namespace FlowVoice.Speech.Interfaces;

public interface ISpeechEngine : IDisposable
{
    event EventHandler<string>? PartialTranscript;
    event EventHandler<string>? FinalTranscript;
    event EventHandler<SpeechError>? Error;

    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync();
    bool IsListening { get; }
}

public class SpeechError
{
    public string Message { get; set; } = "";
    public Exception? Exception { get; set; }
}
