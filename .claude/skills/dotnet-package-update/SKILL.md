---
name: dotnet-package-update
description: Update the NuGet packages of a .NET solution to the most recent versions its target framework supports, using the most recent pre-release for Shuttle.* packages, then fix breaking changes and verify. Use when asked to update, upgrade or bump NuGet/.NET packages or dependencies.
---

# .NET package update

Updates every top-level NuGet package to the most recent *supported* version. Shuttle.* packages also consider
pre-release versions. The user's own instructions (allowed folders, commits, version bumps) take precedence over
this skill.

## 1. Establish a baseline

- Run `git status`. Uncommitted changes in project files are the user's; keep them.
- Find the solution, and any `Directory.Packages.props`, `Directory.Build.props`, `global.json`, `packages.lock.json`
  and `.config/dotnet-tools.json`. Versions may live in any of these rather than in the `.csproj` files.
- Build before changing anything, so that existing errors and warnings are not attributed to the update.

## 2. List the updates

Run the script in this skill's folder (requires PowerShell 7 and a .NET SDK that can build the solution):

```powershell
pwsh -NoProfile -File <skill folder>/get-package-updates.ps1 -Path <solution or project>
```

Use `-PrereleasePrefix` to consider pre-releases for other packages; the default is `Shuttle.`. The script queries
all configured NuGet sources and reports the latest version in the current major (`InMajor`), the latest stable
version, and the latest pre-release for matching packages. It also lists vulnerable and deprecated packages, and
projects that are not in the solution.

## 3. Choose the versions

| Package | Version |
| --- | --- |
| `Shuttle.*` | The highest of `Stable` and `Prerelease`. A pre-release of an already released version is older than the release. |
| `Microsoft.Extensions.*`, `Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore.*`, and `System.*` packages versioned with .NET | The latest version whose major matches the target framework (`net10.0` → `10.0.x`), even when a newer major installs. |
| Packages that track the .NET version, e.g. `Serilog.Extensions.Hosting`, `Serilog.Extensions.Logging`, `Serilog.Settings.Configuration` | As above: match the target framework's major. |
| Everything else | `Stable`, provided that it supports the target framework and satisfies the constraints below. |

- Do not change the target framework to obtain a newer package unless asked.
- Check the dependencies of each major update for framework support and upper bounds. For example,
  `Asp.Versioning.OpenApi` 10.x requires `Microsoft.OpenApi` `[2.7.5, 3.0.0)`, which rules out `Microsoft.OpenApi` 3.x:

  ```text
  https://api.nuget.org/v3-flatcontainer/{lowercase id}/{version}/{lowercase id}.nuspec
  ```

- Keep package families on one version (e.g. `Refit` and `Refit.HttpClientFactory`), and the same package on one
  version across projects.
- When the chosen version exists only on a local or private feed, use it but report it: other machines and build
  servers cannot restore it without that feed. To find the source, run
  `dotnet package search <id> --exact-match --prerelease --format json`.

## 4. Apply

- Edit only the version values. Preserve formatting, byte order marks and line endings; `sed -i` in Git Bash converts
  CRLF to LF, so check `git ls-files --eol` afterwards.
- Never change the `<Version>` of the projects themselves. Suggest a bump instead.
- Projects outside the solution: update them only when they can be built; otherwise leave them and report them.

## 5. Handle breaking changes

For every major update, read the migration guide or release notes; the `.nuspec` and package readme usually link to
them. For Shuttle.* packages, use the Shuttle change log (`Pendel/docs/changelog.md` when checked out alongside, or
pendel.co.za), and check whether a sibling repository has already made the same migration.

- Prefer the smallest change that preserves the existing behaviour.
- Look for changes that still compile: changed defaults, serialization, and **renamed configuration sections**.
  Compare section names (e.g. `SectionName` constants) with every `appsettings*.json`, deployment file and README.
- A package split may require a new reference (e.g. `Refit.Reflection` for `RestService.For` from Refit 17).
- Never downgrade or suppress a warning silently. When a package has to be held back, report which and why.

## 6. Verify

1. Rebuild the whole solution with `--no-incremental`, and compare the errors and warnings with the baseline.
2. **Read the tests before running them.** Do not run tests that use user secrets, or that reach real services such as
   e-mail providers, without permission. Run the remainder.
3. Where major updates are not covered by the tests that can be run, exercise them with a temporary program that uses
   loopback servers and in-memory configuration. Remove it afterwards.
4. Run the script again. Only packages that were deliberately held back should remain, with nothing vulnerable.
5. Review `git diff`; it should contain only version changes and the required migrations.

## 7. Report

- Updated packages, from and to, with major updates marked.
- Packages held back, with the reason.
- Code and configuration changes, including any that are still required in deployed configuration.
- What was verified, and what was not.
- A suggested version bump for packages that are published from the repository.
