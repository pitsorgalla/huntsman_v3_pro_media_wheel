@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Missing .NET Framework 4.x C# compiler.
  exit /b 1
)
if not exist build mkdir build
"%CSC%" /nologo /target:winexe /optimize+ /out:build\MedienradSync.exe src\MedienradSync.cs
if errorlevel 1 exit /b 1
echo Built build\MedienradSync.exe
if /I not "%~1"=="test" exit /b 0
if not exist work mkdir work
"%CSC%" /nologo /target:exe /out:build\Tests.exe src\MedienradSync.cs
if errorlevel 1 exit /b 1
build\Tests.exe --test
exit /b %errorlevel%
