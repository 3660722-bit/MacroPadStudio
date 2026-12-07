param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'bin'),
    [switch]$PublicBeta
)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$sources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Recurse -File -Filter '*.cs' | ForEach-Object FullName
$argsList = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Web.Extensions.dll',('/win32icon:' + (Join-Path $PSScriptRoot 'assets\MacroPadStudio.ico')),('/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest')),('/resource:' + (Join-Path $PSScriptRoot 'assets\en.json') + ',MacroPadStudio.en.json'),('/out:' + (Join-Path $OutputDirectory 'MacroPadStudio.exe'))) + $sources
$arrowResources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'assets') -Filter 'Arrow*.png' | ForEach-Object { '/resource:' + $_.FullName + ',MacroPadStudio.' + $_.BaseName }
$argsList += $arrowResources
if ($PublicBeta) { $argsList += '/define:PUBLIC_BETA' }
& $compiler @argsList
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'App.config') -Destination (Join-Path $OutputDirectory 'MacroPadStudio.exe.config') -Force
