param(
    [Parameter(Mandatory = $true)][string]$Destination,
    [Parameter(Mandatory = $true)][string]$Beta7Executable
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = (Resolve-Path -LiteralPath $Beta7Executable).Path
$baseHash = 'FBC9629F05BF61C1E4A109ED3EF84971FF5739FCA7E27C7C601AE145CAA9B677'
if ((Get-FileHash -LiteralPath $source).Hash -ne $baseHash) { throw 'Expected the official portable Beta 7 executable.' }
$destinationPath = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationPath) { throw 'Choose a new output directory.' }
git -C $root diff --quiet HEAD
if ($LASTEXITCODE -ne 0 -or (git -C $root ls-files --others --exclude-standard)) { throw 'Package a clean committed checkout.' }
$work = Join-Path ([IO.Path]::GetTempPath()) ('MacroPadStudio-release-' + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $work 'download'
$build = Join-Path $work 'build'
New-Item -Path $payload -ItemType Directory -Force | Out-Null
try {
    & (Join-Path $root 'build.ps1') -PublicBeta -OutputDirectory $build
    $target = Join-Path $build 'MacroPadStudio.exe'
    if ((Get-Item -LiteralPath $target).VersionInfo.ProductVersion -ne '0.1.0-beta.8') { throw 'Expected Beta 8.' }
    $targetHash = (Get-FileHash -LiteralPath $target).Hash
    $delta = Join-Path $work 'update.delta'
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DeltaPackage {
    [StructLayout(LayoutKind.Sequential)]
    public struct Input { public IntPtr Data; public UIntPtr Length; public int Editable; }
    [DllImport("msdelta.dll", CharSet=CharSet.Unicode, ExactSpelling=true, SetLastError=true)]
    private static extern bool CreateDeltaW(long type, long flags, long reset, string source, string target,
        string sourceOptions, string targetOptions, Input options, IntPtr time, uint hash, string result);
    public static void Create(string source, string target, string result) {
        if (!CreateDeltaW(1, 0, 0, source, target, null, null, new Input(), IntPtr.Zero, 0, result))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
}
'@
    [DeltaPackage]::Create($source, $target, $delta)
    $hashes = Join-Path $work 'UpdateHashes.cs'
    [IO.File]::WriteAllText($hashes, ('internal static class UpdateHashes { public const string Source="' + $baseHash + '", Target="' + $targetHash + '"; }'))
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $updater = Join-Path $payload 'Update-MacroPadStudio.exe'
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /reference:System.Windows.Forms.dll ("/resource:" + $delta + ",Studio.Update") ("/win32icon:" + (Join-Path $root 'assets/MacroPadStudio.ico')) ("/out:" + $updater) $hashes (Join-Path $PSScriptRoot 'BetaUpdate.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Updater compilation failed.' }
    $test = Join-Path $work 'MacroPadStudio.exe'
    Copy-Item -LiteralPath $source -Destination $test
    function Invoke-UpdateTest([string]$path) {
        $process = Start-Process -FilePath $updater -ArgumentList @('--apply', ('"' + $path + '"')) -WindowStyle Hidden -Wait -PassThru
        return $process.ExitCode
    }
    if ((Invoke-UpdateTest $test) -ne 0 -or (Get-FileHash -LiteralPath $test).Hash -ne $targetHash) { throw 'Round-trip test failed.' }
    $backups = @(Get-ChildItem -LiteralPath $work -Filter '*.bak')
    if ($backups.Count -ne 1 -or (Get-FileHash -LiteralPath $backups[0].FullName).Hash -ne $baseHash) { throw 'Rollback copy test failed.' }
    if ((Invoke-UpdateTest $test) -ne 0 -or @(Get-ChildItem -LiteralPath $work -Filter '*.bak').Count -ne 1) { throw 'Repeated update test failed.' }
    $wrong = Join-Path $work 'wrong-version.exe'
    [IO.File]::WriteAllText($wrong, 'different version')
    $wrongHash = (Get-FileHash -LiteralPath $wrong).Hash
    if ((Invoke-UpdateTest $wrong) -eq 0 -or (Get-FileHash -LiteralPath $wrong).Hash -ne $wrongHash) { throw 'Wrong-version guard failed.' }
    foreach ($name in 'README.md','README.en.md','THIRD-PARTY-LICENSE.txt') {
        Copy-Item -LiteralPath (Join-Path $root $name) -Destination $payload
    }
    New-Item -Path $destinationPath -ItemType Directory | Out-Null
    $archive = Join-Path $destinationPath 'MacroPadStudio-0.1.0-beta.8-update-from-beta.7-win-x64.zip'
    Compress-Archive -Path (Join-Path $payload '*') -DestinationPath $archive
    $digest = (Get-FileHash -LiteralPath $archive).Hash.ToLowerInvariant()
    Set-Content -LiteralPath (Join-Path $destinationPath 'SHA256SUMS.txt') -Value ($digest + ' *' + [IO.Path]::GetFileName($archive)) -Encoding Ascii
    Write-Output ("Verified update, rollback copy, repeat run and wrong version. SHA-256 " + $digest)
} finally {
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    $resolved = (Resolve-Path -LiteralPath $work).Path
    if ([IO.Path]::GetDirectoryName($resolved) + '\' -eq $tempRoot -and [IO.Path]::GetFileName($resolved) -match '^MacroPadStudio-release-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Force -Recurse
    }
}
