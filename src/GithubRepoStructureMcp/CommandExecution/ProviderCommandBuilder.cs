namespace GithubRepoStructureMcp.CommandExecution;

public static class ProviderCommandBuilder
{
    public static ProviderCommand CreateInstallCommand(McpProvider provider, string serverName, string toolCommandName, string? token = null)
    {
        IReadOnlyList<string> tokenArgs = string.IsNullOrWhiteSpace(token) ? [] : ["--env", $"{GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable}={token}"];
        return provider switch
        {
            McpProvider.Codex => new ProviderCommand("codex", ["mcp", "add", serverName, "--", toolCommandName, ..tokenArgs]),
            McpProvider.Claude => new ProviderCommand("claude", ["mcp", "add", "--scope", "user", serverName, "--", toolCommandName, ..tokenArgs]),
            McpProvider.Copilot => new ProviderCommand("copilot", ["mcp", "add", serverName, "--", toolCommandName, ..tokenArgs]),
            McpProvider.Gemini => new ProviderCommand("gemini", ["mcp", "add", "--scope", "user", serverName, toolCommandName, ..tokenArgs]),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null),
        };
    }

    public static ProviderCommand CreateRemoveCommand(McpProvider provider, string serverName)
    {
        return provider switch
        {
            McpProvider.Codex => new ProviderCommand("codex", ["mcp", "remove", serverName]),
            McpProvider.Claude => new ProviderCommand("claude", ["mcp", "remove", "--scope", "user", serverName]),
            McpProvider.Copilot => new ProviderCommand("copilot", ["mcp", "remove", serverName]),
            McpProvider.Gemini => new ProviderCommand("gemini", ["mcp", "remove", "--scope", "user", serverName]),
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null),
        };
    }
}