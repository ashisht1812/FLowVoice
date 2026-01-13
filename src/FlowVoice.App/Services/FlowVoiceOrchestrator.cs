using FlowVoice.Core.Interfaces;
using FlowVoice.Core.Services;
using FlowVoice.Speech.Interfaces;
using System.Text;

namespace FlowVoice.App.Services;

public class FlowVoiceOrchestrator
{
    private readonly ISpeechEngine _speechEngine;
    private readonly IAiRewriteService _aiRewrite;
    private readonly IInputInjectionService _inputInjection;
    private readonly ISelectionCaptureService _selectionCapture;
    private readonly IConfigurationService _config;
    private readonly NotificationService _notifications;
    private readonly LoggingService _logging;

    private readonly StringBuilder _currentTranscript = new();
    private CancellationTokenSource? _currentCts;

    public event EventHandler<string>? PartialTranscriptUpdated;
    public event EventHandler<DictationCompletedEventArgs>? DictationCompleted;
    public event EventHandler<RewriteCompletedEventArgs>? RewriteCompleted;
    public event EventHandler<string>? ErrorOccurred;

    public bool IsListening => _speechEngine.IsListening;
    public bool IsProcessing { get; private set; }
    public IConfigurationService ConfigService => _config;

    public FlowVoiceOrchestrator(
        ISpeechEngine speechEngine,
        IAiRewriteService aiRewrite,
        IInputInjectionService inputInjection,
        ISelectionCaptureService selectionCapture,
        IConfigurationService config,
        NotificationService notifications,
        LoggingService logging)
    {
        _speechEngine = speechEngine;
        _aiRewrite = aiRewrite;
        _inputInjection = inputInjection;
        _selectionCapture = selectionCapture;
        _config = config;
        _notifications = notifications;
        _logging = logging;

        _speechEngine.PartialTranscript += OnPartialTranscript;
        _speechEngine.FinalTranscript += OnFinalTranscript;
        _speechEngine.Error += OnSpeechError;
    }

    public async Task StartDictationAsync()
    {
        if (IsListening)
        {
            await StopDictationAsync();
            return;
        }

        _currentTranscript.Clear();
        _currentCts = new CancellationTokenSource();

        try
        {
            _logging.LogInfo("Starting dictation");
            await _speechEngine.StartAsync(_currentCts.Token);
        }
        catch (Exception ex)
        {
            _logging.LogError($"Failed to start dictation: {ex.Message}");
            ErrorOccurred?.Invoke(this, $"Failed to start dictation: {ex.Message}");
        }
    }

    public async Task StopDictationAsync()
    {
        if (!IsListening)
        {
            return;
        }

        try
        {
            await _speechEngine.StopAsync();

            var finalText = _currentTranscript.ToString().Trim();
            if (string.IsNullOrWhiteSpace(finalText))
            {
                DictationCompleted?.Invoke(this, new DictationCompletedEventArgs { Success = false });
                return;
            }

            IsProcessing = true;

            // Apply auto-rewrite if enabled
            if (_config.Configuration.Styles.AutoRewriteOnFinalize &&
                !string.IsNullOrWhiteSpace(_config.Configuration.Styles.DefaultRewriteStyle))
            {
                var rewriteResult = await _aiRewrite.RewriteAsync(
                    finalText,
                    _config.Configuration.Styles.DefaultRewriteStyle,
                    cancellationToken: _currentCts?.Token ?? default);

                if (rewriteResult.Success && !string.IsNullOrWhiteSpace(rewriteResult.RewrittenText))
                {
                    finalText = rewriteResult.RewrittenText;
                }
            }

            // Inject the text
            _logging.LogInfo($"Dictation complete, inserting text (length: {finalText.Length})");
            var injectionResult = await _inputInjection.InsertTextAsync(finalText, _currentCts?.Token ?? default);

            IsProcessing = false;

            if (injectionResult.Success)
            {
                _logging.LogInfo($"Text injection succeeded via {injectionResult.MethodUsed}");
                _notifications.ShowSuccess("Dictation inserted");
                DictationCompleted?.Invoke(this, new DictationCompletedEventArgs
                {
                    Success = true,
                    Text = finalText
                });
            }
            else
            {
                // Copy to clipboard as fallback
                _logging.LogWarning($"Text injection failed: {injectionResult.ErrorMessage}, using clipboard fallback");
                System.Windows.Clipboard.SetText(finalText);
                _notifications.ShowError("Injection failed, copied to clipboard");
                DictationCompleted?.Invoke(this, new DictationCompletedEventArgs
                {
                    Success = false,
                    Text = finalText
                });
            }
        }
        catch (Exception ex)
        {
            IsProcessing = false;
            ErrorOccurred?.Invoke(this, $"Error during dictation: {ex.Message}");
        }
    }

    public async Task StartCommandModeAsync()
    {
        IsProcessing = true;
        _logging.LogInfo("Starting command mode (selection capture)");

        try
        {
            // Capture selected text
            var captureResult = await _selectionCapture.CaptureSelectedTextAsync();

            if (!captureResult.Success || string.IsNullOrWhiteSpace(captureResult.SelectedText))
            {
                _logging.LogWarning($"Selection capture failed: {captureResult.ErrorMessage}");
                ErrorOccurred?.Invoke(this, captureResult.ErrorMessage ?? "No text selected");
                IsProcessing = false;
                return;
            }

            _logging.LogInfo($"Selection captured (length: {captureResult.SelectedText.Length})");

            // Show command mode UI with selected text
            // This will be handled by the overlay window
            RewriteCompleted?.Invoke(this, new RewriteCompletedEventArgs
            {
                OriginalText = captureResult.SelectedText,
                InCommandMode = true
            });

            IsProcessing = false;
        }
        catch (Exception ex)
        {
            IsProcessing = false;
            _logging.LogError($"Command mode error: {ex.Message}");
            ErrorOccurred?.Invoke(this, $"Command mode error: {ex.Message}");
        }
    }

    public async Task<string?> ExecuteRewriteAsync(string text, string style, string? customInstruction = null)
    {
        try
        {
            IsProcessing = true;

            var styleConfig = _config.Configuration.Styles.Styles
                .FirstOrDefault(s => s.Name == style && s.Enabled);

            if (styleConfig == null)
            {
                ErrorOccurred?.Invoke(this, $"Style '{style}' not found or disabled");
                IsProcessing = false;
                return null;
            }

            var instruction = customInstruction ?? styleConfig.Instruction;

            var result = await _aiRewrite.RewriteAsync(text, style, instruction);

            IsProcessing = false;

            if (result.Success)
            {
                return result.RewrittenText;
            }
            else
            {
                ErrorOccurred?.Invoke(this, result.ErrorMessage ?? "Rewrite failed");
                return null;
            }
        }
        catch (Exception ex)
        {
            IsProcessing = false;
            ErrorOccurred?.Invoke(this, $"Rewrite error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> ReplaceSelectionAsync(string text)
    {
        try
        {
            var result = await _inputInjection.ReplaceSelectionAsync(text);

            if (result.Success)
            {
                _notifications.ShowSuccess("Text replaced");
                return true;
            }
            else
            {
                System.Windows.Clipboard.SetText(text);
                _notifications.ShowError("Injection failed, copied to clipboard");
                return false;
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Replace error: {ex.Message}");
            return false;
        }
    }

    public void Cancel()
    {
        _currentCts?.Cancel();
        if (IsListening)
        {
            _ = _speechEngine.StopAsync();
        }
        IsProcessing = false;
        _currentTranscript.Clear();
    }

    private void OnPartialTranscript(object? sender, string text)
    {
        PartialTranscriptUpdated?.Invoke(this, text);
    }

    private void OnFinalTranscript(object? sender, string text)
    {
        if (_currentTranscript.Length > 0)
        {
            _currentTranscript.Append(" ");
        }
        _currentTranscript.Append(text);
        PartialTranscriptUpdated?.Invoke(this, _currentTranscript.ToString());
    }

    private void OnSpeechError(object? sender, SpeechError error)
    {
        ErrorOccurred?.Invoke(this, error.Message);
    }
}

public class DictationCompletedEventArgs : EventArgs
{
    public bool Success { get; set; }
    public string? Text { get; set; }
}

public class RewriteCompletedEventArgs : EventArgs
{
    public string? OriginalText { get; set; }
    public string? RewrittenText { get; set; }
    public bool InCommandMode { get; set; }
}
