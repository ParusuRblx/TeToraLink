@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\install-driver.ps1"
if errorlevel 1 (
  echo.
  echo ドライバーを登録できませんでした。上のエラー内容とSteamVRの場所を確認してください。
) else (
  echo.
  echo 登録しました。同名の古い登録先があれば整理済みです。SteamVRを再起動してください。
)
echo.
pause
