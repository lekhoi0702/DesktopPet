param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')][string]$Version,
    [string]$Notes = '',
    [string]$InitialPackage
)
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot 'publish\lan-data'
New-Item -ItemType Directory -Force $root | Out-Null
$previous = Get-ChildItem $root -Directory | Where-Object Name -Match '^\d+\.\d+\.\d+$' |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
$params = New-Object System.Security.Cryptography.CspParameters
$params.KeyContainerName = 'DesktopPet.LAN.Release.v1'
$params.ProviderType = 24
$params.Flags = [Security.Cryptography.CspProviderFlags]::UseNonExportableKey
if ($previous) {
    $params.Flags = [Security.Cryptography.CspProviderFlags]::UseExistingKey
    $InitialPackage = Join-Path $previous.FullName "DesktopPet.Windows-$($previous.Name)-full.nupkg"
}
if (!$InitialPackage) { throw 'Provide -InitialPackage for the first LAN release.' }
$rsa = [Security.Cryptography.RSACryptoServiceProvider]::new(3072, $params)
try {
    $public = [Convert]::ToBase64String($rsa.ExportParameters($false).Modulus)
    if ($previous -and (Get-Content "$($previous.FullName)\key.txt" -Raw).Trim() -ne $public) {
        throw 'LAN signing key changed.'
    }
    $out = & "$PSScriptRoot\release.ps1" -Version $Version -PreviousPackage $InitialPackage -LanKey $public |
        Tee-Object -Variable log | Select-Object -Last 1
    $log | Write-Host
    $stage = Join-Path $root ([guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $stage | Out-Null
    Copy-Item "$out\*.nupkg","$out\*.exe","$out\releases.win.json" -Destination $stage
    $feed = [IO.File]::ReadAllBytes("$stage\releases.win.json")
    $signature = $rsa.SignData($feed, 'SHA256')
    [IO.File]::WriteAllBytes("$stage\feed.signed", [byte[]]($signature + $feed))
    [IO.File]::WriteAllText("$stage\key.txt", $public)
    [IO.File]::WriteAllText("$stage\notes.txt", $Notes)
    (Get-FileHash "$stage\DesktopPet.Windows-win-Setup.exe").Hash | Set-Content "$stage\sha256.txt" -Encoding Ascii
    [IO.Directory]::Move($stage, "$root\$Version")
    & "$PSScriptRoot\publish-web.ps1"
    Write-Host "LAN release $Version ready."
} finally { $rsa.Dispose() }
