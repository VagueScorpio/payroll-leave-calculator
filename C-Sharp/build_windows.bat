@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem Version: 1.14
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

rem find.exe is called by its full path on purpose. A bare "find" goes through
rem PATH, and several toolchains put a GNU findutils find.exe ahead of the
rem Windows one - Git Bash does. GNU find reads /c and /v as directories to
rem search, so this line walked the whole drive and ran for over nine minutes
rem instead of a fraction of a second. Found 2026-12-07.
for /f %%s in ('dotnet --list-sdks 2^>nul ^| "%SystemRoot%\System32\find.exe" /c /v ""') do set "SDKCOUNT=%%s"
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
rem Both build scripts stage the manual the same way, so it is done in one
rem file instead of being copied into each. stage_manual.bat says why the
rem build stages it at all, and why it stops when it finds two.
call "%HERE%stage_manual.bat" "%OUT%"
if errorlevel 1 goto failed

echo.
echo [4/4] Done.
echo.
echo   Program: "%OUT%\DecimalTimeCalculator-v1.14.exe"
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
