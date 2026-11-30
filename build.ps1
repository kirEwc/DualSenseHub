$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "No se encontro el compilador C# en: $csc"
}

$appVersionContent = Get-Content (Join-Path $root "src\AppVersion.cs") -Raw
$ver = "1.4.0"
if ($appVersionContent -match 'Version\s*=\s*"([^"]+)"') {
    $ver = $Matches[1]
}
$exeFile = "UniqueDualsense9irdev.exe"
if ($appVersionContent -match 'ExeFileName\s*=\s*"([^"]+)"') {
    $exeFile = $Matches[1]
}

$icoPath = Join-Path $root "assets\app-icon.ico"
$pngPath = Join-Path $root "assets\app-icon.png"
if (-not (Test-Path $icoPath)) { throw "Falta el icono: $icoPath" }
if (-not (Test-Path $pngPath)) { throw "Falta el logo PNG: $pngPath" }

$distDir = Join-Path $root "dist"
if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir -Force | Out-Null
}

# Limpiar binarios anteriores en dist\
Get-ChildItem -Path $distDir -Filter "*.exe" -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue

$appExe = Join-Path $distDir $exeFile
$versionedSetupExe = Join-Path $distDir ("UniqueDualsense9irdev-Setup-v" + $ver + ".exe")
$manifest = Join-Path $root "src\app.manifest"
if (-not (Test-Path $manifest)) {
    throw "No se encontro el manifiesto UAC en: $manifest"
}

$appSources = Get-ChildItem -Path (Join-Path $root "src") -Filter "*.cs" | ForEach-Object { $_.FullName }
if ($appSources.Count -eq 0) {
    throw "No se encontraron archivos .cs en src\"
}

$appArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$icoPath,app-icon.ico",
    "/resource:$pngPath,app-icon.png",
    "/out:$appExe",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Runtime.Serialization.dll",
    "/r:System.Security.dll",
    "/r:System.Xml.dll"
) + $appSources

Write-Host "1/2 Compilando dist\$exeFile v$ver (con logo e icono + requireAdministrator)..."
& $csc @appArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$installerSources = @(Get-ChildItem -Path (Join-Path $root "installer") -Filter "*.cs" | ForEach-Object { $_.FullName })
$installerSources += (Join-Path $root "src\AppVersion.cs")
$installerSources += (Join-Path $root "src\ModernControls.cs")

$setupArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$icoPath,app-icon.ico",
    "/resource:$pngPath,app-icon.png",
    "/resource:$appExe,$exeFile",
    "/out:$versionedSetupExe",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll"
) + $installerSources

Write-Host "2/2 Compilando $versionedSetupExe..."
& $csc @setupArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$appInfo = Get-Item $appExe
$setupInfo = Get-Item $versionedSetupExe
Write-Host ("Compilacion exitosa -> {0} ({1:N1} KB)" -f $appInfo.FullName, ($appInfo.Length / 1KB))
Write-Host ("Instalador listo    -> {0} ({1:N1} KB)" -f $setupInfo.FullName, ($setupInfo.Length / 1KB))
