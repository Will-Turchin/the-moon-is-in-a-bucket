@echo off
setlocal
cd /d "%~dp0"
if not defined UNITY_DATA set "UNITY_DATA=%ProgramFiles%\Unity\Hub\Editor\6000.7.0f1\Editor\Data"
set "MONO=%UNITY_DATA%\MonoBleedingEdge\bin\mono.exe"
set "CSC=%UNITY_DATA%\MonoBleedingEdge\lib\mono\4.5\csc.exe"
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "FLAGS=-noconfig -nostdlib -nologo -langversion:latest"
set "COMMON=MoonBucket\Assets\Game\*.cs"
if not exist "%CSC%" (
    echo Unity C# compiler not found at "%CSC%".
    echo Set UNITY_DATA to your Unity Editor Data directory.
    exit /b 1
)
if not exist Play\Data mkdir Play\Data
for %%E in (bytes txt ogg) do copy /y MoonBucket\Assets\Resources\Grove\*.%%E Play\Data\ >nul
set "WIN=%FLAGS% -platform:x64 -r:%FX%\mscorlib.dll -r:%FX%\System.dll -r:%FX%\System.Core.dll"
"%MONO%" "%CSC%" %WIN% -deterministic -target:winexe -main:Desktop.Launcher -win32icon:Tools\MoonBucket.ico -out:Play\MoonBucket.exe %COMMON% Tools\Desktop.cs Tools\GroveRenderer.cs Tools\TrailerPlayer.cs Tools\Launcher.cs
if errorlevel 1 exit /b %ERRORLEVEL%
echo PASS Windows player build
