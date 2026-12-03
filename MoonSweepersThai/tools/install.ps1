# Moon Sweepers Thai mod installer (by ST01).
# 1. Finds the game folder (Steam libraries, or the folder given / dragged onto the .bat).
# 2. Installs BepInEx 6 Bleeding Edge "Unity IL2CPP win x64" (be.791) if it is missing.
# 3. Copies the Thai mod into BepInEx\plugins and starts the game through Steam.
param([string]$GamePath, [switch]$NoLaunch)

. (Join-Path $PSScriptRoot 'common.ps1')

$BepInExUrl = 'https://builds.bepinex.dev/projects/bepinex_be/791/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.791%2Bb782da4.zip'
$BepInExZipName = 'BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.791+b782da4.zip'
$BepInExSha256 = 'BB1C510909B69522733791F3A0817A487379A52DA6468A492F1C9C19B3EC6F9A'
$ModSource = Join-Path (Split-Path $PSScriptRoot -Parent) 'BepInEx'

function Install-BepInEx([string]$game) {
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('MoonSweepersThai-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        # A copy of the zip next to the .bat files is used offline; otherwise download it.
        $zip = Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) $BepInExZipName
        if (-not (Test-Path -LiteralPath $zip)) {
            $zip = Join-Path $tmp 'bepinex.zip'
            Write-Host 'Downloading BepInEx 6.0.0-be.791 (Unity IL2CPP win x64, about 33 MB)...'
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -Uri $BepInExUrl -OutFile $zip -UseBasicParsing
        }
        $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
        if ($hash -ne $BepInExSha256) { throw "BepInEx download is damaged or not the expected file (SHA256 $hash)." }

        Write-Host 'Extracting BepInEx...'
        $out = Join-Path $tmp 'x'
        Expand-Archive -LiteralPath $zip -DestinationPath $out -Force
        Copy-Item -Path (Join-Path $out '*') -Destination $game -Recurse -Force
        Set-Content -LiteralPath (Join-Path $game $Marker) -Encoding ASCII -Value @(
            'BepInEx 6.0.0-be.791 was installed by the Moon Sweepers Thai mod installer.',
            'The Thai mod uninstaller offers to remove it again.')
        Write-Host 'BepInEx installed.'
    } finally {
        Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}

try {
    Write-Host '=== Moon Sweepers Thai mod - by ST01 ==='
    if (-not (Test-Path -LiteralPath (Join-Path $ModSource 'plugins\MoonSweepersThai\MoonSweepersThai.dll'))) {
        throw "Mod files missing: $ModSource. Extract the whole package before running the installer."
    }
    $game = Find-Game $GamePath
    if (-not $game) { Write-Host 'Cancelled.'; exit 1 }
    Write-Host "Game folder: $game"
    Wait-GameClosed

    if (Test-Path -LiteralPath (Join-Path $game 'BepInEx\core\BepInEx.Unity.IL2CPP.dll')) {
        Write-Host 'BepInEx IL2CPP already installed.'
    } else {
        if (Test-Path -LiteralPath (Join-Path $game 'BepInEx\core\BepInEx.dll')) {
            throw 'A different BepInEx (Mono / BepInEx 5) is in the game folder. Remove it first: it does not work with this game.'
        }
        Install-BepInEx $game
    }

    Write-Host 'Copying Thai mod...'
    Copy-Item -Path (Join-Path $ModSource '*') -Destination (Join-Path $game 'BepInEx') -Recurse -Force
    Write-Host 'Thai mod installed.'
    Write-Host ''
    Write-Host 'The first start after installing BepInEx takes 1-3 minutes (a black console window works in the background).'
    Write-Host 'If the game is not Thai: Settings > Language > Thai (flag of Thailand).'

    if (-not $NoLaunch) {
        Write-Host 'Starting Moon Sweepers through Steam...'
        Start-Process "steam://rungameid/$AppId"
    }
    exit 0
} catch {
    Write-Host ''
    Write-Host ('ERROR: ' + $_.Exception.Message)
    exit 1
}
