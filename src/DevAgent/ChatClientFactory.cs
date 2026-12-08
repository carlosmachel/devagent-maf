using System.ClientModel;
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Extensions.AI;
using OpenAI;

namespace DevAgent;

/// <summary>
/// Isola a escolha do provedor de LLM em um unico ponto.
/// O DevAgent consome apenas IChatClient e nao conhece OpenAI, Azure ou Ollama.
/// </summary>
public static class ChatClientFactory
{
    private const string GitHubModelsEndpoint = "https://models.github.ai/inference";
    private const string DefaultOllamaEndpoint = "http://localhost:11434/v1";

    public static IChatClient CreateFromEnvironment(Func<string, string?>? getEnv = null)
    {
        var env = getEnv ?? Environment.GetEnvironmentVariable;
        var provider = ResolveProvider(env);

        return provider switch
        {
            "github-models" => CreateOpenAiCompatible(
                apiKey: RequireEnv(env, "DEVAGENT_API_KEY", "GITHUB_TOKEN"),
                model: FirstNonEmpty(env("DEVAGENT_MODEL"), "openai/gpt-4o-mini"),
                endpoint: FirstNonEmpty(env("DEVAGENT_ENDPOINT"), GitHubModelsEndpoint)),

            "openai" => CreateOpenAiCompatible(
                apiKey: RequireEnv(env, "DEVAGENT_API_KEY", "OPENAI_API_KEY"),
                model: FirstNonEmpty(env("DEVAGENT_MODEL"), env("OPENAI_MODEL"), "gpt-4o-mini"),
                endpoint: env("DEVAGENT_ENDPOINT")),

            "azure-openai" => CreateAzureOpenAi(
                endpoint: RequireEnv(env, "DEVAGENT_ENDPOINT", "AZURE_OPENAI_ENDPOINT"),
                deployment: RequireEnv(env, "DEVAGENT_MODEL", "AZURE_OPENAI_DEPLOYMENT"),
                apiKey: FirstNonEmptyOrNull(env("DEVAGENT_API_KEY"), env("AZURE_OPENAI_API_KEY"))),

            "ollama" => CreateOpenAiCompatible(
                apiKey: "ollama",
                model: FirstNonEmpty(env("DEVAGENT_MODEL"), "qwen2.5-coder"),
                endpoint: FirstNonEmpty(env("DEVAGENT_ENDPOINT"), DefaultOllamaEndpoint)),

            _ => throw new InvalidOperationException(
                $"Provedor '{provider}' nao suportado. Use: github-models, openai, azure-openai ou ollama.")
        };
    }

    private static IChatClient CreateOpenAiCompatible(string apiKey, string model, string? endpoint)
    {
        var credential = new ApiKeyCredential(apiKey);
        var client = string.IsNullOrWhiteSpace(endpoint)
            ? new OpenAIClient(credential)
            : new OpenAIClient(credential, new OpenAIClientOptions { Endpoint = new Uri(endpoint) });

        return client.GetChatClient(model).AsIChatClient();
    }

    private static IChatClient CreateAzureOpenAi(string endpoint, string deployment, string? apiKey)
    {
        var uri = new Uri(endpoint);
        var client = string.IsNullOrWhiteSpace(apiKey)
            ? new AzureOpenAIClient(uri, new DefaultAzureCredential())
            : new AzureOpenAIClient(uri, new ApiKeyCredential(apiKey));

        return client.GetChatClient(deployment).AsIChatClient();
    }

    private static string ResolveProvider(Func<string, string?> env)
    {
        var explicitProvider = env("DEVAGENT_PROVIDER")?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(explicitProvider))
        {
            return explicitProvider;
        }

        if (!string.IsNullOrWhiteSpace(env("AZURE_OPENAI_ENDPOINT")))
        {
            return "azure-openai";
        }

        if (!string.IsNullOrWhiteSpace(env("OPENAI_API_KEY")))
        {
            return "openai";
        }

        return "github-models";
    }

    private static string RequireEnv(Func<string, string?> env, params string[] names)
    {
        foreach (var name in names)
        {
            var value = env(name);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        throw new InvalidOperationException(
            $"Configuracao obrigatoria ausente. Defina uma das variaveis: {string.Join(" ou ", names)}.");
    }

    private static string FirstNonEmpty(params string?[] values) =>
        FirstNonEmptyOrNull(values) ?? string.Empty;

    private static string? FirstNonEmptyOrNull(params string?[] values) =>
        values.FirstOrDefault(static v => !string.IsNullOrWhiteSpace(v))?.Trim();
}
