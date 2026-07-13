namespace GithubRepoStructureMcp.CommandExecution;

public sealed record ProviderCommand(string FileName, IReadOnlyList<string> Arguments);