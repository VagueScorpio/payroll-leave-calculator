@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem Version: 1.13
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
rem The test runner and its fixture are scratch, not shipping files. They go in
rem their own folder so "build" holds only what an end user receives: the .exe
rem and its small .exe.config. The SDK build keeps the tests under tests\bin
rem for the same reason.
set "TESTOUT=%HERE%tests\nosdk-bin"
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FW%\csc.exe"

echo.
echo Decimal Time Calculator - C# edition - fallback build (no SDK)
echo.

if not exist "%CSC%" goto nocsc
if not exist "%OUT%" mkdir "%OUT%"
if not exist "%TESTOUT%" mkdir "%TESTOUT%"

rem The source files below are named relative to this folder, so the script has
rem to run from it. Without this it works when launched from C-Sharp and fails
rem with "Source file 'src\AppInfo.cs' could not be found" from anywhere else.
rem The setlocal above saves the caller's directory and endlocal restores it on
rem every exit path, so nothing else has to undo this.
cd /d "%HERE%"

set "ENGINE=src\AppInfo.cs src\TimeMath.cs src\Categories.cs src\SimpleJson.cs src\SessionStore.cs src\ClockTime.cs"
set "UI=src\Theme.cs src\Controls.cs src\CategoryCard.cs src\SummaryChip.cs src\MainForm.cs src\Dialogs.cs src\Program.cs src\TimeCalculatorForm.cs"

rem The tests need src\Controls.cs on top of ENGINE, because the expression-box
rem test creates a real PlaceholderTextBox, and that needs WinForms referenced
rem as well. Controls.cs is listed here rather than in ENGINE so the app build
rem above does not receive the same source file twice.
rem
rem KEEP THIS IN STEP WITH tests\ParityTests.csproj. Every Compile item there
rem has to appear on the test command line below, or this script fails while
rem the real build keeps working.
set "TESTENGINE=%ENGINE% src\Controls.cs src\Theme.cs src\SummaryChip.cs"

echo [1/4] Building the app...
"%CSC%" -nologo -target:winexe -optimize+ ^
  -out:"%OUT%\DecimalTimeCalculator-v1.13.exe" ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  %ENGINE% %UI%
if errorlevel 1 goto failed

echo [2/4] Building and running the parity tests...
"%CSC%" -nologo -target:exe -optimize+ ^
  -out:"%TESTOUT%\ParityTests.exe" ^
  -main:DecimalTimeCalculator.Tests.ParityTests ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  tests\ParityTests.cs %TESTENGINE%
if errorlevel 1 goto failed

copy /y "%HERE%tests\reference-cases.tsv" "%TESTOUT%\reference-cases.tsv" >nul
"%TESTOUT%\ParityTests.exe"
if errorlevel 1 goto testsfailed

echo.
echo [3/4] Staging the user manual...
rem Kept in step with build_windows.bat. See the note there for why the build
rem stages the manual rather than leaving it to be copied in by hand.
set "MANUAL="
set "MANUALCOUNT=0"
for %%f in ("%HERE%..\DecimalTimeCalculator-Manual-*.docx") do (
  set /a MANUALCOUNT+=1
  set "MANUAL=%%f"
)
if not defined MANUAL goto nomanual
if %MANUALCOUNT% GTR 1 goto toomanymanuals
copy /y "%MANUAL%" "%OUT%\" >nul
if errorlevel 1 goto manualfailed
for %%f in ("%MANUAL%") do echo   staged %%~nxf
goto manualdone

:nomanual
echo   WARNING: no DecimalTimeCalculator-Manual-*.docx found at the repo root.
echo   The build output has no manual in it.
goto manualdone

:toomanymanuals
echo.
echo ERROR: %MANUALCOUNT% manuals were found at the repo root:
for %%f in ("%HERE%..\DecimalTimeCalculator-Manual-*.docx") do echo     %%~nxf
echo.
echo Only one manual is kept there. Delete the older one and run this again.
echo.
endlocal
exit /b 1

:manualfailed
echo   WARNING: the manual could not be copied into the build folder.

:manualdone

echo.
echo [4/4] Done.
echo.
echo   Program: "%OUT%\DecimalTimeCalculator-v1.13.exe"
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
