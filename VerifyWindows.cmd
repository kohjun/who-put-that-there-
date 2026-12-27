@echo off
setlocal
powershell.exe -NoLogo -NoProfile -File "%~dp0Tools\VerifyWindows.ps1"
set "WPTT_EXIT=%ERRORLEVEL%"
pause
exit /b %WPTT_EXIT%
