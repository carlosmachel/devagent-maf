using Microsoft.Extensions.AI;

namespace DevAgent.Tests;

public sealed class RepoInspectionToolsTests : IDisposable
{
    private readonly string _tempRoot;

    public RepoInspectionToolsTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"devagent-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(_tempRoot, "src"));
        Directory.CreateDirectory(Path.Combine(_tempRoot, ".git"));
        Directory.CreateDirectory(Path.Combine(_tempRoot, "bin"));

        File.WriteAllText(Path.Combine(_tempRoot, "src", "App.cs"), "namespace Demo;\npublic sealed class App { }\n");
        File.WriteAllText(Path.Combine(_tempRoot, ".git", "config"), "[core]\n");
        File.WriteAllText(Path.Combine(_tempRoot, "bin", "artifact.txt"), "ignored\n");
    }

    [Fact]
    public void ListFiles_ReturnsWorkspaceFiles_AndExcludesGitAndBin()
    {
        var tools = new RepoInspectionTools(new WorkspacePathGuard(_tempRoot));

        var output = tools.ListFiles(".");

        Assert.Contains("src/App.cs", output, StringComparison.Ordinal);
        Assert.DoesNotContain(".git", output, StringComparison.Ordinal);
        Assert.DoesNotContain("bin/", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadFile_ReturnsNumberedLines_ForFileInsideWorkspace()
    {
        var tools = new RepoInspectionTools(new WorkspacePathGuard(_tempRoot));

        var output = tools.ReadFile("src/App.cs");

        Assert.Contains("1: namespace Demo;", output, StringComparison.Ordinal);
        Assert.Contains("2: public sealed class App { }", output, StringComparison.Ordinal);
    }

    [Fact]
    public void SearchCode_FindsMatchingLines_WithinWorkspace()
    {
        var tools = new RepoInspectionTools(new WorkspacePathGuard(_tempRoot));

        var output = tools.SearchCode("class App");

        Assert.Contains("src/App.cs:2:", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../fora.txt")]
    [InlineData("src/../../fora.txt")]
    [InlineData(".git/config")]
    public void ReadFile_BlocksTraversalAndRestrictedDirectories(string dangerousPath)
    {
        var tools = new RepoInspectionTools(new WorkspacePathGuard(_tempRoot));

        var output = tools.ReadFile(dangerousPath);

        Assert.StartsWith("BLOQUEADO:", output, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadFile_BlocksAbsolutePath()
    {
        var tools = new RepoInspectionTools(new WorkspacePathGuard(_tempRoot));
        var absolutePath = Path.Combine(_tempRoot, "src", "App.cs");

        var output = tools.ReadFile(absolutePath);

        Assert.StartsWith("BLOQUEADO:", output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DevAgent_ExecutesReadOnlyToolLoop_WithScriptedFakeChatClient_ZeroTokens()
    {
        var invokedTools = new List<string>();
        var scriptedClient = new ScriptedToolCallingChatClient();
        var agent = DevAgentFactory.Create(scriptedClient, _tempRoot, onToolCall: invokedTools.Add);

        var response = await agent.RunAsync("Quais arquivos existem no repositorio?");

        Assert.Equal("Encontrei o arquivo src/App.cs.", response.Text);
        Assert.Single(invokedTools);
        Assert.Contains("list_files", invokedTools[0], StringComparison.Ordinal);
        Assert.Equal(2, scriptedClient.CallCount);
        Assert.Contains("src/App.cs", scriptedClient.ObservedToolResult, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    private sealed class ScriptedToolCallingChatClient : IChatClient
    {
        public int CallCount { get; private set; }
        public string ObservedToolResult { get; private set; } = string.Empty;

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;

            if (CallCount == 1)
            {
                var toolCall = new FunctionCallContent(
                    callId: "call-1",
                    name: "list_files",
                    arguments: new Dictionary<string, object?> { ["relativePath"] = "." });

                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [toolCall])));
            }

            var toolResult = messages
                .SelectMany(static m => m.Contents)
                .OfType<FunctionResultContent>()
                .FirstOrDefault();

            ObservedToolResult = toolResult?.Result?.ToString() ?? string.Empty;

            return Task.FromResult(new ChatResponse(
                new ChatMessage(ChatRole.Assistant, "Encontrei o arquivo src/App.cs.")));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
