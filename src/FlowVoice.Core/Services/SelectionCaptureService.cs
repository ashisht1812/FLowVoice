using System.Runtime.InteropServices;
using FlowVoice.Core.Interfaces;

namespace FlowVoice.Core.Services;

public class SelectionCaptureService : ISelectionCaptureService
{
    private readonly IClipboardService _clipboardService;

    public SelectionCaptureService(IClipboardService clipboardService)
    {
        _clipboardService = clipboardService;
    }

    public async Task<SelectionCaptureResult> CaptureSelectedTextAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Backup current clipboard
            var backup = await _clipboardService.BackupAsync();

            // Clear clipboard to detect if copy worked
            await _clipboardService.SetTextAsync("");

            // Send Ctrl+C
            SendCtrlC();

            // Wait a bit for the copy to complete
            await Task.Delay(150, cancellationToken);

            // Get the copied text
            var selectedText = await _clipboardService.GetTextAsync();

            // Restore original clipboard
            if (backup != null)
            {
                await _clipboardService.RestoreAsync(backup);
            }

            if (string.IsNullOrWhiteSpace(selectedText))
            {
                return SelectionCaptureResult.Failed("No text selected or selection is empty");
            }

            return SelectionCaptureResult.Succeeded(selectedText);
        }
        catch (Exception ex)
        {
            return SelectionCaptureResult.Failed($"Failed to capture selection: {ex.Message}");
        }
    }

    private void SendCtrlC()
    {
        var inputs = new INPUT[]
        {
            // Ctrl down
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_CONTROL,
                        wScan = 0,
                        dwFlags = 0,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            },
            // C down
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_C,
                        wScan = 0,
                        dwFlags = 0,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            },
            // C up
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_C,
                        wScan = 0,
                        dwFlags = KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            },
            // Ctrl up
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_CONTROL,
                        wScan = 0,
                        dwFlags = KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
    }

    #region Win32 API

    private const int INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_C = 0x43;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public int type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    #endregion
}
