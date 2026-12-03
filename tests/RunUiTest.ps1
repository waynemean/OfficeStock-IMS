$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outDir = Join-Path $root 'dist\InventoryManager'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fw = Split-Path -Parent $csc

$names = @('System.dll','System.Core.dll','System.Data.dll','System.Xml.dll',
    'System.Configuration.dll','System.Windows.Forms.dll','System.Drawing.dll')
$refs = @()
foreach ($n in $names) { $refs += (Join-Path $fw $n) }
$refs += (Join-Path $outDir 'System.Data.SQLite.dll')
$refs += (Join-Path $outDir 'NPOI.dll')
$refs += (Join-Path $outDir 'NPOI.OOXML.dll')
$refs += (Join-Path $outDir 'NPOI.OpenXml4Net.dll')
$refs += (Join-Path $outDir 'NPOI.OpenXmlFormats.dll')
$refs += (Join-Path $outDir 'ICSharpCode.SharpZipLib.dll')
$refs += (Join-Path $outDir 'BouncyCastle.Crypto.dll')

$srcs = Get-ChildItem (Join-Path $root 'src\InventoryManager') -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notlike '*\Program.cs' }

$rsp = Join-Path $root 'deps\uittest.rsp'
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('/target:exe')
$lines.Add('/debug')
$lines.Add('/nologo')
$lines.Add('/out:' + (Join-Path $outDir 'UiTest.exe'))
foreach ($r in $refs) { $lines.Add('/r:' + $r) }
foreach ($s in $srcs) { $lines.Add($s.FullName) }
$lines.Add((Join-Path $root 'tests\UiTest.cs'))
[IO.File]::WriteAllLines($rsp, $lines, (New-Object Text.UTF8Encoding($false)))

& $csc ('@' + $rsp)
if ($LASTEXITCODE -ne 0) { throw 'UiTest compilation failed.' }

Push-Location $outDir
& '.\UiTest.exe'
$code = $LASTEXITCODE
Pop-Location

foreach ($f in @('UiTest.exe','UiTest.pdb','officestock.db')) {
    $path = Join-Path $outDir $f
    if (Test-Path $path) { Remove-Item -LiteralPath $path -Force }
}
if ($code -ne 0) { throw 'UiTest failed.' }
