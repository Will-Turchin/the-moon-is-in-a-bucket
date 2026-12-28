@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\Package.ps1"
exit /b %ERRORLEVEL%
