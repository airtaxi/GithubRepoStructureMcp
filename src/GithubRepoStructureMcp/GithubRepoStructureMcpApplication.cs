using System.CommandLine;
using GithubRepoStructureMcp.Cli;
using GithubRepoStructureMcp.CommandExecution;
using GithubRepoStructureMcp.Configuration;
using GithubRepoStructureMcp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace GithubRepoStructureMcp;

public static class GithubRepoStructureMcpApplication
{
    private static readonly McpProvider[] s_supportedProviders = Enum.GetValues<McpProvider>();

    public static async Task<int> RunAsync(string[] args, IProviderCommandRunner? providerCommandRunner = null, TextWriter? outputWriter = null, TextWriter? errorWriter = null, CancellationToken cancellationToken = default)
    {
        outputWriter ??= Console.Out;
        errorWriter ??= Console.Error;
        providerCommandRunner ??= new ProcessProviderCommandRunner(outputWriter, errorWriter);

        if (args.Length == 0) return await RunMcpServerAsync(cancellationToken);
        if (args is ["help"] or ["--help"] or ["-h"])
        {
            outputWriter.WriteLine(HelpText.Create());
            return 0;
        }

        var rootCommand = CreateRootCommand(providerCommandRunner, outputWriter, errorWriter);
        var parseResult = rootCommand.Parse(args);
        return await parseResult.InvokeAsync(new InvocationConfiguration { Output = outputWriter, Error = errorWriter }, cancellationToken);
    }

    private static RootCommand CreateRootCommand(IProviderCommandRunner providerCommandRunner, TextWriter outputWriter, TextWriter errorWriter)
    {
        var rootCommand = new RootCommand("Runs the GitHub Repo Structure MCP server or manages provider MCP registration.");

        var helpCommand = new Command("help", "Show help.");
        helpCommand.SetAction(_ => WriteHelp(outputWriter));

        var installCommand = CreateMcpConfigurationCommand("mcp-install", "Install the MCP server.", isInstall: true, providerCommandRunner, outputWriter, errorWriter);
        var removeCommand = CreateMcpConfigurationCommand("mcp-remove", "Remove the MCP server.", isInstall: false, providerCommandRunner, outputWriter, errorWriter);
        removeCommand.Aliases.Add("mcp-uninstall");

        rootCommand.Subcommands.Add(helpCommand);
        rootCommand.Subcommands.Add(installCommand);
        rootCommand.Subcommands.Add(removeCommand);
        return rootCommand;
    }

    private static Command CreateMcpConfigurationCommand(string name, string description, bool isInstall, IProviderCommandRunner providerCommandRunner, TextWriter outputWriter, TextWriter errorWriter)
    {
        var providerOption = new Option<string?>("--provider")
        {
            Description = "Provider CLI to use: codex, claude, copilot, gemini, opencode, or all.",
        };

        var configOption = new Option<string?>("--config")
        {
            Description = "Path to an mcp.json file to edit directly.",
        };

        var nameOption = new Option<string>("--name")
        {
            Description = "MCP server name.",
            DefaultValueFactory = _ => GithubRepoStructureMcpConstants.DefaultServerName,
        };

        var tokenOption = new Option<string?>("--token")
        {
            Description = "GitHub Personal Access Token. If omitted, prompts interactively or reads GITHUB_PERSONAL_ACCESS_TOKEN env var.",
        };

        var command = new Command(name, description);
        command.Options.Add(providerOption);
        command.Options.Add(configOption);
        command.Options.Add(nameOption);
        command.Options.Add(tokenOption);
        command.SetAction((parseResult, cancellationToken) => ExecuteMcpConfigurationCommandAsync(isInstall, parseResult.GetValue(providerOption), parseResult.GetValue(configOption), parseResult.GetValue(nameOption) ?? GithubRepoStructureMcpConstants.DefaultServerName, parseResult.GetValue(tokenOption), providerCommandRunner, outputWriter, errorWriter, cancellationToken));

        return command;
    }

    private static int WriteHelp(TextWriter outputWriter)
    {
        outputWriter.WriteLine(HelpText.Create());
        return 0;
    }

    private static async Task<int> ExecuteMcpConfigurationCommandAsync(bool isInstall, string? providerValue, string? configPath, string serverName, string? tokenValue, IProviderCommandRunner providerCommandRunner, TextWriter outputWriter, TextWriter errorWriter, CancellationToken cancellationToken)
    {
        var hasProvider = !string.IsNullOrWhiteSpace(providerValue);
        var hasConfig = !string.IsNullOrWhiteSpace(configPath);

        if (hasProvider == hasConfig)
        {
            errorWriter.WriteLine("Specify exactly one of --provider or --config.");
            return 2;
        }

        var token = isInstall ? ResolveToken(tokenValue, outputWriter, Console.In) : null;

        if (hasProvider)
        {
            if (IsAllProviders(providerValue)) return await ExecuteAllProviderCommandsAsync(isInstall, serverName, token, providerCommandRunner, outputWriter, cancellationToken);

            if (!TryParseProvider(providerValue, out var provider))
            {
                errorWriter.WriteLine($"Unsupported provider '{providerValue}'. Supported providers: codex, claude, copilot, gemini, opencode, all.");
                return 2;
            }

            return await ExecuteProviderCommandAsync(isInstall, provider, serverName, token, providerCommandRunner, outputWriter, cancellationToken);
        }

        var configurationManager = new McpJsonConfigurationManager();
        var changed = isInstall ? configurationManager.Install(configPath!, serverName, GithubRepoStructureMcpConstants.ToolCommandName, token) : configurationManager.Remove(configPath!, serverName);
        outputWriter.WriteLine(changed ? $"{(isInstall ? "Installed" : "Removed")} '{serverName}' in {Path.GetFullPath(configPath!)}." : $"No changes were needed for '{serverName}' in {Path.GetFullPath(configPath!)}.");
        return 0;
    }

    private static string? ResolveToken(string? tokenValue, TextWriter outputWriter, TextReader? inputReader = null)
    {
        if (!string.IsNullOrWhiteSpace(tokenValue)) return tokenValue;

        var environmentToken = Environment.GetEnvironmentVariable(GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(environmentToken)) return environmentToken;

        if (Console.IsInputRedirected) return null;

        outputWriter.WriteLine("Enter your GitHub Personal Access Token (press Enter to skip):");
        var inputToken = (inputReader ?? Console.In).ReadLine();
        return string.IsNullOrWhiteSpace(inputToken) ? null : inputToken.Trim();
    }

    private static async Task<int> ExecuteAllProviderCommandsAsync(bool isInstall, string serverName, string? token, IProviderCommandRunner providerCommandRunner, TextWriter outputWriter, CancellationToken cancellationToken)
    {
        var results = new List<ProviderCommandResult>();

        foreach (var provider in s_supportedProviders)
        {
            var exitCode = await ExecuteProviderCommandAsync(isInstall, provider, serverName, token, providerCommandRunner, outputWriter, cancellationToken);
            results.Add(new ProviderCommandResult(provider, exitCode));
        }

        outputWriter.WriteLine("Provider results:");

        var hasFailure = false;
        foreach (var result in results)
        {
            if (result.ExitCode == 0)
            {
                outputWriter.WriteLine($"  {FormatProviderName(result.Provider)}: success");
                continue;
            }

            hasFailure = true;
            outputWriter.WriteLine($"  {FormatProviderName(result.Provider)}: failed with exit code {result.ExitCode}");
        }

        return hasFailure ? 1 : 0;
    }

    private static async Task<int> ExecuteProviderCommandAsync(bool isInstall, McpProvider provider, string serverName, string? token, IProviderCommandRunner providerCommandRunner, TextWriter outputWriter, CancellationToken cancellationToken)
    {
        if (provider is McpProvider.OpenCode) return ExecuteOpenCodeProviderCommand(isInstall, serverName, token, outputWriter);

        var providerCommand = isInstall ? ProviderCommandBuilder.CreateInstallCommand(provider, serverName, GithubRepoStructureMcpConstants.ToolCommandName, token) : ProviderCommandBuilder.CreateRemoveCommand(provider, serverName);
        outputWriter.WriteLine($"Running: {FormatProviderCommand(providerCommand)}");
        return await providerCommandRunner.RunAsync(providerCommand, cancellationToken);
    }

    private static int ExecuteOpenCodeProviderCommand(bool isInstall, string serverName, string? token, TextWriter outputWriter)
    {
        var configPath = GetOpenCodeConfigPath();
        var configurationManager = new OpenCodeConfigurationManager();
        var changed = isInstall ? configurationManager.Install(configPath, serverName, GithubRepoStructureMcpConstants.ToolCommandName, token) : configurationManager.Remove(configPath, serverName);
        outputWriter.WriteLine(changed ? $"{(isInstall ? "Installed" : "Removed")} '{serverName}' in {Path.GetFullPath(configPath)}." : $"No changes were needed for '{serverName}' in {Path.GetFullPath(configPath)}.");
        return 0;
    }

    private static string GetOpenCodeConfigPath()
    {
        var configDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "opencode");
        return Path.Combine(configDirectory, "opencode.json");
    }

    private static bool IsAllProviders(string? value) => string.Equals(value?.Trim(), "all", StringComparison.OrdinalIgnoreCase);

    private static bool TryParseProvider(string? value, out McpProvider provider)
    {
        switch (value?.Trim().ToLowerInvariant())
        {
            case "codex":
                provider = McpProvider.Codex;
                return true;
            case "claude":
            case "claude-code":
                provider = McpProvider.Claude;
                return true;
            case "copilot":
            case "github-copilot":
                provider = McpProvider.Copilot;
                return true;
            case "gemini":
                provider = McpProvider.Gemini;
                return true;
            case "opencode":
                provider = McpProvider.OpenCode;
                return true;
            default:
                provider = default;
                return false;
        }
    }

    private static string FormatProviderCommand(ProviderCommand command)
    {
        var args = command.Arguments;
        var masked = new List<string>(args.Count);

        for (var index = 0; index < args.Count; index++)
        {
            var arg = args[index];

            if (arg == "--env" && index + 1 < args.Count && args[index + 1].StartsWith(GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable + "=", StringComparison.Ordinal))
            {
                masked.Add(arg);
                masked.Add($"{GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable}=***");
                index++;
                continue;
            }

            masked.Add(QuoteArgument(arg));
        }

        return string.Join(" ", [command.FileName, ..masked]);
    }

    private static string FormatProviderName(McpProvider provider) => provider.ToString().ToLowerInvariant();

    private static string QuoteArgument(string argument) => argument.Contains(' ', StringComparison.Ordinal) ? $"\"{argument.Replace("\"", "\\\"", StringComparison.Ordinal)}\"" : argument;

    private static async Task<int> RunMcpServerAsync(CancellationToken cancellationToken)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

        var token = Environment.GetEnvironmentVariable(GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable);
        builder.Services.AddSingleton(sp =>
        {
            var httpClient = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            return new GitHubTreeService(httpClient, token);
        });

        builder.Services.AddMcpServer()
            .WithStdioServerTransport()
            .WithToolsFromAssembly();

        await builder.Build().RunAsync(cancellationToken);
        return 0;
    }

    private sealed record ProviderCommandResult(McpProvider Provider, int ExitCode);
}