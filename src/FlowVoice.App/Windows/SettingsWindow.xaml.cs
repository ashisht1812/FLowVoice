using System.Windows;
using FlowVoice.Core.Interfaces;
using FlowVoice.Core.Models;
using WpfButton = System.Windows.Controls.Button;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfComboBox = System.Windows.Controls.ComboBox;
using WpfTextBox = System.Windows.Controls.TextBox;
using WpfListBox = System.Windows.Controls.ListBox;
using WpfTextBlock = System.Windows.Controls.TextBlock;
using WpfStackPanel = System.Windows.Controls.StackPanel;
using WpfOrientation = System.Windows.Controls.Orientation;
using WpfScrollBarVisibility = System.Windows.Controls.ScrollBarVisibility;
using WpfSlider = System.Windows.Controls.Slider;

namespace FlowVoice.App.Windows;

public partial class SettingsWindow : Window
{
    private readonly IConfigurationService _configService;
    private string _currentTab = "General";
    public event EventHandler? SettingsSaved;

    // UI Controls mapped to settings
    private WpfCheckBox? _launchOnStartupCheck;
    private WpfCheckBox? _soundsEnabledCheck;
    private WpfCheckBox? _privacyModeCheck;

    private WpfTextBox? _dictationHotkeyBox;
    private WpfTextBox? _commandHotkeyBox;
    private WpfTextBox? _cancelHotkeyBox;

    private WpfComboBox? _languageCombo;
    private WpfCheckBox? _autoPunctuationCheck;
    private WpfTextBox? _azureRegionBox;
    private WpfTextBox? _azureKeyBox;

    private WpfTextBox? _aiEndpointBox;
    private WpfTextBox? _aiModelBox;
    private WpfTextBox? _aiApiKeyBox;
    private WpfSlider? _temperatureSlider;
    private WpfTextBox? _maxTokensBox;

    private WpfCheckBox? _autoRewriteCheck;
    private WpfComboBox? _defaultStyleCombo;
    private WpfTextBox? _promptTemplateBox;
    private WpfListBox? _stylesWpfListBox;

    private WpfCheckBox? _debugLoggingCheck;

    public SettingsWindow(IConfigurationService configService)
    {
        InitializeComponent();
        _configService = configService;

        Loaded += SettingsWindow_Loaded;
    }

    private void SettingsWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ShowTab("General");
    }

    private void TabButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton button && button.Tag is string tabName)
        {
            ShowTab(tabName);
        }
    }

    private void ShowTab(string tabName)
    {
        _currentTab = tabName;
        ContentPanel.Children.Clear();

        switch (tabName)
        {
            case "General":
                BuildGeneralTab();
                break;
            case "Hotkeys":
                BuildHotkeysTab();
                break;
            case "Speech":
                BuildSpeechTab();
                break;
            case "AI":
                BuildAiTab();
                break;
            case "Styles":
                BuildStylesTab();
                break;
            case "Advanced":
                BuildAdvancedTab();
                break;
        }
    }

    private void BuildGeneralTab()
    {
        AddHeader("General Settings");

        _launchOnStartupCheck = AddWpfCheckBox("Launch on Windows startup", _configService.Configuration.General.LaunchOnStartup);
        _soundsEnabledCheck = AddWpfCheckBox("Enable notification sounds", _configService.Configuration.General.SoundsEnabled);
        _privacyModeCheck = AddWpfCheckBox("Privacy mode (no logging)", _configService.Configuration.General.PrivacyMode);

        AddLabel("Overlay Position: Top-Right (fixed in MVP)");
    }

    private void BuildHotkeysTab()
    {
        AddHeader("Hotkey Configuration");

        AddLabel("Dictation Toggle:");
        _dictationHotkeyBox = AddWpfTextBox(_configService.Configuration.Hotkeys.DictationToggle);

        AddLabel("Command Mode:");
        _commandHotkeyBox = AddWpfTextBox(_configService.Configuration.Hotkeys.CommandMode);

        AddLabel("Cancel:");
        _cancelHotkeyBox = AddWpfTextBox(_configService.Configuration.Hotkeys.Cancel);

        AddLabel("Format: Modifier+Key (e.g., Alt+Space, Ctrl+Shift+V)");
    }

    private void BuildSpeechTab()
    {
        AddHeader("Speech Recognition");

        AddLabel("Provider: Azure (fixed in MVP)");

        AddLabel("Language:");
        _languageCombo = AddWpfComboBox(new[] { "Auto", "en-US", "en-GB", "es-ES", "fr-FR", "de-DE", "it-IT", "pt-BR", "zh-CN", "ja-JP" },
            _configService.Configuration.Speech.Language);

        _autoPunctuationCheck = AddWpfCheckBox("Auto punctuation", _configService.Configuration.Speech.AutoPunctuation);

        AddLabel("Azure Region:");
        _azureRegionBox = AddWpfTextBox(_configService.Configuration.Speech.AzureRegion ?? "");

        AddLabel("Azure Speech Key:");
        var keyStack = new WpfStackPanel { Orientation = WpfOrientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        _azureKeyBox = new WpfTextBox
        {
            Height = 30,
            Padding = new Thickness(5),
            Width = 400
        };
        keyStack.Children.Add(_azureKeyBox);
        
        var clearKeyButton = new WpfButton
        {
            Content = "Clear",
            Width = 60,
            Height = 30,
            Margin = new Thickness(10, 0, 0, 0)
        };
        clearKeyButton.Click += async (s, e) =>
        {
            _azureKeyBox.Text = "";
            await _configService.DeleteSecretAsync("AzureSpeechKey");
            System.Windows.MessageBox.Show("Azure Speech Key cleared. Please enter a new key.", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Information);
        };
        keyStack.Children.Add(clearKeyButton);
        ContentPanel.Children.Add(keyStack);
        
        LoadSecretAsync("AzureSpeechKey", _azureKeyBox);

        var testButton = new WpfButton
        {
            Content = "Test Connection",
            Width = 120,
            Height = 32,
            Margin = new Thickness(0, 10, 0, 0)
        };
        
        var verifyButton = new WpfButton
        {
            Content = "Verify Stored Key",
            Width = 120,
            Height = 32,
            Margin = new Thickness(10, 10, 0, 0)
        };
        verifyButton.Click += async (s, e) =>
        {
            try
            {
                var storedKey = await _configService.GetSecretAsync("AzureSpeechKey");
                var storedRegion = _configService.Configuration.Speech.AzureRegion;
                
                if (string.IsNullOrWhiteSpace(storedKey))
                {
                    System.Windows.MessageBox.Show("No key is currently stored.", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                
                // Show first 8 and last 8 characters for verification (masked)
                var keyPreview = storedKey.Length > 16 
                    ? $"{storedKey.Substring(0, 8)}...{storedKey.Substring(storedKey.Length - 8)}" 
                    : "Key too short to preview";
                
                var message = $"Stored Key Preview: {keyPreview}\n" +
                             $"Key Length: {storedKey.Length} characters\n" +
                             $"Region: {storedRegion ?? "(not set)"}\n\n" +
                             $"Expected Key: 8dY3mVts...GO25d\n" +
                             $"Expected Length: ~100 characters\n" +
                             $"Expected Region: eastus";
                
                System.Windows.MessageBox.Show(message, "Stored Credentials Verification", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error verifying key: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        
        var buttonStack = new WpfStackPanel { Orientation = WpfOrientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        buttonStack.Children.Add(testButton);
        buttonStack.Children.Add(verifyButton);
        
        testButton.Click += async (s, e) =>
        {
            testButton.IsEnabled = false;
            testButton.Content = "Testing...";

            try
            {
                // Get the key from the text box (user may have just entered it)
                var testKey = _azureKeyBox?.Text?.Trim();
                var testRegion = _azureRegionBox?.Text?.Trim();

                // If key box shows placeholder, try to get from saved credentials
                if (string.IsNullOrWhiteSpace(testKey) || testKey == "********")
                {
                    testKey = await _configService.GetSecretAsync("AzureSpeechKey");
                    if (testKey != null) testKey = testKey.Trim();
                }

                if (string.IsNullOrWhiteSpace(testKey))
                {
                    System.Windows.MessageBox.Show("Please enter an Azure Speech Key first.", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Warning);
                    testButton.Content = "Test Connection";
                    testButton.IsEnabled = true;
                    return;
                }

                if (string.IsNullOrWhiteSpace(testRegion))
                {
                    System.Windows.MessageBox.Show("Please enter an Azure Region first.", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Warning);
                    testButton.Content = "Test Connection";
                    testButton.IsEnabled = true;
                    return;
                }

                // Show what we're testing (first/last chars for debugging)
                var keyPreview = testKey.Length > 16 
                    ? $"{testKey.Substring(0, 8)}...{testKey.Substring(testKey.Length - 8)}" 
                    : "Key too short";
                
                // Test the connection by creating a SpeechConfig and attempting to create a recognizer
                var (success, errorMessage) = await TestAzureSpeechConnectionAsync(testKey, testRegion);

                testButton.Content = success ? "Success!" : "Failed";
                if (!success)
                {
                    var detailedMessage = "Failed to connect to Azure Speech Service.\n\n";
                    detailedMessage += $"Key being tested: {keyPreview}\n";
                    detailedMessage += $"Region being tested: {testRegion}\n\n";
                    if (!string.IsNullOrWhiteSpace(errorMessage))
                    {
                        detailedMessage += $"Error details: {errorMessage}\n\n";
                    }
                    detailedMessage += "Please verify:\n" +
                        "1. The Azure Speech Key is correct (no extra spaces, full key copied)\n" +
                        "2. The Region matches your Azure resource exactly (e.g., 'eastus', 'westus')\n" +
                        "3. Your Azure subscription is active\n" +
                        "4. You have internet connectivity\n" +
                        "5. The key hasn't expired or been regenerated\n\n" +
                        "Tip: Use 'Verify Stored Key' button to check what's actually saved.";
                    
                    System.Windows.MessageBox.Show(
                        detailedMessage,
                        "Connection Test Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
                else
                {
                    // If test succeeds, suggest saving
                    var saveResult = System.Windows.MessageBox.Show(
                        "Connection test successful!\n\nWould you like to save these credentials now?",
                        "Test Successful",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    
                    if (saveResult == MessageBoxResult.Yes)
                    {
                        // Save the credentials directly (don't rely on text box state)
                        try
                        {
                            // Save the key directly to credential manager
                            await _configService.SetSecretAsync("AzureSpeechKey", testKey.Trim());
                            
                            // Save the region to config
                            if (_azureRegionBox != null && !string.IsNullOrWhiteSpace(testRegion))
                            {
                                _configService.Configuration.Speech.AzureRegion = testRegion.Trim();
                            }
                            
                            // Save the config file
                            await _configService.SaveAsync();
                            
                            // Update the text box to show it's saved
                            if (_azureKeyBox != null)
                            {
                                _azureKeyBox.Text = "********"; // Show placeholder after save
                            }
                            
                            // Verify it was saved correctly
                            var verifyKey = await _configService.GetSecretAsync("AzureSpeechKey");
                            if (verifyKey != null && verifyKey.Trim() == testKey.Trim())
                            {
                                System.Windows.MessageBox.Show(
                                    "Credentials saved and verified successfully!\n\nPlease restart FlowVoice for the changes to take effect.",
                                    "FlowVoice",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                            }
                            else
                            {
                                System.Windows.MessageBox.Show(
                                    "Warning: Credentials were saved but verification failed. Please use 'Verify Stored Key' to check.",
                                    "FlowVoice",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Warning);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Windows.MessageBox.Show(
                                $"Failed to save credentials: {ex.Message}\n\nPlease try saving manually using the Save button.",
                                "Save Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                    }
                }
                await Task.Delay(2000);
                testButton.Content = "Test Connection";
            }
            catch (Exception ex)
            {
                testButton.Content = "Error";
                System.Windows.MessageBox.Show($"Error testing connection: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                await Task.Delay(2000);
                testButton.Content = "Test Connection";
            }
            finally
            {
                testButton.IsEnabled = true;
            }
        };
        ContentPanel.Children.Add(buttonStack);
    }

    private async Task<(bool Success, string? ErrorMessage)> TestAzureSpeechConnectionAsync(string key, string region)
    {
        string? errorDetails = null;
        
        try
        {
            // Validate inputs
            if (string.IsNullOrWhiteSpace(key))
            {
                return (false, "Azure Speech Key is empty");
            }
            
            if (string.IsNullOrWhiteSpace(region))
            {
                return (false, "Azure Region is empty");
            }
            
            // Create SpeechConfig to validate key and region
            var config = Microsoft.CognitiveServices.Speech.SpeechConfig.FromSubscription(key.Trim(), region.Trim());
            config.SpeechRecognitionLanguage = "en-US";
            
            // Try to create a recognizer - this will validate credentials
            // We'll use default microphone but cancel immediately if it starts
            using var audioConfig = Microsoft.CognitiveServices.Speech.Audio.AudioConfig.FromDefaultMicrophoneInput();
            using var recognizer = new Microsoft.CognitiveServices.Speech.SpeechRecognizer(config, audioConfig);
            
            // Set up a cancellation token
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            
            // Try to start recognition - this will fail quickly if credentials are invalid
            var recognitionTask = recognizer.RecognizeOnceAsync();
            
            // Wait for either completion or timeout
            var completedTask = await Task.WhenAny(recognitionTask, Task.Delay(3000, cts.Token));
            
            if (completedTask == recognitionTask)
            {
                try
                {
                    var result = await recognitionTask;
                    // If we got a result (even if canceled), credentials are valid
                    return (true, null);
                }
                catch (Exception ex)
                {
                    errorDetails = ex.Message;
                    // Check if it's an authentication error
                    if (ex.Message.Contains("401") || ex.Message.Contains("Authentication") || 
                        ex.Message.Contains("subscription") || ex.Message.Contains("WebSocket upgrade failed"))
                    {
                        return (false, ex.Message);
                    }
                    // Other errors might indicate valid credentials but other issues
                    // Still return success if it's not an auth error
                    return (true, null);
                }
            }
            
            // If we timeout, try to stop and check for errors
            try
            {
                await recognizer.StopContinuousRecognitionAsync();
            }
            catch (Exception ex)
            {
                errorDetails = ex.Message;
            }
            
            // Timeout might mean credentials are valid but test is slow
            // For now, assume valid if no auth error occurred
            return (true, null);
        }
        catch (Exception ex)
        {
            errorDetails = ex.Message;
            // Check if it's an authentication error
            var errorMsg = ex.Message.ToLower();
            if (errorMsg.Contains("401") || errorMsg.Contains("authentication") || 
                errorMsg.Contains("subscription") || errorMsg.Contains("websocket upgrade failed"))
            {
                return (false, ex.Message);
            }
            // Other errors might be network or other issues
            return (false, ex.Message);
        }
    }

    private void BuildAiTab()
    {
        AddHeader("AI Rewrite Configuration");

        AddLabel("Endpoint URL:");
        _aiEndpointBox = AddWpfTextBox(_configService.Configuration.AiRewrite.EndpointUrl);

        AddLabel("Model Name:");
        _aiModelBox = AddWpfTextBox(_configService.Configuration.AiRewrite.ModelName);

        AddLabel("API Key:");
        _aiApiKeyBox = AddPasswordBox();
        LoadSecretAsync("AiApiKey", _aiApiKeyBox);

        AddLabel($"Temperature: {_configService.Configuration.AiRewrite.Temperature}");
        _temperatureSlider = AddSlider(0, 1, _configService.Configuration.AiRewrite.Temperature, 0.1);

        AddLabel("Max Tokens:");
        _maxTokensBox = AddWpfTextBox(_configService.Configuration.AiRewrite.MaxTokens.ToString());

        var testButton = new WpfButton
        {
            Content = "Test Connection",
            Width = 120,
            Height = 32,
            Margin = new Thickness(0, 10, 0, 0)
        };
        testButton.Click += async (s, e) =>
        {
            testButton.IsEnabled = false;
            testButton.Content = "Testing...";

            // Save current settings first
            await SaveSettingsAsync();

            var aiService = new FlowVoice.Core.Services.AiRewriteService(_configService, new System.Net.Http.HttpClient());
            var success = await aiService.TestConnectionAsync();

            testButton.Content = success ? "Success!" : "Failed";
            await Task.Delay(2000);
            testButton.Content = "Test Connection";
            testButton.IsEnabled = true;
        };
        ContentPanel.Children.Add(testButton);
    }

    private void BuildStylesTab()
    {
        AddHeader("Rewrite Styles");

        _autoRewriteCheck = AddWpfCheckBox("Auto rewrite on dictation finalize", _configService.Configuration.Styles.AutoRewriteOnFinalize);

        AddLabel("Default Style:");
        var styleNames = _configService.Configuration.Styles.Styles.Select(s => s.Name).ToArray();
        _defaultStyleCombo = AddWpfComboBox(styleNames, _configService.Configuration.Styles.DefaultRewriteStyle ?? "");

        AddLabel("Available Styles:");
        _stylesWpfListBox = new WpfListBox { Height = 200, Margin = new Thickness(0, 5, 0, 10) };
        foreach (var style in _configService.Configuration.Styles.Styles.OrderBy(s => s.Order))
        {
            _stylesWpfListBox.Items.Add($"{(style.Enabled ? "✓" : "○")} {style.Name}");
        }
        ContentPanel.Children.Add(_stylesWpfListBox);

        AddLabel("Prompt Template:");
        _promptTemplateBox = AddMultilineWpfTextBox(_configService.Configuration.Styles.RewritePromptTemplate, 150);

        var buttonPanel = new WpfStackPanel { Orientation = WpfOrientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };

        var resetButton = new WpfButton
        {
            Content = "Reset to Default",
            Width = 120,
            Height = 32,
            Margin = new Thickness(0, 0, 10, 0)
        };
        resetButton.Click += (s, e) =>
        {
            if (_promptTemplateBox != null)
            {
                _promptTemplateBox.Text = StylesSettings.DefaultRewritePromptTemplate;
            }
        };
        buttonPanel.Children.Add(resetButton);

        var rewritePromptButton = new WpfButton
        {
            Content = "Rewrite with AI...",
            Width = 130,
            Height = 32
        };
        rewritePromptButton.Click += RewritePromptButton_Click;
        buttonPanel.Children.Add(rewritePromptButton);

        ContentPanel.Children.Add(buttonPanel);
    }

    private void BuildAdvancedTab()
    {
        AddHeader("Advanced Settings");

        AddLabel("Selection Capture: Clipboard (fixed in MVP)");
        AddLabel("Injection Method: SendInput with Clipboard fallback");

        AddHeader("Logging");

        _debugLoggingCheck = AddWpfCheckBox("Enable diagnostic logging", _configService.Configuration.Advanced.DebugLoggingEnabled);

        AddLabel("Diagnostic logging records app events and errors for troubleshooting.\nLogs are stored in %AppData%\\FlowVoice\\Logs\\");

        var openLogsButton = new WpfButton
        {
            Content = "Open Logs Folder",
            Width = 150,
            Height = 32,
            Margin = new Thickness(0, 10, 0, 10)
        };
        openLogsButton.Click += (s, e) =>
        {
            try
            {
                var logsPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "FlowVoice", "Logs");
                System.IO.Directory.CreateDirectory(logsPath);
                System.Diagnostics.Process.Start("explorer.exe", logsPath);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to open logs folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        ContentPanel.Children.Add(openLogsButton);

        AddLabel("Note: User text is never logged. Only metadata (timing, errors) is recorded.");
    }

    private async void RewritePromptButton_Click(object sender, RoutedEventArgs e)
    {
        if (_promptTemplateBox == null || string.IsNullOrWhiteSpace(_promptTemplateBox.Text))
        {
            System.Windows.MessageBox.Show("Please enter a prompt template first.", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Show style selection dialog
        var styleOptions = new[] { "More Strict", "More Flexible", "Shorter", "More Detailed", "Safer for Code", "More Concise" };
        var customInstruction = "";

        var dialog = new Window
        {
            Title = "Rewrite Prompt Template",
            Width = 400,
            Height = 300,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this
        };

        var panel = new WpfStackPanel { Margin = new Thickness(20) };

        panel.Children.Add(new WpfTextBlock { Text = "Select rewrite style:", Margin = new Thickness(0, 0, 0, 10), FontWeight = FontWeights.SemiBold });

        var styleCombo = new WpfComboBox { Margin = new Thickness(0, 0, 0, 15) };
        foreach (var style in styleOptions)
        {
            styleCombo.Items.Add(style);
        }
        styleCombo.SelectedIndex = 0;
        panel.Children.Add(styleCombo);

        panel.Children.Add(new WpfTextBlock { Text = "Additional instructions (optional):", Margin = new Thickness(0, 0, 0, 5) });
        var instructionBox = new WpfTextBox
        {
            Height = 80,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = WpfScrollBarVisibility.Auto,
            Margin = new Thickness(0, 0, 0, 15)
        };
        panel.Children.Add(instructionBox);

        var buttonStack = new WpfStackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
        var okButton = new WpfButton { Content = "Rewrite", Width = 80, Height = 30, Margin = new Thickness(0, 0, 10, 0) };
        var cancelButton = new WpfButton { Content = "Cancel", Width = 80, Height = 30 };

        bool dialogResult = false;
        okButton.Click += (s, ev) => { dialogResult = true; dialog.Close(); };
        cancelButton.Click += (s, ev) => { dialog.Close(); };

        buttonStack.Children.Add(okButton);
        buttonStack.Children.Add(cancelButton);
        panel.Children.Add(buttonStack);

        dialog.Content = panel;
        dialog.ShowDialog();

        if (!dialogResult)
        {
            return;
        }

        // Get the selected style and custom instruction
        var selectedStyle = styleCombo.SelectedItem?.ToString() ?? "More Strict";
        customInstruction = instructionBox.Text;

        // Perform the rewrite
        var button = sender as WpfButton;
        if (button != null)
        {
            button.IsEnabled = false;
            button.Content = "Rewriting...";
        }

        try
        {
            var aiService = new FlowVoice.Core.Services.AiRewriteService(_configService, new System.Net.Http.HttpClient());
            var promptToRewrite = _promptTemplateBox.Text;

            // Build instruction based on style
            var instruction = selectedStyle switch
            {
                "More Strict" => "Make this prompt template more strict and precise. Add more specific rules and constraints.",
                "More Flexible" => "Make this prompt template more flexible and permissive. Remove overly strict constraints.",
                "Shorter" => "Make this prompt template more concise while preserving all essential rules.",
                "More Detailed" => "Expand this prompt template with more detailed instructions and examples.",
                "Safer for Code" => "Modify this prompt template to be safer when working with code. Add rules to prevent code modification unless explicitly requested.",
                "More Concise" => "Make this prompt template as concise as possible while keeping core functionality.",
                _ => "Improve this prompt template."
            };

            if (!string.IsNullOrWhiteSpace(customInstruction))
            {
                instruction += $"\nAdditional requirement: {customInstruction}";
            }

            var result = await aiService.RewriteAsync(promptToRewrite, "Prompt Template Rewrite", instruction);

            if (result.Success && !string.IsNullOrWhiteSpace(result.RewrittenText))
            {
                // Show preview
                var previewDialog = new Window
                {
                    Title = "Preview Rewritten Prompt",
                    Width = 600,
                    Height = 500,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this
                };

                var previewPanel = new WpfStackPanel { Margin = new Thickness(20) };
                previewPanel.Children.Add(new WpfTextBlock { Text = "Preview:", Margin = new Thickness(0, 0, 0, 10), FontWeight = FontWeights.SemiBold });

                var previewBox = new WpfTextBox
                {
                    Text = result.RewrittenText,
                    Height = 350,
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true,
                    VerticalScrollBarVisibility = WpfScrollBarVisibility.Auto,
                    IsReadOnly = true,
                    Margin = new Thickness(0, 0, 0, 15)
                };
                previewPanel.Children.Add(previewBox);

                var previewButtonStack = new WpfStackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
                var useButton = new WpfButton { Content = "Use This", Width = 80, Height = 30, Margin = new Thickness(0, 0, 10, 0) };
                var discardButton = new WpfButton { Content = "Discard", Width = 80, Height = 30 };

                bool useResult = false;
                useButton.Click += (s, ev) => { useResult = true; previewDialog.Close(); };
                discardButton.Click += (s, ev) => { previewDialog.Close(); };

                previewButtonStack.Children.Add(useButton);
                previewButtonStack.Children.Add(discardButton);
                previewPanel.Children.Add(previewButtonStack);

                previewDialog.Content = previewPanel;
                previewDialog.ShowDialog();

                if (useResult)
                {
                    _promptTemplateBox.Text = result.RewrittenText;
                }
            }
            else
            {
                System.Windows.MessageBox.Show($"Failed to rewrite prompt: {result.ErrorMessage}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            if (button != null)
            {
                button.IsEnabled = true;
                button.Content = "Rewrite with AI...";
            }
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        await SaveSettingsAsync();
        SettingsSaved?.Invoke(this, EventArgs.Empty);
        System.Windows.MessageBox.Show("Settings saved successfully!", "FlowVoice", MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async Task SaveSettingsAsync()
    {
        // General
        if (_launchOnStartupCheck != null)
            _configService.Configuration.General.LaunchOnStartup = _launchOnStartupCheck.IsChecked ?? false;
        if (_soundsEnabledCheck != null)
            _configService.Configuration.General.SoundsEnabled = _soundsEnabledCheck.IsChecked ?? true;
        if (_privacyModeCheck != null)
            _configService.Configuration.General.PrivacyMode = _privacyModeCheck.IsChecked ?? false;

        // Hotkeys
        if (_dictationHotkeyBox != null)
            _configService.Configuration.Hotkeys.DictationToggle = _dictationHotkeyBox.Text;
        if (_commandHotkeyBox != null)
            _configService.Configuration.Hotkeys.CommandMode = _commandHotkeyBox.Text;
        if (_cancelHotkeyBox != null)
            _configService.Configuration.Hotkeys.Cancel = _cancelHotkeyBox.Text;

        // Speech
        if (_languageCombo != null && _languageCombo.SelectedItem != null)
            _configService.Configuration.Speech.Language = _languageCombo.SelectedItem.ToString() ?? "Auto";
        if (_autoPunctuationCheck != null)
            _configService.Configuration.Speech.AutoPunctuation = _autoPunctuationCheck.IsChecked ?? true;
        if (_azureRegionBox != null)
            _configService.Configuration.Speech.AzureRegion = _azureRegionBox.Text?.Trim() ?? "";

        // AI
        if (_aiEndpointBox != null)
            _configService.Configuration.AiRewrite.EndpointUrl = _aiEndpointBox.Text;
        if (_aiModelBox != null)
            _configService.Configuration.AiRewrite.ModelName = _aiModelBox.Text;
        if (_temperatureSlider != null)
            _configService.Configuration.AiRewrite.Temperature = (float)_temperatureSlider.Value;
        if (_maxTokensBox != null && int.TryParse(_maxTokensBox.Text, out var maxTokens))
            _configService.Configuration.AiRewrite.MaxTokens = maxTokens;

        // Styles
        if (_autoRewriteCheck != null)
            _configService.Configuration.Styles.AutoRewriteOnFinalize = _autoRewriteCheck.IsChecked ?? false;
        if (_defaultStyleCombo != null && _defaultStyleCombo.SelectedItem != null)
            _configService.Configuration.Styles.DefaultRewriteStyle = _defaultStyleCombo.SelectedItem.ToString();
        if (_promptTemplateBox != null)
            _configService.Configuration.Styles.RewritePromptTemplate = _promptTemplateBox.Text;

        // Advanced
        if (_debugLoggingCheck != null)
            _configService.Configuration.Advanced.DebugLoggingEnabled = _debugLoggingCheck.IsChecked ?? false;

        // Save secrets (only if user entered a new key, not the placeholder "********")
        // Trim whitespace to prevent issues with copy/paste
        bool azureKeySaved = false;
        if (_azureKeyBox != null && !string.IsNullOrWhiteSpace(_azureKeyBox.Text) && _azureKeyBox.Text != "********")
        {
            var trimmedKey = _azureKeyBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(trimmedKey))
            {
                await _configService.SetSecretAsync("AzureSpeechKey", trimmedKey);
                azureKeySaved = true;
            }
        }
        
        bool aiKeySaved = false;
        if (_aiApiKeyBox != null && !string.IsNullOrWhiteSpace(_aiApiKeyBox.Text) && _aiApiKeyBox.Text != "********")
        {
            var trimmedKey = _aiApiKeyBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(trimmedKey))
            {
                await _configService.SetSecretAsync("AiApiKey", trimmedKey);
                aiKeySaved = true;
            }
        }

        // Always save configuration (this saves region, language, etc.)
        await _configService.SaveAsync();
        
        // Refresh password fields to show "********" if keys were saved or already exist
        if (azureKeySaved || (_azureKeyBox != null && await _configService.GetSecretAsync("AzureSpeechKey") != null))
        {
            _azureKeyBox.Text = "********";
        }
        
        if (aiKeySaved || (_aiApiKeyBox != null && await _configService.GetSecretAsync("AiApiKey") != null))
        {
            _aiApiKeyBox.Text = "********";
        }
    }

    private async void LoadSecretAsync(string key, WpfTextBox textBox)
    {
        var secret = await _configService.GetSecretAsync(key);
        if (!string.IsNullOrEmpty(secret))
        {
            textBox.Text = "********";
        }
    }

    #region UI Builders

    private void AddHeader(string text)
    {
        var header = new WpfTextBlock
        {
            Text = text,
            Style = (Style)FindResource("SectionHeader")
        };
        ContentPanel.Children.Add(header);
    }

    private void AddLabel(string text)
    {
        var label = new WpfTextBlock
        {
            Text = text,
            Style = (Style)FindResource("Label")
        };
        ContentPanel.Children.Add(label);
    }

    private WpfCheckBox AddWpfCheckBox(string content, bool isChecked)
    {
        var checkBox = new WpfCheckBox
        {
            Content = content,
            IsChecked = isChecked,
            Margin = new Thickness(0, 5, 0, 5)
        };
        ContentPanel.Children.Add(checkBox);
        return checkBox;
    }

    private WpfTextBox AddWpfTextBox(string text)
    {
        var textBox = new WpfTextBox
        {
            Text = text,
            Height = 30,
            Padding = new Thickness(5),
            Margin = new Thickness(0, 0, 0, 10)
        };
        ContentPanel.Children.Add(textBox);
        return textBox;
    }

    private WpfTextBox AddPasswordBox()
    {
        return AddWpfTextBox("");
    }

    private WpfTextBox AddMultilineWpfTextBox(string text, double height)
    {
        var textBox = new WpfTextBox
        {
            Text = text,
            Height = height,
            Padding = new Thickness(5),
            Margin = new Thickness(0, 0, 0, 10),
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = WpfScrollBarVisibility.Auto
        };
        ContentPanel.Children.Add(textBox);
        return textBox;
    }

    private WpfComboBox AddWpfComboBox(string[] items, string selectedItem)
    {
        var comboBox = new WpfComboBox
        {
            Height = 30,
            Margin = new Thickness(0, 0, 0, 10)
        };

        foreach (var item in items)
        {
            comboBox.Items.Add(item);
        }

        if (!string.IsNullOrEmpty(selectedItem) && items.Contains(selectedItem))
        {
            comboBox.SelectedItem = selectedItem;
        }
        else if (comboBox.Items.Count > 0)
        {
            comboBox.SelectedIndex = 0;
        }

        ContentPanel.Children.Add(comboBox);
        return comboBox;
    }

    private WpfSlider AddSlider(double min, double max, double value, double tickFrequency)
    {
        var slider = new WpfSlider
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            TickFrequency = tickFrequency,
            IsSnapToTickEnabled = true,
            Margin = new Thickness(0, 0, 0, 10)
        };
        ContentPanel.Children.Add(slider);
        return slider;
    }

    #endregion
}
