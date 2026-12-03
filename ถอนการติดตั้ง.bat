@echo off
rem Moon Sweepers Thai mod uninstaller - By: ST01
rem Removes the Thai mod (and BepInEx if you choose). Files go to the Recycle Bin.
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0MoonSweepersThai\tools\uninstall.ps1" "%~1"
echo.
pause
