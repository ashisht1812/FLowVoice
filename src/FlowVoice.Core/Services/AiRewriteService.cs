using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FlowVoice.Core.Interfaces;
using FlowVoice.Core.Models;

namespace FlowVoice.Core.Services;

public class AiRewriteService : IAiRewriteService
{
    private readonly IConfigurationService _configService;
    private readonly HttpClient _httpClient;

    public AiRewriteService(IConfigurationService configService, HttpClient httpClient)
    {
        _configService = configService;
        _httpClient = httpClient;
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    public async Task<RewriteResult> RewriteAsync(
        string text,
        string style,
        string? customInstruction = null,
        string? context = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var config = _configService.Configuration.AiRewrite;
            var apiKey = await _configService.GetSecretAsync("AiApiKey");

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return RewriteResult.Failed("API key not configured");
            }

            // Build the prompt using the template
            var prompt = BuildPrompt(text, style, customInstruction, context);

            // Prepare the request
            var requestBody = new
            {
                model = config.ModelName,
                messages = new[]
                {
                    new { role = "system", content = GetSystemPrompt() },
                    new { role = "user", content = prompt }
                },
                temperature = config.Temperature,
                max_tokens = config.MaxTokens
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var request = new HttpRequestMessage(HttpMethod.Post, config.EndpointUrl)
            {
                Content = content
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                return RewriteResult.Failed($"API error: {response.StatusCode} - {errorContent}");
            }

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var responseData = JsonSerializer.Deserialize<JsonElement>(responseJson);

            var rewrittenText = responseData
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(rewrittenText))
            {
                return RewriteResult.Failed("Empty response from API");
            }

            return RewriteResult.Succeeded(rewrittenText.Trim());
        }
        catch (OperationCanceledException)
        {
            return RewriteResult.Failed("Operation cancelled");
        }
        catch (Exception ex)
        {
            return RewriteResult.Failed($"Error: {ex.Message}");
        }
    }

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await RewriteAsync(
                "Test message.",
                "Concise",
                null,
                null,
                cancellationToken);

            return result.Success;
        }
        catch
        {
            return false;
        }
    }

    private string BuildPrompt(string text, string style, string? customInstruction, string? context)
    {
        var template = _configService.Configuration.Styles.RewritePromptTemplate;

        var prompt = template
            .Replace("{{STYLE}}", style)
            .Replace("{{TEXT}}", text);

        if (!string.IsNullOrWhiteSpace(customInstruction))
        {
            prompt = prompt.Replace("{{CUSTOM_INSTRUCTION}}", $"\nAdditional instruction: {customInstruction}");
        }
        else
        {
            prompt = prompt.Replace("{{CUSTOM_INSTRUCTION}}", "");
        }

        prompt = prompt.Replace("{{CONTEXT}}", context ?? "");

        return prompt;
    }

    private string GetSystemPrompt()
    {
        return @"You are a text rewriting assistant. Follow these rules:
- Preserve the original meaning and intent
- Do not add new facts or information
- Keep names, technical terms, and numbers exactly as they appear
- Do not modify code blocks unless explicitly asked
- Apply the requested style consistently
- Return only the rewritten text, no explanations or meta-commentary";
    }
}
