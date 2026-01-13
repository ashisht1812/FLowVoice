namespace FlowVoice.Core.Models;

public class AppConfiguration
{
    public GeneralSettings General { get; set; } = new();
    public HotkeySettings Hotkeys { get; set; } = new();
    public SpeechSettings Speech { get; set; } = new();
    public AiRewriteSettings AiRewrite { get; set; } = new();
    public StylesSettings Styles { get; set; } = new();
    public AdvancedSettings Advanced { get; set; } = new();
}

public class GeneralSettings
{
    public bool LaunchOnStartup { get; set; } = false;
    public string OverlayPosition { get; set; } = "TopRight";
    public bool SoundsEnabled { get; set; } = true;
    public bool PrivacyMode { get; set; } = false;
}

public class HotkeySettings
{
    public string DictationToggle { get; set; } = "Ctrl+Alt+D";
    public string CommandMode { get; set; } = "Ctrl+Alt+R";
    public string Cancel { get; set; } = "Escape";
}

public class SpeechSettings
{
    public string Provider { get; set; } = "Azure";
    public string Language { get; set; } = "Auto";
    public bool AutoPunctuation { get; set; } = true;
    public string? MicrophoneDeviceId { get; set; }

    // Azure-specific settings (stored separately for security)
    public string? AzureRegion { get; set; }
}

public class AiRewriteSettings
{
    public string EndpointUrl { get; set; } = "https://api.openai.com/v1/chat/completions";
    public string ModelName { get; set; } = "gpt-4";
    public float Temperature { get; set; } = 0.3f;
    public int MaxTokens { get; set; } = 1000;

    // API key stored in Windows Credential Manager
}

public class StylesSettings
{
    public List<RewriteStyle> Styles { get; set; } = new();
    public bool AutoRewriteOnFinalize { get; set; } = false;
    public string? DefaultRewriteStyle { get; set; }
    public string RewritePromptTemplate { get; set; } = DefaultRewritePromptTemplate;

    public const string DefaultRewritePromptTemplate = @"You are a text rewriting assistant. Follow these rules:
- Preserve the original meaning and intent
- Do not add new facts or information
- Keep names, technical terms, and numbers exactly as they appear
- Do not modify code blocks unless explicitly asked
- Apply the requested style consistently

Style: {{STYLE}}
{{CUSTOM_INSTRUCTION}}

Text to rewrite:
{{TEXT}}";

    public StylesSettings()
    {
        Styles = GetDefaultStyles();
    }

    public static List<RewriteStyle> GetDefaultStyles()
    {
        return new List<RewriteStyle>
        {
            new RewriteStyle { Name = "Concise", Instruction = "Make the text concise and to the point. Remove unnecessary words while preserving all key information.", Enabled = true, Order = 0 },
            new RewriteStyle { Name = "Professional", Instruction = "Rewrite in a professional, business-appropriate tone. Use formal language and clear structure.", Enabled = true, Order = 1 },
            new RewriteStyle { Name = "Friendly", Instruction = "Make the text warm and friendly. Use a conversational, approachable tone.", Enabled = true, Order = 2 },
            new RewriteStyle { Name = "Direct", Instruction = "Be direct and straightforward. Get to the point immediately with clear, unambiguous language.", Enabled = true, Order = 3 },
            new RewriteStyle { Name = "Executive", Instruction = "Write for an executive audience. Be concise, highlight key points, use bullet points where appropriate.", Enabled = true, Order = 4 },
            new RewriteStyle { Name = "Polished Email", Instruction = "Format as a polished email. Include appropriate greeting if missing, clear paragraphs, and professional closing tone.", Enabled = true, Order = 5 },
            new RewriteStyle { Name = "Slack Reply", Instruction = "Optimize for Slack: casual but clear, use line breaks for readability, friendly tone.", Enabled = true, Order = 6 },
            new RewriteStyle { Name = "PRD Outline", Instruction = "Structure as a PRD outline with clear sections: Overview, Goals, Requirements, Success Metrics. Use headers and bullets.", Enabled = true, Order = 7 }
        };
    }
}

public class RewriteStyle
{
    public string Name { get; set; } = "";
    public string Instruction { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public int Order { get; set; }
    public bool IsCustom { get; set; } = false;
}

public class AdvancedSettings
{
    public string SelectionCaptureMethod { get; set; } = "Clipboard";
    public string InjectionMethod { get; set; } = "SendInput";
    public bool DebugLoggingEnabled { get; set; } = false;
}
