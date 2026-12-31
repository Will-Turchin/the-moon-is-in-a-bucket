@echo off
rem Builds, tests and packs MoonBucket-Linux.tar.gz on Windows. Needs Docker Desktop running.
rem PackageLinux.cmd check   runs the test suite on Linux instead.
setlocal
cd /d "%~dp0"
docker build -q -t moonbucket-linux Tools\Linux || exit /b 1
docker run --rm -v "%CD%:/repo" moonbucket-linux bash /repo/BuildLinux.sh %*
exit /b %ERRORLEVEL%
