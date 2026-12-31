@echo off
rem Builds, signs and packs MoonBucket-Mac.zip on Windows. Needs Docker Desktop running.
rem A container cannot run a Mac app, so this does not test it. BuildMac.sh on a Mac does.
setlocal
cd /d "%~dp0"
docker build -q --platform linux/amd64 -t moonbucket-mac Tools\Mac || exit /b 1
docker run --rm --platform linux/amd64 -v "%CD%:/repo" moonbucket-mac bash /repo/BuildMac.sh
exit /b %ERRORLEVEL%
