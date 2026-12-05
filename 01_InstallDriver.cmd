@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\install-driver.ps1"
if errorlevel 1 goto install_failed
echo.
echo Driver registration updated. Restart SteamVR to load it.
goto install_done
:install_failed
echo.
echo Driver registration failed. Read the PowerShell error above.
:install_done
echo.
pause
