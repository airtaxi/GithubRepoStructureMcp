using System.Net.Http.Headers;
using System.Text.Json;
using GithubRepoStructureMcp.Models;

namespace GithubRepoStructureMcp.Services;

public sealed class GitHubTreeService
{
    private const string GitHubApiBaseUrl = "https://api.github.com/repos";
    private const string UserAgent = "github-repo-structure-mcp";
    private const int MaxDepthUnlimited = 0;

    private static readonly JsonSerializerOptions s_jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string? _token;

    public GitHubTreeService(HttpClient httpClient, string? token = null)
    {
        _httpClient = httpClient;
        _token = token;
    }

    public async Task<GitHubTreeResponse?> GetRepoTreeAsync(string owner, string repo, string? branch = null, CancellationToken cancellationToken = default)
    {
        var resolvedBranch = string.IsNullOrWhiteSpace(branch) ? await GetDefaultBranchAsync(owner, repo, cancellationToken) : branch;
        var requestUrl = $"{GitHubApiBaseUrl}/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repo)}/git/trees/{Uri.EscapeDataString(resolvedBranch)}?recursive=1";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue(UserAgent, "1.0.0"));
        if (!string.IsNullOrWhiteSpace(_token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var treeResponse = JsonSerializer.Deserialize<GitHubTreeResponse>(json, s_jsonSerializerOptions);
        if (treeResponse is not null) treeResponse.ResolvedBranch = resolvedBranch;
        return treeResponse;
    }

    public string RenderTree(GitHubTreeResponse treeResponse, int depth = 3, int maxDepth = 0)
    {
        var effectiveDepth = maxDepth > MaxDepthUnlimited ? maxDepth : depth;
        if (effectiveDepth < MaxDepthUnlimited) effectiveDepth = MaxDepthUnlimited;

        var root = BuildTreeNodes(treeResponse.Tree);
        var stringBuilder = new System.Text.StringBuilder();

        if (root.Children.Count == 0) return stringBuilder.ToString();

        RenderTreeNode(root, stringBuilder, indent: "", effectiveDepth, currentDepth: 0);

        if (treeResponse.Truncated) stringBuilder.AppendLine("\n[WARNING: The tree response was truncated by the GitHub API. Some entries may be missing.]");

        return stringBuilder.ToString();
    }

    private static TreeNode BuildTreeNodes(IReadOnlyList<GitHubTreeItem> treeItems)
    {
        var root = new TreeNode("");
        var allNodeLookup = new Dictionary<string, TreeNode>(StringComparer.Ordinal) { [""] = root };

        foreach (var item in treeItems)
        {
            var pathSegments = item.Path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var currentPath = "";

            foreach (var segment in pathSegments)
            {
                var childPath = string.IsNullOrEmpty(currentPath) ? segment : $"{currentPath}/{segment}";

                if (!allNodeLookup.TryGetValue(childPath, out var childNode))
                {
                    childNode = new TreeNode(segment);
                    allNodeLookup[childPath] = childNode;
                    allNodeLookup[currentPath].Children.Add(childNode);
                }

                currentPath = childPath;
            }

            var leafNode = allNodeLookup[item.Path];
            leafNode.IsDirectory = string.Equals(item.Type, "tree", StringComparison.OrdinalIgnoreCase);
        }

        SortChildren(root);
        return root;
    }

    private static void SortChildren(TreeNode node)
    {
        node.Children.Sort((left, right) =>
        {
            var directoryComparison = right.IsDirectory.CompareTo(left.IsDirectory);
            if (directoryComparison != 0) return directoryComparison;
            return string.CompareOrdinal(left.Name, right.Name);
        });

        foreach (var child in node.Children) SortChildren(child);
    }

    private static void RenderTreeNode(TreeNode node, System.Text.StringBuilder stringBuilder, string indent, int effectiveDepth, int currentDepth)
    {
        for (var index = 0; index < node.Children.Count; index++)
        {
            var child = node.Children[index];
            var isLastChild = index == node.Children.Count - 1;
            var connector = isLastChild ? "└── " : "├── ";
            var suffix = child.IsDirectory ? "/" : "";
            stringBuilder.AppendLine($"{indent}{connector}{child.Name}{suffix}");

            if (child.Children.Count > 0 && (effectiveDepth == MaxDepthUnlimited || currentDepth + 1 < effectiveDepth))
            {
                var childIndent = indent + (isLastChild ? "    " : "│   ");
                RenderTreeNode(child, stringBuilder, childIndent, effectiveDepth, currentDepth + 1);
            }
        }
    }

    private async Task<string> GetDefaultBranchAsync(string owner, string repo, CancellationToken cancellationToken)
    {
        var requestUrl = $"{GitHubApiBaseUrl}/{Uri.EscapeDataString(owner)}/{Uri.EscapeDataString(repo)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue(UserAgent, "1.0.0"));
        if (!string.IsNullOrWhiteSpace(_token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("default_branch", out var branchElement) ? branchElement.GetString() ?? "main" : "main";
    }

    private sealed class TreeNode(string name)
    {
        public string Name { get; } = name;
        public bool IsDirectory { get; set; }
        public List<TreeNode> Children { get; } = [];
    }
}