# FlowVoice

**System-wide voice dictation and AI rewrite tool for Windows 10/11**

FlowVoice runs in your system tray and provides:
- **Voice Dictation**: Press a hotkey to dictate into any application
- **AI Rewrite**: Select text anywhere and rewrite it with AI-powered styles
- **Always-on-top Overlay**: Live transcript and command feedback
- **Configurable Styles**: Professional, Concise, Friendly, and more

---

## Features

### Dictation Mode
- Press `Alt+Space` to start/stop dictation
- Speak naturally - AI handles punctuation
- Text inserts at your cursor position
- Works in Notepad, browsers, Slack, Outlook, and more
- Fallback: If injection fails, text copies to clipboard

### Command Mode (AI Rewrite)
- Select text in any app
- Press `Alt+Shift+Space`
- Choose a rewrite style: Concise, Professional, Friendly, etc.
- Preview the result
- Replace selection, copy, or cancel

### Overlay Window
- Top-right position (configurable)
- Shows live transcript during dictation
- Command mode UI for rewriting
- Doesn't steal focus from your work

### Settings
- **General**: Launch on startup, sounds, privacy mode
- **Hotkeys**: Customize all keyboard shortcuts
- **Speech**: Azure Speech provider, language, microphone
- **AI Rewrite**: OpenAI-compatible endpoint, model, temperature
- **Styles**: Enable/disable/reorder/customize rewrite styles
- **Advanced**: Debug logging, injection methods

---

## Prerequisites

- **Windows 10 (build 19041+) or Windows 11**
- **.NET 8 Runtime** (Desktop): [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Azure Speech Service Key** (for speech recognition)
  - Get one free at: https://azure.microsoft.com/services/cognitive-services/speech-services/
  - Free tier: 5 hours/month
- **OpenAI API Key** or compatible endpoint (for AI rewrite)
  - OpenAI: https://platform.openai.com/
  - Or any OpenAI-compatible API (LocalAI, LM Studio, etc.)

---

## Quick Start

### 1. Build the Application

#### Option A: Visual Studio 2022
1. Open `FlowVoice.sln` in Visual Studio 2022
2. Build > Build Solution (or press `Ctrl+Shift+B`)
3. Run the project (F5) or find the executable at:
   ```
   src\FlowVoice.App\bin\Debug\net8.0-windows\FlowVoice.App.exe
   ```

#### Option B: Command Line (requires .NET 8 SDK)
```bash
# From the FlowVoice root directory
dotnet build FlowVoice.sln -c Release

# The executable will be at:
# src\FlowVoice.App\bin\Release\net8.0-windows\FlowVoice.App.exe
```

### 2. First Run (Mock Mode)

The first time you run FlowVoice without Azure keys, it runs in **Mock Mode**:
- Fake speech recognition with sample text
- No real AI calls
- Perfect for testing the UI and flows

You'll see a notification: "FlowVoice is running in MOCK MODE."

### 3. Configure Azure Speech

1. Right-click the FlowVoice tray icon
2. Click **Settings**
3. Go to the **Speech** tab
4. Enter your **Azure Region** (e.g., `westus`, `eastus`)
5. Enter your **Azure Speech Key**
6. Click **Save**

### 4. Configure AI Rewrite

1. In Settings, go to the **AI Rewrite** tab
2. Set **Endpoint URL**: `https://api.openai.com/v1/chat/completions`
   - Or your custom OpenAI-compatible endpoint
3. Set **Model Name**: `gpt-4` or `gpt-3.5-turbo`
4. Enter your **API Key**
5. Adjust **Temperature** (default: 0.3 for consistent rewrites)
6. Click **Test Connection** to verify
7. Click **Save**

### 5. Try It Out

#### Dictation
1. Open Notepad (or any app)
2. Press `Alt+Space`
3. Start speaking: "Hello world, this is a test."
4. Press `Alt+Space` again to stop
5. Text appears at your cursor

#### AI Rewrite
1. Type some text in Notepad: "hey can u send me the report"
2. Select the text
3. Press `Alt+Shift+Space`
4. Choose style: "Professional"
5. Click **Rewrite**
6. Click **Replace** to update the text

---

## Configuration

### Hotkeys

Default hotkeys (changeable in Settings > Hotkeys):
- **Dictation Toggle**: `Alt+Space`
- **Command Mode**: `Alt+Shift+Space`
- **Cancel**: `Escape` (when overlay is active)

Format: `Modifier+Key` (e.g., `Ctrl+Shift+V`, `Win+D`)

### Languages

Supported languages (Settings > Speech > Language):
- Auto-detect
- English (US, GB)
- Spanish, French, German, Italian, Portuguese
- Chinese, Japanese
- Many more via Azure Speech

### Rewrite Styles

**Default Styles** (Settings > Styles):
1. **Concise**: Removes unnecessary words
2. **Professional**: Formal business tone
3. **Friendly**: Warm, conversational
4. **Direct**: Straightforward, clear
5. **Executive**: Brief, bullet-friendly
6. **Polished Email**: Email-ready formatting
7. **Slack Reply**: Casual, readable
8. **PRD Outline**: Structured with headers

**Custom Styles**: Add your own with custom instructions

**Prompt Template**: Advanced users can edit the system prompt in Settings > Styles

### Auto Rewrite on Finalize

Enable in Settings > Styles to automatically rewrite dictated text before inserting.

---

## Packaging as MSIX

See [packaging/MSIX_BUILD_INSTRUCTIONS.md](packaging/MSIX_BUILD_INSTRUCTIONS.md) for detailed instructions on creating a Windows installer.

Quick summary:
1. Build the app in Release mode
2. Use Visual Studio's Windows Application Packaging Project, or
3. Use `makeappx` and `signtool` manually
4. Sign with a certificate (test or production)
5. Distribute the `.msix` file

---

## Troubleshooting

### "Injection failed, copied to clipboard"
- Some apps (UWP, admin windows) block SendInput
- FlowVoice falls back to clipboard paste
- The text is still available - just paste with `Ctrl+V`

### "No text selected"
- Make sure text is highlighted before pressing the command hotkey
- Try again with a small test selection

### Overlay doesn't appear
- Check if FlowVoice is running (tray icon should be visible)
- Try restarting FlowVoice
- Check Settings > Advanced > Debug Logging for errors

### Speech recognition not working
- Verify Azure Speech Key and Region in Settings
- Check your microphone permissions in Windows Settings
- Test your mic in Windows Voice Recorder
- Check Azure portal for quota limits

### AI rewrite errors
- Click "Test Connection" in Settings > AI Rewrite
- Verify API key is correct
- Check endpoint URL format
- Ensure you have API credits/quota

### Hotkeys not working or "Hotkey Registration Failed"
**If you see a hotkey registration failed dialog:**
- The hotkey is already in use by another application
- Click "Yes" to open Settings and choose a different hotkey
- Common conflicts:
  - `Alt+Space` → Spotlight (macOS via Parallels), launchers
  - `Ctrl+Shift+...` → Browser extensions, IDEs
  - `Win+...` → Windows system shortcuts

**To change hotkeys:**
1. Right-click FlowVoice tray icon → Settings
2. Go to Hotkeys tab
3. Enter new hotkey (e.g., `Ctrl+Alt+D`)
4. Click Save
5. Hotkeys update immediately (no restart needed)

**Still not working?**
- Check logs (Settings > Advanced > Open Logs Folder)
- Enable diagnostic logging in Settings > Advanced
- Some apps may block global hotkeys (security software, games)

### Viewing Logs
**Where are logs?**
- Location: `%AppData%\FlowVoice\Logs\`
- Or: Settings > Advanced > "Open Logs Folder" button
- Logs are dated (YYYY-MM-DD.log)
- Kept for 7 days, then auto-deleted

**What's logged?**
- App start/stop times
- Hotkey registration results
- Speech recognition events (metadata only)
- Text injection method (SendInput vs clipboard)
- AI request timing (no user content)
- Errors and warnings

**Privacy:**
- User text is NEVER logged by default
- Only metadata (lengths, durations, success/failure)
- Enable "diagnostic logging" in Settings > Advanced for detailed logs
- Even with diagnostics, user text is excluded for privacy

**Attaching logs to bug reports:**
1. Settings > Advanced > Open Logs Folder
2. Find today's log file (e.g., `2026-01-13.log`)
3. Attach to GitHub issue or support email

---

## Architecture

### Projects
- **FlowVoice.Core**: Services, models, configuration, business logic
- **FlowVoice.Speech**: Speech engine abstraction, Azure implementation, mock engine
- **FlowVoice.App**: WPF UI, tray app, overlay, settings, orchestration

### Key Services
- **ConfigurationService**: JSON config + Windows Credential Manager for secrets
- **ClipboardService**: Clipboard backup/restore with retry logic
- **InputInjectionService**: SendInput (Unicode) with clipboard fallback
- **SelectionCaptureService**: Clipboard-based selection capture
- **AiRewriteService**: OpenAI-compatible HTTP client
- **FlowVoiceOrchestrator**: Coordinates dictation and command flows

### Technologies
- .NET 8 / WPF
- Azure Cognitive Services Speech SDK
- System.Text.Json for configuration
- Windows Credential Manager (advapi32.dll) for secrets
- Win32 APIs (user32.dll) for hotkeys and input injection
- Microsoft.Toolkit.Uwp.Notifications for toast notifications

---

## Development

### Run in Debug Mode
```bash
dotnet run --project src/FlowVoice.App/FlowVoice.App.csproj
```

### Mock Mode (No Keys Required)
Just run without configuring Azure keys. Mock engine will activate automatically.

### Add a New Rewrite Style
1. Open Settings > Styles
2. Scroll to the bottom
3. Click "Add Custom Style" (TODO: implement this UI)
4. Or edit `config.json` directly at:
   ```
   %AppData%\FlowVoice\config.json
   ```

### Debugging
Enable debug logging in Settings > Advanced. Logs appear in console output.

---

## Security & Privacy

- **API Keys**: Stored in Windows Credential Manager (encrypted by OS)
- **Configuration**: Stored in `%AppData%\FlowVoice\config.json` (no secrets)
- **Privacy Mode**: When enabled, disables debug logging
- **No Telemetry**: FlowVoice does not send any data to third parties
- **Local First**: All processing happens on your machine or your configured APIs

---

## Known Limitations (MVP)

- **Overlay Position**: Top-right only (near-caret positioning not yet implemented)
- **Speech Provider**: Azure only (local Whisper placeholder exists but not functional)
- **Selection Capture**: Clipboard method only (UI Automation experimental, not implemented)
- **No Profiles**: Single configuration per user
- **No Collaboration Features**: No teams, meetings, shared dictionaries

---

## Roadmap (Post-MVP)

- [ ] Local Whisper support (offline dictation)
- [ ] Near-caret overlay positioning
- [ ] UI Automation for selection capture
- [ ] Custom dictionaries (names, technical terms)
- [ ] Punctuation commands ("period", "new line")
- [ ] Multiple configuration profiles
- [ ] Dark mode UI
- [ ] Auto-update mechanism

---

## Contributing

FlowVoice is an MVP project. Contributions welcome for:
- Bug fixes
- Performance improvements
- Additional rewrite styles
- UI/UX enhancements
- Documentation

Please open an issue before starting major work.

---

## License

MIT License - see LICENSE file for details

---

## Credits

Built with:
- [Azure Cognitive Services Speech SDK](https://docs.microsoft.com/azure/cognitive-services/speech-service/)
- [Microsoft.Toolkit.Uwp.Notifications](https://github.com/CommunityToolkit/WindowsCommunityToolkit)
- [.NET 8](https://dotnet.microsoft.com/)

Inspired by tools like Dragon NaturallySpeaking, Talon, and modern AI writing assistants.

---

## Support

- **Issues**: Open an issue on GitHub
- **Questions**: Check the Troubleshooting section above
- **Feature Requests**: Open a feature request issue

---

**Happy dictating!** 🎤✨
