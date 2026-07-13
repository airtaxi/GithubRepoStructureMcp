using System.Text.Json;
using System.Text.Json.Nodes;

namespace GithubRepoStructureMcp.Configuration;

public sealed class OpenCodeConfigurationManager
{
    private static readonly JsonSerializerOptions s_writeOptions = new()
    {
        WriteIndented = true,
    };

    private static readonly JsonDocumentOptions s_readOptions = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    public bool Install(string configPath, string serverName, string toolCommandName, string? token = null)
    {
        var fileExisted = File.Exists(configPath);
        var rootObject = LoadRootObject(configPath);
        var mcpObject = GetOrCreateMcpObject(rootObject);
        var existingServer = mcpObject[serverName] as JsonObject;

        var commandChanged = existingServer is null || !JsonNode.DeepEquals(existingServer["command"], new JsonArray(toolCommandName));
        var typeChanged = existingServer is null || !JsonNode.DeepEquals(existingServer["type"], JsonValue.Create("local"));

        var envChanged = false;
        if (!string.IsNullOrWhiteSpace(token)) envChanged = existingServer?["environment"] is not JsonObject existingEnv || existingEnv[GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable]?.GetValue<string>() != token;

        if (!commandChanged && !typeChanged && !envChanged) return false;

        var targetServer = existingServer ?? new JsonObject();
        targetServer["type"] = "local";
        targetServer["command"] = new JsonArray(toolCommandName);

        if (!string.IsNullOrWhiteSpace(token))
        {
            if (targetServer["environment"] is not JsonObject envObject) envObject = new JsonObject();
            envObject[GithubRepoStructureMcpConstants.GitHubTokenEnvironmentVariable] = token;
            targetServer["environment"] = envObject;
        }

        mcpObject[serverName] = targetServer;
        Save(configPath, rootObject, fileExisted);
        return true;
    }

    public bool Remove(string configPath, string serverName)
    {
        if (!File.Exists(configPath)) return false;

        var rootObject = LoadRootObject(configPath);
        if (rootObject["mcp"] is not JsonObject mcpObject) return false;
        if (!mcpObject.Remove(serverName)) return false;

        Save(configPath, rootObject, fileExisted: true);
        return true;
    }

    private static JsonObject LoadRootObject(string configPath)
    {
        if (!File.Exists(configPath)) return [];

        var json = File.ReadAllText(configPath);
        if (string.IsNullOrWhiteSpace(json)) return [];

        var node = JsonNode.Parse(json, documentOptions: s_readOptions);
        return node as JsonObject ?? throw new InvalidOperationException("The OpenCode configuration root must be a JSON object.");
    }

    private static JsonObject GetOrCreateMcpObject(JsonObject rootObject)
    {
        if (rootObject["mcp"] is JsonObject existingMcpObject) return existingMcpObject;
        if (rootObject["mcp"] is not null) throw new InvalidOperationException("The 'mcp' property must be a JSON object.");

        var mcpObject = new JsonObject();
        rootObject["mcp"] = mcpObject;
        return mcpObject;
    }

    private static void Save(string configPath, JsonObject rootObject, bool fileExisted)
    {
        if (fileExisted) File.Copy(configPath, $"{configPath}.bak", overwrite: true);

        var directory = Path.GetDirectoryName(Path.GetFullPath(configPath));
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);

        File.WriteAllText(configPath, rootObject.ToJsonString(s_writeOptions) + Environment.NewLine);
    }
}