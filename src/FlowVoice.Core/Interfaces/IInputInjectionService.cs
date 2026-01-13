namespace FlowVoice.Core.Interfaces;

public interface IInputInjectionService
{
    Task<InjectionResult> InsertTextAsync(string text, CancellationToken cancellationToken = default);
    Task<InjectionResult> ReplaceSelectionAsync(string text, CancellationToken cancellationToken = default);
}

public class InjectionResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public InjectionMethod MethodUsed { get; set; }

    public static InjectionResult Succeeded(InjectionMethod method) => new() { Success = true, MethodUsed = method };
    public static InjectionResult Failed(string error) => new() { Success = false, ErrorMessage = error };
}

public enum InjectionMethod
{
    SendInput,
    Clipboard
}
