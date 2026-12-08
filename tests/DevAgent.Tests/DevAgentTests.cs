using Microsoft.Extensions.AI;

namespace DevAgent.Tests;

public sealed class DevAgentTests
{
    [Fact]
    public async Task RunAsync_SendsInstructionsAndUserPrompt_WithoutCallingExternalLlm()
    {
        var fakeClient = new FakeChatClient("Resposta deterministica do DevAgent.");
        var agent = DevAgentFactory.Create(fakeClient);

        var response = await agent.RunAsync("Explique a diferenca entre record e class em C#.");

        Assert.Equal("Resposta deterministica do DevAgent.", response.Text);
        Assert.Single(fakeClient.RecordedCalls);

        var call = fakeClient.RecordedCalls[0];
        Assert.Equal(DevAgentFactory.DefaultInstructions, call.Options?.Instructions);
        Assert.Contains(
            call.Messages,
            m => m.Role == ChatRole.User && m.Text.Contains("record e class", StringComparison.Ordinal));
    }

    [Fact]
    public void ChatClientFactory_FailsFast_WhenProviderCredentialsAreMissing()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => ChatClientFactory.CreateFromEnvironment(_ => null));

        Assert.Contains("GITHUB_TOKEN", ex.Message, StringComparison.Ordinal);
    }

    private sealed class FakeChatClient(string replyText) : IChatClient
    {
        public List<(IReadOnlyList<ChatMessage> Messages, ChatOptions? Options)> RecordedCalls { get; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            RecordedCalls.Add(([.. messages], options));
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, replyText)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Streaming nao utilizado neste teste.");

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
