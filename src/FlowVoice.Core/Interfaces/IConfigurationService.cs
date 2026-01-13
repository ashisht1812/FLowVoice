using FlowVoice.Core.Models;

namespace FlowVoice.Core.Interfaces;

public interface IConfigurationService
{
    AppConfiguration Configuration { get; }

    Task LoadAsync();
    Task SaveAsync();

    Task<string?> GetSecretAsync(string key);
    Task SetSecretAsync(string key, string value);
    Task DeleteSecretAsync(string key);
}
