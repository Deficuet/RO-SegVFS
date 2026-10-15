# AGENTS.md

Read-only virtual file system framework built on WinFsp (`winfsp.net`) for Windows.
`README.md` is the authoritative design document — read it before touching the data-manager contract.

## Build / verify

- Runtime is **Windows-only** (WinFsp native DLL + `kernel32` P/Invoke). Nothing here can be executed or integration-tested on Linux.
- This WSL shell has no Linux `dotnet`. Use the Windows SDK through interop from inside the repo dir (WSL maps the path to `D:\...` for the `.exe`):
  - `"/mnt/c/Program Files/dotnet/dotnet.exe" build ROVFS.csproj -c Release`
- There is **no test project, no CI, and no linter/formatter/analyzer config**. Do not invent `dotnet test`/`dotnet format` steps; verification is a clean compile (current baseline: 0 warnings, 0 errors).
- Pack/publish: the version lives in `ROVFS.csproj` `<Version>` and is bumped manually (a `bump version` commit). `dotnet pack -c Release` produces package id `Deficuet.ROVFS`.
- The solution is `ROVFS.slnx` (XML solution format, needs newer VS/dotnet). Building `ROVFS.csproj` directly avoids tooling friction.

## Toolchain constraints

- `netstandard2.0`, `LangVersion 10.0`, `Nullable=enable`, `ImplicitUsings=disable`, `AllowUnsafeBlocks=true`. Keep these when adding files.
- `netstandard2.0` lacks `System.IO.Enumeration.FileSystemName`, which is why `Utils/Win32PatternMatcher.cs` is a hand-port from dotnet/runtime. Do not swap it for the BCL type; if it needs updating, port from upstream.
- `System.Memory` is referenced only to provide span types on netstandard2.0; consumers (e.g. Unity) must ship that DLL too.
- `winfsp.net` 2.1.25156 requires a matching local WinFsp 2.1 install, otherwise the native DLL version check fails.

## Architecture and invariants

Layout: `Core/` = WinFsp `FileSystemBase` implementation; `Data/` = data-manager contract and base classes; `Utils/` = P/Invoke and the ported matcher.

- `ReadOnlyFileSystem` implements only the read half of WinFsp. All write ops return `STATUS_ACCESS_DENIED`, and `Open` rejects any write NT access bit (`WriteAccessMask`). Keep new operations read-only.
- Path resolution is intended to be **two flat dictionaries** keyed by full path, not tree walks. WinFsp paths are always rooted at `\` with `\` separators, even when mounted into an existing folder — the mount point prefix never reaches user mode.
- Directory enumeration must yield entries in a **stable, sorted order**: WinFsp resumes enumeration by the last returned name (`marker`). `PassQueryDirectoryPattern=true`, so `GetEntryInfoEnumerable(marker, pattern)` must also apply the wildcard.
- The root directory's path is `\`; `GetChildFullPath` must not produce doubled backslashes.
- Thread safety is required — WinFsp calls the data manager concurrently. The intended model is populate-once-then-mount, after which lookup structures are never mutated.
- Backing file handles must be opened with `FILE_FLAG_OVERLAPPED` (use `Win32RandomAccess.OpenFileReadOnly`) so a single handle serves concurrent offset-based reads.
