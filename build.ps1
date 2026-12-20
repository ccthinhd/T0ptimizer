$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$src = Join-Path $root 'src'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (($args -contains '-regenIcon') -or -not (Test-Path (Join-Path $src 'app.ico'))) {
    & (Join-Path $src 'make_icon.ps1')
}
$files = @('Core.cs', 'Controls.cs', 'MainForm.cs') | ForEach-Object { Join-Path $src $_ }
$common = @('/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001',
    "/win32icon:$(Join-Path $src 'app.ico')",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
New-Item -ItemType Directory -Force (Join-Path $root 'dist') | Out-Null
& $csc @common "/win32manifest:$(Join-Path $src 'app.manifest')" "/out:$(Join-Path $root 'dist\T0ptimizer.exe')" @files
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($args -contains '-test') {
    New-Item -ItemType Directory -Force (Join-Path $root 'test') | Out-Null
    & $csc @common "/win32manifest:$(Join-Path $src 'test.manifest')" "/out:$(Join-Path $root 'test\T0ptimizer_test.exe')" @files
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
Write-Output "Build OK"
