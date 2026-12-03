# Moon Sweepers Thai mod uninstaller (by ST01).
# Removes the Thai mod; optionally also BepInEx. Everything goes to the Recycle Bin.
param([string]$GamePath, [switch]$RemoveBepInEx, [switch]$KeepBepInEx)

. (Join-Path $PSScriptRoot 'common.ps1')

try {
    Write-Host '=== Moon Sweepers Thai mod uninstaller - by ST01 ==='
    $game = Find-Game $GamePath
    if (-not $game) { Write-Host 'Cancelled.'; exit 1 }
    Write-Host "Game folder: $game"
    Wait-GameClosed

    $removed = $false
    foreach ($rel in $PluginDir, $ConfigFile) {
        $p = Join-Path $game $rel
        if (Test-Path -LiteralPath $p) { Remove-ToRecycleBin $p; Write-Host "Removed: $rel"; $removed = $true }
    }
    if (-not $removed) { Write-Host 'Thai mod was not installed.' }

    if ((Test-Path -LiteralPath (Join-Path $game 'BepInEx')) -and -not $KeepBepInEx) {
        $ours = Test-Path -LiteralPath (Join-Path $game $Marker)
        $others = @(Get-ChildItem -LiteralPath (Join-Path $game 'BepInEx\plugins') -Force -ErrorAction SilentlyContinue)
        Write-Host ''
        if ($others.Count -gt 0) {
            Write-Host 'Other BepInEx mods are still installed:'
            $others | ForEach-Object { Write-Host ('  ' + $_.Name) }
            Write-Host 'Removing BepInEx also disables them.'
        }
        if ($ours) { Write-Host 'BepInEx was installed by the Thai mod installer.' }
        else { Write-Host 'BepInEx was installed before the Thai mod (not by this installer).' }
        $remove = $RemoveBepInEx -or (Confirm-Choice 'Also remove BepInEx (the game goes back to unmodded)?' ($ours -and $others.Count -eq 0))
        if ($remove) {
            foreach ($rel in $BepInExItems) {
                $p = Join-Path $game $rel
                if (Test-Path -LiteralPath $p) { Remove-ToRecycleBin $p; Write-Host "Removed: $rel" }
            }
            Write-Host 'BepInEx removed.'
        } else {
            Write-Host 'BepInEx kept.'
        }
    }

    Write-Host ''
    Write-Host 'Done. Removed files are in the Recycle Bin. If the game was set to Thai, it goes back to English.'
    exit 0
} catch {
    Write-Host ''
    Write-Host ('ERROR: ' + $_.Exception.Message)
    exit 1
}
