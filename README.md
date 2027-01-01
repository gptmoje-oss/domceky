# Domčeky

[Slovenčina](README.md) · [English](README.en.md) · [Čeština](README.cs.md) · [Deutsch](README.de.md)

Farebné domčeky na ploche Windows, do ktorých si odkladáš priečinky, súbory a odkazy.

![Ukážka](obrazky/ukazka.png)

## Stiahnutie

**[Stiahnuť Domceky.exe](https://github.com/gptmoje-oss/domceky/raw/main/stiahnut/Domceky.exe)** pre Windows 10 a 11. Nič sa neinštaluje, súbor ulož, kam chceš, a spusti ho.

Appka nie je digitálne podpísaná, preto Windows pri prvom spustení môže zobraziť upozornenie. Ak jej nechceš veriť, zostav si ju z tohto kódu podľa návodu nižšie.

## Čo to vie

- **Nakresliť domček** potiahnutím myši po prázdnej ploche a dať mu meno, farbu a tvar (domček, obdĺžnik, ovál, šesťuholník, trojuholník, hviezda, srdce).
- **Nakresliť vlastný tvar** voľnou rukou: v paneli klikni na ceruzku a jedným ťahom obkresli obrys. Vyhladí sa a uzavrie sám. Ikony sa ukladajú podľa tvaru, aby nič nevytŕčalo; čo sa nezmestí, je na ďalšej strane (koliesko myši alebo bodky pod názvom).
- **Prefarbiť priečinky** na farbu domčeka. Farbu vidno aj v Prieskumníkovi.
- **Označiť dôležité priečinky** pravým klikom ako prioritné, pracovné alebo finálne. Ostanú v odtieni domčeka, ale dostanú silný obrys a značku.
- **Usporiadať si obsah**: ikony v domčeku pretiahni, kam chceš, poloha sa zapamätá. Pravým klikom ich premenuješ alebo odstrániš do Koša.
- **Stlmiť domčeky**: v ponuke pri hodinách alebo na domčeku zvoľ Plné, Polopriesvitné alebo Sklo.
- **Presunúť veľa vecí naraz**: označ ikony na ploche a z ponuky vyber existujúci alebo nový domček.
- **Štyri jazyky**: slovenčina, angličtina, čeština a nemčina. Appka si vezme jazyk Windows, zmeníš ho v ponuke pri hodinách.
- **Vrátiť všetko späť**: pri vytiahnutí na plochu alebo zrušení domčeka dostanú priečinky pôvodný vzhľad. Zrušenie nič nevymaže.

![Tvary](obrazky/tvary.png)

![Druhy priečinkov](obrazky/druhy.png)

![Priehľadnosť](obrazky/priehladnost.png)

![Hromadné presunutie](obrazky/hromadne.png)

## Ako to funguje

Obsah domčeka sa naozaj presunie do `%USERPROFILE%\Domceky\<meno domčeka>`, takže sa zmení jeho cesta. Nevkladaj priečinky, na ktoré sa odkazuje iný program. Priečinky Windows (Dokumenty, Obrázky, Program Files…) appka presunúť odmietne.

Domčeky kreslí na plochu bežiaca appka. Pri prvom domčeku sa spýta, či sa má spúšťať s Windows. Bez toho domčeky po reštarte neuvidíš, kým ju nespustíš, ale ich obsah ostáva na mieste.

Farba priečinka je ikona zapísaná v jeho `desktop.ini`. Pôvodné nastavenie sa odloží a pri vrátení obnoví.

![](obrazky/jazyky.png)

## Ďalší jazyk

Všetky texty sú v `Jazyk.cs`. Nový jazyk pridáš ako ďalší stĺpec v tabuľke a doplníš jeho kód a meno.

## Zostavenie

Treba Windows 10 alebo 11 s .NET Framework 4.8. Nič sa neinštaluje: spusti `zostav.cmd` a vznikne `Domceky.exe`.

V Linuxe zostaví appku `build.sh` (Mono `mcs`) proti referenčným knižniciam .NET Framework 4.8. Testy ukladania a farbenia sú v `test/Testy.cs`. Pri behu vytvárajú a mažú skúšobné priečinky na ploche, preto ich spúšťaj len v skúšobnom prostredí.

## Licencia

[MIT](LICENSE)
