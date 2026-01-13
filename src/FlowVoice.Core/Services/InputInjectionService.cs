using System.Runtime.InteropServices;
using FlowVoice.Core.Interfaces;

namespace FlowVoice.Core.Services;

public class InputInjectionService : IInputInjectionService
{
    private readonly IClipboardService _clipboardService;

    public InputInjectionService(IClipboardService clipboardService)
    {
        _clipboardService = clipboardService;
    }

    public async Task<InjectionResult> InsertTextAsync(string text, CancellationToken cancellationToken = default)
    {
        // Try SendInput first
        if (TrySendInputText(text))
        {
            return InjectionResult.Succeeded(InjectionMethod.SendInput);
        }

        // Fallback to clipboard
        return await InsertViaClipboardAsync(text, cancellationToken);
    }

    public async Task<InjectionResult> ReplaceSelectionAsync(string text, CancellationToken cancellationToken = default)
    {
        // When selection exists, typing replaces it automatically
        // So we can use the same insert logic
        return await InsertTextAsync(text, cancellationToken);
    }

    private bool TrySendInputText(string text)
    {
        try
        {
            var inputs = new List<INPUT>();

            foreach (char c in text)
            {
                // Key down
                inputs.Add(new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = c,
                            dwFlags = KEYEVENTF_UNICODE,
                            time = 0,
                            dwExtraInfo = IntPtr.Zero
                        }
                    }
                });

                // Key up
                inputs.Add(new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = c,
                            dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                            time = 0,
                            dwExtraInfo = IntPtr.Zero
                        }
                    }
                });
            }

            uint result = SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf(typeof(INPUT)));
            return result == inputs.Count;
        }
        catch
        {
            return false;
        }
    }

    private async Task<InjectionResult> InsertViaClipboardAsync(string text, CancellationToken cancellationToken)
    {
        try
        {
            // Backup clipboard
            var backup = await _clipboardService.BackupAsync();

            // Set text to clipboard
            await _clipboardService.SetTextAsync(text);

            // Small delay to ensure clipboard is set
            await Task.Delay(50, cancellationToken);

            // Send Ctrl+V
            SendCtrlV();

            // Small delay before restoring
            await Task.Delay(100, cancellationToken);

            // Restore clipboard
            if (backup != null)
            {
                await _clipboardService.RestoreAsync(backup);
            }

            return InjectionResult.Succeeded(InjectionMethod.Clipboard);
        }
        catch (Exception ex)
        {
            return InjectionResult.Failed($"Clipboard injection failed: {ex.Message}");
        }
    }

    private void SendCtrlV()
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
            // V down
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_V,
                        wScan = 0,
                        dwFlags = 0,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            },
            // V up
            new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = VK_V,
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
    private const uint KEYEVENTF_UNICODE = 0x0004;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_V = 0x56;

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
