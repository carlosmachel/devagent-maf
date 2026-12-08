using DevAgent;

var (workspaceRoot, prompt) = ParseArgs(args);
prompt ??= ReadPromptFromConsole();

if (string.IsNullOrWhiteSpace(prompt))
{
    Console.Error.WriteLine("Uso: dotnet run --project src/DevAgent -- [--workspace <dir>] \"Sua pergunta aqui\"");
    return 1;
}

try
{
    using var chatClient = ChatClientFactory.CreateFromEnvironment();
    var agent = DevAgentFactory.Create(
        chatClient,
        workspaceRoot,
        onToolCall: call => Console.Error.WriteLine($"  [tool] {call}"));

    var response = await agent.RunAsync(prompt);
    Console.WriteLine();
    Console.WriteLine(response.Text);
    return 0;
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"[Configuracao] {ex.Message}");
    return 2;
}

static (string WorkspaceRoot, string? Prompt) ParseArgs(string[] rawArgs)
{
    var workspace = Directory.GetCurrentDirectory();
    var promptParts = new List<string>();

    for (var i = 0; i < rawArgs.Length; i++)
    {
        if (string.Equals(rawArgs[i], "--workspace", StringComparison.OrdinalIgnoreCase) && i + 1 < rawArgs.Length)
        {
            workspace = rawArgs[++i];
            continue;
        }

        promptParts.Add(rawArgs[i]);
    }

    var combinedPrompt = promptParts.Count > 0 ? string.Join(' ', promptParts) : null;
    return (workspace, combinedPrompt);
}

static string? ReadPromptFromConsole()
{
    Console.Write("DevAgent> ");
    return Console.ReadLine();
}
