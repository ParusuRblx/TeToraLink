@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\remove-driver.ps1"
if errorlevel 1 (
  echo.
  echo ドライバー登録を解除できませんでした。SteamVRの場所を確認してください。
) else (
  echo.
  echo このドライバーの登録をすべて解除しました。SteamVRを再起動してください。
)
echo.
pause
