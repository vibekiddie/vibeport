@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist out mkdir out
call build.cmd || goto fail
call build.cmd --test --timing || goto fail
set "cc=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%cc%" /nologo /codepage:65001 /platform:x64 /optimize+ /warnaserror+ /r:System.ServiceProcess.dll /r:System.Runtime.Serialization.dll /target:winexe /win32manifest:src\vibeport.manifest /define:SERVICE_HOST /out:VibeportService.exe src\*.cs || goto fail
set "opts=/nologo /platform:x64 /codepage:65001 /optimize+ /warnaserror+ /win32icon:src\vibeport.ico /resource:docs\home.png,home"
"%cc%" %opts% /define:REMOVE_CLIENT /target:winexe /win32manifest:src\vibeport.manifest /out:Remove.exe installer\Setup.cs installer\Trust.cs installer\Theme.cs src\WindowFit.cs src\UserSignIn.cs || goto fail
set "pack=%opts% /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /main:Pack /out:out\Pack.exe"
"%cc%" %pack% installer\*.cs src\WindowFit.cs src\UserSignIn.cs || goto fail
out\Pack.exe || goto fail
set "payload=/resource:out\vibeport.msi,payload /resource:out\files.sha256,checks"
"%cc%" %opts% %payload% /target:winexe /win32manifest:src\vibeport.manifest /out:out\vibeport-2.9.20-Setup.exe installer\Setup.cs installer\Trust.cs installer\Theme.cs src\WindowFit.cs src\UserSignIn.cs || goto fail
"%cc%" %pack% %payload% installer\*.cs src\WindowFit.cs src\UserSignIn.cs || goto fail
out\Pack.exe verify || goto fail
popd
exit /b 0
:fail
popd
exit /b 1
