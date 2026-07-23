<div align="center">

# 🧠 WinAssistant

### A lightweight, fully offline AI assistant for Windows.

Run a local AI model, chat naturally in Persian or English, launch applications, search files, and interact with Windows — all without an internet connection.

<p>
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D4?style=for-the-badge">
  <img src="https://img.shields.io/badge/.NET-9-512BD4?style=for-the-badge">
  <img src="https://img.shields.io/badge/AI-Google%20Gemma%204-orange?style=for-the-badge">
  <img src="https://img.shields.io/badge/Offline-100%25-success?style=for-the-badge">
  <img src="https://img.shields.io/badge/License-MIT-green?style=for-the-badge">
</p>

**Private. Local. Fast. Native.**

</div>

---

# ✨ Why WinAssistant?

Most AI assistants are either cloud-based or simply chat interfaces.

**WinAssistant** is different.

It combines a local Large Language Model with native Windows integration, allowing you to control your PC using natural language while keeping everything on your own computer.

- 🔒 Completely offline
- 🖥 Native Windows (WPF)
- ⚡ Lightweight and fast
- 🧠 Powered by Google Gemma 4
- 🇮🇷 Persian & English support

No accounts.

No subscriptions.

No telemetry.

No internet required.

---

# 🚀 Features

## 🧠 AI

- Fully offline Google Gemma 4 inference
- Persian & English conversations
- Natural language understanding
- Fast local responses
- Privacy-first design

---

## 🖥 Windows Integration

- Launch installed applications
- Search your files
- Open folders
- Open media files
- Smart command routing

---

## 💬 User Interface

- Native WPF interface
- Modern chat UI
- RTL support
- Typing animation
- Chat avatars
- Responsive layout

---

## ⚙ Background Experience

- Runs in the System Tray
- Double-click tray icon to reopen
- Right-click context menu
- Lightweight background process

---

## 🔒 Privacy

✔ Works completely offline

✔ No cloud services

✔ No telemetry

✔ No tracking

✔ No account required

✔ Your conversations never leave your computer

---

# 📊 Comparison

| Feature | WinAssistant | Microsoft Copilot | GPT4All |
|----------|-------------|-------------------|----------|
| Fully Offline | ✅ | ❌ | ✅ |
| Native Windows UI | ✅ | ❌ | ❌ |
| Launch Applications | ✅ | ✅ | ❌ |
| Search Local Files | ✅ | ✅ | ❌ |
| System Tray | ✅ | ❌ | ❌ |
| Local AI Model | ✅ | ❌ | ✅ |
| Privacy First | ✅ | ❌ | ✅ |

---

# 🛠 Built With

- .NET 9
- WPF
- Google Gemma 4 (GGUF)
- llama.cpp
- Custom Intent Parser
- Custom Command Router

---

# 📋 Requirements

- Windows 10 / 11 (64-bit)
- .NET 9 SDK (only for building)
- ~6 GB free disk space
- Gemma 4 GGUF model

---

# 🚀 Getting Started

## Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/WinAssistant.git

cd WinAssistant
```

---

## Download the model

Download:

```
gemma-4-E2B-it-Q4_K_M.gguf
```

Place it inside:

```
WinAssistant.UI/
└── Models/
    └── gemma-4-E2B-it-Q4_K_M.gguf
```

> The model file is excluded from Git using `.gitignore`.

---

## Build

```bash
dotnet build
```

---

## Run

```bash
dotnet run --project WinAssistant.UI
```

---

## Publish (Standalone)

```bash
dotnet publish WinAssistant.UI -c Release -r win-x64 --self-contained true -o PublishOutput
```

Then copy the **Models** folder next to the generated executable.

---

# 💬 Example Commands

| Command | Result |
|---------|--------|
| Open Notepad | Launches Notepad |
| Open Calculator | Opens Calculator |
| Search budget.xlsx | Searches files |
| Find my resume | Finds matching files |
| Play music | Opens media |
| سلام | Starts a conversation |

---

# 🏗 Architecture

```
               User
                 │
                 ▼
        WinAssistant UI
                 │
                 ▼
          Intent Parser
                 │
                 ▼
         Command Router
          │           │
          ▼           ▼
      AI Chat    Windows Actions
          │
          ▼
Google Gemma 4 (llama.cpp)
```

---

# 📂 Project Structure

```
WinAssistant/
├── WinAssistant.AI/
├── WinAssistant.Actions/
├── WinAssistant.Core/
├── WinAssistant.UI/
│   ├── Assets/
│   ├── Models/
│   └── MainWindow.xaml
├── WinAssistant.sln
└── README.md
```

---

# 🗺 Roadmap

### Completed

- [x] Offline AI Chat
- [x] Native WPF UI
- [x] File Search
- [x] Application Launcher
- [x] System Tray Support
- [x] RTL Support
- [x] Intent Routing

### Planned

- [ ] Voice Commands
- [ ] Speech Recognition
- [ ] Text-to-Speech
- [ ] Plugin System
- [ ] Automation Workflows
- [ ] OCR
- [ ] Local Document RAG
- [ ] Multi-model Support

---

# 🤝 Contributing

Contributions are welcome!

1. Fork the repository

2. Create a feature branch

```bash
git checkout -b feature/my-feature
```

3. Commit your changes

```bash
git commit -m "Add awesome feature"
```

4. Push your branch

```bash
git push origin feature/my-feature
```

5. Open a Pull Request

---

# 📄 License

This project is licensed under the **MIT License**.

See the **LICENSE** file for details.

---

# 🙏 Acknowledgements

- Google Gemma
- llama.cpp
- Microsoft (.NET & WPF)
- The Open Source Community

---

<div align="center">

### ⭐ If you like this project, consider giving it a Star!

**WinAssistant — Your AI Assistant. Your Windows. Your Privacy.**

</div>
