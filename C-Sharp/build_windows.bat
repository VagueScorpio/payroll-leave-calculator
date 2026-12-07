@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem Version: 1.12
rem File: build_windows.bat
rem
rem Builds the Windows .exe and runs the parity tests.
rem
rem Every path is quoted because the repo lives under "Claude Code Projects",
rem which has spaces in it.
rem
rem Needs the .NET SDK on this machine. End users need nothing: the .exe
rem targets .NET Framework 4.8, which ships with Windows 10 and 11.
rem ---------------------------------------------------------------------------

setlocal
set "HERE=%~dp0"
set "OUT=%HERE%build"
set "APPPROJ=%HERE%DecimalTimeCalculator.csproj"
set "TESTPROJ=%HERE%tests\ParityTests.csproj"

echo.
echo Decimal Time Calculator - C# edition - build
echo.

where dotnet >nul 2>nul
if errorlevel 1 goto nosdk

dotnet --list-sdks >nul 2>nul
if errorlevel 1 goto nosdk

for /f %%s in ('dotnet --list-sdks 2^>nul ^| find /c /v ""') do set "SDKCOUNT=%%s"
if "%SDKCOUNT%"=="0" goto nosdk

echo [1/4] Building the app...
dotnet build "%APPPROJ%" -c Release -o "%OUT%" --nologo
if errorlevel 1 goto failed

echo.
echo [2/4] Running the parity tests...
dotnet run --project "%TESTPROJ%" -c Release --nologo
if errorlevel 1 goto testsfailed

echo.
echo [3/4] Staging the user manual...
rem The manual is staged by the build rather than copied in by hand, so it is
rem still there after anyone clears the build folder. The wildcard means the
rem MANUAL's version needs no edit here on a version bump - the .exe name
rem below still does, and so does the Version line in this file's header.
rem Only one manual is kept at the repo root, the same rule the dist zip
rem follows, and the build stops if it finds two.
rem Two manuals at the repo root means someone forgot to delete one, and the
rem loop below would silently keep whichever came last. Name order is no help:
rem "v1.10" sorts BEFORE "v1.9" as text, so the older one can win. Count them
rem and stop rather than guess.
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
echo Staging the wrong manual would ship it, so the build stops here.
echo.
endlocal
exit /b 1

:manualfailed
echo   WARNING: the manual could not be copied into the build folder.

:manualdone

echo.
echo [4/4] Done.
echo.
echo   Program: "%OUT%\DecimalTimeCalculator-v1.12.exe"
echo.
echo   Copy that one file anywhere. It needs nothing installed.
echo   It creates "Time Calculator Autosaves" and
echo   "Time Calculator Settings.json" beside itself when it saves.
echo.
endlocal
exit /b 0

:nosdk
echo ERROR: the .NET SDK was not found on this machine.
echo.
echo This project is an SDK-style project targeting .NET Framework 4.8, so the
echo .NET SDK is needed to build it. End users still install nothing.
echo.
echo Install it from:  https://dotnet.microsoft.com/download
echo Then open a new terminal and run this script again.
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
