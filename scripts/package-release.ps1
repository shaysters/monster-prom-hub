# Builds the release zip into dist\MonsterPromHub.zip: one MonsterPromHub folder that goes into
# BepInEx\plugins in any of the four games or their demos.
# Usage (from the repo root):
#   powershell -ExecutionPolicy Bypass -File scripts\package-release.ps1
# The four games and their demos must be installed (each module compiles against its own game). If they aren't
# in the default Steam folder, pass their folders, e.g.
#   powershell -ExecutionPolicy Bypass -File scripts\package-release.ps1 -SteamCommon "D:\SteamLibrary\steamapps\common"
param(
    [string]$SteamCommon = "C:\Program Files (x86)\Steam\steamapps\common"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$out = Join-Path $root "bin\MonsterPromHub"
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

dotnet build MonsterPromHub.sln -c Release -p:SteamCommon="$SteamCommon"
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$expected = @(
    "MonsterPromHub.dll",
    "prism.dll",
    "Prism\LICENSE",
    "Games\MonsterPromHub.MonsterProm.dll",
    "Games\MonsterPromHub.MonsterCamp.dll",
    "Games\MonsterPromHub.MonsterRoadtrip.dll",
    "Games\MonsterPromHub.MonsterCon.dll",
    "Games\MonsterPromHub.MonsterCampDemo.dll",
    "Games\MonsterPromHub.MonsterRoadtripDemo.dll",
    "Games\MonsterPromHub.MonsterConDemo.dll",
    "Games\MonsterCamp\Localization\English.lang",
    "Games\MonsterRoadtrip\GalleryDescriptions.txt",
    "Games\MonsterRoadtrip\ManualPages.en.json",
    "Games\MonsterRoadtrip\Localization\English.txt",
    "Games\MonsterCon\ManualPages.en.txt"
)
foreach ($file in $expected) {
    if (-not (Test-Path (Join-Path $out $file))) { throw "Missing release file: $file" }
}

$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$zip = Join-Path $dist "MonsterPromHub.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }

# Entries go under MonsterPromHub/, with forward slashes (Windows PowerShell's ZipFile writes
# backslashes).
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    Get-ChildItem $out -Recurse -File | ForEach-Object {
        $name = "MonsterPromHub/" + $_.FullName.Substring($out.Length + 1).Replace([char]92, [char]47)
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $name) | Out-Null
    }
} finally {
    $archive.Dispose()
}
Write-Host "Built: $zip"
