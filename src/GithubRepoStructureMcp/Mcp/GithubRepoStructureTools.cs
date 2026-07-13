using System.ComponentModel;
using System.Text.Json;
using GithubRepoStructureMcp.Services;
using ModelContextProtocol.Server;

namespace GithubRepoStructureMcp.Mcp;

[McpServerToolType]
public static class GithubRepoStructureTools
{
    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    [McpServerTool(Name = "get_repo_structure", Title = "Get Repo Structure", ReadOnly = true, Destructive = false), Description("Fetch a GitHub repository directory structure as a tree. Uses the git/trees API with recursive=1 to get the full tree in one call. Returns a zread-style tree string with ├── and └── connectors.")]
    public static async Task<string> GetRepoStructure(GitHubTreeService treeService, [Description("Repository owner (e.g. 'github' in github/github-mcp-server)")] string owner, [Description("Repository name (e.g. 'github-mcp-server' in github/github-mcp-server)")] string repo, [Description("Depth limit for the tree output. Default is 3. Use 0 for unlimited depth.")] int depth = 3, [Description("Maximum depth override. When > 0, overrides the depth parameter. 0 means use depth parameter.")] int maxDepth = 0, [Description("Branch or commit SHA to fetch. Defaults to the repository's default branch.")] string? branch = null, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(repo)) return JsonSerializer.Serialize(new { error = "Both 'owner' and 'repo' parameters are required and must not be empty." }, s_jsonSerializerOptions);

            var treeResponse = await treeService.GetRepoTreeAsync(owner, repo, branch, cancellationToken).ConfigureAwait(false);
            if (treeResponse is null) return JsonSerializer.Serialize(new { error = "Failed to fetch repository tree. The repository may not exist or the token may lack access." }, s_jsonSerializerOptions);

            var treeString = treeService.RenderTree(treeResponse, depth, maxDepth);
            var effectiveBranch = treeResponse.ResolvedBranch ?? branch ?? "unknown";
            var response = new GitHubRepoStructureResponse(owner, repo, effectiveBranch, treeResponse.Sha, treeResponse.Truncated, treeString);

            return JsonSerializer.Serialize(response, s_jsonSerializerOptions);
        }
        catch (HttpRequestException exception) { return JsonSerializer.Serialize(new { error = $"GitHub API request failed: {exception.Message}", statusCode = exception.StatusCode?.ToString() }, s_jsonSerializerOptions); }
        catch (JsonException exception) { return JsonSerializer.Serialize(new { error = $"Failed to parse GitHub API response: {exception.Message}" }, s_jsonSerializerOptions); }
        catch (Exception exception) { return JsonSerializer.Serialize(new { error = $"Unexpected error: {exception.Message}" }, s_jsonSerializerOptions); }
    }

    private sealed record GitHubRepoStructureResponse(string Owner, string Repo, string Branch, string Sha, bool Truncated, string Tree);
}