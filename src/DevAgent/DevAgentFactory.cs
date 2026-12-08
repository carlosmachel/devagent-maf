using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace DevAgent;

/// <summary>
/// Cria o DevAgent usando os primitivos nativos do Microsoft Agent Framework.
/// Na tag t1-e02, o agente ganha 3 tools somente-leitura protegidas pelo WorkspacePathGuard.
/// </summary>
public static class DevAgentFactory
{
    public const string DefaultInstructions = """
        Voce e o DevAgent, um engenheiro de software .NET objetivo e rigoroso.
        Responda sempre em portugues do Brasil de forma direta e tecnica.
        Quando precisar responder sobre arquivos, projetos ou codigo do repositorio, use as tools list_files, read_file e search_code antes de afirmar qualquer fato.
        Nunca invente arquivos, classes ou configuracoes que voce nao verificou.
        Se uma tool retornar BLOQUEADO, informe claramente ao usuario que o acesso foi negado pela politica de seguranca do workspace.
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

    public static AIAgent Create(
        IChatClient chatClient,
        string workspaceRoot,
        Action<string>? onToolCall = null,
        string? instructions = null)
    {
        ArgumentNullException.ThrowIfNull(chatClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceRoot);

        var guard = new WorkspacePathGuard(workspaceRoot);
        var toolkit = new RepoInspectionTools(guard, onToolCall);
        var invokingClient = new FunctionInvokingChatClient(chatClient)
        {
            MaximumIterationsPerRequest = 8
        };

        return new ChatClientAgent(
            invokingClient,
            new ChatClientAgentOptions
            {
                Name = "DevAgent",
                Description = "Assistente de repositorio .NET com tools somente-leitura e guarda deterministica.",
                ChatOptions = new ChatOptions
                {
                    Instructions = instructions ?? DefaultInstructions,
                    Tools = [.. toolkit.CreateTools()]
                }
            });
    }
}
