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
    echo Set UNITY_DATA to your Unity Editor Data directory.
    exit /b 1
)
>Tools\UnityCheck.rsp echo -r:"%UNITY_DATA%\NetStandard\ref\2.1.0\netstandard.dll"
for %%F in ("%UNITY_DATA%\Managed\UnityEngine\UnityEngine*.dll" "%UNITY_DATA%\Managed\UnityEditor*.dll") do >>Tools\UnityCheck.rsp echo -r:"%%~fF"
"%MONO%" "%CSC%" %FLAGS% -target:library -out:Tools\UnityCheck.dll @Tools\UnityCheck.rsp %COMMON% MoonBucket\Assets\MoonGame.cs MoonBucket\Assets\Editor\MoonBuild.cs || exit /b 1
echo PASS Unity script API compilation
if not exist Play\Data mkdir Play\Data
for %%E in (bytes txt ogg) do copy /y MoonBucket\Assets\Resources\Grove\*.%%E Play\Data\ >nul
set "WIN=%FLAGS% -platform:x64 -r:%FX%\mscorlib.dll -r:%FX%\System.dll -r:%FX%\System.Core.dll"
"%MONO%" "%CSC%" %WIN% -target:winexe -out:Play\MoonBucket.exe %COMMON% Tools\Desktop.cs Tools\GroveRenderer.cs Tools\TrailerPlayer.cs || exit /b 1
start "" /wait "Play\MoonBucket.exe" --smoke
if errorlevel 1 exit /b 1
echo PASS Windows player smoke
"%MONO%" "%CSC%" %WIN% -target:exe -main:Pair -out:Play\Pair.exe %COMMON% Tools\Desktop.cs Tools\GroveRenderer.cs Tools\TrailerPlayer.cs Tests\*.cs || exit /b 1
Play\Pair.exe
exit /b %ERRORLEVEL%
