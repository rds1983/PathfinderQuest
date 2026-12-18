@echo off
setlocal
set "ROOT=%~dp0.."
set "PACKER="
where myratexpack >nul 2>&1
if not errorlevel 1 set "PACKER=myratexpack"
if not defined PACKER if exist "%USERPROFILE%\.dotnet\tools\myratexpack.exe" set "PACKER=%USERPROFILE%\.dotnet\tools\myratexpack.exe"
if not defined PACKER (
	echo [generate-atlases] myratexpack not found on PATH or in "%USERPROFILE%\.dotnet\tools".
	echo [generate-atlases] Install it with: dotnet tool install --global myratexpack
	exit /b 1
)

call :pack "Images\Tiles\placeholder-tiles" "Atlases\Tiles\placeholder-tiles" 256 128 1
if errorlevel 1 exit /b 1
call :pack "Images\Characters\hero" "Atlases\Characters\hero" 256 128 1
if errorlevel 1 exit /b 1
call :pack "Images\UI" "Atlases\UI\ui-atlas" 256 128 1
if errorlevel 1 exit /b 1
call :pack "Images\Portraits\portraits" "Atlases\Portraits\portraits" 256 128 1
if errorlevel 1 exit /b 1

echo [generate-atlases] Done.
exit /b 0

:pack
set "SRC=%ROOT%\PathfinderQuest\Assets\Source\%~1"
set "OUT=%ROOT%\PathfinderQuest\Assets\Binary\%~2.png"
if not exist "%SRC%" (
	echo [generate-atlases] Source folder not found: "%SRC%"
	exit /b 1
)
for %%I in ("%OUT%") do if not exist "%%~dpI" mkdir "%%~dpI"
"%PACKER%" "%SRC%" "%OUT%" %3 %4 %5
if errorlevel 1 (
	echo [generate-atlases] Failed to pack "%~1"
	exit /b 1
)
exit /b 0
