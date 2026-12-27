**Mischpult 5.16** – App-Audio-Mixer für Windows, made by D3r_Jan

**Herunterladen:** unten bei „Assets“ auf `Mischpult.exe` klicken, dann starten – das Ein-Klick-Fenster fragt: installieren oder nur ausprobieren. Ein Update geht genauso: neue EXE starten → „Aktualisieren“, deine Einstellungen bleiben.

### Neu in 5.16 – Fertige Pulte, Start mit Windows repariert
- **Fertige Pulte**: OPTIONEN → Aussehen → „Fertige Pulte“ oder Rechtsklick auf OPTIONEN. Acht Pulte als kleine Bilder (Klassiker, Studio Schwarz, Rundfunk Silber, Digitalpult bunt, Regie Blau, Champagner, Kanalfarben, Nachtschicht). Ein Klick stellt Metall, Kappen und Displays um, „Wie vorher“ führt zurück; danach lässt sich alles einzeln weiter ändern.
- **Behoben – Start mit Windows**: Startete Mischpult versteckt oder als Mini-Pult, liefen Start-Szene, Hintergrund-Rauschen, zweiter Ausgang, Gamepad, Mausrad am Symbol, heiße Ecke, Widget, Mini-Player und Schublade erst, wenn das große Fenster aufging – die Start-Szene stellte die Lautstärken dann plötzlich um. Jetzt läuft alles sofort. Die Start-Szene wartet dabei, bis ein Ausgabegerät da ist (höchstens 30 Sekunden).
- **Behoben – Ansichten**: Gespeicherte Ansichten merken sich jetzt alles, was man am Pult sieht, auch die Studio-Oberfläche und ihren Aufbau, ALLE / EINGÄNGE / AUSGÄNGE, die Reihenfolge der Ausgänge, ausgeblendete Züge und die ZG01-Anzeigen. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern.
- **Behoben – Mausrad am Symbol neben der Uhr**: Seit „Schneller starten“ (5.10) reagierte es nach einem normalen Start nicht mehr.

![Fertige Pulte](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/fertige-pulte.png)

### Neu in 5.15 – Dein Profipult selbst zusammenstellen
- **Metall und Kappen**: OPTIONEN → Aussehen, direkt unter „Profi-Look“. Metall wie Farbschema, Schwarz, Anthrazit, Silber, Blau oder Champagner; Faderkappen in Silber, Schwarz, Weiß oder in der Kanalfarbe. Die rote Kappe der Ausgänge lässt sich abschalten.
- **Farbige Displays** (Standard aus): Das Namensdisplay jedes Zugs leuchtet ganz in der Kanalfarbe, wie an großen Digitalpulten.
- **Blindplatten und Schriftzug** lassen sich abschalten; der Schriftzug kann auch dein eigener Text sein, zum Beispiel der Name deines Studios.
- **Mini-Pult und Schnell-Fenster** sehen im Profi-Look jetzt aus wie das große Pult: Metall, Displays, Fader-Kappen, LED-Pegel (abschaltbar). Das Mini-Pult braucht dabei in der Messung nur noch etwa ein Zehntel der Zeichenzeit.
- **Behoben – ZG01 beim versteckten Start**: Startete Mischpult versteckt oder als Mini-Pult, wurde das ZG01 erst beim Öffnen des großen Fensters verbunden. Jetzt sofort.
- **Behoben – Ansichten mit Profi-Look**: Gespeicherte Ansichten merken sich jetzt auch den Profi-Look. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern.

![Pult-Varianten](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/pult-varianten.png)

### Neu in 5.14.2 – Profi-Look läuft flüssig
- **Behoben – Pegel stockten im Profi-Look**: War die Pultlampe aus (im Profi-Look ist sie das immer), hielt Mischpult sie viermal pro Sekunde für geändert und zeichnete jedes Mal das ganze Pult neu. Das traf auch jedes andere Design mit ausgeschalteter Lampe. Jetzt wird nur noch gezeichnet, was sich wirklich ändert – in der Messung sinkt die Zeichenzeit im Profi-Look auf etwa ein Viertel bis ein Drittel, das langsamste Bild braucht 5 statt 18 ms.

### Neu in 5.14.1 – Pegel nie mehr hinter dem Ton
- **Behoben – alle Pegel liefen hinter dem Ton her**: Mit „Pegel im Gleichschritt“ warteten alle Pegel auf den langsamsten. Mit einem ZG01 (Pegel über ZGDeck) hingen dadurch Kanäle, Ausgänge, Spektrum und VU-Fenster bis zu 250 ms hinterher. Jetzt geben die Ausgänge den Takt vor und warten nie; nur Kanäle, die vor dem Ton kommen, warten kurz (höchstens 120 ms).
- **ZG01-Züge fallen sofort mit ab**, wenn der Ton aufhört – vorher hielt der ältere Wert aus ZGDeck den Balken noch oben.
- **Alle Pegel sofort** (neuer Schalter, Standard aus): übergeht jede Verzögerung und jeden Nachlauf, auch langsamen Rücklauf und Mittelwert; deine Einstellungen bleiben gemerkt. OPTIONEN → Leuchten & Anzeigen → Pegel oder Rechtsklick auf OPTIONEN.
- **Gleichschritt: auf den spätesten warten** (Standard aus): das alte Verhalten bis 5.14. Die Bild-Statistik zeigt unter PEGEL, was gerade absichtlich später kommt.

### Neu in 5.14 – Profi-Look wie ein echtes Pult
- **Profi-Look „Pult“**: Der Profi-Look sieht jetzt aus wie echte Hardware – pulverbeschichtetes Metall mit feinen Rillen zwischen den Zügen, oben in jedem Zug ein eingelassenes Display mit Namen und Apps, Tasten mit Leuchtbalken (MUTE und SOLO leuchten ganz), Drehregler mit Lichtkranz, hohe silberne Fader-Kappen (am MASTER rot), eine durchgehende Pegelbrücke hinter schwarzem Glas und verschraubte Blindplatten, wo kein Zug steckt. Das Farbschema macht das Metall dunkel, blau oder graphitgrau; helle Designs werden ein hellgraues Pult. Schalter (Standard aus): OPTIONEN → Aussehen → „Profi-Look“ oder Rechtsklick auf OPTIONEN.
- **Art: Pult oder Flach**: Direkt darunter wählst du zwischen der neuen Hardware-Optik und der flachen Optik aus 5.13. Hattest du den Profi-Look schon an, ist jetzt „Pult“ eingestellt.

![Profi-Look „Pult“](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/profi-pult.png)

### Neu in 5.13 – Profi-Look
- **Profi-Look** (Standard aus): ruhig wie an einem großen Studiopult – flache, neutrale Flächen, klare Schrift, schmale Faderkappen, die keine Zahlen mehr verdecken. Die Kanalfarbe steht nur noch als Kante, Nummer und Strich auf dem Fader; hell leuchtet nur, was wichtig ist (MUTE, SOLO, PEAK). Ohne Pultlampe, bunten Rand, Leuchtspuren und Saison-Deko. Legt sich über jedes Design: Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell. Aus = alles genau wie vorher. Schalter: OPTIONEN → Aussehen → „Profi-Look“ oder Rechtsklick auf OPTIONEN.
- **Behoben**: Im hellen Design waren die Namen in der Züge-Liste der Studio-Leiste nicht zu lesen.

![Profi-Look](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/profi-look.png)

### Neu in 5.12.1 – Korrekturen
- **ZG01 im Ducking**: Sprach jemand kurz nach einer Pause weiter, konnte der ZG01-Regler nach und nach leiser werden – jetzt kommt er immer genau auf den alten Wert zurück. Nach einem Absturz klappt das Zurückstellen auch, wenn das ZG01 erst später verbunden ist.
- **Bass-Boost**: Kann Windows ihn nicht, steht das jetzt in der Statuszeile. In den OPTIONEN steht dazu, dass er wie der EQ etwa 30–50 ms Verzögerung hat.

### Neu in 5.12 – Bass-Boost
- **Bass-Boost** (Standard aus): Taste **BASS** am MASTER neben GEHÖRSCHUTZ – mehr Bass für Musik, Filme und Spiele. Rechtsklick: Stärke (+4 bis +12 dB) und Kanäle; Sprach-Kanäle sind zuerst ausgenommen. Gegen Übersteuern wird der Kanal etwas leiser (abschaltbar). Auch als Tastenkürzel und Kopfleisten-Taste. OPTIONEN → Ton → „Bass-Boost (Taste BASS)“.

![Taste BASS am MASTER](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/bass-boost.png)

### Neu in 5.11 – Stream-Check, ZG01 im Ducking, Akku-Sparmodus
- **Stream-Check** (Standard aus): ein Klick vor dem Live-Gehen – Mikro stumm? ZG01-Mikro im Stream stumm? Stream-Mix oder Kanal stumm? Ducking, Nacht-Modus? Mikro still oder Stream-Mix übersteuert? Jeder Punkt mit Knopf zum Beheben; auf Wunsch automatisch beim Start von OBS oder wenn der Stream in OBS losgeht. OPTIONEN → Fenster & Verbindungen → „Stream-Check“.
- **ZG01 im Ducking** (Standard aus): GAME und/oder VOICE am ZG01 gehen beim Ducking mit runter und danach zurück. OPTIONEN → Fenster & Verbindungen → ZG01.
- **Akku-Sparmodus** (Standard aus): auf Akku weniger Bilder pro Sekunde und keine Leucht-Effekte, am Netzteil wieder alles wie eingestellt. OPTIONEN → Allgemein.
- **„Nur Geändertes“** links unten in den OPTIONEN: zeigt nur, was vom Standard abweicht – mit „Auf Standard zurück“ per Rechtsklick.

![Stream-Check](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/stream-check.png)

### Neu in 5.10 – Gleichschritt überall und schneller starten
- **Gleichschritt überall** (Standard an): Spektrum (auch hinter den Kanälen, WLED, Wallpaper), großes VU-Fenster, Stereo-Bild, Oszilloskop und RGB-Beleuchtung laufen mit derselben Verzögerung wie die Ausgänge – alles zuckt im selben Moment. Schalter: OPTIONEN → Leuchten & Anzeigen → „Auch Spektrum, VU-Fenster und Stereo-Bild“.
- **Schneller starten** (Standard an): Startprofil – Windows übersetzt beim nächsten Start vorab auf den anderen Prozessorkernen (wirkt ab dem zweiten Start). Das Symbol im Infobereich kommt erst nach dem ersten Bild. Schalter: OPTIONEN → Allgemein → „Schneller starten“.
- **Startzeit in der Bild-Statistik** unter START – mit den Abschnitten und ob das Startprofil geholfen hat.

### Neu in 5.9.2 – ZG01-Pegel ohne Nachlauf
- **ZG01-Pegel sofort** (Standard an): MIC, VOICE, GAME und Kopfhörer springen mit dem Windows-Pegel desselben Kanals an. Mischpult misst laufend Abstand und Lautstärke; was nur am ZG01 ankommt, zeigt weiter der ZG01-Pegel.
- Schalter: OPTIONEN → Fenster & Verbindungen → ZG01 → „ZG01-Pegel sofort“.

### Neu in 5.9 – ZG01 in Meterbridge und Studio-Leiste
- **ZG01 in der Meterbridge**: rotes MUTE und ein Stream-Licht (rot = geht in den Stream, Ring mit Strich = im Stream stumm) über jeder ZG01-Spalte.
- **ZG01 in der Studio-Leiste**: je Kanal (MIC, VOICE, GAME, Kopfhörer) Pegel, M-Taste und Stream-Licht zum Umschalten; Klick auf den Namen springt zum Zug.
- Beides zuerst aus: OPTIONEN → Fenster & Verbindungen → ZG01 – oder (5.9.1) einfach **Rechtsklick auf einen ZG01-Zug** → „In der Studio-Leiste zeigen“ / „MUTE und Stream-Licht in der Meterbridge“.

![ZG01 in Meterbridge und Studio-Leiste](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/zg01-bridge-leiste.png)

### Neu in 5.8.3 – ZG01-Pegel laufen flüssig
- **ZG01-Pegel weich** (Standard an): Mischpult merkt sich jede Messung des ZG01 mit ihrer Zeit und zeigt in jedem Bild den passenden Zwischenwert – keine Treppen mehr, die ZG01-Züge laufen so flüssig wie die anderen. Dafür ein paar Millisekunden später (steht bei OPTIONEN → Fenster & Verbindungen → „Zustand“).
- Am besten mit **ZGDeck 0.19.2** – das schickt jede Messung sofort mit genauer Zeit. Mit älteren ZGDeck-Versionen wird es auch schon ruhiger.
- Abschaltbar: OPTIONEN → Fenster & Verbindungen → „ZG01-Pegel weich“.

### Neu in 5.8.2 – Ausgänge hängen nicht mehr hinterher
- **Pegel im Gleichschritt** gleicht jetzt auch aus, wenn die Ausgänge hinter den Kanälen herhängen (mit EQ geht der Ton erst durch den Mischer) – bis 250 ms in beide Richtungen. Einschalten: OPTIONEN → Allgemein → „Pegel im Gleichschritt“.
- Bild-Statistik → PEGEL schreibt „… ms früher“ oder „… ms später“.

### Neu in 5.8.1 – Pegel laufen zusammen
- **Pegel im Gleichschritt** (Standard aus): misst, wie viel später Kanäle und ZG01 als die Ausgänge laufen, und zeigt die schnelleren Pegel so viel später – alle laufen zusammen.
- **ZG01-Pegel lückenlos** (höchste Spitze seit dem letzten Bild) und **nicht doppelt verzögert** durch „Pegel an den Ton anpassen“.
- **ZGDeck-Nachrichten zeichnen nur den geänderten ZG01-Zug neu** statt alle.
- **Bild-Statistik → PEGEL**: Quellen, ZGDeck-Takt, Abstand der Pegel.

### Neu in 5.8 – Sparsamer zeichnen und Leistungsanzeige
- **Nur Geändertes neu zeichnen**: Maus über Tasten/Fader und dB-Wert beim Ziehen zeichnen nur noch diese Stelle neu – rund dreimal schneller, sieht gleich aus.
- **Studio-Leiste als fertiges Bild** – etwa fünfmal schneller.
- **Weniger Speicher-Müll** pro Bild (Pinsel, Stifte, Formen, Verläufe, Schriften, Puffer werden wiederverwendet) – seltener Aufräumen, weniger Ruckler.
- **Leistungsanzeige**: Die Bild-Statistik zeigt, wo die Zeit hingeht (Züge, Meterbridge, Leisten, langsamster Zug, Speicher, Müll pro Sekunde, Aufräumen, Startzeit) – mit Kopier-Knopf.
- **Extras zum Sparen** (zuerst aus): bei Stille weniger Bilder, verdecktes Pult nicht zeichnen, Speicher freigeben, wenn versteckt.
- Alles abschaltbar: OPTIONEN → Allgemein → „Sparsamer zeichnen“.

![Sparsamer zeichnen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/sparsamer-zeichnen.png)

### Neu in 5.7 – Mehr Yamaha ZG01 im Pult
- **Zug „ZG01 FX“** (Effekte & Szenen, braucht ZGDeck ab 0.19.1): Effekt aus ZGDeck wählen und an/aus, Szenen 1–16 laden (Bank A–D), Stimm-Verwandler / Radio / Hall einzeln, Fader = Hall-Anteil, Pegel = Mikro nach den Effekten.
- **Im Stream stumm** für ZG01 MIC, VOICE und GAME (Rechtsklick) – nur im Stream-Mix, der Kopfhörer bleibt.
- Einschalten: OPTIONEN → Fenster & Verbindungen → „ZG01: Effekte & Szenen“.

![ZG01 FX](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/zg01-fx.png)

### Neu in 5.6 – Züge selbst gestalten, Fenster „Alle Züge“ und flüssigere Fader
- **Zug bearbeiten**: Name, Farbe, Icon und Beschreibung für jeden Zug – Kanäle, Gruppen, Mikro, Ausgänge, MASTER, Stream, ZG01. Öffnen über ✎ oder Doppelklick in der Liste, im Fenster „Alle Züge“ oder per Rechtsklick → „Bearbeiten …“.
- **Icons**: 19 fertige Symbole – im Namensschild, in der Liste und in der Meterbridge.
- **Fenster „Alle Züge“**: die Liste groß, mit Beschreibungen, zum Verschieben, Ein-/Ausblenden und Bearbeiten (⤢ oben rechts in der Liste oder OPTIONEN → „Alle Züge …“).
- **Liste auf- und zuklappen** (EINGÄNGE / AUSGÄNGE).
- **Flüssiger**: beim Fader-Ziehen fährt nur die Kappe mit statt den ganzen Zug neu zu zeichnen, Lautstärke höchstens alle 15 ms an Windows, Gruppen und Maus-Hover sparsamer.

![Zug bearbeiten](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/zug-bearbeiten.png)

![Alle Züge](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/alle-zuege.png)

### Neu in 5.5 – Ausgänge sortieren, Liste aller Züge und Beschreibungen
- **Ausgänge verschieben wie die Kanäle**: Namensschild packen und ziehen – Geräte, MASTER, Stream, Mikro und die ZG01-Züge, alle untereinander. Oder Rechtsklick → „Nach links/rechts schieben“. Die Reihenfolge bleibt gespeichert.
- **ANSICHT in der Studio-Leiste**: ALLE, EINGÄNGE oder AUSGÄNGE – nur die Ausgänge bekommen dann das ganze Pult.
- **Liste aller Züge** in der Studio-Leiste: Klick zeigt den Zug im Pult, das Auge blendet ihn aus und ein, Ziehen verschiebt ihn, Rechtsklick: Beschreibung und mehr.
- **Beschreibung für jeden Zug** – eine Zeile ganz unten, wie Klebeband am Pult („Fader = Chat im Kopfhörer“). „Vorschläge eintragen“ füllt alle auf einmal. Erscheint erst, wenn ein Zug eine hat.
- **ZG01-Züge wie die anderen Ausgänge**: Gerät, Zustand als Taste, VU-Meter, DIM, MITHÖREN, KH/LS-Tasten, SIG/PEAK und Beschreibung.
- Alles abschaltbar (OPTIONEN → Kanäle & Ausgänge und → Studio-Oberfläche).

![Liste aller Züge und Beschreibungen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/zuege-liste.png)

![Nur die Ausgänge](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/nur-ausgaenge.png)

### Neu in 5.4.1 – Mischpult-Kanäle in ZGDeck
- ZGDeck (ab 0.18) zeigt alle Kanäle des Mischpults in seinem Pult – Fader, MUTE, SOLO, Farben und Pegel, live in beide Richtungen. Dafür die „Offene Schnittstelle“ einschalten (OPTIONEN → Fenster & Verbindungen). Neu in der Schnittstelle: `…/api/v1/mix`.

### Neu in 5.4 – Yamaha ZG01 im Pult
- Mit Yamaha ZG01 und ZGDeck: eigener ZG01-Bereich bei den Ausgängen – Mikro mit ON AIR/STUMM, Selbst-Hören, Voice und Game im Kopfhörer, Kopfhörer/Lautsprecher, mit Pegeln. OPTIONEN → Fenster & Verbindungen → „ZG01 (ZGDeck)“. Zuerst aus.

### Neu in 5.3.1 – Studio-Leiste passend zum Design
- Die Studio-Leiste ist nicht mehr fest blau, sondern passt sich dem Design an: Hintergrund wie die Kanalzüge, Tasten wie die Knöpfe im Pult, leuchtende Tasten in der Akzentfarbe, die Anzeige wie die Displays.
- Abschaltbar: OPTIONEN → Studio-Oberfläche → „Studio-Leiste in Design-Farben“.

![Studio-Leiste in Design-Farben](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-designfarben.png)

### Neu in 5.3 – Szenen-Vorlagen, eigene Studio-Leiste und Replay
- **Fertige Szenen-Vorlagen**: **Zocken**, **Streamen**, **Musik hören**, **Film-Abend**, **Meeting & Telefon**, **Nachts leise**, **Konzentriert arbeiten**. Sie stellen sich selbst auf deine Kanäle ein und zeigen vorher, was passiert. Ein Klick legt die Szene an (SZENEN → „Fertige Szenen-Vorlagen …“).
- **Einrichtungs-Assistent fragt „Wofür nutzt du den PC?“** und stellt Ducking-Vorlage und Szenen gleich ein – dazu „Wie willst du bedienen?“ (klassisch, Studio-Look, Touch).
- **Studio-Leiste selbst bauen**: Bausteine ordnen, eigene Tasten (Szene, Sound, Kanal stumm, Regel, Ducking-Vorlage), Leiste links oder rechts. Rechtsklick auf eine freie Stelle der Leiste.
- **Ducking-Vorlagen überall**: Handy-Fernbedienung, neue Stream-Deck-Taste „Ducking-Vorlage“, Home Assistant (Auswahl).
- **Replay** (zuerst aus, OPTIONEN → Ton → Replay): hält immer die letzten 30 Sekunden Ton fest (15 s bis 2 min, auf Wunsch mit Mikro). REPLAY drücken = Clip als MP3 gespeichert und in der Zwischenablage – **Strg+V in Discord**. Taste, Tastenkürzel, Stream Deck (neue Taste „Replay“), Handy, Home Assistant, Schnittstelle.
- Stream Deck: neue Tasten „Ducking-Vorlage“ und „Replay“ – nach dem Update in OPTIONEN einmal „Plugin installieren …“ klicken.

![Szenen-Vorlagen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/szenen-vorlagen.png)

![Studio-Leiste anpassen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-leiste-anpassen.png)

### Neu in 5.2.1 – Studio-Look ohne doppelte Leiste
- Mit der **Studio-Oberfläche** ist die **Leiste oben weg** – Szenen, DUCKING und ZURÜCK standen ja schon rechts. Das Pult hat dadurch mehr Platz.
- Was nur oben war, steht jetzt rechts in der Studio-Leiste: **Musik-Tasten** (Klick auf die Anzeige = Play/Pause), **AUFNAHME**, **NACHT**, **OPTIONEN** (Rechtsklick: Schnellmenü) und **„⋯“** mit Mini-Ansicht, Uhr und Sleep-Timer, Musik-Menü, Sperren, Bild vom Pult und deinen eigenen Tasten.
- Abschaltbar: OPTIONEN → Studio-Oberfläche → „Leiste oben ausblenden“ – oder „⋯“ → „Leiste oben wieder zeigen“. Mit „Eigene Titelleiste“ kommt ohne Leiste oben die normale Windows-Titelleiste zurück.

![Studio-Look ohne Leiste oben](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-ohne-leiste.png)

### Neu in 5.2 – Ducking für Einsteiger
- **Fertige Ducking-Vorlagen** mit Namen und Erklärung: **Discord & Musik**, **Zocken mit Freunden**, **Streamen & Aufnehmen**, **Telefonieren & Meetings**, **Film & Serie**, **Ganz sanft**, **Fast stumm**. Mischpult erkennt deine Kanäle am Namen (CHAT, MUSIK, SPIEL, BROWSER …) oder an den Apps darin (Discord, Spotify, Chrome …) und zeigt vorher, was passiert – z. B. „CHAT → SPIEL, MUSIK“.
- Ein Klick stellt das Ducking ein. **„Halten = anhören“** lässt dich hören, wie leise es wird, **„Wie vorher“** holt die alte Einstellung zurück.
- Zu finden unter **OPTIONEN → Automatik → Ducking**, im **Ducking-Fenster** unten links („Fertige Vorlagen …“ – erst mit OK übernommen) und per **Rechtsklick auf DUCKING**. Schnittstelle: `…/api/v1/duck/preset/zocken`.
- Eigene Ducking-Vorlagen lassen sich **umbenennen**.
- Die fertigen Vorlagen sind gleich da (sie ändern nichts von selbst), abschaltbar unter OPTIONEN → Automatik → „Fertige Ducking-Vorlagen“.

![Fertige Ducking-Vorlagen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/ducking-vorlagen.png)

### Neu in 5.1.1
- Design **„Digitalpult“** überarbeitet: Die Züge heben sich vom dunklen Grund ab und haben sichtbare Kanten, die Drehknöpfe sind hellgrau mit weißem Zeiger (vorher fast unsichtbar schwarz auf schwarz).

### Neu in 5.1
Alles einzeln schaltbar und zuerst aus:
- **Regeln können mehr** (OPTIONEN → Automatik → Regeln): bis zu fünf Aktionen pro Regel („＋ UND …“), **„nur wenn …“** (Spiel läuft, Uhrzeit von–bis, Mo–Fr, Wochenende), neue Auslöser **„Nur per Taste“** (Tastenkürzel, Stream Deck, Schnittstelle, Home Assistant), **PC gesperrt/entsperrt**, **Kopfhörer-Akku unter …**, **langsame Übergänge** von 5 Sekunden bis 30 Minuten.
- **Verlauf nach einem Neustart behalten** und **A/B-Vergleich** (OPTIONEN → Steuerung): zwei Stände merken und per Klick wechseln – Taste A/B oben, in der Studio-Leiste, per Tastenkürzel und Schnittstelle.
- **Studio-Leiste**: **EDIT** (große EQ-Kurve), **EBENE** (alle, Kanäle, Gruppen), **A/B**, **große Tasten für Touchscreens**.
- **Gast-Code** für die Fernbedienung: nur zuschauen, nur Musik oder Kanäle regeln.
- **Home Assistant per MQTT** (OPTIONEN → Fenster & Verbindungen): meldet sich selbst an – Kanäle als Regler und Schalter, Ausgang, Szene, DUCKING, „Läuft gerade“, Knöpfe. Braucht einen MQTT-Broker (z. B. Mosquitto-Add-on).
- **Companion-Rückmeldung**: Werte als Custom Variables (`mp_musik_db`, `mp_musik_mute`, `mp_scene` …) an Companion.
- **Stream Deck**: neue Taste **„Regel“** – nach dem Update einmal **„Plugin installieren …“** klicken.

![Regeln mit mehreren Aktionen](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/regeln51.png)

### Neu in 5.0 – das große Update
Alles ist zuerst aus. Nach dem Update erscheint einmal eine kurze **Tour**, in der du jede Neuheit gleich einschalten kannst (später: OPTIONEN → Allgemein → „Tour zu 5.0“).
- **Studio-Oberfläche am PC** – das Pult wie die Studio-Ansicht am Tablet, direkt im Mischpult-Fenster (ohne Browser): Studio-Leiste rechts mit Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING und ALLE STUMM, dazu das neue Design **„Digitalpult“**. OPTIONEN → Aussehen.
- **Rückgängig und Verlauf** – **Strg+Z** / **Strg+Y**, Verlauf mit **Strg+H**: jede Änderung mit Uhrzeit und Quelle (PC, Handy, Studio-Fenster, Stream Deck, Schnittstelle, Regel), „Zurück hierhin“. Auch als Taste ↶ oben, im Studio-Pult und auf dem Stream Deck. OPTIONEN → Steuerung.
- **Live-Verbindung** – Handy, Studio-Fenster und Stream Deck bekommen jede Änderung sofort geschickt statt nachzufragen. OPTIONEN → Fenster & Verbindungen.
- **Offene Schnittstelle** – Web-Adressen für **Bitfocus Companion, Touch Portal, Streamer.bot, Home Assistant** & Co., z. B. `…/api/v1/channel/MUSIK/mute`. Nur mit Schlüssel, nur dieser PC oder das Heimnetz, auf Wunsch „Nur lesen“, Anleitung mit Beispielen. OPTIONEN → Fenster & Verbindungen.
- **Regeln „Wenn … dann …“** – Auslöser: App startet/endet, Uhrzeit, Kanal spielt/ist still, Ausgang wird Standard, Szene wird geladen. Aktionen: Szene, MUTE, Lautstärke, DUCKING, Ausgang, Mute-Gruppe, Musik, Hinweis – auf Wunsch „danach wieder wie vorher“. OPTIONEN → Automatik.
- **Stream Deck: Kanal-Ordner** – Druck auf eine Pegel-Taste: die Mischpult-Tasten der Seite werden zum Ordner für diesen Kanal (ZURÜCK, MUTE, LEISER, LAUTER, SOLO, 0 dB, EQ, COMP). Neue Taste **„Rückgängig“**. Nach dem Update einmal **„Plugin installieren …“** klicken.

![Studio-Oberfläche](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-oberflaeche.png)

![Kanal-Ordner am Stream Deck](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/streamdeck-ordner.png)

### Neu in 4.9.1 – schönere Stream-Deck-Tasten mit Pegel
- Tasten werden **live gezeichnet**: Kanalname in der Kanalfarbe, Symbol und unten der **Pegel** (wie laut der Kanal gerade spielt).
- **Lautstärke-Taste** mit großem Wert, Fader und Pegel; **Drehregler** (Stream Deck +) mit Name, Wert, Fader und Pegel.
- Neue Taste **„Pegel (wie laut)“** – links/rechts als große LED-Anzeige, drücken = MUTE.
- **DUCKING** zeigt groß, **welcher Kanal auslöst** (in seiner Farbe) und **wie viel leiser** es wird.
- Nach dem Update im Mischpult einmal **„Plugin installieren …“** klicken.

### Neu in 4.9 – Stream Deck
- Eigenes **Plugin für die Stream-Deck-Software** von Elgato: Unter OPTIONEN → Fenster & Verbindungen **„Stream Deck“** einschalten, dann **„Plugin installieren …“** – in der Stream-Deck-Software erscheint die Gruppe „Mischpult“.
- Tasten für **MUTE**, **SOLO**, **Lautstärke** (Taste oder **Drehregler beim Stream Deck +**), **Szene**, **DUCKING**, **Aufnahme**, **Mute-Gruppe**, **ALLE STUMM** und **Musik** – die Tasten zeigen live, was gerade an ist.
- Läuft nur auf diesem PC (127.0.0.1), keine Firewall-Freigabe. Stream-Deck-Software ab 6.5.

![Stream Deck](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/streamdeck.png)

### Neu in 4.8 – mehr fürs Studio-Pult
Sechs neue Schalter unter OPTIONEN → Fenster & Verbindungen → Fernbedienung, alle zuerst aus (im Studio-Fenster am PC ist alles dabei):
- **Aufnahme am Handy** – ● REC am Ausgang: Aufnahme am PC starten und stoppen, mit laufender Zeit.
- **Spektrum im EQ am Handy** – Taste **RTA**: Hinter der EQ-Kurve läuft live das Spektrum des Kanals mit.
- **Mute-Gruppen am Handy** – die Mute-Gruppen vom PC als Tasten in der Seitenleiste.
- **Szenen speichern am Handy** – den jetzigen Stand als neue Szene sichern oder eine Szene überschreiben.
- **Name und Farbe am Handy** – EDIT → KANAL.
- **Lautheit am Handy** – LUFS (Momentan, Kurzzeit, Integriert) mit Zielwert in PEGEL.
- Im Fenster „Fernbedienung“: Hinweis für Chrome auf Android („Geräte in der Nähe“ erlauben).

### Neu in 4.7 – Studio-Fenster am PC
- Die **Studio-Ansicht** (MIX, EDIT mit EQ-Kurve, PEGEL, Szenen, DUCKING, Musik-Tasten) als **eigenes Fenster hier am PC** – ohne Handy und auch, wenn die Fernbedienung aus ist.
- Einschalten unter OPTIONEN → Fenster & Verbindungen → **„Studio-Fenster am PC“** (zuerst aus), öffnen per Knopf, Rechtsklick auf OPTIONEN oder übers Taskleisten-Symbol.
- Läuft als App-Fenster von **Edge** oder **Chrome** ohne Adressleiste (F11 = Vollbild), nur auf diesem PC (127.0.0.1), keine Firewall-Freigabe nötig.
- Nach einem Neustart des Mischpults verbindet sich ein offenes Fenster von selbst wieder.

### Neu in 4.6 – das Tablet als Studio-Pult
Die Fernbedienung hat eine neue Ansicht **„Studio“** im Stil großer Digitalpulte – auf dem Tablet ist sie der Start (oben „Studio | Pult | Liste“).
- **MIX:** alle Kanalzüge mit Wert, Balance, MUTE, SOLO, Stereo-Pegel und Fader, rechts der Ausgang.
- **Seitenleiste:** Ebenen (Kanäle, Gruppen, Ausgänge), Szenen, DUCKING mit „wer löst aus“, ALLE STUMM.
- **EDIT** (Kanalnamen zweimal antippen): **EQ-Kurve zum Ziehen** mit LO, MID und HI, dazu EQ AN, RESET, COMP. **DYN** (Kompressor, Lautstärke-Ausgleich), **APPS** (jede App mit eigenem Fader), **STREAM**-Anteil.
- **PEGEL:** alle Kanäle und Ausgänge als große Stereo-Pegel.
- **Musik-Tasten** (zurück, Play/Pause, weiter) und oben im Display, was gerade läuft.
- Abschaltbar: „Studio-Ansicht fürs Tablet“ und „Musik-Tasten am Handy“ unter der Fernbedienung.

![Studio-Ansicht](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-mix.png)

![EDIT mit EQ-Kurve](https://raw.githubusercontent.com/D3rJan-Projekt/Mischpult/main/bilder/studio-edit.png)

### Zuletzt neu
- **4.6** – Studio-Ansicht fürs Tablet
- **4.5.2** – schmale Kanäle im Pult, Breite S, M, L
- **4.5.1** – alle Ausgänge, FEIN und Feineinstellung in 0,1-dB-Schritten
- **4.5** – Tablet als Mischpult: senkrechte Fader, EQ, PAN, SOLO und COMP

**Windows warnt?** Die EXE ist nicht digital signiert. Bei „Der Computer wurde durch Windows geschützt“: *Weitere Informationen → Trotzdem ausführen*. Meldet Defender einen Virus, ist das ein Fehlalarm – siehe README.

Voraussetzungen: Windows 10 (ab 2004) oder 11, .NET Framework 4.8 (schon in Windows enthalten).
