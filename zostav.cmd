@echo off
rem Zostavi Domceky.exe priamo vo Windows, nic netreba instalovat
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:domceky.ico /out:Domceky.exe /r:System.Windows.Forms.dll,System.Drawing.dll,System.Xml.dll,System.Core.dll,Accessibility.dll *.cs
pause
