using System;
using System.Collections.Generic;
using System.Globalization;

namespace Domceky
{
    /// <summary>Texty appky. Klucom je slovensky text priamo v kode; dalsi jazyk pribudne ako dalsi stlpec, kod a meno.</summary>
    static class Jazyk
    {
        public static readonly string[] Kody = { "sk", "en", "cs", "de" }, Mena = { "Slovenčina", "English", "Čeština", "Deutsch" };
        static int stlpec = Predvoleny(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        static Dictionary<string, int> riadky;
        public static string Kod { get { return Kody[stlpec]; } }

        /// <summary>Jazyk Windows; co nepozname, dostane anglictinu.</summary>
        public static int Predvoleny(string windows) { int i = Array.IndexOf(Kody, windows); return i >= 0 ? i : 1; }
        public static void Nastav(string kod) { stlpec = Predvoleny(kod); }

        public static string T(string sk, params object[] hodnoty)
        {
            if (riadky == null) { var r = new Dictionary<string, int>(); for (int i = 0; i < Texty.GetLength(0); i++) r[Texty[i, 0]] = i; riadky = r; }
            int k; string t = riadky.TryGetValue(sk, out k) ? Texty[k, stlpec] : sk;
            return hodnoty.Length == 0 ? t : string.Format(CultureInfo.CurrentCulture, t, hodnoty);
        }

        // slovencina, anglictina, cestina, nemcina
        public static readonly string[,] Texty =
        {
            { "Domčeky bežia. Ich ikonu nájdeš vpravo dole pri hodinách, niekedy je schovaná pod šípkou ^.\n\nNový domček nakreslíš potiahnutím myši po prázdnej ploche.\n\nChceš hneď teraz nakresliť prvý?", "Domčeky is running. Its icon is at the bottom right next to the clock, sometimes hidden under the ^ arrow.\n\nTo draw a new house, drag the mouse across an empty part of the desktop.\n\nDo you want to draw the first one now?", "Domčeky běží. Jejich ikonu najdeš vpravo dole u hodin, někdy je schovaná pod šipkou ^.\n\nNový domeček nakreslíš tažením myši po prázdné ploše.\n\nChceš hned teď nakreslit první?", "Domčeky läuft. Das Symbol findest du unten rechts neben der Uhr, manchmal versteckt unter dem Pfeil ^.\n\nEin neues Häuschen zeichnest du, indem du die Maus über eine freie Stelle des Desktops ziehst.\n\nMöchtest du gleich das erste zeichnen?" },
            { "Majú sa Domčeky spúšťať spolu s Windows?\n\nAk nie, po reštarte domčeky na ploche neuvidíš, kým appku nespustíš. Ich obsah ostáva v priečinku {0}.\n\nZmeniť to môžeš v ponuke pri hodinách.", "Should Domčeky start together with Windows?\n\nIf not, you won't see your houses on the desktop after a restart until you start the app. Their contents stay in the folder {0}.\n\nYou can change this in the menu next to the clock.", "Mají se Domčeky spouštět spolu s Windows?\n\nPokud ne, po restartu domečky na ploše neuvidíš, dokud aplikaci nespustíš. Jejich obsah zůstává ve složce {0}.\n\nZměnit to můžeš v nabídce u hodin.", "Soll Domčeky zusammen mit Windows starten?\n\nWenn nicht, siehst du deine Häuschen nach einem Neustart erst wieder, wenn du die App startest. Ihr Inhalt bleibt im Ordner {0}.\n\nÄndern kannst du das im Menü neben der Uhr." },
            { "Nakresliť nový domček", "Draw a new house", "Nakreslit nový domeček", "Neues Häuschen zeichnen" },
            { "Nakresliť vlastný tvar", "Draw your own shape", "Nakreslit vlastní tvar", "Eigene Form zeichnen" },
            { "Kresliť ťahaním po ploche", "Draw by dragging on the desktop", "Kreslit tažením po ploše", "Durch Ziehen auf dem Desktop zeichnen" },
            { "Spúšťať s Windows", "Start with Windows", "Spouštět s Windows", "Mit Windows starten" },
            { "Otvoriť priečinok s domčekmi", "Open the folder with the houses", "Otevřít složku s domečky", "Ordner mit den Häuschen öffnen" },
            { "Jazyk", "Language", "Jazyk", "Sprache" },
            { "Ukončiť", "Exit", "Ukončit", "Beenden" },
            { "Priehľadnosť domčekov", "House transparency", "Průhlednost domečků", "Transparenz der Häuschen" },
            { "Plné", "Solid", "Plné", "Deckend" },
            { "Polopriesvitné", "Translucent", "Poloprůhledné", "Halbtransparent" },
            { "Sklo", "Glass", "Sklo", "Glas" },
            { "Nový domček", "New house", "Nový domeček", "Neues Häuschen" },
            { "Medzi označenými ikonami nie je nič, čo sa dá presunúť. Tento počítač, Kôš a samotné Domčeky ostávajú na ploche.", "None of the selected icons can be moved. This PC, the Recycle Bin and Domčeky itself stay on the desktop.", "Mezi označenými ikonami není nic, co se dá přesunout. Tento počítač, Koš a samotné Domčeky zůstávají na ploše.", "Keines der markierten Symbole lässt sich verschieben. Dieser PC, der Papierkorb und Domčeky selbst bleiben auf dem Desktop." },
            { "„{0}“ sa nedá presunúť: chýbajú práva alebo ho používa iný program.", "“{0}” can't be moved: you don't have permission, or another program is using it.", "„{0}“ nelze přesunout: chybí oprávnění nebo ho používá jiný program.", "„{0}“ lässt sich nicht verschieben: Es fehlen die Rechte oder ein anderes Programm verwendet es." },
            { "„{0}“ sa nedá presunúť: asi je v ňom niečo otvorené. Zavri to a skús znova.", "“{0}” can't be moved: something in it is probably open. Close it and try again.", "„{0}“ nelze přesunout: asi je v něm něco otevřené. Zavři to a zkus to znovu.", "„{0}“ lässt sich nicht verschieben: Wahrscheinlich ist etwas darin geöffnet. Schließe es und versuche es noch einmal." },
            { "…a ďalšie: {0}", "…and {0} more", "…a další: {0}", "…und {0} weitere" },
            { "Ostatné sú v domčeku, toto ostalo na mieste:", "The rest is in the house, this stayed where it was:", "Ostatní jsou v domečku, tohle zůstalo na místě:", "Der Rest ist im Häuschen, das hier blieb an seinem Platz:" },
            { "Vytvoriť", "Create", "Vytvořit", "Erstellen" },
            { "Upraviť domček", "Edit house", "Upravit domeček", "Häuschen bearbeiten" },
            { "Uložiť", "Save", "Uložit", "Speichern" },
            { "Zrušiť", "Cancel", "Zrušit", "Abbrechen" },
            { "To bolo príliš malé. Obtiahni väčší tvar jedným ťahom.", "That was too small. Draw a bigger shape in one stroke.", "To bylo příliš malé. Nakresli větší tvar jedním tahem.", "Das war zu klein. Zeichne eine größere Form in einem Zug." },
            { "Nakresli obrys jedným ťahom, uzavrie sa sám. Esc zruší.", "Draw the outline in one stroke, it closes itself. Esc cancels.", "Nakresli obrys jedním tahem, uzavře se sám. Esc zruší.", "Zeichne den Umriss in einem Zug, er schließt sich selbst. Esc bricht ab." },
            { "Zrušiť domček „{0}“?", "Remove the house “{0}”?", "Zrušit domeček „{0}“?", "Häuschen „{0}“ auflösen?" },
            { "Nič sa nevymaže. Obsah ({0}) sa vráti tam, kde bol, a priečinky dostanú pôvodný vzhľad.", "Nothing will be deleted. The contents ({0}) go back to where they were and the folders get their original look.", "Nic se nesmaže. Obsah ({0}) se vrátí tam, kde byl, a složky dostanou původní vzhled.", "Es wird nichts gelöscht. Der Inhalt ({0}) kommt dorthin zurück, wo er war, und die Ordner erhalten ihr ursprüngliches Aussehen." },
            { "Nepodarilo sa to: {0}", "That didn't work: {0}", "Nepodařilo se to: {0}", "Das hat nicht geklappt: {0}" },
            { "Domčeky už bežia. Ich ikonu nájdeš vpravo dole pri hodinách.", "Domčeky is already running. Its icon is at the bottom right next to the clock.", "Domčeky už běží. Jejich ikonu najdeš vpravo dole u hodin.", "Domčeky läuft bereits. Das Symbol findest du unten rechts neben der Uhr." },
            { "Niečo sa pokazilo: {0}", "Something went wrong: {0}", "Něco se pokazilo: {0}", "Etwas ist schiefgegangen: {0}" },
            { "Domčeky sa nepodarilo spustiť:", "Domčeky couldn't start:", "Domčeky se nepodařilo spustit:", "Domčeky konnte nicht gestartet werden:" },
            { "Pretiahni sem priečinky", "Drag folders here", "Přetáhni sem složky", "Ordner hierher ziehen" },
            { "Otvoriť", "Open", "Otevřít", "Öffnen" },
            { "Označiť ako", "Mark as", "Označit jako", "Markieren als" },
            { "Premenovať…", "Rename…", "Přejmenovat…", "Umbenennen…" },
            { "Ukázať v Prieskumníkovi", "Show in File Explorer", "Ukázat v Průzkumníku", "Im Explorer anzeigen" },
            { "Vrátiť tam, kde bol", "Put back where it was", "Vrátit tam, kde byl", "Zurück an den alten Platz" },
            { "Vrátiť označené ({0}) tam, kde boli", "Put selected ({0}) back where they were", "Vrátit označené ({0}) tam, kde byly", "Markierte ({0}) zurück an den alten Platz" },
            { "Odstrániť do Koša", "Move to Recycle Bin", "Odstranit do Koše", "In den Papierkorb verschieben" },
            { "Odstrániť označené ({0}) do Koša", "Move selected ({0}) to Recycle Bin", "Odstranit označené ({0}) do Koše", "Markierte ({0}) in den Papierkorb verschieben" },
            { "Upraviť názov, farbu a tvar…", "Edit name, color and shape…", "Upravit název, barvu a tvar…", "Name, Farbe und Form ändern…" },
            { "Zoradiť podľa názvu", "Sort by name", "Seřadit podle názvu", "Nach Name sortieren" },
            { "Otvoriť v Prieskumníkovi", "Open in File Explorer", "Otevřít v Průzkumníku", "Im Explorer öffnen" },
            { "Zrušiť domček…", "Remove house…", "Zrušit domeček…", "Häuschen auflösen…" },
            { "Presun sa nedokončil: {0}", "The move wasn't finished: {0}", "Přesun se nedokončil: {0}", "Das Verschieben wurde nicht abgeschlossen: {0}" },
            { "Celý disk sa do domčeka uložiť nedá.", "A whole drive can't go into a house.", "Celý disk se do domečku uložit nedá.", "Ein ganzes Laufwerk passt nicht in ein Häuschen." },
            { "Domček sa nedá vložiť do domčeka.", "A house can't go into another house.", "Domeček nelze vložit do domečku.", "Ein Häuschen kann nicht in ein Häuschen gelegt werden." },
            { "„{0}“ je systémový priečinok Windows, preto ho nepresúvam. Vlož radšej priečinky, ktoré sú v ňom.", "“{0}” is a Windows system folder, so it won't be moved. Add the folders inside it instead.", "„{0}“ je systémová složka Windows, proto ji nepřesouvám. Vlož raději složky, které jsou v ní.", "„{0}“ ist ein Windows-Systemordner und wird deshalb nicht verschoben. Lege lieber die Ordner darin ab." },
            { "„{0}“ patrí programom alebo Windows, preto ho nepresúvam.", "“{0}” belongs to programs or Windows, so it won't be moved.", "„{0}“ patří programům nebo Windows, proto ho nepřesouvám.", "„{0}“ gehört zu Programmen oder Windows und wird deshalb nicht verschoben." },
            { "„{0}“ je systémový priečinok Windows, preto ho nepresúvam.", "“{0}” is a Windows system folder, so it won't be moved.", "„{0}“ je systémová složka Windows, proto ji nepřesouvám.", "„{0}“ ist ein Windows-Systemordner und wird deshalb nicht verschoben." },
            { "„{0}“ sa nenašiel.", "“{0}” wasn't found.", "„{0}“ se nenašel.", "„{0}“ wurde nicht gefunden." },
            { "Názov „{0}“ Windows nedovolí. Nemôže obsahovať znaky \\ / : * ? \" < > | ani byť prázdny.", "Windows doesn't allow the name “{0}”. It can't contain the characters \\ / : * ? \" < > | or be empty.", "Název „{0}“ Windows nedovolí. Nesmí obsahovat znaky \\ / : * ? \" < > | ani být prázdný.", "Windows erlaubt den Namen „{0}“ nicht. Er darf die Zeichen \\ / : * ? \" < > | nicht enthalten und nicht leer sein." },
            { "„{0}“ už v domčeku je.", "“{0}” is already in the house.", "„{0}“ už v domečku je.", "„{0}“ ist schon im Häuschen." },
            { "Niečo z toho sa do Koša presunúť nedalo, asi je to otvorené v inom programe.", "Some of it couldn't be moved to the Recycle Bin, it's probably open in another program.", "Něco z toho se do Koše přesunout nedalo, asi je to otevřené v jiném programu.", "Einiges konnte nicht in den Papierkorb verschoben werden, wahrscheinlich ist es in einem anderen Programm geöffnet." },
            { "Bežný", "Regular", "Běžná", "Normal" },
            { "Prioritný", "Priority", "Prioritní", "Wichtig" },
            { "Pracovný", "In progress", "Pracovní", "In Arbeit" },
            { "Finálny", "Final", "Finální", "Fertig" },
            { "Farba sa nedala zapísať do {0}", "The color couldn't be saved to {0}", "Barvu se nepodařilo zapsat do {0}", "Die Farbe konnte nicht in {0} gespeichert werden" },
            { "Domček", "House", "Domeček", "Häuschen" },
            { "Obdĺžnik", "Rectangle", "Obdélník", "Rechteck" },
            { "Ovál", "Oval", "Ovál", "Oval" },
            { "Šesťuholník", "Hexagon", "Šestiúhelník", "Sechseck" },
            { "Trojuholník", "Triangle", "Trojúhelník", "Dreieck" },
            { "Hviezda", "Star", "Hvězda", "Stern" },
            { "Srdce", "Heart", "Srdce", "Herz" },
            { "Názov", "Name", "Název", "Name" },
            { "Farba", "Color", "Barva", "Farbe" },
            { "Iná…", "Other…", "Jiná…", "Andere…" },
            { "Tvar", "Shape", "Tvar", "Form" },
            { "Vlastný tvar", "Own shape", "Vlastní tvar", "Eigene Form" },
            { "Sledovanie myši sa nedalo zapnúť.", "Mouse tracking couldn't be turned on.", "Sledování myši se nepodařilo zapnout.", "Die Mausverfolgung konnte nicht aktiviert werden." },
            { "Označené: {0}", "Selected: {0}", "Označeno: {0}", "Markiert: {0}" },
            { "Zavrieť do nového domčeka", "Put into a new house", "Zavřít do nového domečku", "In ein neues Häuschen legen" },
            { "Presunúť do domčeka", "Move to a house", "Přesunout do domečku", "In ein Häuschen verschieben" },
            { "Premenovať", "Rename", "Přejmenovat", "Umbenennen" },
        };
    }
}
