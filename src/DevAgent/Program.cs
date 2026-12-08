using DevAgent;

var prompt = args.Length > 0
    ? string.Join(' ', args)
    : ReadPromptFromConsole();

if (string.IsNullOrWhiteSpace(prompt))
{
    Console.Error.WriteLine("Uso: dotnet run --project src/DevAgent -- \"Sua pergunta aqui\"");
    return 1;
}

try
{
    using var chatClient = ChatClientFactory.CreateFromEnvironment();
    var agent = DevAgentFactory.Create(chatClient);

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

static string? ReadPromptFromConsole()
{
    Console.Write("DevAgent> ");
    return Console.ReadLine();
}
