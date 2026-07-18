param()

$ErrorActionPreference = 'Stop'

$root = [System.IO.Path]::GetFullPath((Split-Path -Parent $MyInvocation.MyCommand.Path))
$testProject = Join-Path $root 'tests\ChatGPTUsageFloating.Tests\ChatGPTUsageFloating.Tests.csproj'
$appProject = Join-Path $root 'src\ChatGPTUsageFloating\ChatGPTUsageFloating.csproj'
$releaseExe = Join-Path $root 'src\ChatGPTUsageFloating\bin\Release\net48\ChatGPTUsageFloating.exe'
$dist = [System.IO.Path]::GetFullPath((Join-Path $root 'dist\ChatGPTUsageFloating'))

$rootPrefix = $root.TrimEnd('\') + '\'
if (-not $dist.StartsWith($rootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to modify a distribution path outside the workspace: $dist"
}

Write-Host 'Running tests...'
dotnet run --configuration Release --project $testProject
if ($LASTEXITCODE -ne 0) {
    throw "Tests failed with exit code $LASTEXITCODE"
}

Write-Host 'Restoring application...'
dotnet restore $appProject
if ($LASTEXITCODE -ne 0) {
    throw "Restore failed with exit code $LASTEXITCODE"
}

Write-Host 'Building release executable...'
dotnet build $appProject --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

if (Test-Path -LiteralPath $dist) {
    Remove-Item -LiteralPath $dist -Recurse -Force
}
New-Item -ItemType Directory -Path $dist | Out-Null
Copy-Item -LiteralPath $releaseExe -Destination $dist

$output = Get-Item -LiteralPath (Join-Path $dist 'ChatGPTUsageFloating.exe')
Write-Host ''
Write-Host 'Build complete:'
Write-Host "  $($output.FullName)"
Write-Host "  $($output.Length) bytes"
