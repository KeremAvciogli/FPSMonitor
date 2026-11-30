# Builds everything into dist\: runs the tests, publishes the single-file exe, then makes the installer.
# Usage (from the repo root):  powershell -ExecutionPolicy Bypass -File build.ps1
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$version = ([xml](Get-Content src\FPSMonitor\FPSMonitor.csproj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found. Install it from https://jrsoftware.org/isdl.php' }

dotnet test
if ($LASTEXITCODE) { throw 'Tests failed' }

# No EnableCompressionInSingleFile: it unpacks every assembly into RAM (~290 MB vs ~160 MB).
Remove-Item -Recurse -Force publish -ErrorAction SilentlyContinue
dotnet publish src\FPSMonitor -c Release -r win-x64 --self-contained -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish
if ($LASTEXITCODE) { throw 'Publish failed' }

& $iscc /Q "/DAppVer=$version" installer\FPSMonitor.iss
if ($LASTEXITCODE) { throw 'Installer build failed' }

Write-Host "dist\FPSMonitor-Setup-$version.exe"
