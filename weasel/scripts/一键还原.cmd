@echo off
setlocal
set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if exist "%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe" set "PS=%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe"
"%PS%" -NoProfile -File "%~dp0StarCat.ps1" -Action Restore
if errorlevel 1 goto finish
"%PS%" -NoProfile -File "%~dp0Settings.ps1" -Mode Restore
:finish
set "RC=%errorlevel%"
pause
exit /b %RC%
