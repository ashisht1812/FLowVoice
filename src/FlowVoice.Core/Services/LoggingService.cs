using System.IO;
using System.Text;
using FlowVoice.Core.Interfaces;

namespace FlowVoice.Core.Services;

public class LoggingService
{
    private readonly IConfigurationService _configService;
    private readonly string _logDirectory;
    private readonly object _logLock = new();
    private string? _currentLogFile;

    public LoggingService(IConfigurationService configService)
    {
        _configService = configService;
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _logDirectory = Path.Combine(appDataPath, "FlowVoice", "Logs");
        Directory.CreateDirectory(_logDirectory);
    }

    public void LogInfo(string message, bool includeContent = false)
    {
        Log("INFO", message, includeContent);
    }

    public void LogWarning(string message, bool includeContent = false)
    {
        Log("WARN", message, includeContent);
    }

    public void LogError(string message, bool includeContent = false)
    {
        Log("ERROR", message, includeContent);
    }

    public void LogDebug(string message, bool includeContent = false)
    {
        if (_configService.Configuration.Advanced.DebugLoggingEnabled)
        {
            Log("DEBUG", message, includeContent);
        }
    }

    private void Log(string level, string message, bool includeContent)
    {
        try
        {
            // Check if logging is enabled
            if (!_configService.Configuration.Advanced.DebugLoggingEnabled && level == "DEBUG")
            {
                return;
            }

            // Check privacy mode - only log errors in privacy mode
            if (_configService.Configuration.General.PrivacyMode && level != "ERROR")
            {
                return;
            }

            // If message contains user content and content logging is disabled, skip
            if (includeContent && !_configService.Configuration.Advanced.DebugLoggingEnabled)
            {
                return;
            }

            lock (_logLock)
            {
                var logFile = GetCurrentLogFile();
                var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                var logEntry = $"[{timestamp}] [{level}] {message}{Environment.NewLine}";

                File.AppendAllText(logFile, logEntry, Encoding.UTF8);

                // Also write to Debug output for development
                System.Diagnostics.Debug.WriteLine($"[{level}] {message}");
            }
        }
        catch
        {
            // Never let logging crash the app
        }
    }

    private string GetCurrentLogFile()
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        var logFile = Path.Combine(_logDirectory, $"{today}.log");

        // Clean old logs (keep last 7 days)
        if (_currentLogFile != logFile)
        {
            _currentLogFile = logFile;
            CleanOldLogs();
        }

        return logFile;
    }

    private void CleanOldLogs()
    {
        try
        {
            var cutoffDate = DateTime.Now.AddDays(-7);
            var files = Directory.GetFiles(_logDirectory, "*.log");

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.CreationTime < cutoffDate)
                {
                    File.Delete(file);
                }
            }
        }
        catch
        {
            // If cleanup fails, continue
        }
    }

    public string GetLogDirectory()
    {
        return _logDirectory;
    }
}
