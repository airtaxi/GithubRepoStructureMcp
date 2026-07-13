namespace GithubRepoStructureMcp.Models;

public sealed class GitHubTreeResponse
{
    public string Sha { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool Truncated { get; set; }
    public List<GitHubTreeItem> Tree { get; set; } = [];
    public string? ResolvedBranch { get; set; }
}