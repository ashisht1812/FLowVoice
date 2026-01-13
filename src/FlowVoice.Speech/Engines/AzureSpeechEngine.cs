using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using FlowVoice.Speech.Interfaces;
using FlowVoice.Core.Interfaces;

namespace FlowVoice.Speech.Engines;

public class AzureSpeechEngine : ISpeechEngine
{
    private readonly IConfigurationService? _configService;
    private readonly string? _subscriptionKey; // Fallback if config service not provided
    private readonly string? _region; // Fallback if config service not provided
    private readonly string _language;
    private SpeechRecognizer? _recognizer;
    private bool _isListening;

    public event EventHandler<string>? PartialTranscript;
    public event EventHandler<string>? FinalTranscript;
    public event EventHandler<SpeechError>? Error;

    public bool IsListening => _isListening;

    // Constructor with config service (preferred - reads credentials dynamically)
    public AzureSpeechEngine(IConfigurationService configService, string language = "en-US")
    {
        _configService = configService;
        _language = language == "Auto" ? "en-US" : language;
    }

    // Legacy constructor for backward compatibility
    public AzureSpeechEngine(string subscriptionKey, string region, string language = "en-US")
    {
        _subscriptionKey = subscriptionKey;
        _region = region;
        _language = language == "Auto" ? "en-US" : language;
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isListening)
        {
            return;
        }

        try
        {
            // Read credentials dynamically from config service if available
            string subscriptionKey;
            string region;
            string language = _language;

            if (_configService != null)
            {
                // Read fresh credentials each time
                var key = await _configService.GetSecretAsync("AzureSpeechKey");
                subscriptionKey = key?.Trim() ?? "";
                region = _configService.Configuration.Speech.AzureRegion?.Trim() ?? "westus";
                var configLanguage = _configService.Configuration.Speech.Language;
                if (!string.IsNullOrWhiteSpace(configLanguage) && configLanguage != "Auto")
                {
                    language = configLanguage;
                }
            }
            else
            {
                // Use fallback credentials from constructor
                subscriptionKey = _subscriptionKey ?? "";
                region = _region ?? "westus";
            }

            if (string.IsNullOrWhiteSpace(subscriptionKey))
            {
                Error?.Invoke(this, new SpeechError
                {
                    Message = "Azure Speech Key is not configured. Please set it in Settings."
                });
                return;
            }

            var config = SpeechConfig.FromSubscription(subscriptionKey, region);
            config.SpeechRecognitionLanguage = language;
            config.EnableDictation();

            var audioConfig = AudioConfig.FromDefaultMicrophoneInput();
            _recognizer = new SpeechRecognizer(config, audioConfig);

            _recognizer.Recognizing += (sender, e) =>
            {
                if (e.Result.Reason == ResultReason.RecognizingSpeech && !string.IsNullOrWhiteSpace(e.Result.Text))
                {
                    PartialTranscript?.Invoke(this, e.Result.Text);
                }
            };

            _recognizer.Recognized += (sender, e) =>
            {
                if (e.Result.Reason == ResultReason.RecognizedSpeech && !string.IsNullOrWhiteSpace(e.Result.Text))
                {
                    FinalTranscript?.Invoke(this, e.Result.Text);
                }
            };

            _recognizer.Canceled += (sender, e) =>
            {
                if (e.Reason == CancellationReason.Error)
                {
                    Error?.Invoke(this, new SpeechError
                    {
                        Message = $"Speech recognition error: {e.ErrorDetails}"
                    });
                }
            };

            await _recognizer.StartContinuousRecognitionAsync();
            _isListening = true;
        }
        catch (Exception ex)
        {
            Error?.Invoke(this, new SpeechError
            {
                Message = "Failed to start speech recognition",
                Exception = ex
            });
            throw;
        }
    }

    public async Task StopAsync()
    {
        if (!_isListening || _recognizer == null)
        {
            return;
        }

        try
        {
            await _recognizer.StopContinuousRecognitionAsync();
            _isListening = false;
        }
        catch (Exception ex)
        {
            Error?.Invoke(this, new SpeechError
            {
                Message = "Failed to stop speech recognition",
                Exception = ex
            });
        }
    }

    public void Dispose()
    {
        if (_isListening)
        {
            StopAsync().Wait();
        }
        _recognizer?.Dispose();
    }
}
