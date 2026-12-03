@echo off
rem Moon Sweepers Thai mod installer - By: ST01
rem Double-click: finds the game, installs BepInEx 6 IL2CPP if missing, installs the mod, starts the game.
rem Or drag the game folder onto this file.
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0MoonSweepersThai\tools\install.ps1" "%~1"
echo.
pause
