#!/bin/sh
# Zostavenie v Linuxe. Vzdy proti referencnym kniznicam .NET Framework 4.8 (NuGet microsoft.netframework.referenceassemblies.net48),
# nie proti Mono: to ma navyse metody, ktore vo Windows chybaju. REF = priecinok s mscorlib.dll
: "${REF:?Nastav REF na priecinok v4.8 z NuGet balika microsoft.netframework.referenceassemblies.net48}"
L="-nostdlib -noconfig -r:$REF/mscorlib.dll,$REF/System.dll,$REF/System.Core.dll,$REF/System.Windows.Forms.dll,$REF/System.Drawing.dll,$REF/System.Xml.dll,$REF/Accessibility.dll"
mkdir -p out
mcs -langversion:5 $L -target:winexe -platform:anycpu -win32icon:domceky.ico -out:out/Domceky.exe *.cs &&
mcs -langversion:5 $L -out:out/Testy.exe test/Testy.cs Native.cs Store.cs Farbenie.cs DomOkno.cs Kreslenie.cs Rozlozenie.cs NoveMeno.cs Panel.cs Geometria.cs Jazyk.cs
