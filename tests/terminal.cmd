@echo off
setlocal
cd /d "%~dp0.."
set "OUT=%TEMP%\flyingclawd-tests\cli-%RANDOM%-%RANDOM%"
mkdir "%OUT%" || exit /b 1
echo %OUT%
set CSC="%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001
%CSC% /target:exe /out:"%OUT%\FakeClaude.exe" tests\tools\FakeClaude.cs || exit /b 1
%CSC% /target:exe /main:FlyingClawd.TerminalTest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Core.dll /resource:art.txt,art.txt /resource:LICENSE,LICENSE /resource:update-public-key.txt,update.pub /out:"%OUT%\TerminalTest.exe" Fly.cs Pet.cs Activity.cs Scene.cs Spring.cs AgentPets.cs Dialogue.cs Tray.cs Project.cs Language.cs Updates.cs OneClick.cs Support.cs PetCard.cs tests\TerminalTest.cs || exit /b 1
"%OUT%\TerminalTest.exe" %*
exit /b %errorlevel%
