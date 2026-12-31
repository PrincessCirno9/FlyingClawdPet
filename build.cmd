@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:installer\clawd.ico /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:art.txt,art.txt /resource:LICENSE,LICENSE /resource:update-public-key.txt,update.pub /out:FlyingClawd.exe Fly.cs Pet.cs Activity.cs Scene.cs Spring.cs AgentPets.cs Dialogue.cs Tray.cs Project.cs Language.cs Updates.cs OneClick.cs Support.cs PetCard.cs
