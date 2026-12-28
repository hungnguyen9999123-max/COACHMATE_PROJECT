# CoachMate Windows Environment Readiness

**Result: BLOCKED** — do not begin Backend Sprint 1 until the workload manifests are repaired and Docker/PostgreSQL pass the checks below.

Audit date: 2026-12-24 (UTC)

## 1. Initial state observed

| Area | Observed state |
|---|---|
| .NET executable | `where.exe dotnet` resolves to `C:\Program Files\dotnet\dotnet.exe`. `DOTNET_ROOT` and `DOTNET_ROOT_X64` are unset. No `global.json` in the repository. |
| SDKs | 8.0.428, 9.0.318, 10.0.300 and 10.0.401 are installed and were left in place. |
| Runtimes | x64 `Microsoft.NETCore.App` and `Microsoft.AspNetCore.App` 10.0.12 are present, along with 10.0.8 and earlier major versions. |
| Workload manifests | Under `C:\Program Files\dotnet\sdk-manifests\10.0.100`, `microsoft.net.workload.mono.toolchain.net9` has 10.0.108 and 10.0.112, while `microsoft.net.workload.emscripten.net9` has only 10.0.108. The installed 10.0.112 Mono manifest requires Emscripten 10.0.112. |
| Workload commands | `dotnet workload list` fails in this session because Windows Service Control Manager access is denied. The SDK's resolver also reports the manifest version mismatch. |
| Docker | CLI 29.6.1 and Compose v5.3.0 are installed; context is `desktop-linux`. The Docker Desktop executable exists. Client commands cannot connect to `dockerDesktopLinuxEngine`; no Server is available. |
| WSL / Windows services | `wsl --status` and `wsl --list --verbose` report access denied. `Get-Service` cannot open Service Control Manager in this session. Docker/PostgreSQL service state could not be read. |
| PostgreSQL | `localhost:5432` did not accept a connection. Existing containers/volumes could not be listed because Docker Engine is unavailable. No database or volume was removed. |

## 2. Cause

The .NET 10.0.100 manifest set is internally inconsistent: the installed Mono toolchain manifest at 10.0.112 requires `Microsoft.NET.Workload.Emscripten.net9` 10.0.112, but the Emscripten manifest folder present is only 10.0.108. This matches the resolver exception from the .NET CLI. Microsoft's .NET 10.0.12 release notes list the 10.0.112 manifest release, including the Emscripten net9 manifest. The manifest contents were not edited manually.

Docker CLI is healthy, but its configured Linux Engine named pipe is absent. WSL/service checks were denied by the current Windows permissions, so the exact Docker startup prerequisite cannot be determined from this session.

## 3. Actions performed

- Read-only audit of SDKs, runtimes, manifest directories, environment variables, Docker context/versions and port 5432.
- Started Docker Desktop once using the installed executable. The engine did not become available; the Desktop process was no longer present in a later process check.
- Created a temporary .NET 10 Web API verification project inside the workspace. The template command created the project, but its automatic restore and subsequent explicit restore/build failed with MSB4242 due to the manifest mismatch. The temporary directory was then removed after confirming it was under the workspace.
- Attempted the official `dotnet workload repair` command with elevated execution. Automatic approval review rejected it because it changes machine-wide workload state and requires Administrator access. No workaround was attempted.
- No CoachMate source, frontend, HTML prototype, database design document, SDK, workload manifest, Docker volume or PostgreSQL data was modified. No Git commit or push was made.

## 4. Acceptance tests

| Check | Result | Evidence |
|---|---|---|
| SDK 10.0.401 detected | PASS | `dotnet --list-sdks` lists 10.0.401. |
| x64 .NET / ASP.NET Core runtime 10.0.12 detected | PASS | `dotnet --list-runtimes` lists both 10.0.12 x64 frameworks. |
| `dotnet --info` | PARTIAL | SDK and runtime inventory prints; workload information throws SCM access denied. |
| `dotnet workload list` | FAIL | SCM access denied in this session, with manifest mismatch independently confirmed from files and resolver error. |
| Create ASP.NET Core Web API net10.0 | PARTIAL | Template files were generated in the temporary workspace path, but the post-create restore failed. |
| `dotnet restore` | FAIL | MSB4242: Emscripten net9 10.0.108 is lower than required 10.0.112. |
| `dotnet build` | FAIL | Same workload SDK resolver failure; no successful build. |
| Docker Client | PASS | `docker version` reports Client 29.6.1. |
| Docker Server | FAIL | Client cannot connect to `npipe:////./pipe/dockerDesktopLinuxEngine`. |
| Docker Compose CLI | PASS | `docker compose version` reports v5.3.0. Compose runtime operation is unverified because Server is unavailable. |
| PostgreSQL container healthy / port 5432 | FAIL | No Docker Server and no listener at localhost:5432. |
| PostgreSQL connection and restart persistence | NOT RUN | No container or database connection was available. No existing volume was changed. |

## 5. Required administrator actions

The following steps need to be run by a Windows Administrator or an authorized local operator. They are not executed by this session:

1. In an elevated PowerShell, run the official `dotnet workload repair` command. It reinstalls installed workloads; allow it to access Microsoft's configured NuGet sources. Then run `dotnet workload list` and confirm it completes. Do not manually edit or delete manifest folders.
2. Start Docker Desktop and resolve any WSL 2 / virtualization prerequisite it reports. In elevated PowerShell, inspect `wsl --status`, `wsl --list --verbose`, and Docker Desktop service status. Start or repair only the required Docker Desktop components; do not factory-reset Docker or remove volumes.
3. Confirm `docker version` includes both Client and Server, `docker info` succeeds, and `docker compose version` works.
4. Recheck port 5432 and list existing containers/volumes before creating anything. Only then create a dedicated CoachMate PostgreSQL development container with a named persistent volume and credentials outside Git. Verify `pg_isready`, restart the container, and verify the data remains.
5. Re-run the temporary `net10.0` Web API create, restore and build checks. A successful template generation alone is not sufficient.

## 6. Official references

- [Microsoft .NET 10.0.12 release notes](https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.12/10.0.12.md) — includes the 10.0.112 workload manifest release.
- [Microsoft `dotnet workload repair` documentation](https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-repair) — official command to reinstall installed workloads.
- [Microsoft `dotnet workload update` documentation](https://learn.microsoft.com/dotnet/core/tools/dotnet-workload-update) — official manifest/workload update behavior.

## 7. Remaining blockers and conclusion

The system-wide workload repair could not run because elevated access was denied by automatic approval review. Docker Desktop did not start its Engine, and WSL/service inspection was denied. Until an Administrator repairs workloads and brings up Docker Desktop/WSL, ASP.NET Core restore/build, Compose runtime, and PostgreSQL checks cannot pass.

**Final status: BLOCKED.** The environment is not ready for CoachMate Backend Sprint 1. No destructive operation was performed.
