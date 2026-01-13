using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using Microsoft.Extensions.DependencyInjection;
using FlowVoice.App.Services;
using FlowVoice.App.Windows;
using FlowVoice.Core.Interfaces;
using FlowVoice.Core.Services;
using FlowVoice.Speech.Engines;
using FlowVoice.Speech.Interfaces;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace FlowVoice.App;

public partial class App : Application
{
    private NotifyIcon? _trayIcon;
    private IServiceProvider? _serviceProvider;
    private HotkeyManager? _hotkeyManager;
    private FlowVoiceOrchestrator? _orchestrator;
    private OverlayWindow? _overlayWindow;
    private IConfigurationService? _configService;
    private LoggingService? _loggingService;
    private NotificationService? _notificationService;
    private bool _useMockMode;

    private async void Application_Startup(object sender, StartupEventArgs e)
    {
        // Load configuration first (before DI to avoid async issues)
        var tempConfigService = new ConfigurationService();
        await tempConfigService.LoadAsync();

        // Check for mock mode (if no Azure key is set, use mock)
        _useMockMode = string.IsNullOrEmpty(await tempConfigService.GetSecretAsync("AzureSpeechKey"));

        // Setup dependency injection
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Get the final config service from DI
        _configService = _serviceProvider.GetRequiredService<IConfigurationService>();

        // Get logging and notification services
        _loggingService = _serviceProvider.GetRequiredService<LoggingService>();
        _notificationService = _serviceProvider.GetRequiredService<NotificationService>();

        // Log startup
        _loggingService.LogInfo($"FlowVoice starting (version 1.0.0, mock mode: {_useMockMode})");

        // Get orchestrator
        _orchestrator = _serviceProvider.GetRequiredService<FlowVoiceOrchestrator>();

        // Setup overlay window
        _overlayWindow = new OverlayWindow(_orchestrator);

        // Setup hotkeys
        SetupHotkeys();

        // Setup tray icon
        SetupTrayIcon();

        // Hide main window (we run in tray)
        MainWindow = _overlayWindow;
        _overlayWindow.Hide();

        if (_useMockMode)
        {
            MessageBox.Show(
                "FlowVoice is running in MOCK MODE.\n\n" +
                "No Azure Speech key detected. Speech recognition will use simulated data.\n" +
                "Configure Azure Speech and OpenAI keys in Settings for full functionality.",
                "FlowVoice - Mock Mode",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Configuration
        services.AddSingleton<IConfigurationService, ConfigurationService>();

        // Logging
        services.AddSingleton<LoggingService>();

        // Core Services
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<IInputInjectionService, InputInjectionService>();
        services.AddSingleton<ISelectionCaptureService, SelectionCaptureService>();
        services.AddSingleton<IAiRewriteService, AiRewriteService>();
        services.AddSingleton<System.Net.Http.HttpClient>();

        // Speech Engine - resolved based on mock mode flag set at startup
        services.AddSingleton<ISpeechEngine>(sp =>
        {
            if (_useMockMode)
            {
                return new MockSpeechEngine();
            }
            else
            {
                var config = sp.GetRequiredService<IConfigurationService>();
                // Pass config service so credentials are read dynamically each time
                var language = config.Configuration.Speech.Language ?? "Auto";
                return new AzureSpeechEngine(config, language);
            }
        });

        // App Services
        services.AddSingleton<NotificationService>();
        services.AddSingleton<FlowVoiceOrchestrator>();
    }

    private void SetupHotkeys()
    {
        if (_configService == null || _orchestrator == null || _overlayWindow == null)
            return;

        _hotkeyManager = new HotkeyManager();

        // Need a window handle for hotkeys - use a hidden helper window
        var helperWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false
        };
        helperWindow.Show();
        helperWindow.Hide();

        var hwnd = new WindowInteropHelper(helperWindow).Handle;
        _hotkeyManager.Initialize(hwnd);

        // Subscribe to hotkey failure events
        _hotkeyManager.HotkeyFailed += OnHotkeyFailed;

        // Register dictation hotkey
        var dictationHotkey = _configService.Configuration.Hotkeys.DictationToggle;
        var dictationReg = _hotkeyManager.RegisterHotkey(dictationHotkey, async () =>
        {
            if (_orchestrator.IsListening)
            {
                await _orchestrator.StopDictationAsync();
            }
            else
            {
                _overlayWindow.ShowDictationMode();
                await _orchestrator.StartDictationAsync();
            }
        }, "Dictation Toggle");

        if (dictationReg != null)
        {
            _loggingService?.LogInfo($"Registered dictation hotkey: {dictationHotkey}");
        }

        // Register command mode hotkey
        var commandHotkey = _configService.Configuration.Hotkeys.CommandMode;
        var commandReg = _hotkeyManager.RegisterHotkey(commandHotkey, async () =>
        {
            await _orchestrator.StartCommandModeAsync();
        }, "Command Mode");

        if (commandReg != null)
        {
            _loggingService?.LogInfo($"Registered command mode hotkey: {commandHotkey}");
        }

        // Register cancel hotkey
        var cancelHotkey = _configService.Configuration.Hotkeys.Cancel;
        var cancelReg = _hotkeyManager.RegisterHotkey(cancelHotkey, () =>
        {
            _orchestrator.Cancel();
            _overlayWindow.Hide();
        }, "Cancel");

        if (cancelReg != null)
        {
            _loggingService?.LogInfo($"Registered cancel hotkey: {cancelHotkey}");
        }
    }

    private void OnHotkeyFailed(object? sender, HotkeyFailedEventArgs e)
    {
        _loggingService?.LogWarning($"Hotkey registration failed: {e.HotkeyName} ({e.HotkeyString}) - Reason: {e.Reason}");
        _notificationService?.ShowHotkeyConflict(e.HotkeyName, e.HotkeyString);

        // Show a message box with options
        Dispatcher.Invoke(() =>
        {
            var result = MessageBox.Show(
                $"Failed to register hotkey '{e.HotkeyName}' ({e.HotkeyString}).\n\n" +
                $"This hotkey may already be in use by another application.\n\n" +
                $"Would you like to open Settings to change it?",
                "Hotkey Registration Failed",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes && _configService != null)
            {
                var settingsWindow = new SettingsWindow(_configService);
                settingsWindow.SettingsSaved += OnSettingsSaved;
                settingsWindow.ShowDialog();
                settingsWindow.SettingsSaved -= OnSettingsSaved;
            }
        });
    }

    private void SetupTrayIcon()
    {
        _trayIcon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application, // Replace with custom icon
            Visible = true,
            Text = "FlowVoice"
        };

        var contextMenu = new ContextMenuStrip();

        var startDictationItem = new ToolStripMenuItem("Start Dictation (Alt+Space)");
        startDictationItem.Click += async (s, e) =>
        {
            if (_orchestrator != null && _overlayWindow != null)
            {
                _overlayWindow.ShowDictationMode();
                await _orchestrator.StartDictationAsync();
            }
        };
        contextMenu.Items.Add(startDictationItem);

        var commandModeItem = new ToolStripMenuItem("Command Mode (Alt+Shift+Space)");
        commandModeItem.Click += async (s, e) =>
        {
            if (_orchestrator != null)
            {
                await _orchestrator.StartCommandModeAsync();
            }
        };
        contextMenu.Items.Add(commandModeItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        var settingsItem = new ToolStripMenuItem("Settings");
        settingsItem.Click += (s, e) =>
        {
            if (_configService != null)
            {
                var settingsWindow = new SettingsWindow(_configService);
                settingsWindow.SettingsSaved += OnSettingsSaved;
                settingsWindow.ShowDialog();
                settingsWindow.SettingsSaved -= OnSettingsSaved;
            }
        };
        contextMenu.Items.Add(settingsItem);

        contextMenu.Items.Add(new ToolStripSeparator());

        var quitItem = new ToolStripMenuItem("Quit");
        quitItem.Click += (s, e) => Shutdown();
        contextMenu.Items.Add(quitItem);

        _trayIcon.ContextMenuStrip = contextMenu;

        _trayIcon.DoubleClick += (s, e) =>
        {
            if (_configService != null)
            {
                var settingsWindow = new SettingsWindow(_configService);
                settingsWindow.SettingsSaved += OnSettingsSaved;
                settingsWindow.ShowDialog();
                settingsWindow.SettingsSaved -= OnSettingsSaved;
            }
        };
    }

    private async void OnSettingsSaved(object? sender, EventArgs e)
    {
        // Reload configuration to get updated settings (region, language, etc.)
        if (_configService != null)
        {
            await _configService.LoadAsync();
        }
        
        // Re-register hotkeys with new settings
        if (_hotkeyManager != null && _configService != null && _orchestrator != null && _overlayWindow != null)
        {
            _hotkeyManager.UnregisterAll();
            SetupHotkeys();
        }
        
        // Speech engine now reads credentials dynamically, so no restart needed!
        _loggingService?.LogInfo("Settings saved. Speech engine will use new credentials on next dictation start.");
    }

    private void Application_Exit(object sender, ExitEventArgs e)
    {
        _loggingService?.LogInfo("FlowVoice shutting down");
        _hotkeyManager?.Dispose();
        _trayIcon?.Dispose();
        (_serviceProvider as IDisposable)?.Dispose();
    }
}
