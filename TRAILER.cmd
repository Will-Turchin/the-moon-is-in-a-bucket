@echo off
setlocal
cd /d "%~dp0"
if "%1"=="" (start "" "Play\MoonBucket.exe" --trailer & exit /b)
if "%1"=="record" (python Art\trailer.py & exit /b)
if "%1"=="draft" (python Art\trailer.py --draft & exit /b)
echo TRAILER.cmd           play the trailer
echo TRAILER.cmd record    print the 4K 60 fps master to trailer\trailer.mp4
echo TRAILER.cmd draft     print a quick 720p copy to trailer\draft.mp4
