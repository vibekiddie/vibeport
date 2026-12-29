@echo off
setlocal
cd /d "%~dp0.." || exit /b 1
if not exist out mkdir out
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /r:System.Runtime.Serialization.dll /out:out\ReleaseCheck.exe src\Updates.cs src\Download.cs tools\ReleaseCheck.cs || exit /b 1
out\ReleaseCheck.exe %*
exit /b %errorlevel%