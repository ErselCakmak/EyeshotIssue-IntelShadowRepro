param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [bool]$SelfContained = $true
)

$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$project = Join-Path $root "EyeshotIssue\EyeshotIssue.csproj"
$projectDir = Split-Path $project -Parent
$publishDir = Join-Path $root "artifacts\publish\$Runtime"
$distDir = Join-Path $root "artifacts\dist"

function Clear-Directory {
    param([string]$Path)

    if (Test-Path $Path) {
        Remove-Item $Path -Recurse -Force
    }
}

$selfContainedValue = if ($SelfContained) { "true" } else { "false" }

Clear-Directory (Join-Path $projectDir "bin")
Clear-Directory (Join-Path $projectDir "obj")
Clear-Directory (Join-Path $root "artifacts\publish")
Clear-Directory (Join-Path $root "artifacts\obj")

New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained $selfContainedValue `
    /p:PublishSingleFile=false `
    /p:DebugType=None `
    /p:DebugSymbols=false `
    /p:PlatformTarget=x64 `
    --output $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$zipPath = Join-Path $distDir "EyeshotIssue-IntelShadowRepro-$Runtime-$timestamp.zip"

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -Force

Write-Host ""
Write-Host "Publish folder:"
Write-Host "  $publishDir"
Write-Host ""
Write-Host "Zip package:"
Write-Host "  $zipPath"
