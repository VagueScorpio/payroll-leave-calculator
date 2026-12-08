@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem File: stage_manual.bat
rem
rem Copies the user manual into a build folder. Both build scripts call this
rem with the folder as %1, so the work lives in one place. It used to be
rem copied into each of them, and the copy in build_windows_nosdk.bat carried
rem a comment asking whoever changed one to remember the other.
rem
rem The manual is staged by the build rather than copied in by hand, so it is
rem still there after anyone clears the build folder. The wildcard means the
rem manual's version needs no edit here on a version bump.
rem
rem Only one manual is kept at the repo root, the same rule the dist zip
rem follows, and the build stops if it finds two. Two manuals there means
rem someone forgot to delete one, and the loop below would silently keep
rem whichever came last. Name order is no help: "v1.10" sorts BEFORE "v1.9" as
rem text, so the older one can win. Count them and stop rather than guess.
rem
rem Exit code: 0 when a manual was staged, and also when none was found or the
rem copy failed, which are warnings. 1 when more than one was found, which
rem stops the build.
rem ---------------------------------------------------------------------------

setlocal
set "HERE=%~dp0"
set "OUT=%~1"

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
endlocal
exit /b 0

:nomanual
echo   WARNING: no DecimalTimeCalculator-Manual-*.docx found at the repo root.
echo   The build output has no manual in it.
endlocal
exit /b 0

:manualfailed
echo   WARNING: the manual could not be copied into the build folder.
endlocal
exit /b 0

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
