@echo off
setlocal
pushd "%~dp0.." || exit /b 1
if not exist out mkdir out
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /r:System.Runtime.Serialization.dll /out:out\ReleaseCheck.exe src\Updates.cs src\Download.cs tools\ReleaseCheck.cs || goto failed
out\ReleaseCheck.exe %*
set "result=%errorlevel%"
popd
exit /b %result%
:failed
popd
exit /b 1