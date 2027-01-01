# Domčeky

[Slovenčina](README.md) · [English](README.en.md) · [Čeština](README.cs.md) · [Deutsch](README.de.md)

Barevné domečky na ploše Windows, do kterých si odkládáš složky, soubory a odkazy.

![Ukázka](obrazky/ukazka.png)

## Stažení

**[Stáhnout Domceky.exe](https://github.com/gptmoje-oss/domceky/raw/main/stiahnut/Domceky.exe)** pro Windows 10 a 11. Nic se neinstaluje, soubor ulož, kam chceš, a spusť ho.

Aplikace není digitálně podepsaná, proto Windows při prvním spuštění může zobrazit upozornění. Pokud jí nechceš věřit, sestav si ji z tohoto kódu podle návodu níže.

## Co to umí

- **Nakreslit domeček** tažením myši po prázdné ploše a dát mu jméno, barvu a tvar (domeček, obdélník, ovál, šestiúhelník, trojúhelník, hvězda, srdce).
- **Nakreslit vlastní tvar** volnou rukou: v panelu klikni na tužku a jedním tahem obkresli obrys. Vyhladí se a uzavře sám. Ikony se skládají podle tvaru; co se nevejde, je na další straně (kolečko myši nebo tečky pod názvem).
- **Přebarvit složky** na barvu domečku. Barva je vidět i v Průzkumníku.
- **Označit důležité složky** pravým klikem jako prioritní, pracovní nebo finální. Zůstanou v odstínu domečku, ale dostanou silný obrys a značku.
- **Uspořádat si obsah:** ikony v domečku přetáhni, kam chceš, poloha se zapamatuje. Pravým klikem je přejmenuješ nebo odstraníš do Koše.
- **Ztlumit domečky:** v nabídce u hodin nebo na domečku zvol Plné, Poloprůhledné nebo Sklo.
- **Přesunout hodně věcí najednou:** označ ikony na ploše a z nabídky vyber existující nebo nový domeček.
- **Čtyři jazyky:** slovenština, angličtina, čeština a němčina. Aplikace převezme jazyk Windows, změníš ho v nabídce u hodin.
- **Vrátit všechno zpět:** při vytažení na plochu nebo zrušení domečku dostanou složky původní vzhled. Zrušení nic nesmaže.

![Tvary](obrazky/tvary.png)

![Druhy složek](obrazky/druhy.png)

![Průhlednost](obrazky/priehladnost.png)

![Hromadné přesunutí](obrazky/hromadne.png)

## Jak to funguje

Obsah domečku se opravdu přesune do `%USERPROFILE%\Domceky\<jméno domečku>`, takže se změní jeho cesta. Nevkládej složky, na které odkazuje jiný program. Složky Windows (Dokumenty, Obrázky, Program Files…) aplikace přesunout odmítne.

Domečky kreslí na plochu běžící aplikace. Při prvním domečku se zeptá, zda se má spouštět s Windows. Bez toho domečky po restartu neuvidíš, dokud ji nespustíš, ale jejich obsah zůstává na místě.

Barva složky je ikona zapsaná v jejím `desktop.ini`. Původní nastavení se odloží a při vrácení obnoví.

![](obrazky/jazyky.png)

## Další jazyk

Všechny texty jsou v `Jazyk.cs`. Nový jazyk přidáš jako další sloupec tabulky a doplníš jeho kód a jméno.

## Sestavení

Je potřeba Windows 10 nebo 11 s .NET Framework 4.8. Nic se neinstaluje: spusť `zostav.cmd` a vznikne `Domceky.exe`.

V Linuxu sestaví aplikaci `build.sh` (Mono `mcs`) proti referenčním knihovnám .NET Framework 4.8. Testy jsou v `test/Testy.cs`. Při běhu vytvářejí a mažou zkušební složky na ploše, proto je spouštěj jen ve zkušebním prostředí.

## Licence

[MIT](LICENSE)
