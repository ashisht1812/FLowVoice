namespace FlowVoice.Core.Interfaces;

public interface IClipboardService
{
    Task<ClipboardBackup?> BackupAsync();
    Task RestoreAsync(ClipboardBackup backup);
    Task<string?> GetTextAsync();
    Task SetTextAsync(string text);
}

public class ClipboardBackup
{
    public string? Text { get; set; }
    public object? DataObject { get; set; }  // Stores complete IDataObject
    public bool HasData { get; set; }
}
