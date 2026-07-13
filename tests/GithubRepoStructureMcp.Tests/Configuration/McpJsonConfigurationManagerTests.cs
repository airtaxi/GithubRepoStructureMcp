using System.Text.Json.Nodes;
using GithubRepoStructureMcp.Configuration;

namespace GithubRepoStructureMcp.Tests.Configuration;

public sealed class McpJsonConfigurationManagerTests
{
    [Fact]
    public void InstallCreatesServerConfiguration()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "mcp.json");
        var manager = new McpJsonConfigurationManager();

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcpServers"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Equal(GithubRepoStructureMcpConstants.ToolCommandName, serverObject["command"]!.GetValue<string>());
        Assert.Empty(serverObject["args"]!.AsArray());
    }

    [Fact]
    public void InstallWithTokenCreatesEnvField()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "mcp.json");
        var manager = new McpJsonConfigurationManager();
        var token = "ghp_test_token";

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName, token);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcpServers"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Equal(token, serverObject["env"]![GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable]!.GetValue<string>());
    }

    [Fact]
    public void InstallWithoutTokenDoesNotCreateEnvField()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "mcp.json");
        var manager = new McpJsonConfigurationManager();

        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcpServers"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Null(serverObject["env"]);
    }

    [Fact]
    public void RemoveDeletesServerConfiguration()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "mcp.json");
        var manager = new McpJsonConfigurationManager();
        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var changed = manager.Remove(configPath, GithubRepoStructureMcpConstants.DefaultServerName);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        Assert.Null(rootObject["mcpServers"]![GithubRepoStructureMcpConstants.DefaultServerName]);
    }
}