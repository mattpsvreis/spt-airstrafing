param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [string]$SPTPath = 'D:\SPT_5.0',

    [switch]$InstallMod,

    [switch]$PackageRelease
)

$ErrorActionPreference = 'Stop'

$project = Join-Path $PSScriptRoot 'plugin\AirStrafing.csproj'
dotnet build $project -c $Configuration --nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed ($LASTEXITCODE)" }

$dll = Join-Path $PSScriptRoot "plugin\bin\$Configuration\AirStrafing.dll"
if (-not (Test-Path $dll)) { throw "Build output missing: $dll" }

$versionNode = Select-Xml -Path (Join-Path $PSScriptRoot 'plugin\AirStrafing.csproj') -XPath '/*[local-name()="Project"]/*[local-name()="PropertyGroup"]/*[local-name()="Version"]' | Select-Object -First 1
$version = $versionNode.Node.InnerText.Trim()
if (-not $version) { throw 'Version is missing from plugin\AirStrafing.csproj' }

if ($InstallMod) {
    if (-not (Test-Path "$SPTPath\BepInEx\plugins")) {
        throw "SPT plugins folder not found at '$SPTPath'"
    }

    $installDir = Join-Path $SPTPath 'BepInEx\plugins\AirStrafing'
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Copy-Item $dll (Join-Path $installDir 'AirStrafing.dll') -Force
    Write-Host "Installed AirStrafing.dll to $installDir"
}

if ($PackageRelease) {
    $stage = Join-Path $PSScriptRoot 'releases\_stage'
    $zip = Join-Path $PSScriptRoot "releases\AirStrafing-$version.zip"
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
    New-Item -ItemType Directory -Force -Path (Join-Path $stage 'BepInEx\plugins\AirStrafing') | Out-Null

    Copy-Item $dll (Join-Path $stage 'BepInEx\plugins\AirStrafing\AirStrafing.dll')
    Copy-Item (Join-Path $PSScriptRoot 'README.md') (Join-Path $stage 'README.md')
    Copy-Item (Join-Path $PSScriptRoot 'LICENSE') (Join-Path $stage 'LICENSE')
    Copy-Item (Join-Path $PSScriptRoot 'CHANGELOG.md') (Join-Path $stage 'CHANGELOG.md')

    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip
    Remove-Item $stage -Recurse -Force
    Write-Host "Packaged $zip"
}
