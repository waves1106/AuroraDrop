@echo off
rem nekodrop one-click rollback: gives the Wi-Fi card back to Intel's driver.
rem Double-click it; it asks for administrator rights. Log: %ProgramData%\nekodrop\restore.log
rem fltmc needs administrator rights and, unlike "net session", works in Safe
rem Mode, where the Server service does not run (#72).
set "AURORA_SYS=%SystemRoot%\System32"
if exist "%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe" set "AURORA_SYS=%SystemRoot%\Sysnative"
if not exist "%AURORA_SYS%\fltmc.exe" (echo Missing native fltmc.exe. No recovery performed. & exit /b 1)
if not exist "%AURORA_SYS%\WindowsPowerShell\v1.0\powershell.exe" (echo Missing native PowerShell. No recovery performed. & exit /b 1)
"%AURORA_SYS%\fltmc.exe" >nul 2>&1
if %errorlevel% neq 0 (
  rem An empty -ArgumentList is an error in Windows PowerShell 5.1 (#72).
  if "%~1"=="" (
    "%AURORA_SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs -WindowStyle Hidden"
  ) else (
    "%AURORA_SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "Start-Process -FilePath '%~f0' -ArgumentList '%*' -Verb RunAs -WindowStyle Hidden"
  )
  exit /b
)
"%AURORA_SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0restore.ps1" %*
echo.
pause
