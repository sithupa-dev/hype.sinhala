@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "fx=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%fx%\csc.exe" (
    echo Building requires Windows with .NET Framework 4.8 and the C# compiler.
    popd
    exit /b 1
)
if not exist build mkdir build
"%fx%\csc.exe" /lib:"%fx%\WPF" /target:winexe /out:build\hype.sinhala.exe @tools\application.rsp
if errorlevel 1 (
    popd
    exit /b 1
)
echo Ready: build\hype.sinhala.exe
popd
exit /b 0

