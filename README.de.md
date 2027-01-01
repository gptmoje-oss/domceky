# Domčeky

[Slovenčina](README.md) · [English](README.en.md) · [Čeština](README.cs.md) · [Deutsch](README.de.md)

Bunte Häuschen auf dem Windows-Desktop, in denen du Ordner, Dateien und Verknüpfungen ablegst. „Domčeky“ ist slowakisch für „Häuschen“.

![Vorschau](obrazky/ukazka.png)

## Download

**[Domceky.exe herunterladen](https://github.com/gptmoje-oss/domceky/raw/main/stiahnut/Domceky.exe)** für Windows 10 und 11. Es wird nichts installiert: Speichere die Datei, wo du willst, und starte sie.

Die App ist nicht digital signiert, deshalb kann Windows beim ersten Start eine Warnung anzeigen. Wenn du ihr nicht vertrauen möchtest, baue sie wie unten beschrieben aus diesem Code.

## Was es kann

- **Häuschen zeichnen,** indem du die Maus über eine freie Stelle des Desktops ziehst, und ihm Namen, Farbe und Form geben (Häuschen, Rechteck, Oval, Sechseck, Dreieck, Stern, Herz).
- **Eine eigene Form zeichnen:** Klicke im Fenster auf den Stift und zeichne den Umriss in einem Zug. Er wird geglättet und von selbst geschlossen. Die Symbole richten sich nach der Form; was nicht hineinpasst, steht auf der nächsten Seite (Mausrad oder die Punkte unter dem Namen).
- **Ordner umfärben** in die Farbe des Häuschens. Die Farbe ist auch im Explorer zu sehen.
- **Wichtige Ordner markieren:** per Rechtsklick als wichtig, in Arbeit oder fertig. Sie behalten den Farbton des Häuschens, bekommen aber einen kräftigen Umriss und ein Zeichen.
- **Inhalt anordnen:** Ziehe die Symbole im Häuschen, wohin du willst, die Position bleibt gespeichert. Per Rechtsklick benennst du sie um oder verschiebst sie in den Papierkorb.
- **Häuschen dezenter machen:** Wähle im Menü neben der Uhr oder auf einem Häuschen Deckend, Halbtransparent oder Glas.
- **Vieles auf einmal verschieben:** Markiere Symbole auf dem Desktop und wähle im Menü ein vorhandenes oder neues Häuschen.
- **Vier Sprachen:** Slowakisch, Englisch, Tschechisch und Deutsch. Die App übernimmt die Sprache von Windows, ändern kannst du sie im Menü neben der Uhr.
- **Alles zurückholen:** Beim Herausziehen auf den Desktop oder Auflösen des Häuschens bekommen die Ordner ihr ursprüngliches Aussehen. Das Auflösen löscht nichts.

![Formen](obrazky/tvary.png)

![Ordnerarten](obrazky/druhy.png)

![Transparenz](obrazky/priehladnost.png)

![Mehreres verschieben](obrazky/hromadne.png)

## So funktioniert es

Der Inhalt eines Häuschens wird wirklich nach `%USERPROFILE%\Domceky\<Name des Häuschens>` verschoben, sein Pfad ändert sich also. Lege keine Ordner ab, auf die ein anderes Programm verweist. Windows-Ordner (Dokumente, Bilder, Program Files…) verschiebt die App nicht.

Die Häuschen zeichnet die laufende App. Beim ersten Häuschen fragt sie, ob sie mit Windows starten soll. Sonst siehst du die Häuschen nach einem Neustart erst wieder, wenn du die App startest. Ihr Inhalt bleibt aber an Ort und Stelle.

Die Ordnerfarbe ist ein Symbol, das in der `desktop.ini` des Ordners steht. Die ursprüngliche Einstellung wird aufbewahrt und später wiederhergestellt.

![](obrazky/jazyky.png)

## Weitere Sprache

Alle Texte stehen in `Jazyk.cs`. Füge der Tabelle eine Spalte hinzu und ergänze Kürzel und Namen der Sprache.

## Bauen

Du brauchst Windows 10 oder 11 mit .NET Framework 4.8. Es wird nichts installiert: Starte `zostav.cmd`, dann entsteht `Domceky.exe`.

Unter Linux baut `build.sh` die App (Mono `mcs`) gegen die Referenzbibliotheken von .NET Framework 4.8. Die Tests liegen in `test/Testy.cs`. Sie legen Probeordner auf dem Desktop an und löschen sie wieder, führe sie deshalb nur in einer Testumgebung aus.

## Lizenz

[MIT](LICENSE)
