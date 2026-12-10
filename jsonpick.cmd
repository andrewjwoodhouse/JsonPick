@echo off
if exist "%~dp0JSONhelper.dll" (
    dotnet "%~dp0JSONhelper.dll" %*
    exit /b %ERRORLEVEL%
)
start "" /b /wait "%~dp0JSONhelper.exe" %*
exit /b %ERRORLEVEL%
