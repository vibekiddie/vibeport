@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "options=/nologo /codepage:65001 /platform:x64 /optimize+ /warnaserror+ /r:System.ServiceProcess.dll /r:System.Runtime.Serialization.dll"
if not "%~1"=="" goto tests
"%compiler%" %options% /target:winexe /win32icon:src\vibeport.ico /win32manifest:src\vibeport.manifest /out:vibeport.exe src\*.cs || goto failed
goto done
:tests
"%compiler%" %options% /target:exe /out:Checks.exe /main:Vibeport.Checks src\*.cs tests\*.cs || goto failed
Checks.exe %* || goto failed
:done
popd
exit /b 0
:failed
popd
exit /b 1
