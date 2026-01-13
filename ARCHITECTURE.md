# FlowVoice Architecture

This document explains the internal structure and design of FlowVoice.

---

## Project Structure

```
FlowVoice/
├── src/
│   ├── FlowVoice.Core/           # Business logic, services, models
│   │   ├── Interfaces/           # Service contracts
│   │   ├── Models/               # Configuration, data models
│   │   └── Services/             # Core service implementations
│   │
│   ├── FlowVoice.Speech/         # Speech recognition abstraction
│   │   ├── Interfaces/           # ISpeechEngine
│   │   └── Engines/              # Azure, Mock implementations
│   │
│   └── FlowVoice.App/            # WPF UI, orchestration
│       ├── Services/             # App-specific services
│       ├── Windows/              # WPF windows (Overlay, Settings)
│       ├── App.xaml              # Application entry point
│       └── app.manifest          # Windows manifest
│
├── packaging/                    # MSIX packaging assets
├── README.md
├── QUICKSTART.md
├── ARCHITECTURE.md               # This file
└── FlowVoice.sln
```

---

## Layer Architecture

### 1. FlowVoice.Core (Business Logic)

**Responsibility**: Platform-agnostic business logic, configuration, and core services.

**Key Components**:

- **Models** (`Models/`)
  - `AppConfiguration`: Root configuration object
  - `GeneralSettings`, `HotkeySettings`, `SpeechSettings`, etc.
  - `RewriteStyle`: Represents a rewrite style preset

- **Interfaces** (`Interfaces/`)
  - `IConfigurationService`: Load/save config, manage secrets
  - `IClipboardService`: Backup/restore clipboard
  - `IInputInjectionService`: Insert/replace text
  - `ISelectionCaptureService`: Capture selected text
  - `IAiRewriteService`: AI rewrite API calls

- **Services** (`Services/`)
  - `ConfigurationService`: JSON file + Windows Credential Manager
  - `ClipboardService`: Clipboard management with retry logic
  - `InputInjectionService`: SendInput (Unicode) + clipboard fallback
  - `SelectionCaptureService`: Clipboard-based selection capture
  - `AiRewriteService`: OpenAI-compatible HTTP client

**Dependencies**: None (pure .NET 8)

---

### 2. FlowVoice.Speech (Speech Recognition)

**Responsibility**: Speech-to-text abstraction and implementations.

**Key Components**:

- **Interfaces** (`Interfaces/`)
  - `ISpeechEngine`: Speech engine contract
    - `StartAsync()`, `StopAsync()`
    - Events: `PartialTranscript`, `FinalTranscript`, `Error`

- **Engines** (`Engines/`)
  - `AzureSpeechEngine`: Azure Cognitive Services Speech SDK
    - Streaming recognition
    - Continuous dictation mode
    - Language support
  - `MockSpeechEngine`: Fake engine for testing
    - Simulates partial/final transcripts
    - No API calls

**Dependencies**:
- `FlowVoice.Core`
- `Microsoft.CognitiveServices.Speech` (Azure only)

---

### 3. FlowVoice.App (UI & Orchestration)

**Responsibility**: WPF user interface, tray app, hotkeys, and flow orchestration.

**Key Components**:

- **App.xaml / App.xaml.cs**
  - Entry point
  - Dependency injection setup
  - Tray icon creation
  - Hotkey registration
  - Mock mode detection

- **Services** (`Services/`)
  - `HotkeyManager`: Global hotkey registration (Win32 API)
  - `NotificationService`: Windows toast notifications
  - `FlowVoiceOrchestrator`: Main flow coordinator
    - Dictation flow: Start → Transcript → Stop → Inject
    - Command flow: Capture → Rewrite → Replace/Copy

- **Windows** (`Windows/`)
  - `OverlayWindow.xaml`: Always-on-top overlay
    - Dictation mode UI
    - Command mode UI
    - Status indicator
    - Non-focus-stealing (WS_EX_NOACTIVATE)
  - `SettingsWindow.xaml`: Configuration UI
    - Tab-based navigation
    - Dynamic UI generation
    - Secret management

**Dependencies**:
- `FlowVoice.Core`
- `FlowVoice.Speech`
- `Microsoft.Extensions.DependencyInjection`
- `Microsoft.Toolkit.Uwp.Notifications`

---

## Key Design Patterns

### Dependency Injection

All services are registered in `App.xaml.cs`:

```csharp
services.AddSingleton<IConfigurationService, ConfigurationService>();
services.AddSingleton<IClipboardService, ClipboardService>();
services.AddSingleton<ISpeechEngine>(sp => {
    // Factory: Create Azure or Mock based on config
});
```

### Event-Driven Architecture

Speech engines and orchestrator use events for loose coupling:

```csharp
_speechEngine.PartialTranscript += OnPartialTranscript;
_speechEngine.FinalTranscript += OnFinalTranscript;
```

### Strategy Pattern (Speech Engines)

`ISpeechEngine` abstraction allows swapping providers:
- `AzureSpeechEngine` (production)
- `MockSpeechEngine` (development)
- Future: `WhisperEngine` (local)

### Repository Pattern (Configuration)

`IConfigurationService` abstracts storage:
- JSON file for settings
- Windows Credential Manager for secrets

---

## Data Flow

### Dictation Flow

```
User presses Alt+Space
  ↓
HotkeyManager triggers event
  ↓
App.xaml.cs calls Orchestrator.StartDictationAsync()
  ↓
Orchestrator.StartDictationAsync()
  → Shows overlay window (dictation mode)
  → Calls ISpeechEngine.StartAsync()
  ↓
Speech engine streams events:
  → PartialTranscript → Overlay updates live
  → FinalTranscript → Orchestrator accumulates text
  ↓
User presses Alt+Space again
  ↓
Orchestrator.StopDictationAsync()
  → Stops speech engine
  → Optional: Auto-rewrite with default style
  → Calls InputInjectionService.InsertTextAsync()
  ↓
InputInjectionService attempts SendInput
  → Success: Text injected
  → Failure: Falls back to clipboard paste
  ↓
Notification shown, overlay hidden
```

### Command Mode Flow

```
User selects text, presses Alt+Shift+Space
  ↓
HotkeyManager triggers event
  ↓
App.xaml.cs calls Orchestrator.StartCommandModeAsync()
  ↓
Orchestrator.StartCommandModeAsync()
  → Calls SelectionCaptureService.CaptureSelectedTextAsync()
    → Backups clipboard
    → Sends Ctrl+C
    → Reads clipboard
    → Restores clipboard
  → Raises RewriteCompleted event (InCommandMode=true)
  ↓
OverlayWindow.OnRewriteCompleted()
  → Switches to command mode UI
  → Shows selected text preview
  → Populates style dropdown
  ↓
User selects style, clicks "Rewrite"
  ↓
OverlayWindow calls Orchestrator.ExecuteRewriteAsync()
  ↓
Orchestrator.ExecuteRewriteAsync()
  → Calls AiRewriteService.RewriteAsync()
    → Builds prompt from template
    → HTTP POST to AI endpoint
    → Parses response
  → Returns rewritten text
  ↓
Overlay shows result with Replace/Copy buttons
  ↓
User clicks "Replace"
  ↓
Orchestrator.ReplaceSelectionAsync()
  → Calls InputInjectionService.ReplaceSelectionAsync()
  → Text typed (selection auto-replaced)
  → Notification shown
  ↓
Overlay hidden
```

---

## Win32 API Usage

FlowVoice uses several Win32 APIs for low-level functionality:

### Hotkeys (`user32.dll`)
- `RegisterHotKey()`: Register global hotkeys
- `UnregisterHotKey()`: Cleanup on exit

### Input Injection (`user32.dll`)
- `SendInput()`: Inject Unicode keyboard events
  - Simulates typing character by character
  - Works with all keyboard layouts

### Clipboard
- `System.Windows.Clipboard`: .NET wrapper
- Retry logic for `COMException` (clipboard locked)

### Credential Storage (`advapi32.dll`)
- `CredWrite()`: Store encrypted secrets
- `CredRead()`: Retrieve secrets
- `CredDelete()`: Remove secrets

---

## Configuration Storage

### Settings File
**Location**: `%AppData%\FlowVoice\config.json`

**Format**: JSON
```json
{
  "General": {
    "LaunchOnStartup": false,
    "SoundsEnabled": true,
    "PrivacyMode": false
  },
  "Hotkeys": {
    "DictationToggle": "Alt+Space",
    "CommandMode": "Alt+Shift+Space"
  },
  "Styles": {
    "Styles": [
      {
        "Name": "Concise",
        "Instruction": "Make it brief...",
        "Enabled": true,
        "Order": 0
      }
    ]
  }
}
```

**No Secrets**: API keys NOT stored here.

### Secrets (Windows Credential Manager)
Stored as Generic Credentials:
- Target: `FlowVoice_AzureSpeechKey`
- Target: `FlowVoice_AiApiKey`
- Encrypted by Windows, per-user

---

## Error Handling Strategy

### Speech Recognition
- Errors raised via `ISpeechEngine.Error` event
- Orchestrator shows error notification
- Graceful degradation: Mock mode if no key

### AI Rewrite
- HTTP errors caught, shown in overlay
- "Test Connection" button for diagnostics
- User notified of API quota issues

### Input Injection
- Primary: `SendInput()` (may fail in UWP/admin apps)
- Fallback: Clipboard paste (always works)
- User notified: "Injection failed, copied to clipboard"

### Clipboard
- Retry logic (up to 5 attempts, 50ms delay)
- Handles `COMException` (clipboard locked by another app)

---

## Concurrency & Threading

### UI Thread
- All WPF operations (Overlay, Settings)
- Dispatcher.Invoke() for cross-thread updates

### Background Threads
- Speech recognition (Azure SDK uses its own threads)
- AI HTTP calls (async/await)
- Clipboard operations (run on UI thread, but with retries)

### Cancellation
- `CancellationToken` used for all async operations
- User can cancel via Esc hotkey or overlay Cancel button

---

## Security Considerations

### Secrets Storage
- Never stored in plaintext
- Windows Credential Manager (OS-level encryption)
- Per-user, not accessible to other users

### Clipboard Safety
- Always backup before modification
- Always restore after operation
- Handles edge cases (clipboard locked, empty)

### Injection Safety
- Unicode SendInput prevents encoding issues
- Clipboard fallback prevents data loss
- No shell commands or code execution

### Privacy Mode
- Disables debug logging
- No telemetry to third parties
- All data stays local or goes to user's configured APIs

---

## Testing Strategy

### Mock Mode
- `MockSpeechEngine` simulates speech recognition
- No Azure API calls required
- Perfect for UI development and testing

### Manual Testing Checklist
(See README.md "Acceptance tests" section)

### Future: Unit Tests
- Core services are testable (interfaces)
- Mock implementations for dependencies
- Example: `AiRewriteService` with mocked `HttpClient`

---

## Performance Optimizations

### Clipboard Operations
- Retry logic minimizes failures
- Small delays (50-150ms) ensure reliability

### Input Injection
- Unicode SendInput (no clipboard thrashing)
- Fallback only when SendInput fails

### Speech Streaming
- Azure SDK streams partial results
- Live transcript updates (no buffering delay)

### Configuration
- Loaded once at startup
- Cached in memory
- Saved only when user clicks Save

---

## Extensibility Points

### Add a New Speech Provider
1. Implement `ISpeechEngine`
2. Add factory logic in `App.xaml.cs`
3. Add UI in Settings > Speech tab

### Add a New Rewrite Style
1. Edit `StylesSettings.GetDefaultStyles()`
2. Or add via Settings UI

### Custom Prompt Template
1. Settings > Styles > Prompt Template
2. Use placeholders: `{{STYLE}}`, `{{TEXT}}`, `{{CUSTOM_INSTRUCTION}}`

### Alternative AI Providers
- Any OpenAI-compatible API works
- Change endpoint URL in Settings

---

## Build & Deployment

### Debug Build
```powershell
dotnet build -c Debug
```

### Release Build
```powershell
dotnet build -c Release
```

### Publish (Self-Contained)
```powershell
dotnet publish src/FlowVoice.App/FlowVoice.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true
```

### MSIX Package
See [packaging/MSIX_BUILD_INSTRUCTIONS.md](packaging/MSIX_BUILD_INSTRUCTIONS.md)

---

## Known Technical Debt

1. **Icon**: Using default system icon (needs custom .ico)
2. **Settings UI**: Dynamic generation is basic (could use data binding)
3. **Error Logging**: Console only (should write to file in production)
4. **Auto-Update**: Not implemented (manual download required)
5. **Profiles**: Single configuration (no multi-profile support)
6. **UI Tests**: None (manual testing only)

---

## References

- [Azure Speech SDK Docs](https://docs.microsoft.com/azure/cognitive-services/speech-service/)
- [WPF Documentation](https://docs.microsoft.com/dotnet/desktop/wpf/)
- [Windows Credential Manager](https://docs.microsoft.com/windows/win32/api/wincred/)
- [SendInput API](https://docs.microsoft.com/windows/win32/api/winuser/nf-winuser-sendinput)

---

For questions or clarifications, open an issue on GitHub.
