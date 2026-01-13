# FlowVoice Quick Start Guide

Get FlowVoice running in 5 minutes!

## For Users (Binary Installation)

### Prerequisites
- Windows 10 (19041+) or Windows 11
- .NET 8 Desktop Runtime: https://dotnet.microsoft.com/download/dotnet/8.0

### Steps
1. Download `FlowVoice.msix` from releases
2. Double-click to install
3. Launch FlowVoice from Start Menu
4. Configure in Settings:
   - **Speech Tab**: Add Azure Speech Key and Region
   - **AI Tab**: Add OpenAI API Key
5. Test it:
   - Press `Alt+Space` to dictate
   - Select text and press `Alt+Shift+Space` to rewrite

---

## For Developers (Build from Source)

### Prerequisites
- Windows 10/11
- .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0
- Visual Studio 2022 (optional but recommended)
- Git

### Quick Build

```powershell
# Clone the repository
git clone https://github.com/yourorg/FlowVoice.git
cd FlowVoice

# Build
dotnet build FlowVoice.sln -c Release

# Run
cd src\FlowVoice.App\bin\Release\net8.0-windows
.\FlowVoice.App.exe
```

### With Visual Studio

1. Open `FlowVoice.sln`
2. Press `F5` to run in debug mode
3. Or `Ctrl+Shift+B` to build

---

## Mock Mode (No API Keys Required)

FlowVoice automatically runs in **Mock Mode** if no Azure Speech key is configured:
- Simulated speech recognition
- Simulated AI rewrites
- Perfect for testing the UI and flows

Just run the app - you'll see a "Mock Mode" notification.

---

## Adding API Keys

### Azure Speech (Required for real dictation)

1. Go to https://portal.azure.com
2. Create a Speech Service resource (free tier available)
3. Copy the **Key** and **Region**
4. In FlowVoice: Right-click tray icon > Settings > Speech tab
5. Enter Key and Region, click Save

### OpenAI API (Required for real AI rewriting)

1. Go to https://platform.openai.com/api-keys
2. Create an API key
3. In FlowVoice: Settings > AI Rewrite tab
4. Enter endpoint: `https://api.openai.com/v1/chat/completions`
5. Enter model: `gpt-4` or `gpt-3.5-turbo`
6. Enter API key, click Save

---

## Testing

### Test Dictation
1. Open Notepad
2. Press `Alt+Space`
3. Say: "Hello world, this is a test."
4. Press `Alt+Space` again
5. Text should appear in Notepad

### Test AI Rewrite
1. In Notepad, type: "hey can u help me out"
2. Select the text
3. Press `Alt+Shift+Space`
4. Choose "Professional" style
5. Click "Rewrite"
6. Click "Replace"

---

## Configuration Location

All settings stored in:
```
%AppData%\FlowVoice\config.json
```

API keys stored securely in Windows Credential Manager.

---

## Troubleshooting

**"Hotkey Registration Failed" dialog appears**
- The hotkey is already in use by another app
- Click "Yes" to open Settings
- Change to a different hotkey (e.g., `Ctrl+Alt+D` instead of `Alt+Space`)
- Click Save - new hotkeys work immediately

**Where are logs?**
- Settings > Advanced > "Open Logs Folder"
- Or navigate to: `%AppData%\FlowVoice\Logs\`
- Enable "diagnostic logging" in Settings > Advanced for detailed logs

**"Command not found: dotnet"**
- Install .NET 8 SDK: https://dotnet.microsoft.com/download

**Build errors in Visual Studio**
- Make sure you have the .NET Desktop Development workload installed
- Tools > Get Tools and Features > .NET Desktop Development

**Overlay doesn't appear**
- Check system tray for FlowVoice icon
- Right-click icon > Settings to verify configuration

**"Injection failed, copied to clipboard"**
- Normal for some apps (UWP, admin windows)
- Just press Ctrl+V to paste

---

## Next Steps

- Read the full [README.md](README.md)
- Check [ARCHITECTURE.md](ARCHITECTURE.md) for code structure
- See [packaging/MSIX_BUILD_INSTRUCTIONS.md](packaging/MSIX_BUILD_INSTRUCTIONS.md) for distribution

---

**Happy coding!** 🚀
