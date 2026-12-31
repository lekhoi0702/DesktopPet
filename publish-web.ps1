$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot 'publish\lan-data'
$site = Join-Path $PSScriptRoot 'publish\DesktopPet-Web'
$versions = @(Get-ChildItem $root -Directory | Where-Object Name -Match '^\d+\.\d+\.\d+$' |
    Sort-Object { [version]$_.Name } -Descending)
if (!$versions.Count) { throw 'Run release-lan.ps1 first.' }
$latest = $versions[0].FullName
New-Item -ItemType Directory -Force "$site\updates","$site\pets" | Out-Null
Copy-Item "$PSScriptRoot\src\DesktopPet.Web\*" $site -Force
foreach ($pet in Get-ChildItem "$PSScriptRoot\src\DesktopPet.App\Assets\Sprites\outfits\default\shared" -Directory) {
    Copy-Item "$($pet.FullName)\idle.png" "$site\pets\$($pet.Name).png" -Force
}
function Publish-StaticFile($source, $dest) {
    $temp = "$dest.tmp"
    Copy-Item -LiteralPath $source -Destination $temp -Force
    if (Test-Path -LiteralPath $dest) { [IO.File]::Replace($temp, $dest, [NullString]::Value) }
    else { [IO.File]::Move($temp, $dest) }
}
foreach ($package in Get-ChildItem "$latest\*.nupkg") {
    Publish-StaticFile $package.FullName "$site\updates\$($package.Name)"
}
$setup = Get-Item "$latest\DesktopPet.Windows-win-Setup.exe"
Publish-StaticFile $setup.FullName "$site\DesktopPet-Setup.exe"
$history = foreach ($v in $versions) {
    @{version=$v.Name; notes=[IO.File]::ReadAllText("$($v.FullName)\notes.txt")}
}
$info = @{history=@($history); size=[math]::Round($setup.Length / 1MB); sha256=(Get-Content "$latest\sha256.txt" -Raw).Trim()}
[IO.File]::WriteAllText("$latest\info.json", ($info | ConvertTo-Json -Depth 5))
Publish-StaticFile "$latest\info.json" "$site\info.json"
Publish-StaticFile "$latest\feed.signed" "$site\updates\feed.signed"
Write-Host "IIS site folder: $site"
