using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace DevAgent;

/// <summary>
/// Cria o DevAgent usando os primitivos nativos do Microsoft Agent Framework.
/// </summary>
public static class DevAgentFactory
{
    public const string DefaultInstructions = """
        Voce e o DevAgent, um engenheiro de software .NET objetivo e rigoroso.
        Responda sempre em portugues do Brasil de forma direta e tecnica.
        Nunca invente arquivos, classes ou configuracoes que voce nao verificou.
        Se voce nao tiver acesso aos arquivos do repositorio, diga claramente que nao consegue inspecionar o disco.
        """;

    public static AIAgent Create(IChatClient chatClient, string? instructions = null)
    {
        ArgumentNullException.ThrowIfNull(chatClient);

        return new ChatClientAgent(
            chatClient,
            new ChatClientAgentOptions
            {
                Name = "DevAgent",
                Description = "Assistente de engenharia .NET da serie MAF na pratica v2.",
                ChatOptions = new ChatOptions
                {
                    Instructions = instructions ?? DefaultInstructions
                }
            });
    }
}
