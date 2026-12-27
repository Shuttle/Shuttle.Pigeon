<#
.SYNOPSIS
    Lists the available updates for all top-level NuGet packages of a solution or project. Changes nothing except
    `obj` folders, since a restore is performed.
.PARAMETER Path
    The solution (.slnx/.sln) or project file.
.PARAMETER PrereleasePrefix
    Package id prefixes for which pre-release versions are considered.
#>
param(
    [Parameter(Mandatory)] [string]$Path,
    [string[]]$PrereleasePrefix = @('Shuttle.')
)

$ErrorActionPreference = 'Stop'

$target = (Resolve-Path $Path).Path

$restore = dotnet restore $target 2>&1

if ($LASTEXITCODE -ne 0) {
    throw "The restore failed; fix it before looking for updates:`n$($restore -join "`n")"
}

$queries = [ordered]@{
    Stable     = @('--outdated')
    InMajor    = @('--outdated', '--highest-minor')
    Prerelease = @('--outdated', '--include-prerelease')
    Vulnerable = @('--vulnerable', '--include-transitive')
    Deprecated = @('--deprecated')
}

# The queries are independent and mostly wait on the network.
$results = $queries.GetEnumerator() | ForEach-Object -Parallel {
    $arguments = $_.Value
    $output = dotnet list $using:target package @arguments --no-restore --format json 2>&1 | Out-String

    [pscustomobject]@{ Name = $_.Key; ExitCode = $LASTEXITCODE; Output = $output }
} -ThrottleLimit 5

$packages = @{}

foreach ($result in $results) {
    if ($result.ExitCode -ne 0) {
        throw "The '$($result.Name)' query failed:`n$($result.Output)"
    }

    $packages[$result.Name] = foreach ($project in ($result.Output | ConvertFrom-Json).projects) {
        foreach ($framework in $project.frameworks) {
            foreach ($package in @($framework.topLevelPackages) + @($framework.transitivePackages)) {
                if ($package) {
                    [pscustomobject]@{
                        Id        = $package.id
                        Project   = [IO.Path]::GetFileNameWithoutExtension($project.path)
                        Framework = $framework.framework
                        Current   = $package.resolvedVersion
                        Latest    = $package.latestVersion
                    }
                }
            }
        }
    }
}

function Find-Latest($name, $row) {
    ($packages[$name] | Where-Object { $_.Id -eq $row.Id -and $_.Framework -eq $row.Framework -and $_.Current -eq $row.Current } | Select-Object -First 1).Latest
}

$rows = @($packages.Stable) + @($packages.Prerelease | Where-Object { $id = $_.Id; $PrereleasePrefix | Where-Object { $id.StartsWith($_, 'OrdinalIgnoreCase') } }) |
    Where-Object { $_ } |
    Group-Object Id, Framework, Current |
    Sort-Object Name |
    ForEach-Object {
        $row = $_.Group[0]
        $prerelease = $PrereleasePrefix | Where-Object { $row.Id.StartsWith($_, 'OrdinalIgnoreCase') }

        [pscustomobject]@{
            Package    = $row.Id
            Framework  = $row.Framework
            Current    = $row.Current
            InMajor    = Find-Latest 'InMajor' $row
            Stable     = Find-Latest 'Stable' $row
            Prerelease = $prerelease ? (Find-Latest 'Prerelease' $row) : $null
        }
    }

'Updates (an empty InMajor, Stable or Prerelease means nothing newer):'
$rows ? ($rows | Format-Table -AutoSize | Out-String -Width 200) : '  None.'

foreach ($name in 'Vulnerable', 'Deprecated') {
    "${name}:"
    $found = $packages[$name] | Sort-Object Id, Current -Unique
    $found ? ($found | Format-Table Id, Current, Framework, Project -AutoSize | Out-String -Width 200) : '  None.'
}

# `dotnet list package` only covers projects in the given solution.
if ($target -match '\.slnx?$') {
    $root = Split-Path $target
    $solution = Get-Content $target -Raw
    $orphans = Get-ChildItem $root -Recurse -Filter *.csproj | Where-Object {
        $_.FullName -notmatch '[\\/](bin|obj|node_modules)[\\/]' -and -not $solution.Replace('\', '/').Contains($_.Name)
    }

    'Projects not in the solution (not checked):'
    $orphans ? ($orphans | ForEach-Object { "  $([IO.Path]::GetRelativePath($root, $_.FullName))" }) : '  None.'
}
