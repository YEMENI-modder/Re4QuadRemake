@echo off
rem Builds Re4QuadRemake on Windows, the same way as the GitHub workflow (.github\workflows\main.yml), and makes Re4QuadRemake.zip.
rem Needs Visual Studio or Build Tools for Visual Studio with ".NET desktop build tools" and the .NET Framework 4.8 targeting pack.
rem "Build.bat nopause" does not wait for a key at the end.

setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0"
set "NOPAUSE=%~1"
set "SOLUTION=Re4QuadRemake.sln"
set "OUT=bin\Release"
set "STAGE=release\Re4QuadRemake"
set "ZIP=Re4QuadRemake.zip"
set "PF86=%ProgramFiles(x86)%"
if not defined PF86 set "PF86=%ProgramFiles%"

if not exist "%SOLUTION%" (
    set "PROBLEM=%SOLUTION% was not found. Put this file next to it."
    goto fail
)

echo [1/4] Looking for the build tools...
set "MSBUILD="
rem vswhere comes with Visual Studio. Its folder goes in PATH, because "for /f" has trouble with quotes around a path.
set "PATH=%PF86%\Microsoft Visual Studio\Installer;%PATH%"
for /f "delims=" %%I in ('vswhere -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe 2^>nul') do if not defined MSBUILD set "MSBUILD=%%I"
if not defined MSBUILD for /f "delims=" %%I in ('where msbuild 2^>nul') do if not defined MSBUILD set "MSBUILD=%%I"
if not defined MSBUILD (
    set "PROBLEM=MSBuild was not found. Install Build Tools for Visual Studio with '.NET desktop build tools': https://visualstudio.microsoft.com/downloads/"
    goto fail
)
echo       %MSBUILD%

if not exist "%PF86%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\mscorlib.dll" (
    set "PROBLEM=The .NET Framework 4.8 targeting pack was not found. Add it in the Visual Studio Installer, or get the Developer Pack: https://dotnet.microsoft.com/download/dotnet-framework/net48"
    goto fail
)

set "NUGET="
for /f "delims=" %%I in ('where nuget 2^>nul') do if not defined NUGET set "NUGET=%%I"
if not defined NUGET if exist "packages\nuget.exe" set "NUGET=packages\nuget.exe"
if defined NUGET goto restore
echo       Downloading nuget.exe...
if not exist packages mkdir packages
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ProgressPreference='SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol='Tls12'; Invoke-WebRequest -UseBasicParsing 'https://dist.nuget.org/win-x86-commandline/latest/nuget.exe' -OutFile 'packages\nuget.exe'"
if not exist "packages\nuget.exe" (
    set "PROBLEM=nuget.exe could not be downloaded. Check the internet connection."
    goto fail
)
set "NUGET=packages\nuget.exe"

:restore
echo [2/4] Restoring the NuGet packages...
"%NUGET%" restore "%SOLUTION%"
if errorlevel 1 (
    set "PROBLEM=The NuGet packages could not be restored."
    goto fail
)

echo [3/4] Building...
if exist "%OUT%" rmdir /s /q "%OUT%"
"%MSBUILD%" "%SOLUTION%" /p:Configuration=Release /p:Platform="Any CPU" /m /v:minimal
if errorlevel 1 (
    set "PROBLEM=The build failed. The errors are above."
    goto fail
)
if not exist "%OUT%\Re4QuadRemake.exe" (
    set "PROBLEM=%OUT%\Re4QuadRemake.exe was not made."
    goto fail
)

echo [4/4] Making %ZIP%...
if exist release rmdir /s /q release
if exist "%ZIP%" del /q "%ZIP%"
xcopy "%OUT%" "%STAGE%" /e /i /q /y >nul
if errorlevel 1 (
    set "PROBLEM=The files could not be copied to %STAGE%."
    goto fail
)
rem The DLLs go in "DLLS New", the program puts them in place when it starts. See src\Class\UpdateFiles.cs
mkdir "%STAGE%\DLLS New"
move /y "%STAGE%\*.dll" "%STAGE%\DLLS New\" >nul
if not exist "%STAGE%\DLLS New\OpenTK.dll" (
    set "PROBLEM=OpenTK.dll is missing in DLLS New."
    goto fail
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ProgressPreference='SilentlyContinue'; Compress-Archive -Path '%STAGE%' -DestinationPath '%ZIP%' -CompressionLevel Optimal"
if not exist "%ZIP%" (
    set "PROBLEM=%ZIP% could not be made."
    goto fail
)

echo.
echo Done.
echo   Program: %OUT%\Re4QuadRemake.exe
echo   Release: %ZIP%
if /i not "%NOPAUSE%"=="nopause" pause
exit /b 0

:fail
echo.
echo ERROR: %PROBLEM%
if /i not "%NOPAUSE%"=="nopause" pause
exit /b 1
