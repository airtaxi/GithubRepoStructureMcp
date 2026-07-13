# Help your AI agent understand any GitHub repository at a glance.

[![NuGet](https://img.shields.io/nuget/v/github-repo-structure-mcp.svg)](https://www.nuget.org/packages/github-repo-structure-mcp)
[![NuGet downloads](https://img.shields.io/nuget/dt/github-repo-structure-mcp.svg)](https://www.nuget.org/packages/github-repo-structure-mcp)
[![Pack and Publish](https://github.com/airtaxi/GithubRepoStructureMcp/actions/workflows/pack-and-publish.yml/badge.svg)](https://github.com/airtaxi/GithubRepoStructureMcp/actions/workflows/pack-and-publish.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.txt)

🌐 English | [한국어](README.ko.md)

**github-repo-structure-mcp** is a .NET global tool that fetches GitHub repository directory structures via the git/trees API and exposes them through a stdio MCP server. It helps AI coding agents quickly grasp the layout of any repository — where the source lives, what the test folders look like, how deep the module tree goes — without cloning or browsing the web UI. A single API call returns the full recursive tree, rendered as an indented `tree`-style string that is easy for both humans and agents to scan.

Supports private repositories with a GitHub Personal Access Token.

## Highlights

- Fetch GitHub repository directory structures through MCP tools from Codex, Claude Code, GitHub Copilot CLI, Gemini CLI, OpenCode, or any provider that supports stdio MCP servers.
- Register or remove the server with supported provider CLIs using `mcp-install`, `mcp-remove`, or `mcp-uninstall`.
- Edit arbitrary `mcp.json` files directly for providers that do not have a built-in installer command.
- Support for private repositories via GitHub Personal Access Token (interactive prompt, `--token` option, or `GITHUB_PERSONAL_ACCESS_TOKEN` env var).
- Output a `tree`-style string with `├──` and `└──` connectors, with configurable depth.

## Install

```powershell
dotnet tool install --global github-repo-structure-mcp
```

Update an existing install:

```powershell
dotnet tool update --global github-repo-structure-mcp
```

## Provider Setup

Use a supported provider CLI:

```powershell
github-repo-structure-mcp mcp-install --provider codex
github-repo-structure-mcp mcp-install --provider claude
github-repo-structure-mcp mcp-install --provider copilot
github-repo-structure-mcp mcp-install --provider gemini
github-repo-structure-mcp mcp-install --provider opencode
github-repo-structure-mcp mcp-install --provider all
```

Remove the registration:

```powershell
github-repo-structure-mcp mcp-remove --provider codex
github-repo-structure-mcp mcp-uninstall --provider claude
github-repo-structure-mcp mcp-remove --provider all
```

The default MCP server name is `github-repo-structure`. Override it when needed:

```powershell
github-repo-structure-mcp mcp-install --provider codex --name github-repo-structure
```

The `opencode` provider edits `~/.config/opencode/opencode.json` directly instead of using a CLI command.

## GitHub Personal Access Token

To access private repositories or increase API rate limits, provide a [GitHub Personal Access Token](https://github.com/settings/personal-access-tokens/new). The token is resolved in order:

1. `--token <PAT>` command-line option
2. `GITHUB_PERSONAL_ACCESS_TOKEN` environment variable
3. Interactive console prompt (during `mcp-install` only)

When a token is provided during `mcp-install`, it is injected into the provider configuration as an environment variable so the MCP server can read it at runtime.

```powershell
github-repo-structure-mcp mcp-install --provider codex --token ghp_xxxxxxxxxxxx
```

## Custom mcp.json

For other providers, pass the target MCP config file directly:

```powershell
github-repo-structure-mcp mcp-install --config "C:\path\to\mcp.json"
```

This adds:

```json
{
  "mcpServers": {
    "github-repo-structure": {
      "command": "github-repo-structure-mcp",
      "args": []
    }
  }
}
```

With a token:

```json
{
  "mcpServers": {
    "github-repo-structure": {
      "command": "github-repo-structure-mcp",
      "args": [],
      "env": {
        "GITHUB_PERSONAL_ACCESS_TOKEN": "ghp_xxxxxxxxxxxx"
      }
    }
  }
}
```

The config editor accepts JSON comments and trailing commas when reading. It writes standard formatted JSON and creates a `.bak` file before modifying an existing config.

## MCP Tools

- `get_repo_structure`: Fetches a GitHub repository directory structure as a `tree`-style string.

Parameters:

| Parameter  | Type     | Default | Description |
|-----------|----------|---------|-------------|
| `owner`   | string   | —       | Repository owner (e.g. `github` in `github/github-mcp-server`) |
| `repo`    | string   | —       | Repository name (e.g. `github-mcp-server` in `github/github-mcp-server`) |
| `depth`   | int      | 3       | Depth limit for the tree output. Use 0 for unlimited depth. |
| `maxDepth`| int      | 0       | Maximum depth override. When > 0, overrides the depth parameter. |
| `branch`  | string?  | null    | Branch or commit SHA to fetch. Defaults to the repository's default branch. |

The tool uses the GitHub `git/trees` API with `recursive=1` to fetch the full tree in a single call, then renders it as a tree string with `├──` and `└──` connectors. Directories are listed first (alphabetically), followed by files.

## Manual Server Command

Running without arguments starts the stdio MCP server:

```powershell
github-repo-structure-mcp
```

Show CLI help:

```powershell
github-repo-structure-mcp help
github-repo-structure-mcp --help
```

## Package Development

```powershell
dotnet restore
dotnet build
dotnet test
dotnet pack
```

## License

github-repo-structure-mcp is licensed under the [MIT License](LICENSE.txt).

## Author

Created by [Howon Lee (airtaxi)](https://github.com/airtaxi).