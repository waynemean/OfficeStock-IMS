$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'dist\InventoryManager'
$exe = Get-ChildItem -Path $outDir -Filter '*.exe' | Select-Object -First 1
if ($exe -eq $null) {
    & (Join-Path $PSScriptRoot 'build.ps1')
    $exe = Get-ChildItem -Path $outDir -Filter '*.exe' | Select-Object -First 1
}
if ($exe -eq $null) { throw 'Executable not found.' }
Start-Process -FilePath $exe.FullName -WorkingDirectory $outDir
