@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem Version: 1.11
rem File: build_windows_nosdk.bat
rem
rem FALLBACK BUILD. Use build_windows.bat instead when the .NET SDK is
rem installed. That one is the real build and matches the .csproj.
rem
rem This script exists because the .NET SDK is not on this machine yet, and
rem without it build_windows.bat cannot run at all. It compiles the same source
rem files with csc.exe, the C# compiler that ships inside Windows itself, so
rem the edition can be built and tested today with nothing installed.
rem
rem It works only because the source deliberately avoids any syntax newer than
rem C# 5. If someone adds string interpolation, ?. or a tuple, this script will
rem start failing while build_windows.bat keeps working. That is the signal to
rem install the SDK and retire this file.
rem
rem It also produces a plain .exe with no assembly version metadata, because
rem csc.exe has no .csproj to read that from.
rem ---------------------------------------------------------------------------

setlocal
set "HERE=%~dp0"
set "OUT=%HERE%build"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"

echo.
echo Decimal Time Calculator - C# edition - fallback build (no SDK)
echo.

if not exist "%CSC%" goto nocsc
if not exist "%OUT%" mkdir "%OUT%"

set "ENGINE=src\AppInfo.cs src\TimeMath.cs src\Categories.cs src\SimpleJson.cs src\SessionStore.cs src\ClockTime.cs"
set "UI=src\Theme.cs src\Controls.cs src\CategoryCard.cs src\SummaryChip.cs src\MainForm.cs src\Dialogs.cs src\Program.cs src\TimeCalculatorForm.cs"

echo [1/4] Building the app...
"%CSC%" -nologo -target:winexe -optimize+ ^
  -out:"%OUT%\DecimalTimeCalculator-v1.11.exe" ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  %ENGINE% %UI%
if errorlevel 1 goto failed

echo [2/4] Building and running the parity tests...
"%CSC%" -nologo -target:exe -optimize+ ^
  -out:"%OUT%\ParityTests.exe" ^
  -main:DecimalTimeCalculator.Tests.ParityTests ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" -r:"%FW%\System.Drawing.dll" ^
  tests\ParityTests.cs %ENGINE%
if errorlevel 1 goto failed

copy /y "%HERE%tests\reference-cases.tsv" "%OUT%\reference-cases.tsv" >nul
"%OUT%\ParityTests.exe"
if errorlevel 1 goto testsfailed

echo.
echo [3/4] Staging the user manual...
rem Kept in step with build_windows.bat. See the note there for why the build
rem stages the manual rather than leaving it to be copied in by hand.
set "MANUAL="
for %%f in ("%HERE%..\DecimalTimeCalculator-Manual-*.docx") do set "MANUAL=%%f"
if not defined MANUAL goto nomanual
copy /y "%MANUAL%" "%OUT%\" >nul
if errorlevel 1 goto manualfailed
for %%f in ("%MANUAL%") do echo   staged %%~nxf
goto manualdone

:nomanual
echo   WARNING: no DecimalTimeCalculator-Manual-*.docx found at the repo root.
echo   The build output has no manual in it.
goto manualdone

:manualfailed
echo   WARNING: the manual could not be copied into the build folder.

:manualdone

echo.
echo [4/4] Done.
echo.
echo   Program: "%OUT%\DecimalTimeCalculator-v1.11.exe"
echo.
echo   Copy that one file anywhere. It needs nothing installed.
echo.
endlocal
exit /b 0

:nocsc
echo ERROR: csc.exe was not found at
echo   "%CSC%"
echo.
echo That compiler ships with Windows, so this is unexpected. Install the
echo .NET SDK and use build_windows.bat instead.
echo.
endlocal
exit /b 1

:testsfailed
echo.
echo ERROR: the parity tests failed. The .exe was built but should not be
echo shipped until the failures above are fixed.
echo.
endlocal
exit /b 1

:failed
echo.
echo ERROR: the build failed. See the messages above.
echo.
endlocal
exit /b 1
