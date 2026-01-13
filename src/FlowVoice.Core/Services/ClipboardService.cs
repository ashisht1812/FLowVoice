using System.Windows;
using FlowVoice.Core.Interfaces;

namespace FlowVoice.Core.Services;

public class ClipboardService : IClipboardService
{
    private const int MaxRetries = 5;
    private const int RetryDelayMs = 50;

    public async Task<ClipboardBackup?> BackupAsync()
    {
        return await ExecuteWithRetryAsync(() =>
        {
            var backup = new ClipboardBackup();

            // Save complete IDataObject to preserve all formats (text, image, files, etc.)
            var dataObject = Clipboard.GetDataObject();
            if (dataObject != null)
            {
                backup.DataObject = dataObject;
                backup.HasData = true;

                // Also save text separately for convenience
                if (Clipboard.ContainsText())
                {
                    backup.Text = Clipboard.GetText();
                }
            }

            return Task.FromResult(backup);
        });
    }

    public async Task RestoreAsync(ClipboardBackup backup)
    {
        await ExecuteWithRetryAsync<bool>(() =>
        {
            if (backup.HasData && backup.DataObject != null)
            {
                // Restore complete data object to preserve all formats
                Clipboard.SetDataObject(backup.DataObject, true);
            }
            else
            {
                Clipboard.Clear();
            }
            return Task.FromResult(true);
        });
    }

    public async Task<string?> GetTextAsync()
    {
        return await ExecuteWithRetryAsync(() =>
        {
            return Task.FromResult(Clipboard.ContainsText() ? Clipboard.GetText() : null);
        });
    }

    public async Task SetTextAsync(string text)
    {
        await ExecuteWithRetryAsync<bool>(() =>
        {
            Clipboard.SetText(text);
            return Task.FromResult(true);
        });
    }

    private async Task<T?> ExecuteWithRetryAsync<T>(Func<Task<T>> action)
    {
        for (int i = 0; i < MaxRetries; i++)
        {
            try
            {
                return await action();
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                if (i == MaxRetries - 1) throw;
                await Task.Delay(RetryDelayMs);
            }
        }
        return default;
    }
}
