@echo off
setlocal
cd /d "%~dp0.."
set "OUT=%TEMP%\flyingclawd-tests\activity-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
echo %OUT%
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:FlyingClawd.ActivityTest /win32icon:installer\clawd.ico /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:art.txt,art.txt /resource:LICENSE,LICENSE /resource:update-public-key.txt,update.pub /out:"%OUT%\ActivityTest.exe" Fly.cs Pet.cs Activity.cs Scene.cs Spring.cs AgentPets.cs Dialogue.cs Tray.cs Project.cs Language.cs Updates.cs OneClick.cs Support.cs PetCard.cs tests\ActivityTest.cs tests\SceneTest.cs tests\SpringTest.cs tests\AgentTest.cs tests\DialogueTest.cs || exit /b 1
"%OUT%\ActivityTest.exe" %*
exit /b %errorlevel%
