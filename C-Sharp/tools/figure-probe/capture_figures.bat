@echo off
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem File: tools/figure-probe/capture_figures.bat
rem
rem Recaptures the nine screenshots the user manual uses. Run it after a
rem version bump, because the version shows in the title bar, the header and
rem the About window, and a figure showing the old one is simply wrong.
rem
rem It compiles FigProbe.cs against the edition's own source with the csc.exe
rem that ships inside Windows, so it needs no SDK, and writes the images
rem straight into manual-figures\ at the repository root. Review the result
rem with "git diff --stat manual-figures" before committing: a figure that
rem has not changed will not show up there at all.
rem
rem Do NOT replace csc.exe with the .NET SDK here. csc.exe writes no
rem application manifest, which leaves the probe DPI-unaware, so the figures
rem come out at 100% on any machine. See the header of FigProbe.cs.

setlocal

rem Run from this script's own folder, or every relative path below is
rem measured from wherever the caller happened to be standing.
set "HERE=%~dp0"
cd /d "%HERE%"

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"
set "SRC=..\..\src"
set "OUT=bin"
set "FIGURES=..\..\..\manual-figures"

if not exist "%CSC%" goto nocsc
if not exist "%SRC%\MainForm.cs" goto nosource
if not exist "%FIGURES%" goto nofigures

if not exist "%OUT%" mkdir "%OUT%"

echo [1/2] Building the probe...
rem src\*.cs picks up Program.cs too, which has its own Main, so -main: says
rem which one to start. The wildcard is deliberate: it keeps this script in
rem step with the app project, which also takes the whole src folder.
"%CSC%" -nologo -target:exe -optimize+ ^
  -out:"%OUT%\FigProbe.exe" ^
  -main:DecimalTimeCalculator.FigProbe.FigProbe ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  "%SRC%\*.cs" FigProbe.cs
if errorlevel 1 goto failed

echo.
echo [2/2] Capturing the figures...
"%OUT%\FigProbe.exe" "%FIGURES%"
if errorlevel 1 goto failed

echo.
echo Done. The images are in:
echo   "%FIGURES%"
echo.
echo Check what actually changed:
echo   git diff --stat manual-figures
endlocal
exit /b 0

:nocsc
echo ERROR: csc.exe was not found at
echo   "%CSC%"
echo This script needs the .NET Framework compiler that ships inside Windows.
endlocal
exit /b 1

:nosource
echo ERROR: the edition's source was not found at
echo   "%SRC%"
echo Run this script from inside the repository.
endlocal
exit /b 1

:nofigures
echo ERROR: the figures folder was not found at
echo   "%FIGURES%"
echo Run this script from inside the repository.
endlocal
exit /b 1

:failed
echo.
echo FAILED. Nothing was written.
endlocal
exit /b 1
