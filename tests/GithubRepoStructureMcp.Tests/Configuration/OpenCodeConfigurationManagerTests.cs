using System.Text.Json.Nodes;
using GithubRepoStructureMcp.Configuration;

namespace GithubRepoStructureMcp.Tests.Configuration;

public sealed class OpenCodeConfigurationManagerTests
{
    [Fact]
    public void InstallCreatesServerConfiguration()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcp"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Equal("local", serverObject["type"]!.GetValue<string>());
        var commandArray = serverObject["command"]!.AsArray();
        Assert.Single(commandArray);
        Assert.Equal(GithubRepoStructureMcpConstants.ToolCommandName, commandArray[0]!.GetValue<string>());
    }

    [Fact]
    public void InstallWithTokenCreatesEnvironmentField()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();
        var token = "ghp_test_token";

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName, token);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcp"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Equal(token, serverObject["environment"]![GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable]!.GetValue<string>());
    }

    [Fact]
    public void InstallWithoutTokenDoesNotCreateEnvironmentField()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();

        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var serverObject = rootObject["mcp"]![GithubRepoStructureMcpConstants.DefaultServerName]!.AsObject();
        Assert.Null(serverObject["environment"]);
    }

    [Fact]
    public void InstallPreservesExistingServers()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        File.WriteAllText(configPath, """
        {
          "model": "test/model",
          "mcp": {
            "existing-server": {
              "type": "local",
              "command": ["existing-command"]
            }
          }
        }
        """);
        var manager = new OpenCodeConfigurationManager();

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        var mcpObject = rootObject["mcp"]!.AsObject();
        Assert.True(mcpObject.ContainsKey("existing-server"));
        Assert.True(mcpObject.ContainsKey(GithubRepoStructureMcpConstants.DefaultServerName));
        Assert.Equal("test/model", rootObject["model"]!.GetValue<string>());
    }

    [Fact]
    public void InstallIsIdempotent()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();
        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var changed = manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        Assert.False(changed);
    }

    [Fact]
    public void RemoveDeletesServerConfiguration()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();
        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var changed = manager.Remove(configPath, GithubRepoStructureMcpConstants.DefaultServerName);

        Assert.True(changed);
        var rootObject = JsonNode.Parse(File.ReadAllText(configPath))!.AsObject();
        Assert.Null(rootObject["mcp"]![GithubRepoStructureMcpConstants.DefaultServerName]);
    }

    [Fact]
    public void RemoveReturnsFalseWhenServerNotFound()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();
        manager.Install(configPath, GithubRepoStructureMcpConstants.DefaultServerName, GithubRepoStructureMcpConstants.ToolCommandName);

        var changed = manager.Remove(configPath, "nonexistent-server");

        Assert.False(changed);
    }

    [Fact]
    public void RemoveReturnsFalseWhenFileDoesNotExist()
    {
        using var temporaryDirectory = new TemporaryDirectory();
        var configPath = Path.Combine(temporaryDirectory.Path, "opencode.json");
        var manager = new OpenCodeConfigurationManager();

        var changed = manager.Remove(configPath, GithubRepoStructureMcpConstants.DefaultServerName);

        Assert.False(changed);
    }
}