@echo off
rem builds the two helper programs the tests need
cd /d "%~dp0"
set C="%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+
%C% /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:TestWin.exe TestWin.cs
%C% /target:exe /out:FakeClaude.exe FakeClaude.cs
