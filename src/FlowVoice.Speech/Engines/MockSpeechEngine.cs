using FlowVoice.Speech.Interfaces;

namespace FlowVoice.Speech.Engines;

public class MockSpeechEngine : ISpeechEngine
{
    private bool _isListening;
    private CancellationTokenSource? _cts;

    public event EventHandler<string>? PartialTranscript;
    public event EventHandler<string>? FinalTranscript;
    public event EventHandler<SpeechError>? Error;

    public bool IsListening => _isListening;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isListening)
        {
            return;
        }

        _isListening = true;
        _cts = new CancellationTokenSource();

        // Simulate speech recognition
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(500, _cts.Token);
                PartialTranscript?.Invoke(this, "This is a mock");

                await Task.Delay(500, _cts.Token);
                PartialTranscript?.Invoke(this, "This is a mock transcript");

                await Task.Delay(500, _cts.Token);
                PartialTranscript?.Invoke(this, "This is a mock transcript for testing");

                await Task.Delay(1000, _cts.Token);
                FinalTranscript?.Invoke(this, "This is a mock transcript for testing FlowVoice without Azure Speech keys.");
            }
            catch (OperationCanceledException)
            {
                // Expected when stopped
            }
        }, _cts.Token);
    }

    public Task StopAsync()
    {
        if (!_isListening)
        {
            return Task.CompletedTask;
        }

        _cts?.Cancel();
        _isListening = false;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
