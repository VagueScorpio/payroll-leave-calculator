@echo off
rem ---------------------------------------------------------------------------
rem Decimal Time Calculator - C# edition (Windows, WinForms)
rem Version: 1.14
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

rem The app sources are NOT listed here. csc.exe is given the same
rem recursive wildcard the .csproj uses, so the two build paths compile
rem exactly the same set of files and cannot drift apart.
rem
rem They WERE listed here, by hand, in two variables. The December 2026
rem audit pointed out that this is the same fault that had already been
rem fixed for the TEST source list below: a new file under src\ would go
rem into the SDK build and not into this one, and the two scripts would
rem then produce different programs with neither of them failing.
rem
rem -recurse: is what matches "src\**\*.cs"; a plain src\*.cs would miss
rem a subfolder. -main: is explicit so that adding a second type with a
rem Main - a probe, a test harness - is a clear error rather than a
rem silently different entry point.
set "APPSOURCES=-recurse:src\*.cs -main:DecimalTimeCalculator.Program"

rem The source files the tests compile are READ OUT of tests\ParityTests.csproj
rem rather than listed again here. They were listed in both places, with a
rem comment asking whoever changed one to remember the other, and nothing
rem checked that anyone had: the December 2026 audit found this script could
rem not compile the tests at all because the two lists had drifted. Now there
rem is one list, in the project file, and this reads it.
rem
rem Every <Compile Include="..."> there names a path relative to the tests
rem folder. One starting with "..\" loses it and so becomes relative to this
rem folder; anything else gets "tests\" in front.
rem
rem Three details of the line below are each the result of something that did
rem not work, so leave them be:
rem   - findstr.exe is called by its full path, for the same reason find.exe is
rem     in build_windows.bat: a bare name goes through PATH.
rem   - the file is piped in with "type" instead of being named as findstr's
rem     argument, because a command inside for /f that STARTS with a quoted
rem     path is mangled by the cmd /c that runs it. The path is relative, and
rem     so unquoted, because quoting inside for /f does not survive either -
rem     an absolute path through "Claude Code Projects" produced nothing at
rem     all. The cd /d above is what makes a relative path work here.
rem   - the search string leaves off the opening angle bracket. Inside for /f
rem     a "<" is read as input redirection even within quotes, and escaping it
rem     as "^<" puts the caret into the search string, so nothing matches.
rem     The subroutine ignores anything that is not a .cs file, so the looser
rem     search string costs nothing.
rem   - ">" is in the delimiter set as well as "=", which drops the " />" that
rem     ends each line. Left in, it reached "call" as a redirection and the
rem     subroutine was never run at all - silently, since the error went to
rem     the redirect.
set "TESTSOURCES="
for /f "tokens=2 delims==>" %%s in ('type tests\ParityTests.csproj ^| "%SystemRoot%\System32\findstr.exe" /i /c:"Compile Include="') do call :addtestsource %%s
if not defined TESTSOURCES goto notestsources

echo [1/4] Building the app...
"%CSC%" -nologo -target:winexe -optimize+ ^
  -out:"%OUT%\DecimalTimeCalculator-v1.14.exe" ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  %APPSOURCES%
if errorlevel 1 goto failed

echo [2/4] Building and running the parity tests...
"%CSC%" -nologo -target:exe -optimize+ ^
  -out:"%TESTOUT%\ParityTests.exe" ^
  -main:DecimalTimeCalculator.Tests.ParityTests ^
  -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  %TESTSOURCES%
if errorlevel 1 goto failed

copy /y "%HERE%tests\reference-cases.tsv" "%TESTOUT%\reference-cases.tsv" >nul
"%TESTOUT%\ParityTests.exe"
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
echo.
endlocal
exit /b 0

rem Turns one <Compile Include="path"> value into a source file name this
rem script can hand to csc.exe, and appends it to TESTSOURCES. Anything that
rem is not a .cs file is dropped, which is what keeps the search string above
rem from having to be exact.
:addtestsource
set "P=%~1"
if /i not "%P:~-3%"==".cs" goto :eof
if "%P:~0,3%"=="..\" (set "P=%P:..\=%") else (set "P=tests\%P%")
set "TESTSOURCES=%TESTSOURCES% %P%"
goto :eof

:nocsc
echo ERROR: csc.exe was not found at
echo   "%CSC%"
echo.
echo That compiler ships with Windows, so this is unexpected. Install the
echo .NET SDK and use build_windows.bat instead.
echo.
endlocal
exit /b 1

:notestsources
echo.
echo ERROR: no ^<Compile Include^> items were read from
echo   "%HERE%tests\ParityTests.csproj"
echo.
echo This script compiles the test program from that list, so it cannot
echo continue. Check that the project file is still there and still lists its
echo source files one per line.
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
