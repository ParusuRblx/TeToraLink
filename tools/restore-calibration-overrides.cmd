@echo off
cd /d "%~dp0"
bridge_setup.exe --restore-calibration-overrides
echo.
pause
