@echo off
setlocal
set "ROOT=%~dp0.."
set "EXPORTER="
where myra-export >nul 2>&1
if not errorlevel 1 set "EXPORTER=myra-export"
if not defined EXPORTER if exist "%USERPROFILE%\.dotnet\tools\myra-export.exe" set "EXPORTER=%USERPROFILE%\.dotnet\tools\myra-export.exe"
if not defined EXPORTER (
	echo [export-ui] myra-export not found on PATH or in "%USERPROFILE%\.dotnet\tools".
	echo [export-ui] Install it with: dotnet tool install --global myra-export
	exit /b 1
)

pushd "%ROOT%"
for /r "PathfinderQuest\UI" %%F in (*.xmmp) do (
	echo [export-ui] Exporting %%~nxF...
	"%EXPORTER%" "%%~fF"
	if errorlevel 1 (popd & exit /b 1)
)
popd

echo [export-ui] Done.
exit /b 0
