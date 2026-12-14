@echo off
cd /d "%~dp0"
if not exist build mkdir build
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror /codepage:65001 /r:Microsoft.VisualBasic.dll /target:winexe /platform:x64 /optimize+ /win32icon:Pulse.ico /out:build\Pulse.exe Pulse.cs
exit /b %errorlevel%
