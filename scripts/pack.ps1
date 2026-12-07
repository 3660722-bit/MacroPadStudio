param(
    [Parameter(Mandatory = $true)]
    [string]$Destination
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$destinationPath = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) { throw 'Choose a new output directory.' }

git -C $root diff --quiet HEAD
if ($LASTEXITCODE -ne 0) { throw 'Build release archives from a committed checkout.' }
$portable = Join-Path $destinationPath 'portable'
& (Join-Path $root 'build.ps1') -PublicBeta -OutputDirectory $portable

$version = (Get-Item -LiteralPath (Join-Path $portable 'MacroPadStudio.exe')).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+-beta\.\d+$') { throw 'Unexpected release version.' }
foreach ($name in 'README.md','README.en.md','THIRD-PARTY-LICENSE.txt') {
    Copy-Item -LiteralPath (Join-Path $root $name) -Destination $portable
}
$portableArchive = Join-Path $destinationPath "MacroPadStudio-$version-win-x64.zip"
$sourceArchive = Join-Path $destinationPath "MacroPadStudio-$version-source.zip"
Compress-Archive -Path (Join-Path $portable '*') -DestinationPath $portableArchive
git -C $root archive --format=zip --output=$sourceArchive HEAD
if ($LASTEXITCODE -ne 0) { throw 'Could not archive the committed source.' }
Get-FileHash -LiteralPath @($portableArchive,$sourceArchive) -Algorithm SHA256 |
    ForEach-Object { "$($_.Hash.ToLowerInvariant()) *$([IO.Path]::GetFileName($_.Path))" } |
    Set-Content -LiteralPath (Join-Path $destinationPath 'SHA256SUMS.txt') -Encoding Ascii
