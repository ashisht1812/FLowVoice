namespace FlowVoice.Core.Interfaces;

public interface IAiRewriteService
{
    Task<RewriteResult> RewriteAsync(
        string text,
        string style,
        string? customInstruction = null,
        string? context = null,
        CancellationToken cancellationToken = default);

    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);
}

public class RewriteResult
{
    public bool Success { get; set; }
    public string? RewrittenText { get; set; }
    public string? ErrorMessage { get; set; }

    public static RewriteResult Succeeded(string text) => new() { Success = true, RewrittenText = text };
    public static RewriteResult Failed(string error) => new() { Success = false, ErrorMessage = error };
}
