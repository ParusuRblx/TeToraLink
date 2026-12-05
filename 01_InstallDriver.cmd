@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\install-driver.ps1"
if errorlevel 1 (
  echo.
  echo ドライバーを登録できませんでした。SteamVRの場所を確認してください。
) else (
  echo.
  echo 登録しました。同じフォルダーでの次回更新時は再登録不要です。
)
echo.
pause
