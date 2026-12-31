param(
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [switch]$FirstRelease,
    [string]$PreviousPackage,
    [string]$LanKey,
    [switch]$Publish
)

$ErrorActionPreference = 'Stop'
function Invoke-ReleaseDotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($args[0]) failed ($LASTEXITCODE)" }
}

Push-Location $PSScriptRoot
try {
    $project = 'src/DesktopPet.App/DesktopPet.App.csproj'
    $repo = ([xml](Get-Content $project -Raw)).Project.PropertyGroup.RepositoryUrl
    if ($Publish -and (!$env:VPK_TOKEN -or !$repo)) { throw 'Set VPK_TOKEN and RepositoryUrl before publishing.' }
    if ($PreviousPackage -and ($Publish -or $FirstRelease)) { throw 'PreviousPackage is for local delta tests only.' }
    $run = [guid]::NewGuid().ToString('N')
    $app = "publish/vpk/$run"
    $out = "Releases/$Version-$run"
    New-Item -ItemType Directory -Path $out | Out-Null
    Invoke-ReleaseDotnet tool restore
    if ($PreviousPackage) {
        Copy-Item -LiteralPath $PreviousPackage -Destination $out
    } elseif (!$FirstRelease) {
        Invoke-ReleaseDotnet vpk download github --repoUrl $repo -o $out
    }
    if (!$FirstRelease) {
        $base = @(Get-ChildItem $out -Filter '*-full.nupkg')
        if ($base.Count -ne 1 -or $base[0].Name -notmatch '^DesktopPet\.Windows-(\d+\.\d+\.\d+)-full\.nupkg$') {
            throw 'Missing previous DesktopPet package. Only use -FirstRelease for the initial release.'
        }
        if ([version]$Version -le [version]$Matches[1]) { throw 'Version must increase.' }
    }
    Invoke-ReleaseDotnet test tests/DesktopPet.Tests -c Release
    Invoke-ReleaseDotnet publish $project -c Release -r win-x64 --self-contained true -p:VelopackBuild=true "-p:Version=$Version" "-p:LanKey=$LanKey" -p:DebugType=None -o $app
    Invoke-ReleaseDotnet vpk pack -u DesktopPet.Windows -v $Version -p $app -e DesktopPet.exe --runtime win-x64 --packTitle DesktopPet --packAuthors DesktopPet --noPortable -o $out
    if (!$FirstRelease -and !(Test-Path "$out/DesktopPet.Windows-$Version-delta.nupkg")) {
        throw 'Delta package missing.'
    }
    Write-Host "Packages: $out"
    if ($LanKey) { return (Resolve-Path $out).Path }
    if ($Publish) {
        Invoke-ReleaseDotnet vpk upload github --repoUrl $repo -o $out --tag "v$Version" --publish
    }
} finally {
    Pop-Location
}
