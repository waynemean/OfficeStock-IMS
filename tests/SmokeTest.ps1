$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'dist\InventoryManager'
$exe = Get-ChildItem -Path $outDir -Filter '*.exe' | Select-Object -First 1
if ($exe -eq $null) { throw 'Executable not found.' }

$required = @(
    'System.Data.SQLite.dll', 'NPOI.dll', 'NPOI.OOXML.dll',
    'NPOI.OpenXml4Net.dll', 'NPOI.OpenXmlFormats.dll',
    'ICSharpCode.SharpZipLib.dll', 'BouncyCastle.Crypto.dll', 'x86\SQLite.Interop.dll', 'x64\SQLite.Interop.dll'
)
foreach ($file in $required) {
    $path = Join-Path $outDir $file
    if (-not (Test-Path $path)) { throw ('Missing dependency: ' + $file) }
}

$config = Get-ChildItem -Path $outDir -Filter '*.exe.config' | Select-Object -First 1
if ($config -eq $null) { throw 'Config file not found.' }

$zip = Get-ChildItem -Path (Join-Path $root 'dist') -Filter '*.zip' | Select-Object -First 1
if ($zip -eq $null) { throw 'Package zip not found.' }

$db = Join-Path $outDir 'officestock.db'
if (Test-Path $db) { Remove-Item -LiteralPath $db -Force }
$log = Join-Path $outDir 'logs\error.log'
if (Test-Path $log) { Remove-Item -LiteralPath $log -Force }

$process = Start-Process -FilePath $exe.FullName -WorkingDirectory $outDir -PassThru
Start-Sleep -Seconds 5
if ($process.HasExited) { throw ('Process exited with code ' + $process.ExitCode) }
if (-not (Test-Path $db)) { throw 'Database was not created on first run.' }

Stop-Process -Id $process.Id -Force
Start-Sleep -Milliseconds 500

if (Test-Path $log) {
    $errors = Get-Content -LiteralPath $log | Where-Object { $_ -match '\[ERROR\]' }
    if ($errors.Count -gt 0) { throw ('Runtime errors found: ' + ($errors -join ' | ')) }
}

Remove-Item -LiteralPath $db -Force
if (Test-Path $log) { Remove-Item -LiteralPath $log -Force }
Write-Host 'SMOKE TEST OK: exe started, database created, dependencies complete.'
