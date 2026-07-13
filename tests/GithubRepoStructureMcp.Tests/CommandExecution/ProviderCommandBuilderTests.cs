using GithubRepoStructureMcp.CommandExecution;

namespace GithubRepoStructureMcp.Tests.CommandExecution;

public sealed class ProviderCommandBuilderTests
{
    [Fact]
    public void CreateInstallCommandCreatesCodexCommand()
    {
        var command = ProviderCommandBuilder.CreateInstallCommand(McpProvider.Codex, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.Equal("codex", command.FileName);
        Assert.Equal(["mcp", "add", "github-repo-structure", "--", "github-repo-structure-mcp"], command.Arguments);
    }

    [Fact]
    public void CreateRemoveCommandCreatesClaudeCommand()
    {
        var command = ProviderCommandBuilder.CreateRemoveCommand(McpProvider.Claude, GithubRepoStructureMcpConstants.DefaultServerName);

        Assert.Equal("claude", command.FileName);
        Assert.Equal(["mcp", "remove", "--scope", "user", "github-repo-structure"], command.Arguments);
    }

    [Fact]
    public void CreateInstallCommandWithTokenIncludesEnvArgs()
    {
        var token = "ghp_test_token";
        var command = ProviderCommandBuilder.CreateInstallCommand(McpProvider.Codex, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName, token);

        Assert.Equal("codex", command.FileName);
        Assert.Contains($"--env", command.Arguments);
        Assert.Contains($"GITHUB_PERSONAL_ACCESS_TOKEN={token}", command.Arguments);
    }

    [Fact]
    public void CreateInstallCommandWithoutTokenDoesNotIncludeEnvArgs()
    {
        var command = ProviderCommandBuilder.CreateInstallCommand(McpProvider.Claude, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.DoesNotContain("--env", command.Arguments);
    }
}