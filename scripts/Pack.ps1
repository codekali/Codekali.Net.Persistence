[CmdletBinding()]
param(
    [ValidateSet('8', '9', '10')]
    [string[]]$ReleaseLine = @('8', '9', '10'),
    [string]$Version
)
$ErrorActionPreference = 'Stop'
if ($Version -and $ReleaseLine.Count -ne 1) {
    throw 'Use -Version only with one -ReleaseLine.'
}
$project = Join-Path $PSScriptRoot '..\Codekali.Net.Persistence.csproj'
$output = Join-Path $PSScriptRoot '..\artifacts'
foreach ($line in $ReleaseLine) {
    $packArguments = @('pack', $project, '-c', 'Release', '-o', $output, "-p:ReleaseLine=$line", '--force', '--source', 'https://api.nuget.org/v3/index.json')
    if ($Version) { $packArguments += "-p:Version=$Version" }
    & dotnet @packArguments
    if ($LASTEXITCODE -ne 0) { throw "Packaging release line $line failed." }
}
