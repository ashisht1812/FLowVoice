namespace FlowVoice.Core.Interfaces;

public interface ISelectionCaptureService
{
    Task<SelectionCaptureResult> CaptureSelectedTextAsync(CancellationToken cancellationToken = default);
}

public class SelectionCaptureResult
{
    public bool Success { get; set; }
    public string? SelectedText { get; set; }
    public string? ErrorMessage { get; set; }

    public static SelectionCaptureResult Succeeded(string text) => new() { Success = true, SelectedText = text };
    public static SelectionCaptureResult Failed(string error) => new() { Success = false, ErrorMessage = error };
}
