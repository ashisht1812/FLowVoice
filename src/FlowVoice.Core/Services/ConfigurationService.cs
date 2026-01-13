using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.Json;
using FlowVoice.Core.Interfaces;
using FlowVoice.Core.Models;

namespace FlowVoice.Core.Services;

public class ConfigurationService : IConfigurationService
{
    private const string AppName = "FlowVoice";
    private readonly string _configPath;

    public AppConfiguration Configuration { get; private set; } = new();

    public ConfigurationService()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var flowVoiceDir = Path.Combine(appDataPath, AppName);
        Directory.CreateDirectory(flowVoiceDir);
        _configPath = Path.Combine(flowVoiceDir, "config.json");
    }

    public async Task LoadAsync()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(_configPath);
                Configuration = JsonSerializer.Deserialize<AppConfiguration>(json) ?? new AppConfiguration();
            }
            catch
            {
                Configuration = new AppConfiguration();
            }
        }
        else
        {
            Configuration = new AppConfiguration();
        }
    }

    public async Task SaveAsync()
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        var json = JsonSerializer.Serialize(Configuration, options);
        await File.WriteAllTextAsync(_configPath, json);
    }

    public Task<string?> GetSecretAsync(string key)
    {
        return Task.Run(() =>
        {
            try
            {
                var credential = CredentialManager.ReadCredential($"{AppName}_{key}");
                var password = credential?.Password;
                // Trim any whitespace that might have been introduced
                return password?.Trim();
            }
            catch
            {
                return null;
            }
        });
    }

    public Task SetSecretAsync(string key, string value)
    {
        return Task.Run(() =>
        {
            // Trim the value to remove any whitespace issues
            var trimmedValue = value?.Trim() ?? string.Empty;
            
            // Delete existing credential first to ensure clean write
            try
            {
                CredentialManager.DeleteCredential($"{AppName}_{key}");
            }
            catch
            {
                // Ignore if doesn't exist
            }
            
            // Write the credential (use Session persistence instead of LocalMachine to avoid admin issues)
            CredentialManager.WriteCredential($"{AppName}_{key}", "FlowVoice", trimmedValue, CredentialPersistence.Session);
        });
    }

    public Task DeleteSecretAsync(string key)
    {
        return Task.Run(() =>
        {
            try
            {
                CredentialManager.DeleteCredential($"{AppName}_{key}");
            }
            catch
            {
                // Ignore if doesn't exist
            }
        });
    }
}

// Windows Credential Manager wrapper
internal static class CredentialManager
{
    public static void WriteCredential(string target, string username, string password, CredentialPersistence persistence)
    {
        var credential = new NativeCredential
        {
            TargetName = target,
            UserName = username,
            CredentialBlob = password,
            Persist = (int)persistence,
            Type = 1, // GENERIC
            AttributeCount = 0
        };

        if (!CredWrite(ref credential, 0))
        {
            throw new InvalidOperationException("Failed to write credential");
        }
    }

    public static NetworkCredential? ReadCredential(string target)
    {
        if (!CredRead(target, 1, 0, out var credPtr))
        {
            return null;
        }

        try
        {
            var credential = Marshal.PtrToStructure<NativeCredential>(credPtr);
            return new NetworkCredential
            {
                UserName = credential.UserName,
                Password = credential.CredentialBlob
            };
        }
        finally
        {
            CredFree(credPtr);
        }
    }

    public static void DeleteCredential(string target)
    {
        CredDelete(target, 1, 0);
    }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredWrite([In] ref NativeCredential credential, [In] int flags);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool CredFree(IntPtr credential);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CredDelete(string target, int type, int flags);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public int Flags;
        public int Type;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetName;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlobPtr;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetAlias;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string UserName;

        public string CredentialBlob
        {
            get
            {
                if (CredentialBlobPtr == IntPtr.Zero || CredentialBlobSize == 0) return string.Empty;
                // CredentialBlobSize is in bytes, Unicode is 2 bytes per char
                var charCount = CredentialBlobSize / 2;
                var result = Marshal.PtrToStringUni(CredentialBlobPtr, charCount) ?? string.Empty;
                // Remove any null terminators that might have been included
                return result.TrimEnd('\0');
            }
            set
            {
                // Free previous allocation if any
                if (CredentialBlobPtr != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(CredentialBlobPtr);
                    CredentialBlobPtr = IntPtr.Zero;
                }
                
                if (value == null) value = string.Empty;
                // CredentialBlobSize should be the exact byte count (Windows API handles null terminator)
                CredentialBlobSize = Encoding.Unicode.GetByteCount(value);
                CredentialBlobPtr = Marshal.StringToCoTaskMemUni(value);
            }
        }
    }
}

public class NetworkCredential
{
    public string? UserName { get; set; }
    public string? Password { get; set; }
}

public enum CredentialPersistence
{
    Session = 1,
    LocalMachine = 2,
    Enterprise = 3
}
