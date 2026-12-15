[CmdletBinding()]
param(
    [ValidateSet('8', '9', '10')]
    [string[]]$ReleaseLine = @('8', '9', '10')
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\tests\Codekali.Net.Persistence.Tests\Codekali.Net.Persistence.Tests.csproj'
foreach ($line in $ReleaseLine) {
    & dotnet restore $project "-p:ReleaseLine=$line" --force --source https://api.nuget.org/v3/index.json
    if ($LASTEXITCODE -ne 0) { throw "Restore for release line $line failed." }
    & dotnet test $project -c Release "-p:ReleaseLine=$line" --no-restore
    if ($LASTEXITCODE -ne 0) { throw "Tests for release line $line failed." }
}
