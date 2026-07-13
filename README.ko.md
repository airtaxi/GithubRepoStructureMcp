# AI 에이전트가 GitHub 레포지터리 구조를 한눈에 파악하세요.

[![NuGet](https://img.shields.io/nuget/v/github-repo-structure-mcp.svg)](https://www.nuget.org/packages/github-repo-structure-mcp)
[![NuGet downloads](https://img.shields.io/nuget/dt/github-repo-structure-mcp.svg)](https://www.nuget.org/packages/github-repo-structure-mcp)
[![Pack and Publish](https://github.com/airtaxi/GithubRepoStructureMcp/actions/workflows/pack-and-publish.yml/badge.svg)](https://github.com/airtaxi/GithubRepoStructureMcp/actions/workflows/pack-and-publish.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE.txt)

🌐 [English](README.md) | 한국어

**github-repo-structure-mcp**는 GitHub git/trees API를 통해 레포지터리 디렉터리 구조를 가져와 stdio MCP 서버로 노출하는 .NET 글로벌 도구입니다. AI 코딩 에이전트가 어떤 레포지터리든 빠르게 파악할 수 있도록 도와줍니다 — 소스가 어디 있는지, 테스트 폴더 구조는 어떤지, 모듈 트리가 얼마나 깊은지를 클론하거나 웹 UI를 둘러볼 필요 없이 한 번의 API 호출로 확인할 수 있습니다. 전체 재귀 트리를 들여쓰기 `tree` 스타일 문자열로 렌더링하여 사람과 에이전트 모두 빠르게 훑어볼 수 있습니다.

GitHub Personal Access Token으로 private 레포지터리도 지원합니다.

## 주요 기능

- Codex, Claude Code, GitHub Copilot CLI, Gemini CLI, OpenCode 또는 stdio MCP 서버를 지원하는 임의의 provider에서 GitHub 레포지터리 구조 조회 도구를 사용할 수 있습니다.
- `mcp-install`, `mcp-remove`, `mcp-uninstall` 명령으로 지원 provider에 MCP 서버를 등록하거나 제거합니다.
- provider 설치 명령이 없는 환경을 위해 임의의 `mcp.json` 파일을 직접 편집할 수 있습니다.
- GitHub Personal Access Token으로 private 레포지터리 접근 및 API 레이트 리밋 증가를 지원합니다 (인터랙티브 프롬프트, `--token` 옵션, `GITHUB_PERSONAL_ACCESS_TOKEN` 환경변수).
- `├──`, `└──` 커넥터를 사용하는 `tree` 스타일 트리 문자열 출력, 깊이 설정 가능.

## 설치

```powershell
dotnet tool install --global github-repo-structure-mcp
```

기존 설치를 업데이트하려면 다음을 실행합니다.

```powershell
dotnet tool update --global github-repo-structure-mcp
```

## Provider 설정

지원되는 provider CLI를 통해 등록합니다.

```powershell
github-repo-structure-mcp mcp-install --provider codex
github-repo-structure-mcp mcp-install --provider claude
github-repo-structure-mcp mcp-install --provider copilot
github-repo-structure-mcp mcp-install --provider gemini
github-repo-structure-mcp mcp-install --provider opencode
github-repo-structure-mcp mcp-install --provider all
```

등록을 제거하려면 다음을 실행합니다.

```powershell
github-repo-structure-mcp mcp-remove --provider codex
github-repo-structure-mcp mcp-uninstall --provider claude
github-repo-structure-mcp mcp-remove --provider all
```

기본 MCP 서버 이름은 `github-repo-structure`입니다. 필요하면 이름을 지정할 수 있습니다.

```powershell
github-repo-structure-mcp mcp-install --provider codex --name github-repo-structure
```

`opencode` provider는 CLI 명령 대신 `~/.config/opencode/opencode.json` 파일을 직접 편집합니다.

## GitHub Personal Access Token

private 레포지터리에 접근하거나 API 레이트 리밋을 늘리려면 [GitHub Personal Access Token](https://github.com/settings/personal-access-tokens/new)을 제공하세요. 토큰은 다음 순서로 확인됩니다:

1. `--token <PAT>` 명령줄 옵션
2. `GITHUB_PERSONAL_ACCESS_TOKEN` 환경변수
3. 인터랙티브 콘솔 프롬프트 (`mcp-install` 시에만)

`mcp-install` 시 토큰을 제공하면 provider 설정에 환경변수로 주입되어 MCP 서버가 런타임에 읽을 수 있습니다.

```powershell
github-repo-structure-mcp mcp-install --provider codex --token ghp_xxxxxxxxxxxx
```

## 사용자 지정 mcp.json

다른 provider에서는 대상 MCP 설정 파일을 직접 지정합니다.

```powershell
github-repo-structure-mcp mcp-install --config "C:\path\to\mcp.json"
```

다음 항목이 추가됩니다.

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

토큰과 함께:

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

설정 편집기는 읽을 때 JSON 주석과 trailing comma를 허용합니다. 저장할 때는 표준 JSON으로 정규화하며, 기존 설정 파일을 수정하기 전에 `.bak` 백업을 만듭니다.

## MCP 도구

- `get_repo_structure`: GitHub 레포지터리 디렉터리 구조를 `tree` 스타일 트리 문자열로 가져옵니다.

파라미터:

| 파라미터  | 타입     | 기본값 | 설명 |
|-----------|----------|--------|------|
| `owner`   | string   | —      | 레포지터리 소유자 (예: `github/github-mcp-server`의 `github`) |
| `repo`    | string   | —      | 레포지터리 이름 (예: `github/github-mcp-server`의 `github-mcp-server`) |
| `depth`   | int      | 3      | 트리 출력 깊이 제한. 0은 무제한. |
| `maxDepth`| int      | 0      | 최대 깊이 오버라이드. 0보다 클 때 depth 파라미터를 대체. |
| `branch`  | string?  | null   | 가져올 브랜치 또는 커밋 SHA. 기본값은 레포지터리의 기본 브랜치. |

이 도구는 GitHub `git/trees` API의 `recursive=1`을 사용하여 전체 트리를 한 번에 가져온 뒤, `├──`와 `└──` 커넥터로 트리 문자열을 렌더링합니다. 디렉터리가 먼저 (알파벳순) 나열되고 그 다음 파일이 나열됩니다.

## 수동 서버 명령

인자 없이 실행하면 stdio MCP 서버가 시작됩니다.

```powershell
github-repo-structure-mcp
```

CLI 도움말은 다음으로 확인합니다.

```powershell
github-repo-structure-mcp help
github-repo-structure-mcp --help
```

## 패키지 개발

```powershell
dotnet restore
dotnet build
dotnet test
dotnet pack
```

## 라이선스

github-repo-structure-mcp는 [MIT License](LICENSE.txt)로 배포됩니다.

## 작성자

[Howon Lee (airtaxi)](https://github.com/airtaxi)가 만들었습니다.