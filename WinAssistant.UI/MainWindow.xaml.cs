using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using WinAssistant.AI;
using WinAssistant.Core;
using WinAssistant.Actions;
using Forms = System.Windows.Forms;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;
using Brushes = System.Windows.Media.Brushes;
using Orientation = System.Windows.Controls.Orientation;
using FlowDirection = System.Windows.FlowDirection;
namespace WinAssistant.UI;

public partial class MainWindow : Window
{
    private enum StatusState { Loading, Ready, Error }

    private GemmaService? _gemma;
    private readonly CommandRouter _router = new(new IAction[]
{
    new OpenAppAction(),
    new SearchFileAction(),
    new VolumeAction(),
    new PowerAction(),
    new BrightnessAction(),
    new WifiAction(),
    new WallpaperAction(),
});
    private bool _isModelLoading = true;
    private bool _isSending;

    private DispatcherTimer? _typingTimer;
    private Ellipse[]? _typingDots;
    private int _typingStep;

    private Forms.NotifyIcon? _trayIcon;
    private bool _isExiting;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        InitializeTrayIcon();
    }

   private void InitializeTrayIcon()
{
    try
    {
        // بارگذاری آیکون از فایل embedded resource
        var iconUri = new Uri("pack://application:,,,/Assets/tray.ico");
        var streamInfo = System.Windows.Application.GetResourceStream(iconUri);

        if (streamInfo != null)
        {
            // ساخت آیکون از استریم
            using (var stream = streamInfo.Stream)
            {
                var icon = new System.Drawing.Icon(stream);
                _trayIcon = new Forms.NotifyIcon
                {
                    Icon = icon,          // ← آیکون شما نمایش داده می‌شود
                    Visible = true,
                    Text = "دستیار هوشمند ویندوز"
                };
            }
        }
        else
        {
            // در صورت نبود فایل، از آیکون پیش‌فرض استفاده کن
            _trayIcon = new Forms.NotifyIcon
            {
                Icon = System.Drawing.SystemIcons.Application,
                Visible = true,
                Text = "دستیار هوشمند ویندوز"
            };
        }
    }
    catch (Exception)
    {
        // در صورت بروز خطا، آیکون پیش‌فرض
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            Text = "دستیار هوشمند ویندوز"
        };
    }

    // رویدادها و منو
    _trayIcon!.DoubleClick += (_, _) => ShowFromTray();

    var menu = new Forms.ContextMenuStrip();
    menu.Items.Add("باز کردن", null, (_, _) => ShowFromTray());
    menu.Items.Add(new Forms.ToolStripSeparator());
    menu.Items.Add("خروج", null, (_, _) => ExitApplication());
    _trayIcon.ContextMenuStrip = menu;
}
    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            _trayIcon?.ShowBalloonTip(1500, "دستیار هوشمند ویندوز", "برنامه در پس‌زمینه فعال باقی موند.", Forms.ToolTipIcon.Info);
            return;
        }

        _trayIcon?.Dispose();
        base.OnClosing(e);
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
        System.Windows.Application.Current.Shutdown();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        SetStatus("در حال بارگذاری مدل...", StatusState.Loading);
        AddMessage("در حال بارگذاری... لطفا چند ثانیه منتظر بمانید", isUser: false);

        var modelPath = System.IO.Path.Combine(AppContext.BaseDirectory, "Models", "gemma-4-E2B-it-Q4_K_M.gguf");

        if (!File.Exists(modelPath))
        {
            SetStatus("مدل پیدا نشد", StatusState.Error);
            AddMessage($"فایل مدل پیدا نشد:\n{modelPath}", isUser: false);
            return;
        }

        try
        {
            _gemma = await Task.Run(() => new GemmaService(modelPath));
            _isModelLoading = false;
            SetStatus("آماده", StatusState.Ready);
            AddMessage("سلام، چطور می‌تونم کمک کنم؟", isUser: false);
            UpdateSendButtonState();
            InputBox.Focus();
        }
        catch (Exception ex)
        {
            SetStatus("خطا در بارگذاری", StatusState.Error);
            AddMessage($"خطا در بارگذاری مدل:\n{ex.Message}", isUser: false);
        }
    }

    private void InputBox_KeyDown(
    object sender,
    System.Windows.Input.KeyEventArgs e)    {
        if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
        {
            e.Handled = true;
            SendButton_Click(sender, e);
        }
    }

    private void InputBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        PlaceholderText.Visibility = string.IsNullOrEmpty(InputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        UpdateSendButtonState();
    }

    private void UpdateSendButtonState()
    {
        SendButton.IsEnabled = !_isModelLoading && !_isSending && !string.IsNullOrWhiteSpace(InputBox.Text);
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        var userText = InputBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(userText) || _gemma is null || _isModelLoading || _isSending)
            return;

        InputBox.Text = string.Empty;
        AddMessage(userText, isUser: true);

        _isSending = true;
        UpdateSendButtonState();
        InputBox.IsEnabled = false;

        var typingRow = StartTypingIndicator();

        try
        {
            string response;

            // اگه Router منتظر جواب یه سوال قبلی بود، این پیام رو مستقیم به همون اکشن بده
            // (بدون اینکه دوباره از مدل بخوایم تشخیص قصد بده)
            if (_router.IsAwaitingFollowUp)
            {
                response = await _router.ContinueAsync(userText);
            }
            else
            {
                var rawOutput = await _gemma.AskAsync(userText);
                var intent = IntentParser.TryParse(rawOutput);

                response = intent is null
                    ? "نتونستم منظورت رو بفهمم، دوباره امتحان کن."
                    : await _router.RouteAsync(intent);
            }

            StopTypingIndicator(typingRow);
            AddMessage(response, isUser: false);
        }
        catch (Exception ex)
        {
            StopTypingIndicator(typingRow);
            AddMessage($"خطا: {ex.Message}", isUser: false);
        }
        finally
        {
            _isSending = false;
            InputBox.IsEnabled = true;
            UpdateSendButtonState();
            InputBox.Focus();
        }
    }

    private void SetStatus(string text, StatusState state)
    {
        StatusText.Text = text;
        StatusDot.Fill = state switch
        {
            StatusState.Ready => new SolidColorBrush(Color.FromRgb(0x19, 0xC3, 0x7D)),
            StatusState.Error => new SolidColorBrush(Color.FromRgb(0xE5, 0x48, 0x48)),
            _ => new SolidColorBrush(Color.FromRgb(0xF5, 0xA6, 0x23)),
        };
    }

    private void AddMessage(string text, bool isUser)
    {
        var row = BuildMessageRow(text, isUser);
        ChatPanel.Children.Add(row);
        ChatScroll.ScrollToEnd();
    }

    private static DockPanel BuildMessageRow(string text, bool isUser)
    {
        var row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 6, 0, 6) };

        FrameworkElement avatar = BuildAvatar(isUser);
        FrameworkElement content = isUser ? BuildUserBubble(text) : BuildAssistantContent(text);

        var dock = isUser ? Dock.Right : Dock.Left;
        avatar.Margin = isUser ? new Thickness(10, 0, 0, 0) : new Thickness(0, 0, 10, 0);

        DockPanel.SetDock(avatar, dock);
        DockPanel.SetDock(content, dock);
        row.Children.Add(avatar);
        row.Children.Add(content);

        return row;
    }

    private static readonly SolidColorBrush AccentGreenBrush = new(Color.FromRgb(0x19, 0xC3, 0x7D));
    private static readonly SolidColorBrush AccentPurpleBrush = new(Color.FromRgb(0x6B, 0x5B, 0xE0));

    private static FrameworkElement BuildAvatar(bool isUser)
    {
        const double size = 32;
        var grid = new Grid
        {
            Width = size,
            Height = size,
            VerticalAlignment = VerticalAlignment.Top,
            Clip = new EllipseGeometry(new Point(size / 2, size / 2), size / 2, size / 2)
        };

        grid.Children.Add(new Ellipse
        {
            Width = size,
            Height = size,
            Fill = isUser ? AccentPurpleBrush : AccentGreenBrush
        });

        grid.Children.Add(isUser ? BuildPersonIcon() : BuildBotIcon());

        return grid;
    }

    private static Canvas BuildBotIcon()
    {
        var canvas = new Canvas { Width = 32, Height = 32 };

        var head = new Rectangle { Width = 14, Height = 10, RadiusX = 3, RadiusY = 3, Fill = Brushes.White };
        Canvas.SetLeft(head, 9);
        Canvas.SetTop(head, 13);
        canvas.Children.Add(head);

        var eyeL = new Ellipse { Width = 2.4, Height = 2.4, Fill = AccentGreenBrush };
        Canvas.SetLeft(eyeL, 12.3);
        Canvas.SetTop(eyeL, 16.8);
        canvas.Children.Add(eyeL);

        var eyeR = new Ellipse { Width = 2.4, Height = 2.4, Fill = AccentGreenBrush };
        Canvas.SetLeft(eyeR, 17.3);
        Canvas.SetTop(eyeR, 16.8);
        canvas.Children.Add(eyeR);

        var antennaStem = new Rectangle { Width = 1.6, Height = 4, Fill = Brushes.White };
        Canvas.SetLeft(antennaStem, 15.2);
        Canvas.SetTop(antennaStem, 9);
        canvas.Children.Add(antennaStem);

        var antennaBall = new Ellipse { Width = 3, Height = 3, Fill = Brushes.White };
        Canvas.SetLeft(antennaBall, 14.5);
        Canvas.SetTop(antennaBall, 6.5);
        canvas.Children.Add(antennaBall);

        return canvas;
    }

    private static Canvas BuildPersonIcon()
    {
        var canvas = new Canvas { Width = 32, Height = 32 };

        var body = new Ellipse { Width = 22, Height = 20, Fill = Brushes.White };
        Canvas.SetLeft(body, 5);
        Canvas.SetTop(body, 18);
        canvas.Children.Add(body);

        var head = new Ellipse { Width = 11, Height = 11, Fill = Brushes.White };
        Canvas.SetLeft(head, 10.5);
        Canvas.SetTop(head, 7);
        canvas.Children.Add(head);

        return canvas;
    }

    private static Border BuildUserBubble(string text)
    {
        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF4, 0xF4, 0xF6)),
            CornerRadius = new CornerRadius(16, 16, 4, 16),
            Padding = new Thickness(14, 10, 14, 10),
            MaxWidth = 480,
            Child = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = FlowDirection.RightToLeft,
                TextAlignment = TextAlignment.Right,
                Foreground = Brushes.Black,
                FontSize = 14
            }
        };
    }

    private static Border BuildAssistantContent(string text)
    {
        return new Border
        {
            Padding = new Thickness(2, 6, 2, 6),
            MaxWidth = 520,
            Child = new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = FlowDirection.RightToLeft,
                TextAlignment = TextAlignment.Right,
                Foreground = new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)),
                FontSize = 14,
                LineHeight = 22
            }
        };
    }

    private DockPanel StartTypingIndicator()
    {
        var dots = new[] { new Ellipse(), new Ellipse(), new Ellipse() };
        var dotsPanel = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var dot in dots)
        {
            dot.Width = 7;
            dot.Height = 7;
            dot.Margin = new Thickness(3, 0, 3, 0);
            dot.Fill = new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0xA5));
            dot.Opacity = 0.35;
            dotsPanel.Children.Add(dot);
        }

        var bubble = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0xF4, 0xF4, 0xF6)),
            CornerRadius = new CornerRadius(16),
            Padding = new Thickness(14, 12, 14, 12),
            Child = dotsPanel
        };

        var avatar = BuildAvatar(isUser: false);
        avatar.Margin = new Thickness(0, 0, 10, 0);

        var row = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 6, 0, 6) };
        DockPanel.SetDock(avatar, Dock.Left);
        DockPanel.SetDock(bubble, Dock.Left);
        row.Children.Add(avatar);
        row.Children.Add(bubble);

        ChatPanel.Children.Add(row);
        ChatScroll.ScrollToEnd();

        _typingDots = dots;
        _typingStep = 0;
        _typingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _typingTimer.Tick += TypingTimer_Tick;
        _typingTimer.Start();

        return row;
    }

    private void TypingTimer_Tick(object? sender, EventArgs e)
    {
        if (_typingDots is null) return;

        for (var i = 0; i < _typingDots.Length; i++)
            _typingDots[i].Opacity = i == _typingStep ? 1.0 : 0.35;

        _typingStep = (_typingStep + 1) % _typingDots.Length;
    }

    private void StopTypingIndicator(DockPanel row)
    {
        if (_typingTimer is not null)
        {
            _typingTimer.Tick -= TypingTimer_Tick;
            _typingTimer.Stop();
            _typingTimer = null;
        }

        _typingDots = null;
        ChatPanel.Children.Remove(row);
    }
}