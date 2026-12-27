using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>4.0: "Was ist neu" – nach einem Update einmal zeigen (abschaltbar), sonst ueber die Einstellungen.</summary>
    internal sealed class WhatsNewWindow : Form
    {
        /// <summary>5.16 (darunter 5.15, 5.14): Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections5160 =
        {
            new[] { "Fertige Pulte",
                "Fertige Pulte zum Anklicken", "OPTIONEN → Aussehen → „Fertige Pulte“ oder Rechtsklick auf OPTIONEN: acht Pulte als kleine Bilder, vom schwarzen Studiopult über Rundfunk Silber bis zum bunten Digitalpult. Ein Klick stellt Metall, Kappen und Displays um, „Wie vorher“ führt zurück." },
            new[] { "Behoben",
                "Start mit Windows", "Startet Mischpult versteckt mit Windows oder als Mini-Pult, laufen Start-Szene, Hintergrund-Rauschen, zweiter Ausgang, Gamepad, Mausrad am Symbol, heiße Ecke, Widget, Mini-Player und Schublade jetzt sofort – bisher erst, wenn das große Fenster aufging.",
                "Ansichten vollständig", "Gespeicherte Ansichten merken sich jetzt alles, was man am Pult sieht: Studio-Oberfläche und ihren Aufbau, ALLE / EINGÄNGE / AUSGÄNGE, Reihenfolge der Ausgänge, ausgeblendete Züge, ZG01-Anzeigen, Leuchten und Optik. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern.",
                "Mausrad am Symbol neben der Uhr", "Seit „Schneller starten“ (5.10) reagierte es nach einem normalen Start nicht mehr. Behoben." },
        };

        internal static int Count5160
        {
            get { int n = 0; foreach (var s in Sections5160) n += (s.Length - 1) / 2; return n; }
        }

        internal static readonly string[][] Sections5150 =
        {
            new[] { "Dein Profipult selbst zusammenstellen",
                "Metall und Kappen", "OPTIONEN → Aussehen, direkt unter „Profi-Look“: Metall wie Farbschema, Schwarz, Anthrazit, Silber, Blau oder Champagner. Faderkappen in Silber, Schwarz, Weiß oder in der Kanalfarbe. Die rote Kappe der Ausgänge lässt sich abschalten.",
                "Farbige Displays", "Das Namensdisplay jedes Zugs leuchtet ganz in der Kanalfarbe, wie an großen Digitalpulten – so findest du einen Kanal schneller. Standard aus.",
                "Blindplatten", "Die verschraubten Platten im freien Bereich lassen sich abschalten – dann bleibt die Fläche glatt.",
                "Schriftzug auf dem Pult", "Abschaltbar oder mit eigenem Text, zum Beispiel dem Namen deines Studios („Eigener Schriftzug“).",
                "Mini-Pult und Schnell-Fenster wie das Pult", "Beide bekommen Metall, Displays, Fader-Kappen und LED-Pegel wie das große Pult. Im Mini-Pult zeigt das Display unter der Maus den Wert." },
            new[] { "Behoben",
                "ZG01 beim versteckten Start", "Startete Mischpult versteckt oder als Mini-Pult, wurde das ZG01 erst beim Öffnen des großen Fensters verbunden. Jetzt sofort.",
                "Ansichten mit Profi-Look", "Gespeicherte Ansichten merken sich jetzt auch den Profi-Look mit Metall, Kappen und Displays. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern." },
        };

        internal static int Count5150
        {
            get { int n = 0; foreach (var s in Sections5150) n += (s.Length - 1) / 2; return n; }
        }

        internal static readonly string[][] Sections5140 =
        {
            new[] { "5.14.2: Profi-Look läuft flüssig",
                "Zeichnen ohne Pultlampe", "Behoben: War die Pultlampe aus – im Profi-Look immer –, wurde das ganze Pult viermal pro Sekunde neu gezeichnet und die Pegel stockten. Jetzt wird nur noch gezeichnet, was sich ändert; der Profi-Look braucht damit weniger Rechenzeit als die anderen Designs." },
            new[] { "5.14.1: Pegel nie mehr hinter dem Ton",
                "Pegel im Gleichschritt", "Behoben: Im Gleichschritt warteten alle Pegel auf den langsamsten – mit ZG01 liefen Kanäle, Ausgänge und Spektrum dadurch bis zu 250 ms hinter dem Ton. Jetzt geben die Ausgänge den Takt vor und warten nie; nur Kanäle, die zu früh kommen, warten kurz. Die ZG01-Züge fallen auch sofort mit ab, wenn der Ton aufhört.",
                "Alle Pegel sofort", "Neuer Schalter gegen jede Verzögerung und jeden Nachlauf – auch gegen langsamen Rücklauf und Mittelwert. Deine Einstellungen bleiben gemerkt. Auch im Schnellmenü (Rechtsklick auf OPTIONEN). Standard aus." },
            new[] { "Profi-Look: jetzt wie ein echtes Pult",
                "Profi-Look", "Sieht jetzt aus wie echte Hardware: pulverbeschichtetes Metall mit feinen Rillen zwischen den Zügen, oben in jedem Zug ein eingelassenes Display mit Namen und Apps, Tasten mit Leuchtbalken (MUTE und SOLO leuchten ganz), Drehregler mit Lichtkranz, hohe silberne Fader-Kappen – am MASTER rot –, eine durchgehende Pegelbrücke hinter schwarzem Glas und verschraubte Blindplatten, wo kein Zug steckt. Legt sich über jedes Design; das Farbschema macht das Metall dunkel, blau oder graphitgrau, helle Designs werden ein hellgraues Pult. Standard aus.",
                "Art: Pult oder Flach", "Direkt unter dem Schalter „Profi-Look“ (OPTIONEN → Aussehen): „Pult“ ist die neue Hardware-Optik, „Flach“ die ruhige Optik aus 5.13." },
        };

        internal static int Count5140
        {
            get { int n = 0; foreach (var s in Sections5140) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.13: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections5130 =
        {
            new[] { "Profi-Look",
                "Profi-Look, Art „Flach“", "Ruhig und klar: flache, neutrale Flächen, klare Schrift, schmale Faderkappen, die keine Zahlen mehr verdecken. Die Kanalfarbe steht nur noch als Kante, Nummer und Strich auf dem Fader. Hell leuchtet nur, was wichtig ist – MUTE, SOLO, PEAK. Ohne Pultlampe, bunten Rand, Leuchtspuren und Saison-Deko. Legt sich über jedes Design: Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell. Aus = alles genau wie vorher. Auch im Schnellmenü (Rechtsklick auf OPTIONEN). Standard aus." },
        };

        internal static int Count5130
        {
            get { int n = 0; foreach (var s in Sections5130) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.12: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections5120 =
        {
            new[] { "Bass-Boost",
                "Bass-Boost (Taste BASS)", "Neben GEHÖRSCHUTZ am MASTER eine Taste BASS: ein Klick, und Musik, Filme und Spiele bekommen mehr Bass (Tiefen bis 120 Hz). Rechtsklick auf BASS: Stärke – leicht +4, mittel +6, stark +9 oder extra +12 dB – und für welche Kanäle. Sprach-Kanäle (die das Ducking auslösen, z. B. CHAT) sind zuerst ausgenommen, damit Stimmen nicht dröhnen. Damit laute Stellen nicht verzerren, wird der Kanal dabei um die Hälfte der Anhebung leiser (abschaltbar). Auch als Tastenkürzel, als eigene Taste in der Kopfleiste, im Schnellmenü und im Infobereich. Braucht wie der EQ Windows 10 Version 2004 oder neuer. Standard aus." },
        };

        internal static int Count5120
        {
            get { int n = 0; foreach (var s in Sections5120) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.11: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections5110 =
        {
            new[] { "Stream-Check",
                "Stream-Check", "Vor dem Live-Gehen ein Klick: Ist das Mikro stumm? Geht das ZG01-Mikro in den Stream? Ist der Stream-Mix oder ein Kanal stumm, Ducking an, der Nacht-Modus an? Kommt vom Mikro nichts an oder übersteuert etwas (die letzten 10 Sekunden)? Jeder Punkt hat einen Knopf zum Beheben, das Fenster läuft live. Zu finden in der Studio-Leiste (mit Zahl, wenn etwas nicht passt), im Schnellmenü, unter „⋯“, im Infobereich und in der Befehlssuche. Standard aus.",
                "Automatisch prüfen", "Auf Wunsch prüft das Mischpult von selbst, wenn OBS (oder Streamlabs, Twitch Studio, XSplit) startet oder der Stream in OBS losgeht – das Fenster kommt nur, wenn etwas nicht passt, sonst kurz „alles bereit“." },
            new[] { "ZG01 im Ducking",
                "ZG01 im Ducking", "Spricht jemand, gehen auch GAME und/oder VOICE am ZG01 mit runter (Kopfhörer-Mix, über ZGDeck) – etwas, deutlich oder stark – und danach wieder auf den alten Wert. Drehst du währenddessen selbst am ZG01, bleibt es dabei. Stürzt das Pult beim Ducking ab, stellt der nächste Start die Regler zurück. Standard aus." },
            new[] { "Akku-Sparmodus",
                "Akku-Sparmodus", "Am Laptop auf Akku (oder nur bei Windows-Energiesparen): weniger Bilder pro Sekunde (30, 20 oder 45), keine Leucht-Effekte, dazu Stille-Sparen und Verdeckt-Pause. Am Netzteil ist wieder alles wie eingestellt. Ton, Ducking und Push-to-Talk laufen normal weiter. Standard aus." },
            new[] { "Nur Geändertes",
                "„Nur Geändertes“ in den OPTIONEN", "Links unten in den OPTIONEN: Jede Seite – und die Suche – zeigt nur, was anders ist als beim ersten Start, mit dem Standardwert dabei; links an den Seiten steht, wie viel dort geändert ist. Rechtsklick auf eine Einstellung: „Auf Standard zurück“, oben „Alles hier auf Standard“ (vorher wird gesichert). Ändert selbst nichts, darum gleich an." },
        };

        internal static int Count5110
        {
            get { int n = 0; foreach (var s in Sections5110) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.10: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections5100 =
        {
            new[] { "Gleichschritt überall",
                "Auch Spektrum, VU-Fenster und Stereo-Bild", "Was direkt vom Ton kommt und nicht über einen Zug läuft, war bisher schneller als die Pegel: das Spektrum (oben, hinter den Kanälen, auf WLED und als Wallpaper), das große VU-Fenster, das Stereo-Bild (Goniometer), das Oszilloskop und die RGB-Beleuchtung. Jetzt bekommen sie genau dieselbe Verzögerung wie die Ausgänge – „Pegel an den Ton anpassen“ plus „Pegel im Gleichschritt“. So zuckt alles im selben Moment. Standard an, aus = wie bis 5.9." },
            new[] { "Schneller starten",
                "Schneller starten", "Den größten Teil der Startzeit übersetzt .NET das Programm Stück für Stück. Mit Startprofil merkt sich Windows, welche Teile beim Start gebraucht werden, und übersetzt sie beim nächsten Start schon vorab auf den anderen Prozessorkernen – das wirkt ab dem zweiten Start (nach einem Update einmal neu). Das Symbol im Infobereich kommt erst, wenn das Pult zu sehen ist. Das Profil liegt nur auf diesem PC, nie in der Cloud. Standard an, aus = wie bis 5.9.",
                "Startzeit in der Bild-Statistik", "In der Bild-Statistik steht unter START, wie lange es bis zum ersten Bild gedauert hat und wofür: Einstellungen laden, Pult bauen, sichtbar, erstes Bild – und ob das Startprofil schon geholfen hat. So kannst du vorher und nachher vergleichen." },
        };

        internal static int Count5100
        {
            get { int n = 0; foreach (var s in Sections5100) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.9: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections59 =
        {
            new[] { "ZG01-Pegel ohne Nachlauf (5.9.2)",
                "ZG01-Pegel sofort", "Die ZG01-Pegel kommen über ZGDeck und liefen darum sichtbar hinter den anderen her. Denselben Ton gibt es am PC schon früher – am Windows-Gerät des ZG01 (Lautsprecher = GAME, Voice = VOICE, Mikrofon = MIC). Mischpult misst laufend, wie viel später und wie viel leiser der ZG01-Pegel ist, und lässt die ZG01-Züge dann sofort mit anspringen. Was nur am ZG01 ankommt, zeigt weiter der ZG01-Pegel. Nach Regler- oder Lautstärke-Änderung wird ein paar Sekunden neu gemessen. Standard an." },
            new[] { "ZG01 in Meterbridge und Studio-Leiste",
                "ZG01 in der Meterbridge", "Die ZG01-Spalten oben in der Meterbridge zeigen rechts neben dem Namen ein rotes MUTE, wenn der Kanal stumm ist, und ein Stream-Licht: rot = geht in den Stream, Ring mit Strich = im Stream stumm. Beim Zeigen auf die Spalte steht es auch als Text. Standard aus.",
                "ZG01 in der Studio-Leiste", "Neuer Baustein „ZG01“ in der Leiste rechts: je Kanal (MIC, VOICE, GAME, Kopfhörer) eine Zeile mit eigenem Pegel, M-Taste (stumm an/aus) und Stream-Licht (Klick: im Stream stumm an/aus). Klick auf den Namen springt zum Zug. Steht hinter den Szenen und lässt sich in der eigenen Leisten-Reihenfolge verschieben. Standard aus.",
                "Liste bleibt stehen", "Bewegen sich nur die ZG01-Pegel, zeichnet die Studio-Leiste nur diese Pegel neu – die Liste aller Züge bleibt, wie sie ist.",
                "Per Rechtsklick (5.9.1)", "Rechtsklick auf einen ZG01-Zug: „In der Studio-Leiste zeigen“ und „MUTE und Stream-Licht in der Meterbridge“ direkt an/aus – ist die Meterbridge aus, geht sie gleich mit an. Rechtsklick auf eine freie Stelle der Studio-Leiste: „ZG01 in der Leiste“." },
        };

        internal static int Count59
        {
            get { int n = 0; foreach (var s in Sections59) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.8: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections58 =
        {
            new[] { "ZG01-Pegel laufen flüssig (5.8.3)",
                "ZG01-Pegel weich", "Das ZG01 misst seltener, als Mischpult zeichnet, und die Messungen kommen unregelmäßig an – deshalb liefen die ZG01-Züge in Treppen. Jetzt merkt sich Mischpult jede Messung mit ihrer Zeit und zeigt in jedem Bild den passenden Zwischenwert. Dafür ein paar Millisekunden später. Am besten mit ZGDeck 0.19.2 (schickt jede Messung sofort mit Messzeit). Standard an." },
            new[] { "Pegel laufen zusammen (5.8.1 und 5.8.2)",
                "Pegel im Gleichschritt", "Ausgänge und Mikro misst Windows am Gerät, die Kanäle kommen aus einer Messung der Apps, die ZG01-Züge über ZGDeck. Mit EQ geht der Ton erst durch den Mischer – dann hängen die Ausgänge hinter den Kanälen her; ZG01 kommt meist etwas später. An: Mischpult misst laufend, wie weit sie auseinander liegen, und zeigt die früheren Pegel genau so viel später – dann laufen alle zusammen. 5.8.2: gleicht jetzt auch aus, wenn die Ausgänge hinterherhängen. Standard aus.",
                "Pegel lückenlos übernehmen", "Gilt jetzt auch für die ZG01-Züge: kommen zwischen zwei Bildern mehrere Pegel von ZGDeck, zählt die höchste Spitze – vorher nur der letzte Wert, Spitzen gingen verloren.",
                "ZG01-Pegel auch verzögern", "„Pegel an den Ton anpassen“ (für Funk- und Bluetooth-Kopfhörer) verzögert die ZG01-Züge nicht mehr zusätzlich – ihre Pegel kommen aus dem Gerät selbst und sind ohnehin etwas später. Mit dem Schalter wieder wie bis 5.8.",
                "Nur Geändertes neu zeichnen", "Schickt ZGDeck einen neuen Zustand, zeichnet Mischpult nur noch die ZG01-Züge neu, bei denen sich etwas geändert hat – bisher alle, bei jeder Nachricht. Das entlastet das Pult, gerade wenn ZGDeck oft Nachrichten schickt.",
                "Genaue Messwerte in der Bild-Statistik", "Neuer Teil PEGEL: woher die Pegel kommen, wie oft ZGDeck Pegel schickt und wie alt sie sind, und wie viel später Kanäle und ZG01 als die Ausgänge laufen." },
            new[] { "Sparsamer zeichnen",
                "Nur Geändertes neu zeichnen", "Fährt die Maus über Tasten, Felder oder den Fader, wird nur diese Stelle des Zugs neu gezeichnet statt der ganze Zug mit Schildern, Knöpfen, Skala und Schrift – rund dreimal schneller. Genauso der dB-Wert beim Fader-Ziehen. Sieht gleich aus.",
                "Studio-Leiste als fertiges Bild", "Die Leiste rechts im Studio-Design wird einmal gezeichnet und danach nur noch hingesetzt. Neu gezeichnet wird nur die Liste der Züge oder was sich wirklich ändert – etwa fünfmal schneller.",
                "Weniger Speicher-Müll", "Pinsel, Stifte, runde Formen, Farbverläufe, Schriften und Puffer werden wiederverwendet statt bei jedem Bild neu angelegt. Weniger Müll heißt: .NET muss seltener aufräumen – und das Aufräumen ist eine häufige Ursache für kurzes Ruckeln.",
                "Auch sonst sparsamer", "Die Meterbridge schickt pro Bild nur noch einen Neuzeichnen-Auftrag statt einen pro Spalte, ZG01-Züge zeichnen nur neu, wenn sich bei ihnen wirklich etwas ändert, und die Leiste rechts merkt schneller, ob sich etwas getan hat. Gehört zu den Schaltern oben." },
            new[] { "Leistungsanzeige",
                "Bild-Statistik einblenden", "Die Bild-Statistik oben links zeigt jetzt auch, wo die Zeit hingeht: wie lange Züge, Meterbridge, Kopfleiste und Studio-Leiste pro Sekunde zeichnen, wie oft ein Zug ganz oder nur teilweise neu gezeichnet wird, den langsamsten Zug, Speicher, Speicher-Müll pro Sekunde, wie oft aufgeräumt wird und wie lange der Start gedauert hat.",
                "Genaue Messwerte in der Bild-Statistik", "Die neuen Zeilen lassen sich einzeln abschalten. Gemessen wird nur, solange die Bild-Statistik zu sehen ist.",
                "Messwerte kopieren", "Der Kopier-Knopf neben dem × (oder Rechtsklick auf die Statistik) legt alle Werte als Text in die Zwischenablage – zum Einfügen in eine Nachricht, wenn etwas ruckelt. Auch unter OPTIONEN → Allgemein." },
            new[] { "Extras zum Sparen (zuerst aus)",
                "Bei Stille weniger Bilder", "Spielt nichts und wird 3 Sekunden lang weder Maus noch Tastatur benutzt, zeichnet das Pult nur 20 Bilder pro Sekunde. Sobald Ton kommt oder du die Maus bewegst, sofort wieder voll.",
                "Verdecktes Pult nicht zeichnen", "Liegt ein anderes Fenster ganz über dem Pult (nicht nur ein Vollbild-Spiel), stehen Pegel und Anzeigen still, bis wieder etwas vom Pult zu sehen ist. Ton und Automatik laufen weiter.",
                "Speicher freigeben, wenn versteckt", "Ist das Pult eine Minute lang versteckt oder minimiert, gibt es seine Zwischenbilder und den nicht gebrauchten Speicher an Windows zurück. Zum Ausprobieren gibt es „Speicher jetzt freigeben“ unter OPTIONEN → Allgemein." },
        };

        internal static int Count58
        {
            get { int n = 0; foreach (var s in Sections58) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.7: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections57 =
        {
            new[] { "Mehr Yamaha ZG01 im Pult",
                "ZG01: Effekte & Szenen", "Ein neuer Zug „ZG01 FX“ gleich hinter dem Mikro: Effekt aus ZGDeck wählen (Stimme, Spaß & Gaming, Funk & Technik, Raum) und mit einem Klick an und aus, die Szenen aus ZGDeck laden (4 Tasten, „SZENE A ▸“ wechselt zwischen A bis D = Szene 1 bis 16), Stimm-Verwandler (VC), Radio/Tremolo (FX) und Hall einzeln schalten. Der Fader regelt den Hall-Anteil, der Pegel zeigt das Mikro nach den Effekten. Braucht ZGDeck ab 0.19.1. OPTIONEN → Fenster & Verbindungen.",
                "Im Stream stumm", "Rechtsklick auf ZG01 MIC, VOICE oder GAME → „… im Stream stumm“: nimmt die Quelle nur aus dem Stream-Mix des ZG01, im Kopfhörer bleibt sie. Der Zug zeigt dann rot „NICHT IM STREAM“." },
        };

        internal static int Count57
        {
            get { int n = 0; foreach (var s in Sections57) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.6: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections56 =
        {
            new[] { "Jeden Zug selbst gestalten",
                "Zug bearbeiten", "Name, Farbe, Icon und Beschreibung für jeden Zug in einem Fenster – für Kanäle, Gruppen, Mikro, Ausgänge, MASTER, Stream und die ZG01-Züge. Die Vorschau oben zeigt sofort, wie es aussieht. Öffnen: in der Liste rechts auf den Stift ✎ oder doppelt auf den Zug, im Fenster „Alle Züge“ oder per Rechtsklick auf einen Zug → „Bearbeiten …“.",
                "Icons", "19 fertige Symbole zum Anklicken – Controller, Note, Chat, Kopfhörer, Lautsprecher, Mikrofon, Bildschirm, Glocke, Mond, Blitz, Funk, Kamera, Aufnahme, Stumm und mehr. Das Icon steht rechts im Namensschild, in der Liste und oben in der Meterbridge." },
            new[] { "Die Liste",
                "Alle Züge", "Die Liste aller Züge gibt es jetzt auch als großes Fenster: Farbe, Icon, Name und Beschreibung auf einen Blick, ziehen zum Verschieben, Auge zum Aus- und Einblenden, ✎ zum Bearbeiten. Öffnen über ⤢ oben rechts in der Liste, OPTIONEN → „Alle Züge …“ oder OPTIONEN → Kanäle & Ausgänge.",
                "Auf- und zuklappen", "EINGÄNGE und AUSGÄNGE lassen sich in der Liste (und im Fenster) auf- und zuklappen – zugeklappt steht nur noch die Anzahl da." },
            new[] { "Flüssiger",
                "Fader flüssig ziehen", "Beim Ziehen fährt jetzt nur die Fader-Kappe mit, statt bei jeder Mausbewegung den ganzen Zug neu zu zeichnen; der Wert darunter läuft zehnmal pro Sekunde mit. Die Lautstärke geht höchstens alle 15 ms an Windows, bei Gruppen werden die Kanäle seltener neu gezeichnet, und über Pegel und Skala zeichnet die Maus nichts mehr neu." },
        };

        internal static int Count56
        {
            get { int n = 0; foreach (var s in Sections56) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.5: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections55 =
        {
            new[] { "Dein Pult, deine Reihenfolge",
                "Ausgänge per Maus verschieben", "Die Ausgänge lassen sich jetzt genauso verschieben wie die Kanäle: Namensschild packen und nach links oder rechts ziehen – Geräte, MASTER, Stream, Mikro und die ZG01-Züge, alle untereinander. Oder Rechtsklick → „Nach links schieben“ / „Nach rechts schieben“. Die Reihenfolge bleibt gespeichert, auch wenn ein Gerät mal fehlt." },
            new[] { "Studio-Leiste",
                "ANSICHT: ALLE / EINGÄNGE / AUSGÄNGE", "Drei Tasten in der Studio-Leiste: alles, nur die Eingänge (Kanäle, Gruppen, Mikro) oder nur die Ausgänge – dann bekommen sie das ganze Pult. Nochmal drücken = wieder alle.",
                "Liste aller Züge", "Alle Eingänge und Ausgänge untereinander, mit ihrer Farbe. Klick holt den Zug ins Bild und lässt ihn kurz aufleuchten, das Auge blendet ihn aus und wieder ein, Ziehen verschiebt ihn – Kanäle unter Kanälen, Ausgänge unter Ausgängen. Rechtsklick: Beschreibung, nach oben/unten. Ist die Leiste zu niedrig, wird die Liste kürzer oder zur Taste „ZÜGE ▾“." },
            new[] { "Für jeden Zug",
                "Beschreibung unter jedem Zug", "Eine Zeile ganz unten in jedem Zug – wie Klebeband am Pult: „Fader = Chat im Kopfhörer“, „Hier: Spiel, Musik“ … Für Kanäle, Gruppen, Mikro, Ausgänge, Stream und ZG01. Klick aufs Feld oder Rechtsklick → „Beschreibung …“; „Vorschläge eintragen“ füllt alle auf einmal (OPTIONEN → Kanäle & Ausgänge). Die Zeile erscheint erst, wenn ein Zug eine Beschreibung hat.",
                "ZG01-Züge wie die anderen", "Die ZG01-Züge sind aufgebaut wie die übrigen Ausgänge: oben das Gerät (ZG01 über ZGDeck), darunter der Zustand als Taste (ON AIR / STUMM, VOICE AN, KOPFHÖRER), was der Fader macht, VU-Meter, DIM (auf ein Drittel, nochmal = zurück), MITHÖREN beim Mikro, KOPFH. und LAUTSPR. als eigene Tasten, SIG/PEAK – und die Beschreibung." },
        };

        internal static int Count55
        {
            get { int n = 0; foreach (var s in Sections55) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.3: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections53 =
        {
            new[] { "Für Einsteiger",
                "Fertige Szenen-Vorlagen", "Sieben Szenen mit Namen und Erklärung: „Zocken“, „Streamen“, „Musik hören“, „Film-Abend“, „Meeting & Telefon“, „Nachts leise“ und „Konzentriert arbeiten“. Mischpult erkennt deine Kanäle und zeigt vorher, was passiert – z. B. „SPIEL 0 · CHAT −3 · MUSIK −18“. Ein Klick legt die Szene an, der nächste lädt sie. Unter SZENEN → „Fertige Szenen-Vorlagen …“ und OPTIONEN → Automatik.",
                "Einrichtungs-Assistent fragt „Wofür?“", "Neu im Assistenten: „Wofür nutzt du den PC?“ (Zocken, Streamen, Musik & Filme, Arbeiten & Meetings …) – danach sind Ducking und passende Szenen gleich eingestellt. Und: „Wie willst du bedienen?“ – klassisch, Studio-Look oder Studio-Look für Touch." },
            new[] { "Studio-Leiste selbst bauen",
                "Studio-Leiste anpassen", "Was in der Studio-Leiste steht und in welcher Reihenfolge, bestimmst du selbst – mit ▲ ▼ ✕, die Änderung siehst du sofort. Dazu eigene Tasten: Szene laden, Sound abspielen, Kanal stumm, Regel ausführen, Ducking-Vorlage laden. Und die Leiste links oder rechts. Rechtsklick auf eine freie Stelle der Leiste oder OPTIONEN → Studio-Oberfläche." },
            new[] { "Überall dabei",
                "Ducking-Vorlagen auf Handy & Stream Deck", "Die Ducking-Vorlagen (fertige und eigene) gibt es jetzt auf der Handy-Fernbedienung, als Stream-Deck-Taste „Ducking-Vorlage“ (leuchtet, solange sie eingestellt ist) und in Home Assistant als Auswahl." },
            new[] { "5.4.1 – Mischpult-Kanäle in ZGDeck",
                "Kanäle in ZGDeck", "ZGDeck (ab 0.18) zeigt alle Kanäle des Mischpults in seinem Pult – Fader, MUTE, SOLO, Farben und Pegel, in beide Richtungen live. So brauchst du nur ein Fenster offen; das Mischpult läuft im Hintergrund (Infobereich) weiter und macht den Ton. Dafür die „Offene Schnittstelle“ einschalten (OPTIONEN → Fenster & Verbindungen) und den Schlüssel in ZGDeck eintragen." },
            new[] { "5.4 – Yamaha ZG01 im Pult",
                "ZG01 (ZGDeck)", "Hast du ein Yamaha ZG01 und ZGDeck (das Steuer-Programm dafür), steht rechts bei den Ausgängen ein eigener ZG01-Bereich: das Mikro mit großem ON AIR bzw. STUMM (zählt auch, wenn der Mic-Regler am ZG01 ganz unten ist), Selbst-Hören, Voice und Game im Kopfhörer und die Kopfhörer- bzw. Lautsprecher-Lautstärke – mit Pegeln, in beide Richtungen live. Umgekehrt kann ZGDeck das Pult steuern, z. B. Mic an → Ducking an. OPTIONEN → Fenster & Verbindungen. Zuerst aus." },
            new[] { "5.3.1 – Studio-Leiste passend zum Design",
                "Studio-Leiste in Design-Farben", "Die Studio-Leiste ist nicht mehr fest blau, sondern passt sich deinem Design an: Hintergrund wie die Kanalzüge, Tasten wie die Knöpfe im Pult, leuchtende Tasten in deiner Akzentfarbe, die Anzeige wie die Displays. Wer das Blau mag, schaltet es hier aus." },
            new[] { "Das krasse Extra",
                "Replay", "Wie das Video-Replay beim Zocken – nur für Ton: Mischpult hält im Hintergrund immer die letzten 30 Sekunden (15 s bis 2 min) fest, was du hörst, auf Wunsch mit deinem Mikrofon. War gerade etwas lustig? REPLAY drücken – der Clip wird als MP3 gespeichert und liegt in der Zwischenablage: Strg+V in Discord, fertig. Per Taste, Tastenkürzel, Stream Deck, Handy, Home Assistant und Schnittstelle. Zuerst aus." },
        };

        internal static int Count53
        {
            get { int n = 0; foreach (var s in Sections53) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.2: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections52 =
        {
            new[] { "Ducking für Einsteiger",
                "Fertige Ducking-Vorlagen", "Sieben Vorlagen mit Namen und Erklärung: „Discord & Musik“, „Zocken mit Freunden“, „Streamen & Aufnehmen“, „Telefonieren & Meetings“, „Film & Serie“, „Ganz sanft“ und „Fast stumm“. Mischpult erkennt deine Kanäle am Namen (CHAT, MUSIK, SPIEL, BROWSER) und an den Apps darin und zeigt vorher, was passiert – z. B. „CHAT → MUSIK“. Ein Klick, fertig.",
                "Anhören und „Wie vorher“", "Bei der aktiven Vorlage „Halten = anhören“: solange du drückst, hörst du, wie leise es wird. „Wie vorher“ holt deine alte Einstellung zurück.",
                "Überall zu finden", "Im Ducking-Fenster unten links („Fertige Vorlagen …“ – erst mit OK übernommen), per Rechtsklick auf DUCKING, unter OPTIONEN → Automatik → Ducking und über die Schnittstelle (…/api/v1/duck/preset/zocken).",
                "Eigene Vorlagen umbenennen", "Rechtsklick auf DUCKING → „Vorlage umbenennen“. Beim Speichern steht der Name der fertigen Vorlage schon drin." },
            new[] { "5.2.1 – Studio-Look ohne doppelte Leiste",
                "Leiste oben ausblenden", "Im Studio-Look stand vieles doppelt – oben in der Leiste und rechts in der Studio-Leiste. Jetzt ist die Leiste oben weg und das Pult hat mehr Platz. Was nur oben war, steht rechts: Musik-Tasten (Klick auf die Anzeige = Play/Pause), AUFNAHME, NACHT, OPTIONEN und „⋯“ mit Mini-Ansicht, Uhr und Sleep-Timer, Sperren, Bild vom Pult und deinen eigenen Tasten. Wer die Leiste oben behalten will, schaltet es hier aus – oder unter „⋯“ → „Leiste oben wieder zeigen“." },
        };

        internal static int Count52
        {
            get { int n = 0; foreach (var s in Sections52) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.1: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections51 =
        {
            new[] { "Regeln können mehr",
                "Mehrere Aktionen und „nur wenn …“", "Eine Regel tut bis zu fünf Dinge auf einmal („＋ UND …“) und gilt auf Wunsch nur, wenn ein Spiel läuft (oder keins), zwischen zwei Uhrzeiten, Mo–Fr oder am Wochenende.",
                "Neue Auslöser", "„Nur per Taste“ – per Tastenkürzel, Stream-Deck-Taste, Schnittstelle oder Home Assistant, „nochmal drücken: wie vorher“ –, PC wird gesperrt oder entsperrt, Kopfhörer-Akku unter 10 bis 40 %.",
                "Langsame Übergänge", "Lautstärke-Aktionen auf Wunsch langsam – in 5 Sekunden bis 30 Minuten, z. B. ab 23 Uhr ganz sanft leiser." },
            new[] { "Verlauf und A/B",
                "Verlauf nach einem Neustart behalten", "Der Verlauf überlebt einen Neustart – Strg+Z geht auch auf die Änderungen von gestern zurück.",
                "A/B-Vergleich", "Zwei Stände merken und per Klick hin- und herschalten, um zu hören, was besser klingt: Taste A/B oben, in der Studio-Leiste, per Tastenkürzel und Schnittstelle." },
            new[] { "Studio-Oberfläche",
                "EDIT und Ebenen in der Studio-Leiste", "EDIT öffnet die große EQ-Kurve eines Kanals, EBENE zeigt alle Züge, nur Kanäle oder nur Gruppen. Passt nicht alles hin, steht dort „+N SZENEN“.",
                "Große Tasten für Touchscreens", "Die Studio-Leiste wird breiter, ihre Tasten größer – zum Tippen auf Touchscreen-PCs." },
            new[] { "Fernbedienung",
                "Gast-Code", "Ein zweiter Code für Freunde oder die Familie: nur zuschauen, nur die Musik steuern oder Kanäle regeln – das Pult prüft jeden Befehl selbst." },
            new[] { "Home Assistant und Companion",
                "Home Assistant (MQTT)", "Das Pult meldet sich per MQTT selbst bei Home Assistant an – jeder Kanal als Regler und Schalter, dazu Ausgang, Szene, DUCKING, „Läuft gerade“ und Knöpfe für Rückgängig und Regeln. Ganz ohne YAML.",
                "Companion: Werte schicken", "Lautstärke, MUTE, Szene, DUCKING und mehr als Custom Variables an Bitfocus Companion – so zeigen Companion-Tasten den Zustand an." },
            new[] { "Stream Deck",
                "Regel-Taste am Stream Deck", "Neue Taste „Regel“: führt eine Regel aus, bei „nochmal drücken: wie vorher“ schaltet sie an und aus und leuchtet grün. Nach dem Update das Plugin einmal neu installieren." },
        };

        internal static int Count51
        {
            get { int n = 0; foreach (var s in Sections51) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>5.0: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections50 =
        {
            new[] { "Studio am PC",
                "Studio-Oberfläche", "Das Pult am PC wie die Studio-Ansicht am Tablet – direkt im Mischpult-Fenster, ohne Browser: rechts die Studio-Leiste mit Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING und ALLE STUMM.",
                "Design „Digitalpult“", "Neues Design: fast schwarze Züge mit Linie in der Kanalfarbe, graue Tasten, Anzeigen in Cyan, Werte in Orange (OPTIONEN → Aussehen → Design)." },
            new[] { "Rückgängig und Verlauf",
                "Rückgängig und Verlauf", "Strg+Z macht die letzte Änderung rückgängig, Strg+Y wiederholt sie. Der Verlauf (Strg+H) zeigt jede Änderung mit Uhrzeit und Quelle – PC, Handy, Studio-Fenster, Stream Deck, Schnittstelle oder Regel – und springt mit „Zurück hierhin“ auf einen früheren Stand. Auch als Taste ↶ oben, im Studio-Pult und auf dem Stream Deck." },
            new[] { "Live-Verbindung",
                "Live-Verbindung", "Handy, Tablet, Studio-Fenster und Stream Deck bekommen jede Änderung sofort geschickt, statt ständig nachzufragen – schneller und mit weniger WLAN-Verkehr. Klappt es nicht, fragen die Geräte wie bisher nach." },
            new[] { "Offene Schnittstelle",
                "Offene Schnittstelle", "Einfache Web-Adressen für Bitfocus Companion, Touch Portal, Streamer.bot, Home Assistant & Co., z. B. …/api/v1/channel/MUSIK/mute. Nur mit Schlüssel, nur dieser PC oder das Heimnetz, auf Wunsch „Nur lesen“. Mit Anleitung und Beispielen." },
            new[] { "Regeln „Wenn … dann …“",
                "Regeln", "Eigene Abläufe zusammenklicken: Wenn eine App startet, eine Uhrzeit kommt, ein Kanal spielt oder still ist, ein Ausgang Standard wird oder eine Szene geladen wird – dann Szene, MUTE, Lautstärke, DUCKING, Mute-Gruppe, Musik oder Hinweis. Auf Wunsch danach wieder wie vorher." },
            new[] { "Stream Deck",
                "Kanal-Ordner am Stream Deck", "Druck auf eine Pegel-Taste: die Mischpult-Tasten der Seite werden zum Ordner für diesen Kanal – ZURÜCK, MUTE, LEISER, LAUTER (halten = weiter), SOLO, 0 dB, EQ und COMP.",
                "Rückgängig am Stream Deck", "Neue Taste „Rückgängig“: zeigt, was sie zurücknimmt. Nach dem Update das Plugin einmal neu installieren (OPTIONEN → Fenster & Verbindungen → Stream Deck)." },
        };

        internal static int Count50
        {
            get { int n = 0; foreach (var s in Sections50) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>4.4/4.5: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections44 =
        {
            new[] { "Stream Deck (4.9)",
                "Stream Deck", "Eigenes Plugin für die Stream-Deck-Software von Elgato: Tasten für MUTE, SOLO, Lautstärke (auch per Drehregler), Szenen, DUCKING, Aufnahme, Mute-Gruppen, ALLE STUMM und Musik – die Tasten zeigen, was gerade an ist. Einschalten, dann „Plugin installieren …“.",
                "Pegel auf dem Stream Deck", "Die Tasten zeigen Kanalfarbe, Namen und live den Pegel; neue Taste „Pegel (wie laut)“; DUCKING zeigt, welcher Kanal auslöst und wie viel leiser es wird (4.9.1)." },
            new[] { "Mehr fürs Studio-Pult (4.8)",
                "Aufnahme am Handy", "Am Ausgang eine Aufnahme-Taste: startet und stoppt die Aufnahme am PC, mit laufender Zeit.",
                "Spektrum im EQ am Handy", "Taste RTA in EDIT → EQ: Hinter der EQ-Kurve läuft live das Spektrum des Kanals mit – so siehst du, wo es dröhnt oder zischt.",
                "Mute-Gruppen am Handy", "Die Mute-Gruppen vom PC als Tasten in der Seitenleiste – ein Tipp schaltet mehrere Kanäle zusammen stumm.",
                "Szenen speichern am Handy", "„＋ SPEICHERN“: den jetzigen Stand als neue Szene sichern oder eine Szene überschreiben.",
                "Name und Farbe am Handy", "EDIT → KANAL: Name und Farbe eines Kanals ändern.",
                "Lautheit am Handy", "In PEGEL die Lautheit (LUFS) – Momentan, Kurzzeit, Integriert – mit dem Zielwert aus OPTIONEN.",
                "Hinweis für Chrome", "Im Fenster „Fernbedienung“ steht, was bei „ERR_TOO_MANY_RETRIES“ in Chrome auf Android hilft." },
            new[] { "Studio-Fenster am PC (4.7)",
                "Studio-Fenster am PC", "Die Studio-Ansicht als eigenes Fenster hier am PC – ohne Handy und auch, wenn die Fernbedienung aus ist. Öffnen per Rechtsklick auf OPTIONEN oder über das Mischpult-Symbol in der Taskleiste." },
            new[] { "Studio-Pult fürs Tablet (4.6)",
                "Studio-Ansicht fürs Tablet", "Die Fernbedienung im Stil großer Digitalpulte: MIX mit allen Kanalzügen und Master rechts, rechts Ebenen (Kanäle, Gruppen, Ausgänge), Szenen, DUCKING und ALLE STUMM.",
                "EQ-Kurve zum Ziehen", "EDIT: Den Namen eines Kanals zweimal antippen – die Punkte LO, MID und HI auf der Kurve ziehen, daneben Regler, dazu DYN (COMP, AUTO), APPS und STREAM-Anteil.",
                "PEGEL-Übersicht", "Alle Kanäle und Ausgänge als große Stereo-Pegel nebeneinander.",
                "Musik-Tasten am Handy", "Zurück, Play/Pause und Weiter für die Musik am PC – oben im Display steht, was gerade läuft." },
            new[] { "Tablet als Mischpult (4.5)",
                "Pult-Ansicht fürs Tablet", "Auf dem Tablet sieht die Fernbedienung aus wie das Pult: senkrechte Fader mit Skala und Pegelanzeige, Namensschild in der Kanalfarbe. Oben rechts zwischen „Pult“ und „Liste“ umschalten – am Handy startet die Liste.",
                "EQ, Balance und SOLO am Handy", "Pro Kanal LO, MID und HI drehen (zweimal tippen = Mitte), EQ-Taste, PAN, SOLO und COMP – wie am PC.",
                "Apps im Pult", "Auf die App-Symbole eines Kanals tippen – unten erscheinen die Apps und lassen sich einzeln regeln.",
                "Alle Ausgänge am Handy", "Rechts im Pult alle Ausgabegeräte – Lautsprecher, Kopfhörer, HDMI – mit Lautstärke, MUTE und Pegel (4.5.1).",
                "Fein einstellen", "Taste FEIN: Fader und Drehregler bewegen sich 4× langsamer, EQ in 0,1-dB-Schritten. Wert unter dem Fader antippen = Lautstärke, EQ und PAN in kleinen Schritten (4.5.1).",
                "Schmale Kanäle", "Oben rechts S, M, L: wie breit die Kanäle im Pult sind. S (schmal) ist Standard – so passen mehr Kanäle auf den Bildschirm (4.5.2)." },
            new[] { "Fernbedienung vom Handy",
                "Fernbedienung im Browser", "Handy, Tablet oder ein anderer PC im selben WLAN öffnen eine Adresse im Browser – keine App nötig – und regeln Kanäle, Ausgang und MUTE. Verbinden per QR-Code, nur im Heimnetz und nur mit Zugangscode.",
                "Szenen und DUCKING am Handy", "Szenen antippen und DUCKING an- und ausschalten – mit Anzeige, wer gerade auslöst.",
                "Lautstärke einzelner Apps am Handy", "Unter jedem Kanal die Apps aufklappen und einzeln regeln, z. B. nur Spotify leiser.",
                "Firewall und Fehlersuche (4.4.1)", "Das Fenster „Fernbedienung“ zeigt die letzten Verbindungsversuche und ob die Windows-Firewall das Pult durchlässt – mit Knopf „Firewall freigeben“ (nur fürs eigene Heimnetz)." },
        };

        /// <summary>Anzahl der 4.4- und 4.5-Neuheiten.</summary>
        internal static int Count44
        {
            get { int n = 0; foreach (var s in Sections44) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>4.3: Neuheiten (Titel, dann Paare Name/Erklaerung). Namen wie die Schalter, damit rechts ein Schalter steht.</summary>
        internal static readonly string[][] Sections43 =
        {
            new[] { "Ducking: Wer löst aus?",
                "DUCKING-Taste zeigt, wer auslöst", "Auf der DUCKING-Taste steht, wer gerade auslöst und wie viel leiser es ist – z. B. „MIKRO −15“. Der auslösende Kanal zeigt „LÖST AUS“, die leiseren Kanäle „DUCK“.",
                "Taste zum Halten", "Solange du eine Taste gedrückt hältst, wird die Musik leiser – z. B. wenn jemand ins Zimmer kommt.",
                "Soundboard als Auslöser", "Spielt ein Sound vom Soundboard, wird die Musik leiser. Im Ducking-Fenster „SOUNDBOARD“ anhaken.",
                "Ducking-Vorlagen", "Ducking-Einstellungen als „Zocken“, „Stream“ oder „Film“ speichern und per Rechtsklick auf DUCKING wechseln.",
                "Ducking nur, wenn …", "… ein Spiel läuft und/oder zu bestimmten Uhrzeiten – sonst bleibt die Musik in Ruhe." },
            new[] { "Komfort",
                "Profil auch für andere Apps", "Szene pro App, nicht nur pro Spiel: startet OBS, kommt „Stream“, bei VLC „Film“.",
                "Timer für einzelne Kanäle", "Nur MUSIK nach 30 Minuten sanft ausblenden, der Rest läuft weiter – Rechtsklick auf den Kanal → Timer.",
                "Windows-Töne stumm beim Zocken", "Kein Ping und kein Fehlerton mitten im Spiel – danach sind die Systemklänge wieder da.",
                "Kopfhörer-Akku in der Kopfleiste", "Der Akkustand deines Bluetooth-Kopfhörers oben im Pult." },
            new[] { "Optik",
                "Drei neue Designs", "Steampunk (Kupfer, Messing, Zahnräder), Arktis (eisblau, Schnee auf den Zügen) und Japan (schwarz-roter Lack mit Gold).",
                "Neue bewegte Hintergründe", "Gewitter (es blitzt zum Bass), Sternenwirbel und Glühwürmchen.",
                "Neue Wände", "Graffiti, Bücherregal und Serverraum hinter dem Pult.",
                "Plattenspieler", "Neue Deko: Die Platte dreht sich, solange Musik läuft – das Etikett ist das Album-Cover." },
        };

        /// <summary>Anzahl der 4.3-Neuheiten.</summary>
        internal static int Count43
        {
            get { int n = 0; foreach (var s in Sections43) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>4.2: Neuheiten (Titel, dann Paare Name/Erklaerung).</summary>
        internal static readonly string[][] Sections42 =
        {
            new[] { "Installieren, Aktualisieren & GitHub (4.2.5 – 4.2.7)",
                "Programme-Ordner", "Beim Installieren wählen: Programme-Ordner für alle Benutzer oder nur für dich ohne Admin-Abfrage. Beim Update zieht eine alte Installation auf Wunsch um.",
                "Updates automatisch installieren", "Findet das Mischpult beim Start eine neue Version auf GitHub, installiert es sie selbst – ohne Klick.",
                "GitHub-Links", "„Auf GitHub“ und „Fehler melden“ im Über-Fenster – öffnet die Projektseite bzw. ein vorausgefülltes Formular." },
            new[] { "Ducking-Feinschliff (4.2.3)",
                "Lämpchen bei den Auslösern", "Im Ducking-Fenster leuchtet neben jedem Auslöser ein Punkt, wenn er gerade auslöst.",
                "Kurze Geräusche ignorieren", "Tippen, Mausklicks und Pieptöne machen die Musik nicht mehr leiser.",
                "Übergang selbst einstellen", "Wie schnell die Musik leiser und wie sanft sie wieder lauter wird.",
                "MIKRO in den Ducking-Regeln", "Eigene Stärke, wenn du sprichst – z. B. MIKRO −6 dB, TS −15 dB." },
            new[] { "Optik",
                "Drei neue Designs", "Synthwave (Sonnenuntergang mit Neon-Gitter), Retro-Game (Pixel-Look) und Cockpit (wie im Flugzeug).",
                "Neue bewegte Hintergründe", "Nordlicht, Unterwasser, Kaminfeuer und Matrix-Regen.",
                "Neue Wände", "Samtvorhang, Sichtbeton und Kacheln hinter dem Pult.",
                "Spiegelnder Tisch", "Das Pult steht auf einer glänzenden Fläche – die Züge und ihr Licht spiegeln sich.",
                "RGB-Welle", "Ein Regenbogen läuft über die Ränder aller Kanäle, auf Wunsch im Takt.",
                "Leuchtender Fensterrand", "Der Fensterrahmen leuchtet in der Akzentfarbe oder mit der Musik (Windows 11).",
                "Startbild", "Beim Start fahren die Fader hoch, das Logo leuchtet auf.",
                "App-Symbol auf der Faderkappe", "Das Symbol der App, die gerade spielt, sitzt auf der Kappe." },
            new[] { "Extras",
                "Klang-Kunst", "Jeden Abend ein Bild aus dem, was du gehört hast – Ringe wie Jahresringe, mit Galerie.",
                "Schalter im Was-ist-neu-Fenster", "Neuheiten direkt hier ein- und ausschalten.",
                "Funktions-Pakete", "Gamer, Streamer, Musik hören, Show oder Schlicht – ein Klick schaltet Passendes ein.",
                "Doppelklick auf Mischpult-Dateien", "Umzugs-Pakete und EQ-Presets öffnen sich direkt im Mischpult.",
                "Ducking mit mehreren Auslösern", "4.2.1: Im Ducking-Fenster (Rechtsklick auf DUCKING) mehrere Auslöser anhaken – einer, der spricht, reicht. Ab 4.2.2 auch dein MIKRO." },
        };

        /// <summary>Anzahl der 4.2-Neuheiten.</summary>
        internal static int Count42
        {
            get { int n = 0; foreach (var s in Sections42) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>4.1: Neuheiten dieser Version (Titel, dann Paare Name/Erklaerung).</summary>
        internal static readonly string[][] Sections41 =
        {
            new[] { "Installieren & Aktualisieren",
                "Ein-Klick-Fenster", "Startest du eine heruntergeladene Mischpult.exe, fragt sie gleich: installieren oder aktualisieren. Die alte Version beendet sich von selbst.",
                "Update per Ziehen", "Neue Mischpult.exe einfach aufs Pult ziehen.",
                "Download-Ordner im Blick", "Liegt dort eine neuere Mischpult.exe, kommt ein Hinweis mit „Jetzt aktualisieren“ – ohne Internet.",
                "Online nach Updates suchen", "Einmal am Tag beim GitHub-Projekt nachsehen und auf Knopfdruck aktualisieren.",
                "Neuheiten im Update-Fenster", "Vor dem Aktualisieren sehen, was neu ist.",
                "Sicherung vor dem Update", "Einstellungen werden gesichert, die alte Version aufgehoben – und lässt sich zurückholen.",
                "Sauber deinstallieren", "Auf Wunsch kommen beim Deinstallieren auch die Einstellungen weg." },
            new[] { "Sicher starten",
                "Start-Schutz", "Zweimal direkt beim Start ausgestiegen? Dann fragt das Mischpult: abgesichert starten, vorige Version oder nochmal versuchen.",
                "Abgesicherter Start", "Umschalt beim Start gedrückt halten: ohne Designs, Effekte und Zusatzfenster – nur für diesen Start.",
                "Autostart mit Verzögerung", "Mit Windows erst nach 10, 30 oder 60 Sekunden starten – der PC fährt schneller hoch." },
            new[] { "Umziehen & Aufräumen",
                "Umzugs-Paket", "Einstellungen, Sounds, Kanal-Bilder und Hintergrund in einer Datei – auf dem neuen PC ist alles wieder da.",
                "Mischpult reparieren", "Leistung, Aussehen und Fensterpositionen zurück auf Werkseinstellung, Kanäle und Szenen bleiben.",
                "Was ist eingeschaltet", "Eine Seite zeigt nur, was du verändert hast – mit „Alle Extras aus“." },
        };

        /// <summary>Anzahl der 4.1-Neuheiten.</summary>
        internal static int Count41
        {
            get { int n = 0; foreach (var s in Sections41) n += (s.Length - 1) / 2; return n; }
        }

        /// <summary>Abschnitte: Titel, dann Paare (Name, Erklaerung).</summary>
        internal static readonly string[][] Sections =
        {
            new[] { "Speichern & Start",
                "Alles im Ordner Dokumente", "Einstellungen, Sicherungen, Aufnahmen, Bilder und Protokolle liegen in Dokumente\\Mischpult – nicht mehr versteckt unter AppData.",
                "Einstellungen in der Cloud", "Ordner in OneDrive, Dropbox & Co. wählen – deine Einstellungen wandern mit auf den zweiten PC.",
                "Benutzer-Profile", "Mehrere Profile (z. B. „Jan“, „Gast“), jedes mit eigenem Pult. Auf Wunsch fragt das Mischpult beim Start.",
                "Installieren", "Mit einem Klick installieren: Startmenü, Desktop-Verknüpfung und Eintrag zum Deinstallieren in Windows.",
                "Einfache Einstellungen", "Nur das Wichtigste in den Einstellungen zeigen – umschalten links unten.",
                "Was ist neu", "Dieses Fenster. Erscheint nach einem Update einmal." },
            new[] { "Klang",
                "Parametrischer EQ", "Pro Kanal und Ausgang bis zu 8 Bänder mit Frequenz, Stärke und Güte – Punkte einfach in der Kurve ziehen.",
                "Kopfhörer-Profile (AutoEq)", "Profil für deinen Kopfhörer von autoeq.app laden (Datei „ParametricEQ.txt“) – klingt danach neutraler.",
                "EQ und Kompressor für Gruppen", "Eine Gruppe kann selbst EQ und Kompressor haben – wirkt auf alle ihre Kanäle.",
                "Hörtest mit EQ", "Kurzer Test mit Tönen pro Ohr – daraus macht das Pult einen EQ, der leise gehörte Töne etwas anhebt." },
            new[] { "Ton & Komfort",
                "Abendkurve", "Ab einer Uhrzeit wird es über eine Stunde (einstellbar) langsam leiser – morgens wieder normal.",
                "Geräte-Wechsel-Schutz", "Neues Gerät (z. B. Bluetooth-Kopfhörer) startet nie zu laut, und Windows schaltet nicht mehr von selbst um.",
                "Ausgänge koppeln", "Zwei Ausgänge werden gemeinsam lauter und leiser.",
                "Panik-Taste", "Ein Druck: alles stumm. Noch einer: alles wie vorher.",
                "Zeit-Limit pro Kanal", "Hat ein Kanal heute lange genug gespielt, blendet er aus – mit Passwort aus 3.5 auch kindersicher.",
                "Surround-Pegel", "Bei 5.1/7.1 zeigt der MASTER alle Kanäle einzeln.",
                "EQ-Presets teilen", "Eigene EQ-Presets als Datei speichern und auf einem anderen PC laden.",
                "Sleep-Timer mit Ende", "Nach dem Sleep-Timer: Bildschirm aus, Energiesparen oder Herunterfahren (30 Sekunden zum Abbrechen)." },
            new[] { "Optik",
                "Zwei neue Designs", "„Carbon“ und „Holz & Messing“.",
                "Design folgt Windows", "Hell oder dunkel – wie in Windows eingestellt, auch beim Umschalten.",
                "Lautheits-Radar", "Rundes Radar in der Meterbridge: ein Zeiger kreist einmal pro Minute und malt die Lautheit – grün ums Ziel.",
                "Hintergrund tanzt zur Musik", "Hinter den Kanälen glüht es in der Akzentfarbe – stärker, wenn der Bass kommt.",
                "Drehknöpfe statt Fader", "Ein großer Drehknopf in jedem Zug, die Pegel bleiben daneben.",
                "Nixie-Balken", "Pegel als orange glimmende Nixie-Balkenröhren hinter Glas.",
                "Bewegte GIF-Bilder", "Kanal-Bilder dürfen animierte GIFs sein.",
                "Motor-Surren", "Leises Surren, wenn die Motorfader fahren.",
                "Cover als Hintergrund", "Das Album-Cover weich verschwommen hinter den Kanälen.",
                "Neue Uhren", "Wortuhr („ES IST HALB ZEHN“) und Binäruhr.",
                "Mehr Saison-Deko", "Ostern, Frühling, Sommer, Herbstlaub und Konfetti an deinem Geburtstag.",
                "Klick-Arten", "Studio-Taste, Schreibmaschine oder Retro-Schalter." },
            new[] { "Aufbau",
                "Kanalzug anpassen", "Teile des Kanalzugs ausblenden, die du nicht brauchst (Panorama, EQ-Knöpfe, Tasten …).",
                "Zwei Reihen", "Viele Kanäle? Bei hohem Fenster stehen sie in zwei Reihen.",
                "Barrierefreiheit", "Bildschirmleser, deutlicher Fokus-Rahmen, kräftigere Schrift und weniger Bewegung." },
            new[] { "Bedienung",
                "Fader-Automation", "Fader-Bewegungen aufnehmen und abspielen (auch als Schleife).",
                "Mausrad über einem Fenster", "Alt (oder eine andere Zusatztaste) + Mausrad über einem Fenster macht genau diese App lauter oder leiser.",
                "Heiße Ecke", "Mausrad in einer Bildschirmecke ändert die Lautstärke – egal welches Fenster vorne ist.",
                "Apps ziehen", "App-Symbol von einem Kanal auf einen anderen ziehen.",
                "Kanal-Fenster", "Einen Kanal als kleines eigenes Fenster auf den Bildschirm legen.",
                "Eigene Tasten", "Bis zu 6 eigene Tasten in der Kopfleiste – für jede Aktion, Szene oder ein Programm.",
                "Kanal-Suche", "Strg+F: Kanal oder App suchen.",
                "Teil-Szenen", "Szenen, die nur einige Kanäle ändern." },
            new[] { "Fenster & Extras",
                "Spiel-Overlay", "Lautstärke und Song klein über dem Spiel (randloses Fenster).",
                "Desktop-Widget", "Lautstärke-Knopf und Song direkt auf dem Desktop.",
                "Raum-Ansicht", "Kanäle im Raum verschieben: Abstand = Lautstärke, Seite = links/rechts.",
                "Ton-Zeitleiste", "Wann lief heute welcher Kanal?",
                "Statistik", "Hörzeit pro Kanal und Tag, Lieblings-Szenen, lauteste Momente.",
                "Mini-Player", "Kleines Fenster mit Cover, Titel und Musik-Tasten.",
                "Ton-Doktor", "Sucht typische Ton-Probleme und behebt viele mit einem Klick.",
                "Fokus-Timer", "25 Minuten Ruhe vor Spiel und Chat, dann Pause – mit sanftem Gong.",
                "Geplante Aufnahme", "Aufnahme startet und stoppt zu einer Uhrzeit." },
            new[] { "Musik & Geräte",
                "Mehr Musik-Tasten", "10 Sekunden spulen, Zufall und Wiederholen.",
                "Lautstärke pro Interpret", "Für einen Interpreten oder Podcast eine eigene Lautstärke merken.",
                "Was läuft – pro Kanal", "Im App-Feld steht klein der Fenstertitel der lautesten App (Video, Spiel …).",
                "MIDI-Rückmeldung", "Motorfader und Leuchten am MIDI-Controller folgen dem Pult.",
                "OBS-Steuerung", "Stream, Aufnahme und Szenen in OBS – Szenen auf Wunsch verbunden, ON-AIR-Lampe folgt OBS.",
                "WLED-Raumlicht", "LED-Streifen mit WLED leuchten zur Musik." },
        };

        private readonly NewsView _view;

        public event Action OpenSettings;
        /// <summary>4.2: Schalter zu einer Neuheit (null = keine Schalter zeigen).</summary>
        public Func<string, SToggle> ToggleFor { get => _view.ToggleFor; set => _view.ToggleFor = value; }

        public WhatsNewWindow()
        {
            Text = "Was ist neu – Mischpult " + Program.Version;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            BackColor = Theme.MenuBg;
            ForeColor = Theme.Text;
            Font = Theme.Ui(12f);
            ClientSize = new Size(Theme.Px(640), Theme.Px(640));
            MinimumSize = new Size(Theme.Px(480), Theme.Px(400));
            _view = new NewsView { Dock = DockStyle.Fill };
            var bar = new Panel { Dock = DockStyle.Bottom, Height = Theme.Px(56), BackColor = Theme.MenuBg };
            var ok = new Button { Text = "Alles klar", Width = Theme.Px(130), Height = Theme.Px(34), FlatStyle = FlatStyle.Flat, BackColor = Theme.Button, ForeColor = Theme.ButtonText };
            var set = new Button { Text = "Zu den Einstellungen", Width = Theme.Px(190), Height = Theme.Px(34), FlatStyle = FlatStyle.Flat, BackColor = Theme.Button, ForeColor = Theme.ButtonText };
            ok.FlatAppearance.BorderColor = Theme.Accent;
            set.FlatAppearance.BorderColor = Theme.MenuBorder;
            ok.Click += (s, e) => Close();
            set.Click += (s, e) => { Close(); OpenSettings?.Invoke(); };
            bar.Controls.Add(ok); bar.Controls.Add(set);
            bar.Layout += (s, e) =>
            {
                ok.Location = new Point(bar.Width - ok.Width - Theme.Px(16), (bar.Height - ok.Height) / 2);
                set.Location = new Point(ok.Left - set.Width - Theme.Px(10), ok.Top);
            };
            Controls.Add(_view);
            Controls.Add(bar);
            AcceptButton = ok;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTitle.Apply(Handle);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.PageDown) _view.ScrollBy(e.KeyCode == Keys.Down ? Theme.F(40) : _view.Height * 0.8f);
            else if (e.KeyCode == Keys.Up || e.KeyCode == Keys.PageUp) _view.ScrollBy(-(e.KeyCode == Keys.Up ? Theme.F(40) : _view.Height * 0.8f));
        }

        /// <summary>Anzahl der Funktionen in der Liste.</summary>
        internal static int Count
        {
            get { int n = 0; foreach (var s in Sections) n += (s.Length - 1) / 2; return n; }
        }

        private sealed class NewsView : Control
        {
            private float _scroll, _contentH;

            public Func<string, SToggle> ToggleFor;
            private readonly Dictionary<string, SToggle> _toggles = new Dictionary<string, SToggle>();
            private readonly List<KeyValuePair<RectangleF, SToggle>> _hits = new List<KeyValuePair<RectangleF, SToggle>>();

            private SToggle Toggle(string name)
            {
                if (ToggleFor == null) return null;
                if (!_toggles.TryGetValue(name, out var t)) { try { t = ToggleFor(name); } catch { t = null; } _toggles[name] = t; }
                return t;
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                foreach (var h in _hits)
                    if (h.Key.Contains(e.Location) && h.Value.IsEnabled) { try { h.Value.Set(!h.Value.Get()); } catch { } Invalidate(); return; }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                bool hit = false;
                foreach (var h in _hits) if (h.Key.Contains(e.Location)) { hit = true; break; }
                Cursor = hit ? Cursors.Hand : Cursors.Default;
            }

            public NewsView()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            }

            public void ScrollBy(float d)
            {
                float max = Math.Max(0f, _contentH - Height);
                _scroll = Math.Max(0f, Math.Min(max, _scroll + d));
                Invalidate();
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                ScrollBy(-e.Delta / 120f * Theme.F(60));
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Theme.Setup(g);
                g.Clear(Theme.MenuBg);
                float x = Theme.F(28), w = Width - Theme.F(56), y = Theme.F(22) - _scroll;
                using (var tb = Theme.Solid580(Theme.Text))
                using (var db = Theme.Solid580(Theme.TextDim))
                using (var ab = Theme.Solid580(Theme.AccentText))
                {
                    var big = Theme.Ui(20f, FontStyle.Bold);
                    var subF = Theme.Ui(11.5f);
                    var head = Theme.UiSemi(13.5f);
                    var name = Theme.UiSemi(11.5f);
                    var desc = Theme.Ui(11f);
                    _hits.Clear();
                    for (int part = -16; part < 5; part++)
                    {
                    // 5.16 oben, darunter 5.15, 5.14, 5.13, 5.12, 5.11, 5.10, 5.9, 5.8, 5.7, 5.6, 5.5, 5.3/5.4, 5.2 … bis alles aus 4.0
                    if (part > -16) y += Theme.F(22);
                    Theme.Str(g, part == -16 ? "Neu in Mischpult " + Program.Version : part == -15 ? "Aus Version 5.15" : part == -14 ? "Aus Version 5.14" : part == -13 ? "Aus Version 5.13" : part == -12 ? "Aus Version 5.12" : part == -11 ? "Aus Version 5.11" : part == -10 ? "Aus Version 5.10" : part == -9 ? "Aus Version 5.9" : part == -8 ? "Aus Version 5.8" : part == -7 ? "Aus Version 5.7" : part == -6 ? "Aus Version 5.6" : part == -5 ? "Aus Version 5.5" : part == -4 ? "Aus Version 5.3 und 5.4" : part == -3 ? "Aus Version 5.2" : part == -2 ? "Aus Version 5.1" : part == -1 ? "Aus Version 5.0" : part == 0 ? "Aus Version 4.4 bis 4.9" : part == 1 ? "Aus Version 4.3" : part == 2 ? "Aus Version 4.2" : part == 3 ? "Aus Version 4.1" : "Aus Version 4.0", part == -16 ? big : Theme.Ui(17f, FontStyle.Bold), tb, new RectangleF(x, y, w, Theme.F(34)), Theme.Left);
                    y += Theme.F(part == -16 ? 38 : 32);
                    string sub = part == -16
                        ? "Fertige Pulte zum Anklicken, und beim Start mit Windows läuft jetzt alles sofort. Ansichten merken sich das ganze Pult."
                        : part == -15
                        ? "Stell dir dein Profipult selbst zusammen: Metall, Kappen, farbige Displays, Blindplatten und Schriftzug. Mini-Pult und Schnell-Fenster sehen jetzt genauso aus." +
                          (ToggleFor != null ? " Die Schalter wirken im Profi-Look, Art „Pult“." : "")
                        : part == -14
                        ? "5.14.2: Der Profi-Look zeichnet flüssig, die Pegel stocken nicht mehr. 5.14.1: Die Pegel laufen nicht mehr hinter dem Ton her. 5.14: Der Profi-Look sieht jetzt aus wie ein echtes Profipult: Metall, eingelassene Displays, Tasten mit Leuchtbalken, hohe Fader-Kappen und Blindplatten. Ist zuerst aus."
                        : part == -13
                        ? "Der erste Profi-Look: ruhig, flach und klar – ein Schalter, der sich über jedes Design legt. Seit 5.14 unter Art → „Flach“."
                        : part == -12
                        ? "5.12.1: ZG01-Regler kommen nach dem Ducking immer genau zurück, auch bei kurzen Sprechpausen und nach einem Absturz. 5.12: Mehr Bass auf Knopfdruck: die neue Taste BASS am MASTER – mit Stärke von +4 bis +12 dB und eigener Auswahl der Kanäle. Sprach-Kanäle bleiben zuerst außen vor. Ist zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du die Taste hier an und aus." : "")
                        : part == -11
                        ? "Bereit für den Stream? Der Stream-Check zeigt auf einen Blick, ob Mikro, ZG01, Stream-Mix und Pegel passen – mit Knopf zum Beheben, auf Wunsch automatisch beim Start von OBS. Dazu: ZG01 im Ducking, ein Akku-Sparmodus für Laptops und „Nur Geändertes“ in den OPTIONEN. Bis auf „Nur Geändertes“ ist alles zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier an und aus." : "")
                        : part == -10
                        ? "Alles im selben Moment: Spektrum, VU-Fenster, Stereo-Bild, Oszilloskop und RGB-Beleuchtung laufen jetzt im Gleichschritt mit den Pegeln. Und das Pult startet schneller – mit Startprofil ab dem zweiten Start; wie lange es dauert, steht in der Bild-Statistik unter START. Beides ist gleich an und lässt sich abschalten." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier aus und an." : "")
                        : part == -9
                        ? "5.9.2: Die ZG01-Pegel laufen nicht mehr hinterher – sie springen mit dem Windows-Pegel desselben Kanals sofort an. 5.9: Der Yamaha ZG01 auch in der Meterbridge und der Studio-Leiste: MUTE und ein Stream-Licht über jeder ZG01-Spalte, dazu in der Leiste je Kanal Pegel, M-Taste und Stream-Licht zum Umschalten. Beides ist zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier an und aus." : "")
                        : part == -8
                        ? "5.8.3: Die ZG01-Pegel laufen flüssig – Zwischenwerte aus Messungen mit Zeit statt Treppen. 5.8.1/5.8.2: Die Pegel laufen zusammen – „Pegel im Gleichschritt“ gleicht aus, wenn Kanäle, Ausgänge und ZG01 nicht gleichzeitig zucken (z. B. Ausgänge hinter den Kanälen mit EQ), die ZG01-Pegel kommen lückenlos und werden nicht doppelt verzögert. 5.8: Das Pult läuft sparsamer: beim Überfahren von Tasten und beim Fader-Ziehen wird nur noch die Stelle neu gezeichnet, die sich ändert, die Studio-Leiste kommt als fertiges Bild, und pro Bild fällt viel weniger Speicher-Müll an. Die Bild-Statistik zeigt jetzt, wo die Zeit hingeht – mit Kopier-Knopf. Dazu drei Extras zum Sparen, die zuerst aus sind." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier aus und an." : "")
                        : part == -7
                        ? "Mehr vom Yamaha ZG01 direkt im Pult: ein eigener Zug für Effekte und Szenen aus ZGDeck – Effekt wählen und an/aus, Szenen laden, Verwandler, Radio und Hall einzeln, der Fader regelt den Hall. Dazu „Im Stream stumm“ für Mikro, Voice und Game." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier an und aus." : "")
                        : part == -6
                        ? "Jeden Zug selbst gestalten: Name, Farbe, Icon und Beschreibung in einem Fenster – aus der Liste rechts, aus dem neuen großen Fenster „Alle Züge“ oder per Rechtsklick. Die Liste klappt auf und zu, und das Pult läuft beim Fader-Ziehen deutlich flüssiger." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier aus und an." : "")
                        : part == -5
                        ? "Dein Pult, wie du es magst: die Ausgänge verschiebst du jetzt genau wie die Kanäle – auch Stream, Mikro und die ZG01-Züge. In der Studio-Leiste zeigt ANSICHT alles, nur die Eingänge oder nur die Ausgänge, und eine Liste aller Züge lässt dich jeden Zug zeigen, ausblenden und verschieben. Dazu bekommt jeder Zug auf Wunsch eine Beschreibung ganz unten, und die ZG01-Züge sind aufgebaut wie die anderen Ausgänge." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier aus und an." : "")
                        : part == -4
                        ? "Aus 5.4: dein Yamaha ZG01 als eigener Bereich im Pult (über ZGDeck). Aus 5.3: Für alle, die gerade erst anfangen: fertige Szenen-Vorlagen und ein Assistent, der fragt, wofür du den PC nutzt. Die Studio-Leiste baust du dir selbst zusammen, Ducking-Vorlagen gibt es auf Handy, Stream Deck und in Home Assistant – und als krasses Extra das Replay: die letzten Sekunden Ton als Clip, mit Strg+V direkt in Discord. Replay ist zuerst aus, die Vorlagen sind gleich da. Mit 5.3.1: die Studio-Leiste in den Farben deines Designs." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es hier an und aus." : "")
                        : part == -3
                        ? "Ducking für alle, die sich damit nicht auskennen: sieben fertige Vorlagen mit Namen und Erklärung, die sich selbst auf deine Kanäle einstellen – mit Anhören und „Wie vorher“. Dazu: eigene Vorlagen umbenennen. Die Vorlagen sind gleich an (nur eine Hilfe, sie ändern nichts von selbst) und lassen sich abschalten. " +
                          "Mit 5.2.1: Im Studio-Look ist die doppelte Leiste oben weg – alles Nötige steht rechts in der Studio-Leiste." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du sie hier aus und an." : "")
                        : part == -2
                        ? "Mehr aus 5.0 herausgeholt: Regeln mit mehreren Aktionen, „nur wenn …“, neuen Auslösern und langsamen Übergängen, Verlauf über Neustart, A/B-Vergleich, EDIT und Ebenen in der Studio-Leiste, Gast-Code, Home Assistant per MQTT und Companion-Rückmeldung. Alles ist zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es gleich hier ein." : "")
                        : part == -1
                        ? "Das große Update: Studio-Oberfläche am PC, Rückgängig mit Verlauf, Live-Verbindung, offene Schnittstelle für Companion, Touch Portal, Streamer.bot und Home Assistant, Regeln „Wenn … dann …“ und der Kanal-Ordner am Stream Deck. Alles ist zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du es gleich hier ein." : " Einschalten unter OPTIONEN – oder mit der Tour (OPTIONEN → Allgemein → „Tour zu 5.0“).")
                        : part == 0
                        ? "Die Fernbedienung: Handy, Tablet oder ein anderer PC regeln das Pult im Browser – ohne App, nur im Heimnetz, mit Zugangscode. Mit 4.9 kam das Stream Deck – eigene Tasten fürs Mischpult (OPTIONEN → Fenster & Verbindungen → „Stream Deck“). Seit 4.8: Aufnahme, Spektrum im EQ, Mute-Gruppen, Szenen speichern, Name/Farbe und Lautheit im Studio-Pult – jedes einzeln einschaltbar. Seit 4.7: die Studio-Ansicht auch als eigenes Fenster am PC. Seit 4.6: die Studio-Ansicht fürs Tablet – wie ein großes Digitalpult mit MIX, EDIT (EQ-Kurve zum Ziehen), PEGEL und Musik-Tasten. Seit 4.5 gibt es außerdem das Pult mit EQ, PAN, SOLO, COMP, allen Ausgängen und Feineinstellung. Einschalten unter OPTIONEN → Fenster & Verbindungen („Fernbedienung“). Zuerst aus." +
                          (ToggleFor != null ? " Mit dem Schalter rechts schaltest du sie gleich hier ein." : "")
                        : part == 1
                        ? Count43 + " neue Sachen: Ducking (wer löst aus, Halte-Taste, Soundboard, Vorlagen, nur wenn …), Komfort (Profil pro App, Kanal-Timer, Windows-Töne, Kopfhörer-Akku) und Optik (Designs, Hintergründe, Wände, Plattenspieler) – jede einzeln an- und ausschaltbar unter OPTIONEN → Automatik („Ducking“ und „4.3 – Komfort“) und Aussehen („4.3 – Optik“). Alles ist zuerst aus." +
                          ""
                        : part == 2
                        ? Count42 + " Neuheiten aus 4.2 bis 4.2.7: automatische Updates, Programme-Ordner, Ducking-Feinschliff, Optik und Extras – unter OPTIONEN → Allgemein, Automatik („Ducking“) und Aussehen („4.2 – Optik“)."
                        : part == 3
                        ? Count41 + " Funktionen rund ums Installieren, Aktualisieren und Aufräumen – unter OPTIONEN → Allgemein (Abschnitte „4.1“) und Sichern."
                        : Count + " Funktionen aus 4.0 – Schau unter OPTIONEN in die Abschnitte „4.0“.";
                    float sh = g.MeasureString(sub, subF, (int)w).Height;
                    Theme.Str(g, sub, subF, db, new RectangleF(x, y, w, sh + 4), Theme.Wrap);
                    y += sh + Theme.F(14);
                    foreach (var s in part == -16 ? Sections5160 : part == -15 ? Sections5150 : part == -14 ? Sections5140 : part == -13 ? Sections5130 : part == -12 ? Sections5120 : part == -11 ? Sections5110 : part == -10 ? Sections5100 : part == -9 ? Sections59 : part == -8 ? Sections58 : part == -7 ? Sections57 : part == -6 ? Sections56 : part == -5 ? Sections55 : part == -4 ? Sections53 : part == -3 ? Sections52 : part == -2 ? Sections51 : part == -1 ? Sections50 : part == 0 ? Sections44 : part == 1 ? Sections43 : part == 2 ? Sections42 : part == 3 ? Sections41 : Sections)
                    {
                        y += Theme.F(8);
                        Theme.Str(g, s[0].ToUpperInvariant(), head, ab, new RectangleF(x, y, w, Theme.F(24)), Theme.Left);
                        y += Theme.F(26);
                        for (int i = 1; i + 1 < s.Length; i += 2)
                        {
                            using (var dot = Theme.Solid580(Theme.Accent)) g.FillEllipse(dot, x + Theme.F(2), y + Theme.F(7), Theme.F(5), Theme.F(5));
                            var tg = Toggle(s[i]);   // 4.2: Schalter rechts
                            float tw = tg != null ? Theme.F(56) : 0f;
                            if (tg != null)
                            {
                                var tr = new RectangleF(x + w - Theme.F(42), y + Theme.F(2), Theme.F(38), Theme.F(20));
                                bool on = false;
                                try { on = tg.Get(); } catch { }
                                SettingsView.DrawToggle(g, tr, on, tg.IsEnabled, false);
                                _hits.Add(new KeyValuePair<RectangleF, SToggle>(RectangleF.Inflate(tr, Theme.F(4), Theme.F(4)), tg));
                            }
                            float nh = g.MeasureString(s[i], name, (int)(w - Theme.F(16) - tw)).Height;
                            Theme.Str(g, s[i], name, tb, new RectangleF(x + Theme.F(14), y, w - Theme.F(16) - tw, nh + 2), Theme.Wrap);
                            y += nh;
                            float dh = g.MeasureString(s[i + 1], desc, (int)(w - Theme.F(16) - tw)).Height;
                            Theme.Str(g, s[i + 1], desc, db, new RectangleF(x + Theme.F(14), y, w - Theme.F(16) - tw, dh + 2), Theme.Wrap);
                            y += dh + Theme.F(8);
                        }
                    }
                    }
                }
                _contentH = y + _scroll + Theme.F(20);
                if (_contentH > Height)
                {
                    float th = Math.Max(Theme.F(30), Height * Height / _contentH);
                    float ty = (Height - th) * (_scroll / Math.Max(1f, _contentH - Height));
                    Theme.FillRound(g, Theme.Alpha(Theme.TextDim, 90), new RectangleF(Width - Theme.F(9), ty + Theme.F(2), Theme.F(5), th - Theme.F(4)), Theme.F(2.5f));
                }
            }
        }
    }
}
