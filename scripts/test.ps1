$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$testOutput = Join-Path $root 'bin\tests'
New-Item -ItemType Directory -Path $testOutput -Force | Out-Null
$sources = (Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -File -Filter '*.cs').FullName
$assets = Join-Path $root 'assets'
$resources = @('/resource:' + (Join-Path $assets 'en.json') + ',MacroPadStudio.en.json')
$resources += Get-ChildItem -LiteralPath $assets -File -Filter 'Arrow*.png' |
    ForEach-Object { '/resource:' + $_.FullName + ',MacroPadStudio.' + $_.BaseName }
$compilerArguments = @(
    '/nologo', '/target:exe', '/platform:x64', '/define:PUBLIC_BETA', '/codepage:65001',
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll', '/reference:System.Web.Extensions.dll'
)
foreach ($test in (Get-ChildItem -LiteralPath (Join-Path $root 'tests') -File -Filter '*.cs' | Sort-Object Name)) {
    $output = Join-Path $testOutput ($test.BaseName + '.exe')
    & $compiler @compilerArguments ("/main:" + $test.BaseName) ("/out:" + $output) @resources @sources $test.FullName
    if ($LASTEXITCODE -ne 0) { throw "Test compilation failed for $($test.BaseName)" }
    & $output
    if ($LASTEXITCODE -ne 0) { throw "Test failed: $($test.BaseName)" }
}
