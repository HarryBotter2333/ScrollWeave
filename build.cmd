@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist bin mkdir bin
"%CSC%" /nologo /optimize+ /codepage:65001 /target:winexe /win32icon:src\scroll.ico /out:bin\ScrollWeave.exe src\*.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="test" exit /b 0
"%CSC%" /nologo /codepage:65001 /out:bin\Tests.exe tests\Tests.cs src\Stitch.cs
if errorlevel 1 exit /b 1
bin\Tests.exe
if errorlevel 1 exit /b 1
node tests\feedback.cjs
exit /b %errorlevel%
