using System.Windows;
using System.Windows.Media;
using FlowVoice.App.Services;
using FlowVoice.Core.Models;
using WpfBrush = System.Windows.Media.Brush;

namespace FlowVoice.App.Windows;

public partial class OverlayWindow : Window
{
    private readonly FlowVoiceOrchestrator _orchestrator;
    private string? _currentOriginalText;
    private string? _currentRewrittenText;

    public OverlayWindow(FlowVoiceOrchestrator orchestrator)
    {
        InitializeComponent();
        _orchestrator = orchestrator;

        // Position window at top-right
        var workingArea = SystemParameters.WorkArea;
        Left = workingArea.Right - Width - 20;
        Top = 20;

        // Subscribe to events
        _orchestrator.PartialTranscriptUpdated += OnTranscriptUpdated;
        _orchestrator.RewriteCompleted += OnRewriteCompleted;
        _orchestrator.ErrorOccurred += OnErrorOccurred;

        Loaded += OverlayWindow_Loaded;
    }

    private void OverlayWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // Prevent window from stealing focus
        var helper = new System.Windows.Interop.WindowInteropHelper(this);
        SetWindowLong(helper.Handle, GWL_EXSTYLE, GetWindowLong(helper.Handle, GWL_EXSTYLE) | WS_EX_NOACTIVATE);
    }

    public void ShowDictationMode()
    {
        Dispatcher.Invoke(() =>
        {
            CommandModePanel.Visibility = Visibility.Collapsed;
            TranscriptText.Visibility = Visibility.Visible;
            RewriteButton.Visibility = Visibility.Collapsed;
            ReplaceButton.Visibility = Visibility.Collapsed;
            CopyButton.Visibility = Visibility.Collapsed;

            TranscriptText.Text = "Start speaking...";
            SetStatus("Listening...", System.Windows.Media.Brushes.Green);

            Show();
            Activate();
        });
    }

    public void ShowCommandMode(string selectedText, List<RewriteStyle> styles)
    {
        Dispatcher.Invoke(() =>
        {
            _currentOriginalText = selectedText;

            CommandModePanel.Visibility = Visibility.Visible;
            TranscriptText.Visibility = Visibility.Collapsed;
            RewriteButton.Visibility = Visibility.Visible;
            ReplaceButton.Visibility = Visibility.Collapsed;
            CopyButton.Visibility = Visibility.Collapsed;
            ResultPanel.Visibility = Visibility.Collapsed;

            SelectedText.Text = selectedText.Length > 400 ? selectedText.Substring(0, 400) + "..." : selectedText;

            StyleComboBox.Items.Clear();
            foreach (var style in styles.Where(s => s.Enabled).OrderBy(s => s.Order))
            {
                StyleComboBox.Items.Add(style.Name);
            }

            if (StyleComboBox.Items.Count > 0)
            {
                StyleComboBox.SelectedIndex = 0;
            }

            CustomInstructionBox.Text = "";
            SetStatus("Command Mode", System.Windows.Media.Brushes.Blue);

            Show();
            Activate();
        });
    }

    private void OnTranscriptUpdated(object? sender, string transcript)
    {
        Dispatcher.Invoke(() =>
        {
            TranscriptText.Text = string.IsNullOrWhiteSpace(transcript) ? "Start speaking..." : transcript;
        });
    }

    private void OnRewriteCompleted(object? sender, RewriteCompletedEventArgs e)
    {
        if (e.InCommandMode && !string.IsNullOrWhiteSpace(e.OriginalText))
        {
            ShowCommandMode(e.OriginalText, _orchestrator.ConfigService.Configuration.Styles.Styles);
        }
    }

    private void OnErrorOccurred(object? sender, string errorMessage)
    {
        Dispatcher.Invoke(() =>
        {
            SetStatus("Error", System.Windows.Media.Brushes.Red);
            TranscriptText.Text = $"Error: {errorMessage}";
            System.Windows.MessageBox.Show(errorMessage, "FlowVoice Error", MessageBoxButton.OK, MessageBoxImage.Error);
        });
    }

    private async void RewriteButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentOriginalText))
        {
            return;
        }

        var selectedStyle = StyleComboBox.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(selectedStyle))
        {
            System.Windows.MessageBox.Show("Please select a style", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetStatus("Processing...", System.Windows.Media.Brushes.Orange);
        RewriteButton.IsEnabled = false;

        var customInstruction = string.IsNullOrWhiteSpace(CustomInstructionBox.Text) ? null : CustomInstructionBox.Text;
        var result = await _orchestrator.ExecuteRewriteAsync(_currentOriginalText, selectedStyle, customInstruction);

        RewriteButton.IsEnabled = true;

        if (!string.IsNullOrWhiteSpace(result))
        {
            _currentRewrittenText = result;
            ResultText.Text = result;
            ResultPanel.Visibility = Visibility.Visible;
            ReplaceButton.Visibility = Visibility.Visible;
            CopyButton.Visibility = Visibility.Visible;
            SetStatus("Rewrite Complete", System.Windows.Media.Brushes.Green);
        }
        else
        {
            SetStatus("Rewrite Failed", System.Windows.Media.Brushes.Red);
        }
    }

    private async void ReplaceButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentRewrittenText))
        {
            return;
        }

        SetStatus("Replacing...", System.Windows.Media.Brushes.Orange);
        await _orchestrator.ReplaceSelectionAsync(_currentRewrittenText);
        Hide();
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentRewrittenText))
        {
            return;
        }

        System.Windows.Clipboard.SetText(_currentRewrittenText);
        System.Windows.MessageBox.Show("Copied to clipboard", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _orchestrator.Cancel();
        Hide();
    }

    private void SetStatus(string text, WpfBrush color)
    {
        StatusText.Text = text;
        StatusIndicator.Fill = color;
    }

    protected override void OnClosed(EventArgs e)
    {
        _orchestrator.PartialTranscriptUpdated -= OnTranscriptUpdated;
        _orchestrator.RewriteCompleted -= OnRewriteCompleted;
        _orchestrator.ErrorOccurred -= OnErrorOccurred;
        base.OnClosed(e);
    }

    #region Win32 API for NoActivate

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    #endregion
}
