@echo off
rem builds FlyingClawd-Setup.exe from the installed FlyingClawd.exe
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:clawd.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:..\FlyingClawd.exe,FlyingClawd.exe /resource:head.png,head.png /out:FlyingClawd-Setup.exe Setup.cs ApplyUpdate.cs ..\Project.cs ..\Language.cs
