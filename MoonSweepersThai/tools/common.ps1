# Shared helpers for install.ps1 / uninstall.ps1 (Moon Sweepers Thai mod, by ST01).
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$AppId = '5335510'
$GameExe = 'MoonSweepers.exe'
$PluginDir = 'BepInEx\plugins\MoonSweepersThai'
$ConfigFile = 'BepInEx\config\th.moonsweepers.thai.cfg'
# Written by install.ps1 when it installs BepInEx itself, so uninstall.ps1 knows it may remove it.
$Marker = 'BepInEx\installed-by-thai-mod.txt'
# Files and folders the BepInEx IL2CPP zip puts into the game folder.
$BepInExItems = @('BepInEx', 'dotnet', 'winhttp.dll', 'doorstop_config.ini', '.doorstop_version', 'changelog.txt')

function Test-GameDir([string]$dir) {
    return $dir -and (Test-Path -LiteralPath (Join-Path $dir $GameExe))
}

# Steam library folders: registry Steam path + every "path" in libraryfolders.vdf.
function Get-SteamLibraries {
    $libs = New-Object System.Collections.Generic.List[string]
    foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
        try {
            $p = Get-ItemProperty -Path $key -ErrorAction Stop
            foreach ($v in $p.SteamPath, $p.InstallPath) { if ($v) { $libs.Add(($v -replace '/', '\')) } }
        } catch { }
    }
    foreach ($root in @($libs)) {
        $vdf = Join-Path $root 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
                $libs.Add(($m.Groups[1].Value -replace '\\\\', '\'))
            }
        }
    }
    return $libs | Select-Object -Unique
}

function Find-Game([string]$given) {
    if ($given) {
        $given = $given.Trim('"')
        if (Test-GameDir $given) { return (Resolve-Path -LiteralPath $given).Path }
        Write-Host "Not the Moon Sweepers folder (no $GameExe): $given"
    }
    $candidates = New-Object System.Collections.Generic.List[string]
    foreach ($lib in Get-SteamLibraries) {
        $acf = Join-Path $lib "steamapps\appmanifest_$AppId.acf"
        if (Test-Path -LiteralPath $acf) {
            $m = [regex]::Match((Get-Content -LiteralPath $acf -Raw), '"installdir"\s+"([^"]+)"')
            if ($m.Success) { $candidates.Add((Join-Path $lib ('steamapps\common\' + $m.Groups[1].Value))) }
        }
        $candidates.Add((Join-Path $lib 'steamapps\common\Moon Sweepers'))
    }
    foreach ($d in 'C','D','E','F','G') { $candidates.Add("${d}:\SteamLibrary\steamapps\common\Moon Sweepers") }
    foreach ($c in $candidates) { if (Test-GameDir $c) { return $c } }

    while ($true) {
        Write-Host ''
        Write-Host 'Moon Sweepers folder not found automatically.'
        Write-Host 'Steam: right-click Moon Sweepers > Manage > Browse local files, copy the folder path.'
        $p = Read-Host 'Paste the game folder path (empty = cancel)'
        if (-not $p) { return $null }
        $p = $p.Trim().Trim('"')
        if (Test-GameDir $p) { return $p }
        Write-Host "No $GameExe in: $p"
    }
}

function Wait-GameClosed {
    if (-not (Get-Process -Name 'MoonSweepers' -ErrorAction SilentlyContinue)) { return }
    Write-Host ''
    Write-Host 'Moon Sweepers is running. Close the game - this continues by itself once it is closed.'
    while (Get-Process -Name 'MoonSweepers' -ErrorAction SilentlyContinue) { Start-Sleep -Seconds 2 }
    Start-Sleep -Seconds 2  # let the game release its files
}

function Confirm-Choice([string]$question, [bool]$default) {
    $hint = if ($default) { '[Y/n]' } else { '[y/N]' }
    $a = Read-Host "$question $hint"
    if (-not $a) { return $default }
    return $a.Trim().ToLower().StartsWith('y')
}

# Moves a file or folder to the Recycle Bin (recoverable) instead of deleting it.
function Remove-ToRecycleBin([string]$path) {
    Add-Type -AssemblyName Microsoft.VisualBasic
    $ui = [Microsoft.VisualBasic.FileIO.UIOption]::OnlyErrorDialogs
    $bin = [Microsoft.VisualBasic.FileIO.RecycleOption]::SendToRecycleBin
    if (Test-Path -LiteralPath $path -PathType Container) {
        [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory($path, $ui, $bin)
    } elseif (Test-Path -LiteralPath $path) {
        [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteFile($path, $ui, $bin)
    }
}
