namespace GithubRepoStructureMcp.Models;

public sealed class GitHubTreeItem
{
    public string Path { get; set; } = string.Empty;
    public string Mode { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Size { get; set; }
    public string Sha { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}