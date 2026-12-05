@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\remove-driver.ps1"
if errorlevel 1 goto remove_failed
echo.
echo All driver registrations removed. Restart SteamVR to unload it.
goto remove_done
:remove_failed
echo.
echo Driver removal failed. Read the PowerShell error above.
:remove_done
echo.
pause
