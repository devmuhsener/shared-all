using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Shared.TestKit.Mcp;

public static class McpClientExtensions
{
    private static readonly JsonSerializerOptions DefaultMcpJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<IList<McpClientTool>> ShouldExposeToolsAsync(
        this McpClient client,
        params string[] expectedToolNames)
    {
        var tools = await client.ListToolsAsync();
        var actualNames = tools.Select(t => t.Name).ToArray();
        actualNames.Should().Contain(expectedToolNames);
        return tools;
    }

    public static async Task<TResult> CallToolAndDeserializeAsync<TResult>(
        this McpClient client,
        string toolName,
        IReadOnlyDictionary<string, object?>? arguments = null,
        JsonSerializerOptions? options = null)
    {
        var result = await client.CallToolAsync(
            toolName,
            arguments ?? new Dictionary<string, object?>());

        result.IsError.Should().NotBeTrue(
            $"expected MCP tool '{toolName}' to succeed, but got error: {ExtractText(result)}");

        var text = ExtractText(result);
        var deserialized = JsonSerializer.Deserialize<TResult>(text, options ?? DefaultMcpJsonOptions);
        deserialized.Should()
            .NotBeNull($"expected MCP tool '{toolName}' response to deserialize to {typeof(TResult).Name}");
        return deserialized!;
    }

    public static async Task<string> CallToolExpectingErrorAsync(
        this McpClient client,
        string toolName,
        IReadOnlyDictionary<string, object?>? arguments = null,
        string? expectedErrorCode = null)
    {
        var result = await client.CallToolAsync(
            toolName,
            arguments ?? new Dictionary<string, object?>());

        result.IsError.Should().BeTrue($"expected MCP tool '{toolName}' to return an error");

        var text = ExtractText(result);
        if (!string.IsNullOrWhiteSpace(expectedErrorCode))
        {
            text.Should().Contain(expectedErrorCode);
        }

        return text;
    }

    private static string ExtractText(CallToolResult result) =>
        result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text ?? string.Empty;
}
