@echo off
setlocal
set "DOTNET_ROOT=%~dp0tools\dotnet"
set "host=%DOTNET_ROOT%\dotnet.exe"
if not exist "%host%" goto missing
if not exist "%DOTNET_ROOT%\host\fxr\10.0.16\hostfxr.dll" goto missing
if not exist "%DOTNET_ROOT%\shared\Microsoft.WindowsDesktop.App\10.0.16\System.Windows.Forms.dll" goto missing
if not exist "%DOTNET_ROOT%\shared\Microsoft.NETCore.App\10.0.16\coreclr.dll" goto missing
"%host%" "%~dp0tools\Hunter.Patcher.dll" %*
set "rc=%errorlevel%"
if not "%rc%"=="0" if "%~1"=="" pause
exit /b %rc%
:missing
echo Incomplete portable .NET runtime. Check the extracted folder and Windows Security history.
if "%~1"=="" pause
exit /b 1
