@echo off
setlocal
cd /d "%~dp0"
if not defined UNITY_DATA set "UNITY_DATA=%ProgramFiles%\Unity\Hub\Editor\6000.7.0f1\Editor\Data"
set "MONO=%UNITY_DATA%\MonoBleedingEdge\bin\mono.exe"
set "CSC=%UNITY_DATA%\MonoBleedingEdge\lib\mono\4.5\csc.exe"
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%CSC%" (
    echo Unity C# compiler not found at "%CSC%".
    echo Set UNITY_DATA to your Unity Editor Data directory.
    exit /b 1
)
rem Always rebuilt, so results follow the current game rules.
if not exist Tools\WaveLab\bin mkdir Tools\WaveLab\bin
"%MONO%" "%CSC%" -noconfig -nostdlib -nologo -langversion:latest -optimize+ -platform:x64 -r:"%FX%\mscorlib.dll" -r:"%FX%\System.dll" -r:"%FX%\System.Core.dll" -target:exe -out:Tools\WaveLab\bin\WaveLab.exe MoonBucket\Assets\Game\*.cs Tools\WaveLab\*.cs
if errorlevel 1 exit /b 1
Tools\WaveLab\bin\WaveLab.exe %*
exit /b %ERRORLEVEL%
