@echo off
setlocal
cd /d "%~dp0..\installer"
set "OUT=%TEMP%\flyingclawd-tests\setup-harness-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:FlyingClawdSetup.InstallerUiTest /codepage:65001 /win32icon:clawd.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:..\FlyingClawd.exe,FlyingClawd.exe /resource:head.png,head.png /out:"%OUT%\SetupTest.exe" Setup.cs ApplyUpdate.cs ..\Project.cs ..\Language.cs ..\tests\InstallerUiTest.cs || exit /b 1
"%OUT%\SetupTest.exe"
exit /b %errorlevel%
