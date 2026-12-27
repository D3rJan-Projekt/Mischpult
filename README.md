<div align="center">

# Mischpult

**Der App-Mixer für Windows – jede App auf ihrem eigenen Fader, im Look eines echten Studiopults.**

made by **D3r_Jan** · Windows 10 / 11 · kostenlos

[![Neueste Version](https://img.shields.io/github/v/release/D3rJan-Projekt/Mischpult?label=Version&color=orange)](../../releases/latest)
[![Downloads](https://img.shields.io/github/downloads/D3rJan-Projekt/Mischpult/total?label=Downloads&color=brightgreen)](../../releases)

### [⬇ Mischpult.exe herunterladen](../../releases/latest)

![Mischpult](bilder/vorschau.png)

</div>

---

## Worum geht's?

Windows hat nur einen kleinen Lautstärkemixer. Das **Mischpult** macht daraus ein richtiges Pult: Du verteilst deine Apps auf Kanäle wie **SPIEL**, **CHAT**, **MUSIK** und **BROWSER** und regelst jeden Kanal mit Fader, EQ, Kompressor und Pegelanzeige – so wie an einem echten Mischpult im Studio.

- **Kein Treiber, keine Admin-Rechte.** Das Mischpult nutzt nur, was in Windows schon drin ist.
- **Eine einzige Datei.** EXE herunterladen, starten, fertig. Installieren geht mit einem Klick, ist aber kein Muss.
- **Alles ist abschaltbar.** Jede Funktion lässt sich einzeln ein- und ausschalten. Neue Funktionen sind erst einmal aus – nur reine Hilfen wie die fertigen Ducking-Vorlagen sind gleich da, und im Studio-Look ist die doppelte Leiste oben gleich weg.

## Neu in 5.16 – Fertige Pulte, Start mit Windows repariert

- **Fertige Pulte**: OPTIONEN → Aussehen → „Fertige Pulte“ oder Rechtsklick auf OPTIONEN. Acht Pulte als kleine Bilder (Klassiker, Studio Schwarz, Rundfunk Silber, Digitalpult bunt, Regie Blau, Champagner, Kanalfarben, Nachtschicht). Ein Klick stellt Metall, Kappen und Displays um, „Wie vorher“ führt zurück; danach lässt sich alles einzeln weiter ändern.
- **Behoben – Start mit Windows**: Startete Mischpult versteckt oder als Mini-Pult, liefen Start-Szene, Hintergrund-Rauschen, zweiter Ausgang, Gamepad, Mausrad am Symbol, heiße Ecke, Widget, Mini-Player und Schublade erst, wenn das große Fenster aufging – die Start-Szene stellte die Lautstärken dann plötzlich um. Jetzt läuft alles sofort. Die Start-Szene wartet dabei, bis ein Ausgabegerät da ist (höchstens 30 Sekunden).
- **Behoben – Ansichten**: Gespeicherte Ansichten merken sich jetzt alles, was man am Pult sieht, auch die Studio-Oberfläche und ihren Aufbau, ALLE / EINGÄNGE / AUSGÄNGE, die Reihenfolge der Ausgänge, ausgeblendete Züge und die ZG01-Anzeigen. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern.
- **Behoben – Mausrad am Symbol neben der Uhr**: Seit „Schneller starten“ (5.10) reagierte es nach einem normalen Start nicht mehr.

![Fertige Pulte](bilder/fertige-pulte.png)

## Neu in 5.15 – Dein Profipult selbst zusammenstellen

- **Metall und Kappen**: OPTIONEN → Aussehen, direkt unter „Profi-Look“. Metall wie Farbschema, Schwarz, Anthrazit, Silber, Blau oder Champagner; Faderkappen in Silber, Schwarz, Weiß oder in der Kanalfarbe. Die rote Kappe der Ausgänge lässt sich abschalten.
- **Farbige Displays** (Standard aus): Das Namensdisplay jedes Zugs leuchtet ganz in der Kanalfarbe, wie an großen Digitalpulten.
- **Blindplatten und Schriftzug** lassen sich abschalten; der Schriftzug kann auch dein eigener Text sein, zum Beispiel der Name deines Studios.
- **Mini-Pult und Schnell-Fenster** sehen im Profi-Look jetzt aus wie das große Pult: Metall, Displays, Fader-Kappen, LED-Pegel (abschaltbar). Das Mini-Pult braucht dabei in der Messung nur noch etwa ein Zehntel der Zeichenzeit.
- **Behoben – ZG01 beim versteckten Start**: Startete Mischpult versteckt oder als Mini-Pult, wurde das ZG01 erst beim Öffnen des großen Fensters verbunden. Jetzt sofort.
- **Behoben – Ansichten mit Profi-Look**: Gespeicherte Ansichten merken sich jetzt auch den Profi-Look. Ältere Ansichten einmal mit „Überschreiben mit jetziger“ neu speichern.

![Pult-Varianten](bilder/pult-varianten.png)

![Mini-Pult im Pult-Look](bilder/mini-pult.png)

## Neu in 5.14.2 – Profi-Look läuft flüssig

- **Behoben – Pegel stockten im Profi-Look**: War die Pultlampe aus (im Profi-Look ist sie das immer), hielt Mischpult sie viermal pro Sekunde für geändert und zeichnete jedes Mal das ganze Pult neu. Das traf auch jedes andere Design mit ausgeschalteter Lampe. Jetzt wird nur noch gezeichnet, was sich wirklich ändert – in der Messung sinkt die Zeichenzeit im Profi-Look auf etwa ein Viertel bis ein Drittel, das langsamste Bild braucht 5 statt 18 ms.

## Neu in 5.14.1 – Pegel nie mehr hinter dem Ton

- **Behoben – alle Pegel liefen hinter dem Ton her**: Mit „Pegel im Gleichschritt“ warteten alle Pegel auf den langsamsten. Mit einem ZG01 (Pegel über ZGDeck) hingen dadurch Kanäle, Ausgänge, Spektrum und VU-Fenster bis zu 250 ms hinterher. Jetzt geben die Ausgänge den Takt vor und warten nie; nur Kanäle, die vor dem Ton kommen, warten kurz (höchstens 120 ms).
- **ZG01-Züge fallen sofort mit ab**, wenn der Ton aufhört – vorher hielt der ältere Wert aus ZGDeck den Balken noch oben.
- **Alle Pegel sofort** (neuer Schalter, Standard aus): übergeht jede Verzögerung und jeden Nachlauf, auch langsamen Rücklauf und Mittelwert; deine Einstellungen bleiben gemerkt. OPTIONEN → Leuchten & Anzeigen → Pegel oder Rechtsklick auf OPTIONEN.
- **Gleichschritt: auf den spätesten warten** (Standard aus): das alte Verhalten bis 5.14. Die Bild-Statistik zeigt unter PEGEL, was gerade absichtlich später kommt.

## Neu in 5.14 – Profi-Look wie ein echtes Pult

- **Profi-Look „Pult“**: Der Profi-Look sieht jetzt aus wie echte Hardware – pulverbeschichtetes Metall mit feinen Rillen zwischen den Zügen, oben in jedem Zug ein eingelassenes Display mit Namen und Apps, Tasten mit Leuchtbalken (MUTE und SOLO leuchten ganz), Drehregler mit Lichtkranz, hohe silberne Fader-Kappen (am MASTER rot), eine durchgehende Pegelbrücke hinter schwarzem Glas und verschraubte Blindplatten, wo kein Zug steckt. Das Farbschema macht das Metall dunkel, blau oder graphitgrau; helle Designs werden ein hellgraues Pult. Schalter (Standard aus): OPTIONEN → Aussehen → „Profi-Look“ oder Rechtsklick auf OPTIONEN.
- **Art: Pult oder Flach**: Direkt darunter wählst du zwischen der neuen Hardware-Optik und der flachen Optik aus 5.13. Hattest du den Profi-Look schon an, ist jetzt „Pult“ eingestellt.

![Profi-Look „Pult“](bilder/profi-pult.png)

## Neu in 5.13 – Profi-Look

- **Profi-Look** (Standard aus): ruhig wie an einem großen Studiopult – flache, neutrale Flächen, klare Schrift, schmale Faderkappen, die keine Zahlen mehr verdecken. Die Kanalfarbe steht nur noch als Kante, Nummer und Strich auf dem Fader; hell leuchtet nur, was wichtig ist (MUTE, SOLO, PEAK). Ohne Pultlampe, bunten Rand, Leuchtspuren und Saison-Deko. Legt sich über jedes Design: Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell. Aus = alles genau wie vorher. Schalter: OPTIONEN → Aussehen → „Profi-Look“ oder Rechtsklick auf OPTIONEN.
- **Behoben**: Im hellen Design waren die Namen in der Züge-Liste der Studio-Leiste nicht zu lesen.

![Profi-Look](bilder/profi-look.png)

## Neu in 5.12.1 – Korrekturen

- **ZG01 im Ducking**: Sprach jemand kurz nach einer Pause weiter, konnte der ZG01-Regler nach und nach leiser werden – jetzt kommt er immer genau auf den alten Wert zurück. Nach einem Absturz klappt das Zurückstellen auch, wenn das ZG01 erst später verbunden ist.
- **Bass-Boost**: Kann Windows ihn nicht, steht das jetzt in der Statuszeile. In den OPTIONEN steht dazu, dass er wie der EQ etwa 30–50 ms Verzögerung hat.

## Neu in 5.12 – Bass-Boost

- **Bass-Boost** (Standard aus): Neben GEHÖRSCHUTZ am MASTER eine Taste **BASS** – ein Klick, und Musik, Filme und Spiele bekommen mehr Bass (Tiefen bis 120 Hz, wie der Bass-Regler im EQ). Rechtsklick auf BASS: Stärke (leicht +4, mittel +6, stark +9, extra +12 dB) und für welche Kanäle. Sprach-Kanäle (die das Ducking auslösen, z. B. CHAT) sind zuerst ausgenommen, damit Stimmen nicht dröhnen. Damit laute Stellen nicht verzerren, wird der Kanal um die Hälfte der Anhebung leiser (abschaltbar). Auch als Tastenkürzel „Bass-Boost an/aus“, als eigene Taste in der Kopfleiste, über MIDI, im Schnellmenü, im Infobereich und in der Befehlssuche. Braucht wie der EQ Windows 10 Version 2004 oder neuer. Schalter: OPTIONEN → Ton → „Bass-Boost (Taste BASS)“.

![Taste BASS am MASTER](bilder/bass-boost.png)

## Neu in 5.11 – Stream-Check, ZG01 im Ducking, Akku-Sparmodus

- **Stream-Check** (Standard aus): Vor dem Live-Gehen ein Klick – ist das Mikro stumm? Geht das ZG01-Mikro in den Stream (oder ist es dort stumm)? Ist der Stream-Mix stumm, ein Kanal stumm, Ducking an, der Nacht-Modus an? Kommt vom Mikro nichts an oder übersteuert der Stream-Mix (die letzten 10 Sekunden)? Wichtiges steht oben, jeder Punkt hat einen Knopf zum Beheben, das Fenster läuft live. Zu finden in der Studio-Leiste (mit Zahl, wenn etwas nicht passt), im Schnellmenü (Rechtsklick auf OPTIONEN), unter „⋯“, im Infobereich und in der Befehlssuche. Auf Wunsch **automatisch**, wenn OBS (oder Streamlabs, Twitch Studio, XSplit) startet oder der Stream in OBS losgeht – dann kommt das Fenster nur, wenn etwas nicht passt. Schalter: OPTIONEN → Fenster & Verbindungen → „Stream-Check“.
- **ZG01 im Ducking** (Standard aus): Spricht jemand, gehen auch GAME und/oder VOICE am ZG01 mit runter (Kopfhörer-Mix, über ZGDeck) – etwas, deutlich oder stark – und danach wieder auf den alten Wert. Drehst du währenddessen selbst am ZG01, bleibt es dabei; stürzt das Pult beim Ducking ab, stellt der nächste Start die Regler zurück. Schalter: OPTIONEN → Fenster & Verbindungen → ZG01 → „ZG01 im Ducking“.
- **Akku-Sparmodus** (Standard aus): Am Laptop auf Akku – oder nur, wenn Windows-Energiesparen an ist – zeichnet das Pult weniger Bilder pro Sekunde (30, 20 oder 45), spart die Leucht-Effekte und nutzt Stille-Sparen und Verdeckt-Pause mit. Am Netzteil ist wieder alles wie eingestellt; Ton, Ducking und Push-to-Talk laufen normal weiter. Schalter: OPTIONEN → Allgemein → „Akku-Sparmodus“.
- **„Nur Geändertes“ in den OPTIONEN** (gleich an, ändert selbst nichts): Links unten ein Schalter – jede Seite und die Suche zeigen dann nur, was anders ist als beim ersten Start, mit dem Standardwert dabei; links an den Seiten steht, wie viel dort geändert ist. Rechtsklick auf eine Einstellung: „Auf Standard zurück“; oben „Alles hier auf Standard“ (vorher wird gesichert).

![Stream-Check](bilder/stream-check.png)

## Neu in 5.10 – Gleichschritt überall und schneller starten

- **Gleichschritt überall** (Standard an): Was direkt vom Ton kommt und nicht über einen Zug läuft, war bisher schneller als die Pegel – das Spektrum (oben, hinter den Kanälen, auf WLED und als Wallpaper), das große VU-Fenster, das Stereo-Bild (Goniometer), das Oszilloskop und die RGB-Beleuchtung. Jetzt bekommen sie genau dieselbe Verzögerung wie die Ausgänge („Pegel an den Ton anpassen“ plus „Pegel im Gleichschritt“) – alles zuckt im selben Moment. Schalter: OPTIONEN → Leuchten & Anzeigen → „Auch Spektrum, VU-Fenster und Stereo-Bild“.
- **Schneller starten** (Standard an): Den größten Teil der Startzeit übersetzt .NET das Programm Stück für Stück. Mit Startprofil merkt sich Windows, welche Teile gebraucht werden, und übersetzt sie beim nächsten Start schon vorab auf den anderen Prozessorkernen – wirkt ab dem zweiten Start (nach einem Update einmal neu). Das Symbol im Infobereich kommt erst, wenn das Pult zu sehen ist. Das Profil liegt nur auf diesem PC (nie in der Cloud). Schalter: OPTIONEN → Allgemein → „Schneller starten“.
- **Startzeit in der Bild-Statistik**: unter START steht, wie lange es bis zum ersten Bild gedauert hat und wofür (Einstellungen, Pult bauen, sichtbar, erstes Bild) – und ob das Startprofil schon geholfen hat.

## Neu in 5.9.2 – ZG01-Pegel ohne Nachlauf

- **ZG01-Pegel sofort** (Standard an): Die ZG01-Pegel kommen über ZGDeck und liefen sichtbar hinter den anderen her. Denselben Ton gibt es am PC früher – am Windows-Gerät des ZG01 (Lautsprecher = GAME, Voice = VOICE, Mikrofon = MIC). Mischpult misst laufend, wie viel später und wie viel leiser der ZG01-Pegel ist, und lässt MIC, VOICE, GAME und Kopfhörer sofort mit anspringen. Was nur am ZG01 ankommt (Line-In, Konsole …), zeigt weiter der ZG01-Pegel. Nach Regler- oder Lautstärke-Änderung wird ein paar Sekunden neu gemessen.
- Schalter: OPTIONEN → Fenster & Verbindungen → ZG01 → „ZG01-Pegel sofort“ (dort steht auch, was gerade gemessen ist); in der Bild-Statistik unter PEGEL.

## Neu in 5.9 – ZG01 in Meterbridge und Studio-Leiste

- **ZG01 in der Meterbridge**: Über jeder ZG01-Spalte steht rechts neben dem Namen ein rotes **MUTE**, wenn der Kanal stumm ist, und ein **Stream-Licht** – rot = geht in den Stream, Ring mit Strich = im Stream stumm. Beim Zeigen auf die Spalte steht es auch als Text.
- **ZG01 in der Studio-Leiste**: neuer Baustein „ZG01“ in der Leiste rechts – je Kanal (MIC, VOICE, GAME, Kopfhörer) eine Zeile mit **eigenem Pegel**, **M-Taste** (stumm an/aus) und **Stream-Licht** (Klick: im Stream stumm an/aus). Klick auf den Namen springt zum Zug. Steht hinter den Szenen und lässt sich in der eigenen Leisten-Reihenfolge verschieben.
- Bewegen sich nur die ZG01-Pegel, zeichnet die Studio-Leiste nur diese neu – die Liste aller Züge bleibt stehen.
- Beides ist zuerst aus: OPTIONEN → Fenster & Verbindungen → ZG01 → „ZG01 in der Meterbridge“ und „ZG01 in der Studio-Leiste“ – seit 5.9.1 auch per **Rechtsklick auf einen ZG01-Zug** (ist die Meterbridge aus, geht sie gleich mit an) oder Rechtsklick auf eine freie Stelle der Studio-Leiste.

![ZG01 in Meterbridge und Studio-Leiste](bilder/zg01-bridge-leiste.png)

## Neu in 5.8.3 – ZG01-Pegel laufen flüssig

- **ZG01-Pegel weich** (Standard an, behebt ruckelnde ZG01-Pegel): Das ZG01 misst seltener, als Mischpult zeichnet, und die Messungen kommen unregelmäßig an – deshalb liefen die ZG01-Züge in Treppen. Jetzt merkt sich Mischpult jede Messung mit ihrer Zeit und zeigt in jedem Bild den passenden Zwischenwert. Dafür laufen sie ein paar Millisekunden später; wie viel, steht bei OPTIONEN → Fenster & Verbindungen → „Zustand“.
- Am besten mit **ZGDeck 0.19.2**: Das schickt jede Messung des ZG01 sofort mit genauer Messzeit statt 30-mal pro Sekunde geglättet. Mit älteren ZGDeck-Versionen wird es auch schon ruhiger.
- Ausschalten: OPTIONEN → Fenster & Verbindungen → „ZG01-Pegel weich“ (dann wie bis 5.8.2).

## Neu in 5.8.2 – Ausgänge hängen nicht mehr hinterher

- **Pegel im Gleichschritt** gleicht jetzt auch den häufigsten Fall aus: Mit EQ geht der Ton erst durch den Mischer, dann zucken die Ausgänge spürbar nach den Kanälen. Mischpult misst den Abstand (bis 250 ms, in beide Richtungen) und zeigt die Kanäle genau so viel später – Eingang und Ausgang laufen zusammen. Einschalten: OPTIONEN → Allgemein → „Pegel im Gleichschritt“.
- Die Bild-Statistik schreibt unter PEGEL jetzt „… ms früher“ oder „… ms später“.

## Neu in 5.8.1 – Pegel laufen zusammen

- **Pegel im Gleichschritt** (OPTIONEN → Allgemein, bei „Kanal-Pegel so schnell wie die Ausgänge“; Standard aus): Ausgänge und Mikro misst Windows am Gerät, die Kanäle kommen aus einer Messung der Apps, die ZG01-Züge über ZGDeck. Mischpult misst laufend, wie weit sie auseinander liegen, und zeigt die früheren Pegel genau so viel später – dann laufen alle zusammen.
- **ZG01-Pegel lückenlos**: Kommen zwischen zwei Bildern mehrere Pegel von ZGDeck, zählt die höchste Spitze (wie bei den Windows-Pegeln).
- **ZG01-Pegel nicht doppelt verzögert**: „Pegel an den Ton anpassen“ (Funk/Bluetooth) verzögert die ZG01-Züge nicht mehr zusätzlich. Schalter „ZG01-Pegel auch verzögern“ = wie bis 5.8.
- **ZGDeck-Nachrichten zeichnen nur den geänderten Zug neu** statt jedes Mal alle ZG01-Züge.
- **Bild-Statistik → PEGEL**: woher die Pegel kommen, wie oft ZGDeck Pegel schickt und wie alt sie sind, und wie viel später Kanäle und ZG01 als die Ausgänge laufen – mit dem Kopier-Knopf zum Weitergeben.

## Neu in 5.8 – Sparsamer zeichnen und Leistungsanzeige

- **Nur Geändertes neu zeichnen**: Fährt die Maus über Tasten, Felder oder den Fader, wird nur diese Stelle des Zugs neu gezeichnet statt der ganze Zug – rund dreimal schneller. Genauso der dB-Wert beim Fader-Ziehen. Sieht gleich aus.
- **Studio-Leiste als fertiges Bild**: Die Leiste rechts wird einmal gezeichnet und dann nur noch hingesetzt; neu gezeichnet wird nur die Liste der Züge oder was sich wirklich ändert – etwa fünfmal schneller.
- **Weniger Speicher-Müll**: Pinsel, Stifte, runde Formen, Farbverläufe, Schriften und Puffer werden wiederverwendet statt bei jedem Bild neu angelegt – .NET muss seltener aufräumen, das vermeidet kurzes Ruckeln. Dazu schickt die Meterbridge pro Bild nur noch einen Neuzeichnen-Auftrag, und die ZG01-Züge zeichnen nur neu, wenn sich bei ihnen etwas ändert.
- **Leistungsanzeige**: Die Bild-Statistik (OPTIONEN → Allgemein → „Bild-Statistik einblenden“) zeigt jetzt, wo die Zeit hingeht – Zeichenzeit für Züge, Meterbridge, Kopfleiste und Studio-Leiste, ganze und teilweise neu gezeichnete Züge, den langsamsten Zug, Speicher, Speicher-Müll pro Sekunde, wie oft aufgeräumt wird und wie lange der Start gedauert hat. Mit **Kopier-Knopf** (neben dem × oder Rechtsklick), um die Werte in eine Nachricht einzufügen.
- **Extras zum Sparen** (zuerst aus): **Bei Stille weniger Bilder** (nichts spielt, keine Eingabe → 20 Bilder/s, sofort wieder voll), **Verdecktes Pult nicht zeichnen** (ein anderes Fenster liegt ganz darüber) und **Speicher freigeben, wenn versteckt** (nach einer Minute im Hintergrund; plus Knopf „Speicher jetzt freigeben“).
- Alles einzeln abschaltbar: OPTIONEN → Allgemein → „Sparsamer zeichnen“.

![Sparsamer zeichnen](bilder/sparsamer-zeichnen.png)

## Neu in 5.7 – Mehr Yamaha ZG01 im Pult

- **Zug „ZG01 FX“** (Effekte & Szenen) gleich hinter dem Mikro – für alle mit Yamaha ZG01 und ZGDeck (ab 0.19.1):
  - **Effekt wählen** aus der Bibliothek von ZGDeck (Stimme, Spaß & Gaming, Funk & Technik, Raum) und mit einem Klick an und aus.
  - **Szenen laden**: 4 Tasten, „SZENE A ▸“ wechselt die Bank (A–D = Szene 1–16). Leere Szenen sind abgedunkelt, die geladene leuchtet.
  - **VC / FX / HALL**: Stimm-Verwandler, Radio/Tremolo und Hall des ZG01 einzeln schalten.
  - **Fader = Hall-Anteil** deiner Stimme, **Pegel = Mikro nach den Effekten**. **FX AUS** schaltet alles ab.
- **Im Stream stumm**: Rechtsklick auf ZG01 MIC, VOICE oder GAME – nimmt die Quelle nur aus dem Stream-Mix, im Kopfhörer bleibt sie. Der Zug zeigt rot „NICHT IM STREAM“.
- Einschalten: OPTIONEN → Fenster & Verbindungen → „ZG01: Effekte & Szenen“ (wie immer zuerst aus).

![ZG01 FX](bilder/zg01-fx.png)

## Neu in 5.6 – Züge selbst gestalten, Fenster „Alle Züge“ und flüssigere Fader

- **Zug bearbeiten**: Name, Farbe, Icon und Beschreibung für jeden Zug in einem Fenster – für Kanäle, Gruppen, Mikro, Ausgänge, MASTER, Stream und die ZG01-Züge. Die Vorschau oben zeigt sofort, wie es aussieht. Öffnen: in der Liste rechts auf den Stift ✎ oder doppelt auf den Zug, im Fenster „Alle Züge“ oder per Rechtsklick auf einen Zug → „Bearbeiten …“.
- **Icons**: 19 fertige Symbole zum Anklicken (Controller, Note, Chat, Kopfhörer, Lautsprecher, Mikrofon, Bildschirm, Glocke, Mond, Blitz, Funk, Kamera, Aufnahme, Stumm …). Das Icon steht rechts im Namensschild, in der Liste und oben in der Meterbridge.
- **Fenster „Alle Züge“**: die Liste als großes Fenster – Farbe, Icon, Name und Beschreibung auf einen Blick, ≡ ziehen zum Verschieben, Auge zum Aus- und Einblenden, ✎ zum Bearbeiten. Öffnen über ⤢ oben rechts in der Liste, OPTIONEN → „Alle Züge …“ oder OPTIONEN → Kanäle & Ausgänge.
- **Liste auf- und zuklappen**: EINGÄNGE und AUSGÄNGE klappen per Klick auf und zu, zugeklappt steht nur die Anzahl da.
- **Flüssiger**: Beim Fader-Ziehen fährt nur noch die Kappe mit, statt bei jeder Mausbewegung den ganzen Zug neu zu zeichnen; die Lautstärke geht höchstens alle 15 ms an Windows, Gruppen-Fader zeichnen ihre Kanäle seltener neu, und über Pegel und Skala zeichnet die Maus nichts mehr neu. Abschaltbar: OPTIONEN → Kanäle & Ausgänge → „Fader flüssig ziehen“.

![Zug bearbeiten](bilder/zug-bearbeiten.png)

![Alle Züge](bilder/alle-zuege.png)

## Neu in 5.5 – Ausgänge sortieren, Liste aller Züge und Beschreibungen

- **Ausgänge verschieben wie die Kanäle**: Namensschild eines Ausgangs packen und nach links oder rechts ziehen – Geräte, MASTER, Stream, Mikro und die **ZG01-Züge**, alle untereinander. Oder Rechtsklick → „Nach links schieben“ / „Nach rechts schieben“. Die Reihenfolge bleibt gespeichert, auch wenn ein Gerät mal fehlt. Abschaltbar unter OPTIONEN → Kanäle & Ausgänge.
- **ANSICHT in der Studio-Leiste**: **ALLE**, **EINGÄNGE** (Kanäle, Gruppen, Mikro) oder **AUSGÄNGE** – nur die Ausgänge bekommen dann das ganze Pult. Nochmal drücken = wieder alle.
- **Liste aller Züge** in der Studio-Leiste: alle Eingänge und Ausgänge untereinander, mit ihrer Farbe. Klick holt den Zug ins Bild und lässt ihn kurz aufleuchten, das **Auge** blendet ihn aus und wieder ein, **Ziehen** verschiebt ihn (Kanäle unter Kanälen, Ausgänge unter Ausgängen), Rechtsklick: Beschreibung, nach oben/unten. Ist das Fenster zu niedrig, wird die Liste kürzer oder zur Taste „ZÜGE ▾“.
- **Beschreibung für jeden Zug** – eine Zeile ganz unten, wie Klebeband am Pult: „Fader = Chat im Kopfhörer“, „Hier: Spiel, Musik“ … Klick aufs Feld oder Rechtsklick → „Beschreibung …“. **„Vorschläge eintragen“** (OPTIONEN → Kanäle & Ausgänge) füllt alle Züge auf einmal. Die Zeile erscheint erst, wenn ein Zug eine Beschreibung hat.
- **ZG01-Züge wie die anderen Ausgänge**: oben das Gerät (ZG01 über ZGDeck), der Zustand als Taste (ON AIR / STUMM, VOICE AN, KOPFHÖRER), was der Fader macht, VU-Meter, **DIM** (auf ein Drittel, nochmal = zurück), **MITHÖREN** beim Mikro, **KH** und **LS** (Kopfhörer / Lautsprecher) als eigene Tasten, SIG/PEAK und die Beschreibung.
- Alles lässt sich abschalten. ANSICHT und Liste stehen in der Studio-Leiste (auch in einer selbst gebauten – im Editor wieder herausnehmbar).

![Liste aller Züge und Beschreibungen](bilder/zuege-liste.png)

![Nur die Ausgänge](bilder/nur-ausgaenge.png)

## Neu in 5.4.1 – Mischpult-Kanäle in ZGDeck

ZGDeck (ab 0.18) zeigt alle Kanäle des Mischpults in seinem eigenen Pult (Ebene **MISCHPULT**): Fader, MUTE, SOLO, Farben und Pegel – live in beide Richtungen. So reicht ein offenes Fenster; das Mischpult läuft im Hintergrund weiter und macht den Ton. Dafür unter **OPTIONEN → Fenster & Verbindungen** die **„Offene Schnittstelle“** einschalten und den Schlüssel in ZGDeck eintragen. Neu in der Schnittstelle: `…/api/v1/mix` (Kanäle mit Farbe und Pegel).

## Neu in 5.4 – Yamaha ZG01 im Pult

Wer ein **Yamaha ZG01** hat und ZGDeck (das Steuer-Programm fürs ZG01) benutzt, bekommt rechts bei den Ausgängen einen eigenen **ZG01-Bereich**:

- **ZG01 MIC** mit großem **ON AIR** bzw. **STUMM** – zählt auch, wenn der Mic-Regler am ZG01 ganz unten ist. Klick oder MUTE schaltet das Mikro am ZG01. Der Fader ist das **Selbst-Hören**.
- **VOICE** und **GAME** – was davon im Kopfhörer ankommt, mit MUTE (merkt sich die Lautstärke).
- **KOPFHÖRER / LAUTSPRECHER** – Lautstärke am ZG01, Taste schaltet um.
- Pegel für alles, live in beide Richtungen: Was du am ZG01 oder in ZGDeck änderst, sieht das Pult sofort.

Einschalten unter **OPTIONEN → Fenster & Verbindungen → „ZG01 (ZGDeck)“** (zuerst aus). ZGDeck muss laufen (ab 0.17, Port 47812). Umgekehrt kann ZGDeck das Pult über die offene Schnittstelle steuern – z. B. „Mic an → Ducking an“.

![ZG01 im Pult](bilder/zg01.png)

## Neu in 5.3.1 – Studio-Leiste passend zum Design

Die Studio-Leiste rechts ist nicht mehr fest blau, sondern passt sich deinem Design an – Hintergrund, Tasten, Anzeige und leuchtende Tasten in deiner Akzentfarbe. Wer das Blau mag: OPTIONEN → Studio-Oberfläche → „Studio-Leiste in Design-Farben“ aus.

![Studio-Leiste in Design-Farben](bilder/studio-designfarben.png)

## Neu in 5.3 – Szenen-Vorlagen, eigene Studio-Leiste und Replay

- **Fertige Szenen-Vorlagen**: **Zocken**, **Streamen**, **Musik hören**, **Film-Abend**, **Meeting & Telefon**, **Nachts leise** und **Konzentriert arbeiten** – Mischpult erkennt deine Kanäle und zeigt vorher, was passiert (z. B. „SPIEL 0 · CHAT −3 · MUSIK −18“). Ein Klick legt die Szene an.
- **Einrichtungs-Assistent fragt „Wofür?“** – Zocken, Streamen, Musik & Filme, Arbeiten & Meetings – und stellt Ducking und Szenen gleich passend ein. Dazu „Wie willst du bedienen?“: klassisch, Studio-Look oder Touch.
- **Studio-Leiste selbst bauen**: Bausteine ordnen, eigene Tasten (Szene, Sound, Kanal stumm, Regel, Ducking-Vorlage), Leiste links oder rechts.
- **Ducking-Vorlagen auf Handy, Stream Deck und in Home Assistant.**
- **Replay**: Die letzten 30 Sekunden Ton (auf Wunsch mit deinem Mikro) mit einem Druck als MP3 speichern – die Datei liegt gleich in der Zwischenablage, **Strg+V in Discord**, fertig. Per Taste, Tastenkürzel, Stream Deck, Handy und Home Assistant.

![Szenen-Vorlagen](bilder/szenen-vorlagen.png)

![Studio-Leiste anpassen](bilder/studio-leiste-anpassen.png)

<img src="bilder/handy-replay.png" width="360" alt="Handy: Replay und Ducking-Vorlagen"> <img src="bilder/streamdeck-vorlage-replay.png" width="420" alt="Stream Deck: Ducking-Vorlage und Replay">

## Neu in 5.2.1 – Studio-Look ohne doppelte Leiste

Mit der Studio-Oberfläche stand vieles doppelt – oben in der Leiste und rechts in der Studio-Leiste. Jetzt ist die **Leiste oben weg**, das Pult hat mehr Platz, und rechts steht alles, was du brauchst: **Musik-Tasten**, **AUFNAHME**, **NACHT**, **OPTIONEN** und **„⋯“** (Mini-Ansicht, Uhr und Sleep-Timer, Sperren, Bild vom Pult, eigene Tasten). Wer die Leiste oben behalten will: OPTIONEN → Studio-Oberfläche → „Leiste oben ausblenden“ aus.

![Studio-Look ohne Leiste oben](bilder/studio-ohne-leiste.png)

## Neu in 5.2 – Ducking für Einsteiger

Du willst, dass die Musik leiser wird, wenn deine Freunde im Discord reden – weißt aber nicht, was „Auslöser“ und „dB“ bedeuten? Dann nimm eine **fertige Ducking-Vorlage**:

- **Sieben Vorlagen mit Namen und Erklärung**: **Discord & Musik**, **Zocken mit Freunden**, **Streamen & Aufnehmen**, **Telefonieren & Meetings**, **Film & Serie**, **Ganz sanft** und **Fast stumm**.
- **Stellt sich selbst auf deine Kanäle ein**: Mischpult erkennt CHAT, MUSIK, SPIEL und BROWSER am Namen – oder an den Apps darin (Discord, Spotify, Chrome …). Jede Karte zeigt vorher, was passiert, z. B. „CHAT → SPIEL, MUSIK“.
- **Ein Klick, fertig** – dann **„Halten = anhören“**, um zu hören, wie leise es wird, und **„Wie vorher“**, falls es doch nichts ist.
- Zu finden unter **OPTIONEN → Automatik → Ducking**, im **Ducking-Fenster** unten links und per **Rechtsklick auf DUCKING**. Über die Schnittstelle: `…/api/v1/duck/preset/zocken`.
- Außerdem: eigene Ducking-Vorlagen **umbenennen**.

Die fertigen Vorlagen sind gleich da – sie sind nur eine Auswahl und ändern nichts von selbst. Abschalten geht unter OPTIONEN → Automatik → „Fertige Ducking-Vorlagen“.

![Fertige Ducking-Vorlagen](bilder/ducking-vorlagen.png)

## Neu in 5.1

Mehr aus 5.0 herausgeholt – wieder alles einzeln schaltbar und zuerst aus:

- **Regeln können mehr**: bis zu fünf Aktionen pro Regel („＋ UND …“), **„nur wenn …“** (ein Spiel läuft, zwischen zwei Uhrzeiten, Mo–Fr, Wochenende), neue Auslöser **„Nur per Taste“** (Tastenkürzel, Stream Deck, Schnittstelle, Home Assistant – nochmal drücken = wie vorher), **PC gesperrt/entsperrt** und **Kopfhörer-Akku leer**, dazu **langsame Übergänge** (5 Sekunden bis 30 Minuten).
- **Verlauf nach einem Neustart behalten** und **A/B-Vergleich**: zwei Stände merken und per Klick hin- und herschalten.
- **Studio-Leiste**: **EDIT** mit der großen EQ-Kurve, **EBENE** (alle, nur Kanäle, nur Gruppen), **A/B** und **große Tasten für Touchscreens**.
- **Gast-Code** für die Fernbedienung: Freunde dürfen nur zuschauen, nur die Musik steuern oder Kanäle regeln – das Pult prüft jeden Befehl selbst.
- **Home Assistant per MQTT**: Das Pult meldet sich selbst an – jeder Kanal als Regler und Schalter, dazu Ausgang, Szene, DUCKING, „Läuft gerade“ und Knöpfe. Ganz ohne YAML.
- **Companion-Rückmeldung**: Lautstärke, MUTE, Szene, DUCKING … als Custom Variables an Companion, damit die Tasten den Zustand zeigen.
- **Stream Deck**: neue Taste **„Regel“**.

![Regeln mit mehreren Aktionen](bilder/regeln51.png)

![Studio-Leiste mit EDIT, A/B und großen Tasten](bilder/studio51.png)

## Neu in 5.0 – das große Update

Alles ist zuerst aus und lässt sich einzeln einschalten – am einfachsten mit der **Tour**, die nach dem Update einmal erscheint (später unter OPTIONEN → Allgemein → „Tour zu 5.0“).

- **Studio-Oberfläche am PC** – das Pult wie die Studio-Ansicht am Tablet, direkt im Mischpult-Fenster und ohne Browser: rechts die **Studio-Leiste** mit Anzeige, Szenen, Mute-Gruppen, ZURÜCK, DUCKING und ALLE STUMM, dazu das neue Design **„Digitalpult“**. Ausschalten = alles wie vorher.
- **Rückgängig und Verlauf** – **Strg+Z** nimmt die letzte Änderung zurück, **Strg+Y** holt sie wieder. Der **Verlauf** (Strg+H) zeigt jede Änderung mit Uhrzeit und **woher sie kam**: PC, Handy, Studio-Fenster, Stream Deck, Schnittstelle oder Regel. „Zurück hierhin“ springt auf einen früheren Stand.
- **Live-Verbindung** – Handy, Tablet, Studio-Fenster und Stream Deck bekommen jede Änderung **sofort geschickt**, statt ständig nachzufragen.
- **Offene Schnittstelle** – einfache Web-Adressen für **Bitfocus Companion, Touch Portal, Streamer.bot und Home Assistant**, z. B. `…/api/v1/channel/MUSIK/mute`. Nur mit Schlüssel, nur dieser PC oder das Heimnetz.
- **Regeln „Wenn … dann …“** – z. B. „Wenn Discord startet, dann SPIEL auf −20 dB – danach zurück“ oder „Wenn CHAT spielt, dann Musik pausieren“.
- **Stream Deck: Kanal-Ordner** – Druck auf eine Pegel-Taste öffnet einen Ordner mit MUTE, LEISER, LAUTER, SOLO, 0 dB, EQ und COMP für diesen Kanal. Neue Taste **„Rückgängig“**.

![Studio-Oberfläche am PC](bilder/studio-oberflaeche.png)

**Verlauf** – jede Änderung mit Quelle, „Zurück hierhin“ springt auf einen früheren Stand:

![Verlauf](bilder/verlauf.png)

**Regeln** – Wenn … dann …, zum Zusammenklicken:

![Regeln](bilder/regeln.png)

## Das kann es (eine Auswahl)

**Mischen**
- Apps per Klick auf Kanäle verteilen – Discord, TeamSpeak, Spotify, Browser und Co. werden automatisch sortiert, Spiele landen von selbst im Kanal SPIEL
- Pro Kanal: Fader, MUTE, SOLO, Balance, FADE-Taste, Lautstärke pro App
- Gruppen, Mute-Gruppen, Crossfader, eigenes Ausgabegerät pro Kanal
- **Szenen**: den kompletten Mix auf Knopfdruck laden – auch nach Uhrzeit oder automatisch pro Spiel oder App
- Timer pro Kanal (nur MUSIK nach 30 Minuten ausblenden), Windows-Töne stumm beim Zocken, Akku des Bluetooth-Kopfhörers in der Kopfleiste
- **Stream-Mix** für OBS und **Sprach-Ausgang** für Discord (mit virtuellem Audiokabel)

**Klang**
- 3-Band-EQ pro Kanal, großer und parametrischer EQ, Kopfhörer-Profile
- Kompressor, Nachtmodus, Loudness bei leisem Hören
- **Gehörschutz** gegen plötzlich laute Knaller und eine Lautstärke-Obergrenze
- Profi-Ton: De-Esser, Wärme, Rauschsperre, Hall-Bus, Limiter für den Stream und mehr

**Ducking**
- Musik wird automatisch leiser, sobald im Discord oder TeamSpeak jemand spricht – oder wenn **du selbst** sprichst (MIKRO als Auslöser)
- Mehrere Auslöser, Lämpchen, die zeigen, wer gerade auslöst, kurze Geräusche (Tippen, Klicks) ignorieren, einstellbarer Übergang
- **Wer löst aus?** Auf der DUCKING-Taste steht z. B. „MIKRO −15“, am auslösenden Kanal „LÖST AUS“, an den leiseren Kanälen „DUCK“
- Taste zum Halten, Soundboard als Auslöser, Vorlagen („Zocken“, „Stream“, „Film“), nur wenn ein Spiel läuft oder zu bestimmten Uhrzeiten
- Eigene Regeln mit eigener Stärke pro Auslöser, z. B. MIKRO −6 dB und TS −15 dB

**Anzeigen**
- Pegel in Echtzeit mit SIG- und PEAK-Leuchten, VU-Meter mit Zeiger, Meterbridge
- Spektrum, Wasserfall, Lautheit (LUFS), Stereo-Bild, „Jetzt läuft“ mit Cover

**Optik**
- **22 Designs** – von Studio-Metall über Vintage, Neon und Holz & Messing bis Synthwave, Cockpit, Steampunk, Arktis, Japan und **Digitalpult** (neu in 5.0)
- Bewegte Hintergründe (z. B. Gewitter, das zum Bass blitzt), Wände hinter dem Pult, Deko wie der Plattenspieler mit dem Album-Cover, Pultlampe, RGB-Welle, spiegelnder Tisch – alles einzeln abschaltbar

**Bedienung**
- **Stream Deck**: eigene Tasten fürs Mischpult – MUTE, SOLO, Lautstärke (auch per Drehregler), Szenen, DUCKING, Aufnahme, Musik, Kanal-Ordner, Rückgängig
- **Rückgängig (Strg+Z) mit Verlauf** und **A/B-Vergleich**, **Regeln „Wenn … dann …“** und eine **offene Schnittstelle** für Companion, Touch Portal, Streamer.bot und Home Assistant (auch per MQTT)
- **Fernbedienung vom Handy**: Handy, Tablet oder ein anderer PC im selben WLAN regeln das Pult im Browser – ohne App, Verbinden per QR-Code. Auf dem Tablet sieht sie aus wie ein großes Digitalpult, mit EQ-Kurve, PAN, SOLO, COMP und Musik-Tasten
- Tastenkürzel, die überall funktionieren – auch im Spiel
- MIDI-Controller, Xbox-Controller, Mini-Ansicht, Overlay, Desktop-Widget
- Einstellungsfenster mit Suche (Strg+F) und Übersicht „Was ist eingeschaltet“

## Stream Deck

Das Mischpult hat ein eigenes Plugin für die **Stream-Deck-Software von Elgato** (neu in 4.9). Unter **OPTIONEN → Fenster & Verbindungen → „Stream Deck“** einschalten und **„Plugin installieren …“** klicken – in der Stream-Deck-Software erscheint die Gruppe **„Mischpult“** mit diesen Tasten:

- **MUTE** und **SOLO** für Kanäle, Gruppen und Ausgänge – mit Kanalname in der Kanalfarbe und live dem **Pegel**
- **Lautstärke** – Taste lauter/leiser mit Wert, Fader und Pegel, oder **Drehregler beim Stream Deck +** (drehen = Lautstärke, drücken = MUTE)
- **Pegel (wie laut)** – zeigt live links/rechts, wie laut ein Kanal gerade ist
- **DUCKING** – zeigt groß, **welcher Kanal auslöst** und **wie viel leiser** es wird
- **Szene**, **Aufnahme** (mit laufender Zeit), **Mute-Gruppe**, **ALLE STUMM**, **Musik** (zurück, Play/Pause, weiter)
- **Kanal-Ordner** (neu in 5.0): Druck auf eine **Pegel-Taste** – die Mischpult-Tasten der Seite werden zum Ordner für diesen Kanal: **ZURÜCK**, **MUTE**, **LEISER**, **LAUTER** (halten = weiter), **SOLO**, **0 dB**, **EQ**, **COMP**. Nach 30 Sekunden, mit ZURÜCK oder beim Seitenwechsel ist alles wieder wie vorher. Wer lieber MUTE auf der Pegel-Taste hat, stellt das in der Taste um.
- **Rückgängig** (neu in 5.0): nimmt die letzte Änderung zurück und zeigt, was – dafür im Mischpult „Rückgängig und Verlauf“ einschalten.
- **Regel** (neu in 5.1): führt eine Regel aus dem Mischpult aus. Bei „Nur per Taste“ mit „nochmal drücken: wie vorher“ schaltet die Taste die Regel an und aus und leuchtet grün.

Läuft nur auf diesem PC (127.0.0.1), braucht die Stream-Deck-Software ab 6.5. Nach einem Update im Mischpult einmal **„Plugin installieren …“** klicken.

![Stream Deck](bilder/streamdeck.png)

![Kanal-Ordner am Stream Deck](bilder/streamdeck-ordner.png)

## Offene Schnittstelle (Companion, Touch Portal, Streamer.bot, Home Assistant)

Unter **OPTIONEN → Fenster & Verbindungen → „Offene Schnittstelle“** einschalten (neu in 5.0, zuerst aus). Dann gibt es einfache Adressen, die jedes Programm aufrufen kann – mit dem **Schlüssel** aus den Einstellungen:

```
http://127.0.0.1:8768/api/v1/state?key=SCHLÜSSEL
http://127.0.0.1:8768/api/v1/channel/MUSIK/mute?key=SCHLÜSSEL
http://127.0.0.1:8768/api/v1/channel/SPIEL/volume/-12?key=SCHLÜSSEL
http://127.0.0.1:8768/api/v1/scene/Zocken?key=SCHLÜSSEL
```

Dazu `…/volume/up`, `…/volume/50%`, `output/master/volume/40`, `duck/on`, `muteall`, `mutegroup/NAME`, `media/play`, `record/start`, `undo` und mehr. Den Schlüssel gibt es auch als Kopfzeile `Authorization: Bearer SCHLÜSSEL` (z. B. für Home Assistant). **„Wer darf zugreifen“**: nur dieser PC (Standard) oder das Heimnetz, auf Wunsch **„Nur lesen“**. Alle Adressen mit Beispielen für Companion, Touch Portal, Streamer.bot und Home Assistant stehen auf der Startseite der Schnittstelle (Knopf **„Anleitung und Beispiele“**). Das Mikrofon lässt sich darüber nicht steuern.

![Schnittstelle: Anleitung](bilder/schnittstelle.png)

### Home Assistant per MQTT (neu in 5.1)

Unter **OPTIONEN → Fenster & Verbindungen → „Home Assistant (MQTT)“** einschalten, die Adresse des MQTT-Brokers eintragen (z. B. Home Assistant mit dem **Mosquitto-Add-on**) und Benutzer/Passwort angeben. Das Pult meldet sich dann selbst an (MQTT-Discovery) und erscheint unter **Einstellungen → Geräte → MQTT** als „Mischpult *PC-Name*“:

- jeder Kanal als **Regler** (−60 bis 0 dB) und **Schalter** (stumm)
- **Ausgang** (Lautstärke in %, stumm), **Szene** (Auswahl), **DUCKING**, **„Läuft gerade“**
- Knöpfe für **Rückgängig** und für **„Nur per Taste“-Regeln**

Das Passwort wird verschlüsselt gespeichert. Das Mikrofon bleibt draußen.

### Companion: Zustand auf den Tasten (neu in 5.1)

Mit **„Companion: Werte schicken“** schickt das Pult Werte als **Custom Variables** an Bitfocus Companion (Standard 127.0.0.1:8000), z. B. `mp_musik_db`, `mp_musik_mute`, `mp_master`, `mp_scene`, `mp_duck`, `mp_rec`, `mp_playing`. Auf einer Taste z. B. `$(custom:mp_musik_db) dB` als Text oder eine Rückmeldung „Variable = 1“ für eine rote MUTE-Taste. Die Variablen vorher in Companion unter **Variables → Custom Variables** anlegen – **„Namen kopieren“** im Mischpult hilft dabei.

## Fernbedienung vom Handy

Unter **OPTIONEN → Fenster & Verbindungen → „Fernbedienung im Browser“** einschalten und den **QR-Code** mit dem Handy scannen – fertig. Im Browser des Handys (oder Tablets, oder eines anderen PCs im selben WLAN) erscheinen alle Kanäle mit Schieber, MUTE und Pegel, dazu die Apps pro Kanal, die Szenen und die DUCKING-Taste mit „wer löst aus“. Eine App braucht es nicht.

**Studio-Ansicht** (neu in 4.6, auf dem Tablet der Start): die Fernbedienung im Stil großer Digitalpulte. **MIX** mit allen Kanalzügen (Wert, Balance, MUTE, SOLO, Stereo-Pegel, Fader) und dem Ausgang rechts, daneben **Ebenen** (Kanäle, Gruppen, Ausgänge), **Szenen**, **DUCKING** und **ALLE STUMM**. **EDIT** (Kanalnamen zweimal antippen): **EQ-Kurve zum Ziehen** (LO, MID, HI), **DYN** (COMP, AUTO), **APPS** und **STREAM**-Anteil. **PEGEL**: alle Pegel groß nebeneinander. Oben die **Musik-Tasten** und was gerade läuft.

![Studio-Ansicht: MIX](bilder/studio-mix.png)

![Studio-Ansicht: EDIT mit EQ-Kurve](bilder/studio-edit.png)

**Live-Verbindung** (neu in 5.0): Unter **OPTIONEN → Fenster & Verbindungen → „Live-Verbindung“** einschalten – dann schickt das Pult jede Änderung sofort an Handy, Tablet, Studio-Fenster und Stream Deck, statt dass sie mehrmals pro Sekunde nachfragen. Klappt das einmal nicht, fragen die Geräte einfach wie bisher nach.

**Studio-Fenster am PC** (neu in 4.7): dieselbe Studio-Ansicht als eigenes Fenster am PC – ohne Handy, auch wenn die Fernbedienung aus ist. Unter **OPTIONEN → Fenster & Verbindungen → „Studio-Fenster am PC“** einschalten, öffnen per Rechtsklick auf OPTIONEN oder übers Taskleisten-Symbol. Läuft als App-Fenster von Edge oder Chrome (ohne Adressleiste, F11 = Vollbild), nur auf diesem PC.

![Studio-Fenster am PC](bilder/studio-fenster.png)

**Mehr fürs Studio-Pult** (neu in 4.8, je ein Schalter unter der Fernbedienung, zuerst aus): **Aufnahme** starten und stoppen, **Spektrum (RTA)** hinter der EQ-Kurve, **Mute-Gruppen** in der Seitenleiste, **Szenen speichern** und überschreiben, **Name und Farbe** eines Kanals ändern, **Lautheit (LUFS)** mit Zielwert in PEGEL.

![Spektrum hinter der EQ-Kurve](bilder/studio-rta.png)

![PEGEL mit Lautheit](bilder/studio-lufs.png)

**Pult-Ansicht** (seit 4.5, oben „Pult“) – die Fernbedienung als **Pult**: senkrechte Fader mit Skala und Pegel, pro Kanal **EQ** (LO, MID, HI – hoch/runter ziehen, zweimal tippen = Mitte) mit EQ-Taste, **PAN**, **SOLO**, **COMP** und **MUTE**. Tipp auf die App-Symbole eines Kanals = Apps einzeln regeln. Oben rechts zwischen **„Pult“** und **„Liste“** umschalten. Rechts im Pult stehen **alle Ausgänge** (Lautsprecher, Kopfhörer, HDMI …) mit Lautstärke, MUTE und Pegel. Oben rechts **S, M, L** für die Breite der Kanäle – S (schmal) ist Standard. Abschaltbar unter der Fernbedienung: „Studio-Ansicht fürs Tablet“, „Pult-Ansicht fürs Tablet“, „Alle Ausgänge am Handy“, „Musik-Tasten am Handy“ und „EQ, Balance und SOLO am Handy“.

![Tablet als Mischpult](bilder/tablet-pult.png)

**Fein einstellen** (4.5.1): Die Taste **FEIN** lässt Fader und Drehregler 4× langsamer laufen, EQ in 0,1-dB-Schritten. Den **Wert unter einem Fader antippen** – dann gibt es Tasten für ±0,1 / ±1 dB, EQ LO/MID/HI und PAN (Taste halten = weiterzählen).

![Fein einstellen](bilder/tablet-fein.png)

- **Gast-Code** (neu in 5.1): ein zweiter Code für Freunde oder die Familie – sie dürfen **nur zuschauen**, **nur die Musik** steuern (Play/Pause, Weiter, Zurück und ein Kanal) oder **Kanäle regeln** (ohne Ausgänge, EQ, Aufnahme, Speichern). Das Pult prüft jeden Befehl selbst. Unter der Fernbedienung einschalten, „Link kopieren“ schickt den Link mit dem Gast-Code.

![Gast-Code am Handy](bilder/gast.png)

- Funktioniert **nur im eigenen Heimnetz** und **nur mit Zugangscode** (6 Ziffern, nach 5 falschen Versuchen eine Minute gesperrt).
- Beim ersten Einschalten fragt die Windows-Firewall einmal – dort **„Private Netzwerke“** erlauben.
- Tipp: Im Handy-Browser **„Zum Startbildschirm hinzufügen“** – dann startet die Fernbedienung wie eine App.
- **Klappt es nicht?** Im Fenster „Fernbedienung“ (QR-Code zeigen) stehen unten die letzten Verbindungsversuche und ob die Windows-Firewall durchlässt. Blockiert sie, hilft **„Firewall freigeben …“** (nur für diesen Port und nur fürs Heimnetz). Das Handy muss im selben WLAN sein (nicht im Gäste-WLAN), ein VPN auf dem Handy sollte aus sein. Mit **„Am PC testen“** siehst du, ob das Pult selbst antwortet. **Chrome auf Android** braucht ab Android 17 die Berechtigung **„Geräte in der Nähe“** (Einstellungen → Apps → Chrome → Berechtigungen), sonst kommt „ERR_TOO_MANY_RETRIES“ – oder einen anderen Browser nehmen, z. B. Samsung Internet.

![Fernbedienung](bilder/fernbedienung.png)

## Download und Installation

1. Unter **[Releases](../../releases/latest)** die neueste `Mischpult.exe` herunterladen.
2. Doppelklick auf die Datei. Es erscheint ein Fenster mit zwei Möglichkeiten:
   - **Installieren** – Startmenü, Desktop-Verknüpfung und Eintrag unter Windows → Apps. Du wählst, wohin:
     - **Programme-Ordner** (`C:\Programme\Mischpult`) für alle Benutzer – Windows fragt dafür nach Admin-Rechten, auch bei Updates.
     - **Nur für mich** – ohne Admin-Abfrage.
   - **Nur ausprobieren** – startet ohne Installation.
3. Fertig.

**Aktualisieren:** Die neue `Mischpult.exe` einfach starten (oder aufs offene Pult ziehen) und **Aktualisieren** klicken. Die alte Version beendet sich von selbst, deine Einstellungen bleiben erhalten.

**Oder automatisch:** Unter OPTIONEN → Allgemein **„Online nach Updates suchen“** einschalten – dann meldet sich das Pult, sobald es hier eine neue Version gibt, und aktualisiert sich mit einem Klick. Mit **„Updates automatisch installieren“** passiert das beim Start sogar ganz von selbst. Beide Schalter sind zuerst aus.

**Deinstallieren:** Windows-Einstellungen → **Apps** → Mischpult → Deinstallieren. Auf Wunsch kommen dabei auch die Einstellungen mit weg.

### Windows warnt beim Start?

Das Mischpult ist nicht digital signiert. Deshalb kann Windows bei neuen Versionen misstrauisch sein:

- **„Der Computer wurde durch Windows geschützt“** – auf **Weitere Informationen → Trotzdem ausführen** klicken.
- **Virenwarnung von Microsoft Defender** – das ist ein Fehlalarm, wie er bei neuen, nicht signierten Programmen vorkommt. Unter **Windows-Sicherheit → Viren- & Bedrohungsschutz → Schutzverlauf** den Eintrag mit `Mischpult.exe` öffnen und **Zulassen** bzw. **Wiederherstellen** wählen. Fehlalarme lassen sich bei Microsoft melden: [microsoft.com/wdsi/filesubmission](https://www.microsoft.com/wdsi/filesubmission).

Der komplette Quellcode liegt hier im Projekt – jeder kann nachsehen, was das Mischpult macht.

## Voraussetzungen

- **Windows 10 oder 11.** EQ, Kompressor, Nachtmodus, Stream-Mix, Soundboard und Sprach-Ausgang brauchen Windows 10 Version 2004 oder neuer.
- **.NET Framework 4.8** – ist in Windows 10 (ab 1903) und Windows 11 schon enthalten.
- Optional für Stream-Mix und Sprach-Ausgang: ein virtuelles Audiokabel, z. B. [VB-Cable](https://vb-audio.com/Cable/) (kostenlos).

## Kurzanleitung

| Was | So geht's |
|---|---|
| Lautstärke | Fader ziehen oder Mausrad über dem Kanal · **Shift** beim Ziehen = fein · Doppelklick = 0 dB |
| Apps zuordnen | Klick auf das App-Feld eines Kanals, Häkchen setzen |
| Szenen | **SZENEN** oben: Mix speichern und mit einem Klick wieder laden |
| Ducking | **DUCKING** oben schaltet es an und aus, **Rechtsklick** öffnet die Einstellungen |
| Einstellungen | **OPTIONEN** oben rechts · **Strg+F** sucht in allen Einstellungen |
| Vorschau ohne Ton | `Mischpult.exe --demo` |

![Ducking-Fenster](bilder/ducking.png)

## Gut zu wissen

- Das Mischpult regelt die **Windows-Lautstärke der Apps** – dieselbe wie im Windows-Lautstärkemixer. Beim Beenden bleiben die normalen Werte erhalten.
- **EQ und Kompressor:** Windows hat keinen EQ pro App. Ist er an, nimmt das Mischpult den Ton der App direkt ab (Windows-Funktion „Prozess-Loopback“), bearbeitet ihn und gibt ihn wieder aus. Diese Kanäle haben dadurch etwa 30–50 ms Verzögerung.
- Apps im **Exklusivmodus** (ASIO / WASAPI exklusiv) lassen sich von Windows aus nicht regeln.
- **Einstellungen** liegen unter `Dokumente\Mischpult`. Unter OPTIONEN → Sichern lassen sie sich exportieren oder als **Umzugs-Paket** auf einen neuen PC mitnehmen.
- **Datenschutz:** Das Mischpult schickt nichts ins Internet. Ausnahmen gibt es nur, wenn du sie selbst einschaltest: „Online nach Updates suchen“ (fragt bei GitHub nach einer neuen Version), OBS (auf deinem PC), WLED, die Fernbedienung und die offene Schnittstelle (nur auf deinem PC bzw. in deinem Heimnetz).

## Bilder

**Alle 22 Designs** – umschaltbar unter OPTIONEN → Aussehen → Design

![Alle 22 Designs](bilder/designs.png)

**Ducking zeigt, wer auslöst** – auf der DUCKING-Taste „MIKRO −15“, am Kanal „LÖST AUS“ und „DUCK“, dazu der Kanal-Timer (12′) und der Kopfhörer-Akku oben

![Wer löst aus](bilder/ducking43.png)

**Neue Hintergründe, Wände und der Plattenspieler (4.3)**

![Optik 4.3](bilder/optik43.png)

**Optik und Extras aus Version 4.2**

![Optik](bilder/optik.png)

**Einstellungen mit Suche**

![Einstellungen](bilder/einstellungen.png)

**Die Tour zu 5.0** – Seite für Seite, jede Neuheit mit Schalter

![Tour](bilder/tour.png)

## Selbst bauen

**Windows:** [.NET SDK](https://dotnet.microsoft.com/download) (8 oder neuer) installieren, dann im Projektordner:

```
dotnet build -c Release
```

Die EXE liegt danach unter `bin\Release\net48\Mischpult.exe`. Alternativ das Projekt in Visual Studio 2022 öffnen.

**Linux (Cross-Build):** `mono-complete` und das .NET SDK installieren, dann:

```
dotnet build -c Release -p:FrameworkPathOverride=/usr/lib/mono/4.8-api
```

### Aufbau

| Ordner | Inhalt |
|---|---|
| `src/Native` | Anbindung an Windows: Core Audio, WASAPI, Prozess-Loopback, MIDI, Direct2D |
| `src/Audio` | Audio-Thread, EQ- und Effekt-Mischer, Lautheit, Aufnahme, Sounds laden |
| `src/UI` | Oberfläche: Kanalzüge, Designs, Meterbridge, Einstellungsfenster, Dialoge |
| `src/Settings*.cs` | Kanäle, Szenen und Einstellungen (JSON) |
| `assets` | Programmsymbol und Manifest |

## Versionen

| Version | Neu |
|---|---|
| **5.16** | Fertige Pulte zum Anklicken; Start mit Windows, Ansichten und Mausrad am Symbol repariert |
| **5.15** | Profipult selbst zusammenstellen: Metall, Kappen, farbige Displays, Schriftzug; Mini-Pult im Pult-Look |
| **5.14.2** | Profi-Look und Pult ohne Lampe zeichnen flüssig, Pegel stocken nicht mehr |
| **5.14.1** | Pegel laufen nicht mehr hinter dem Ton her, Schalter „Alle Pegel sofort“ |
| **5.14** | Profi-Look wie ein echtes Pult: Metall, Displays, Leuchtbalken, hohe Fader-Kappen |
| **5.13** | Profi-Look: ruhige, flache Optik für jedes Design |
| **5.12.1** | Korrekturen: ZG01 im Ducking kommt genau zurück, Bass-Boost-Hinweis |
| **5.12** | Bass-Boost: Taste BASS am MASTER (+4 bis +12 dB, Kanäle wählbar) |
| **5.11** | Stream-Check (auf Wunsch beim Start von OBS), ZG01 im Ducking, Akku-Sparmodus, „Nur Geändertes“ in den OPTIONEN |
| **5.10** | Gleichschritt überall (Spektrum, VU-Fenster, Stereo-Bild, Oszilloskop, RGB) und schneller starten (Startprofil, Startzeit in der Bild-Statistik) |
| **5.9.2** | ZG01-Pegel sofort: MIC, VOICE, GAME und Kopfhörer springen mit dem Windows-Pegel an – kein sichtbarer Nachlauf |
| **5.9.1** | ZG01 in Studio-Leiste und Meterbridge auch per Rechtsklick an/aus |
| **5.9** | ZG01 in der Meterbridge (MUTE und Stream-Licht) und in der Studio-Leiste (je Kanal Pegel, M-Taste, Stream-Licht zum Umschalten) |
| **5.8.3** | ZG01-Pegel weich: jede Messung mit Zeit, in jedem Bild der passende Zwischenwert – die ZG01-Züge laufen flüssig (am besten mit ZGDeck 0.19.2) |
| **5.8.2** | Pegel im Gleichschritt gleicht auch aus, wenn die Ausgänge hinter den Kanälen herhängen (EQ-Weg), bis 250 ms in beide Richtungen |
| **5.8.1** | Pegel im Gleichschritt (Kanäle, Ausgänge und ZG01 laufen zusammen), ZG01-Pegel lückenlos und nicht doppelt verzögert, ZGDeck-Nachrichten zeichnen nur den geänderten Zug neu, Bild-Statistik mit Teil PEGEL |
| **5.8** | Sparsamer zeichnen (nur die geänderte Stelle eines Zugs, Studio-Leiste als fertiges Bild), weniger Speicher-Müll, Bild-Statistik „Wo die Zeit hingeht“ mit Kopier-Knopf, Extras: bei Stille weniger Bilder, verdecktes Pult nicht zeichnen, Speicher freigeben |
| **5.7** | Zug „ZG01 FX“ (Effekte & Szenen aus ZGDeck, Fader = Hall), „Im Stream stumm“ für ZG01 MIC, VOICE und GAME |
| **5.6** | Zug bearbeiten (Name, Farbe, Icon, Beschreibung) für alle Züge, 19 Icons im Namensschild, in der Liste und in der Meterbridge, Fenster „Alle Züge“, Liste auf- und zuklappen, flüssigeres Fader-Ziehen |
| **5.5** | Ausgänge verschieben wie die Kanäle (auch Stream, Mikro, ZG01), Studio-Leiste mit ANSICHT (alle / Eingänge / Ausgänge) und Liste aller Züge, Beschreibung für jeden Zug, ZG01-Züge wie die anderen Ausgänge |
| **5.4.1** | Schnittstelle `mix` (Kanäle mit Farbe und Pegel) – ZGDeck zeigt alle Mischpult-Kanäle |
| **5.4** | Yamaha ZG01 im Pult (über ZGDeck): Mikro mit ON AIR/STUMM, Selbst-Hören, Voice und Game im Kopfhörer, Kopfhörer/Lautsprecher – mit Pegeln |
| **5.3.1** | Studio-Leiste in den Farben des Designs statt fest blau (abschaltbar) |
| **5.3** | Fertige Szenen-Vorlagen, Assistent „Wofür?“, Studio-Leiste selbst bauen (eigene Tasten, links/rechts), Ducking-Vorlagen auf Handy, Stream Deck und in Home Assistant, Replay: die letzten Sekunden Ton als Clip für Discord |
| **5.2.1** | Studio-Look ohne doppelte Leiste: die Leiste oben ist weg, Musik-Tasten, AUFNAHME, NACHT, OPTIONEN und „⋯“ stehen rechts in der Studio-Leiste (abschaltbar) |
| **5.2** | Ducking für Einsteiger: sieben fertige Vorlagen mit Namen und Erklärung, die sich selbst auf deine Kanäle einstellen – mit Anhören und „Wie vorher“; eigene Vorlagen umbenennen |
| **5.1.1** | Design „Digitalpult“ überarbeitet: mehr Kontrast, sichtbare Kanten und hellgraue Drehknöpfe |
| **5.1** | Regeln mit mehreren Aktionen, „nur wenn …“, neuen Auslösern und langsamen Übergängen · Verlauf über Neustart, A/B-Vergleich · EDIT, Ebenen und große Tasten in der Studio-Leiste · Gast-Code · Home Assistant per MQTT, Companion-Rückmeldung · Regel-Taste am Stream Deck |
| **5.0** | Das große Update: Studio-Oberfläche am PC mit Design „Digitalpult“, Rückgängig (Strg+Z) mit Verlauf und Quelle, Live-Verbindung, offene Schnittstelle (Companion, Touch Portal, Streamer.bot, Home Assistant), Regeln „Wenn … dann …“, Kanal-Ordner und Rückgängig am Stream Deck, Tour nach dem Update |
| **4.9.1** | Stream Deck: Tasten neu gezeichnet mit Kanalfarbe und live Pegel, neue Pegel-Taste, DUCKING zeigt Auslöser und wie viel leiser |
| **4.9** | Stream Deck: eigenes Plugin – MUTE, SOLO, Lautstärke (auch Drehregler), Szenen, DUCKING, Aufnahme, Mute-Gruppen, ALLE STUMM, Musik; Tasten zeigen den Zustand |
| **4.8** | Studio-Pult: Aufnahme, Spektrum (RTA) im EQ, Mute-Gruppen, Szenen speichern, Name und Farbe, Lautheit (LUFS) – je ein Schalter · Chrome-Hinweis im Fenster „Fernbedienung“ |
| **4.7** | Studio-Fenster am PC: die Studio-Ansicht als eigenes Fenster – ohne Handy, auch wenn die Fernbedienung aus ist, nur auf diesem PC |
| **4.6** | Studio-Ansicht fürs Tablet: MIX mit Kanalzügen und Master, EDIT mit EQ-Kurve zum Ziehen, DYN (COMP, AUTO), APPS und STREAM-Anteil, PEGEL-Übersicht, Ebenen, Szenen, DUCKING, ALLE STUMM, Musik-Tasten |
| **4.5.2** | Fernbedienung: schmale Kanäle im Pult (Standard), Breite oben rechts mit S, M, L |
| **4.5.1** | Fernbedienung: alle Ausgänge mit Lautstärke, MUTE und Pegel · Taste FEIN und Feineinstellung in 0,1-dB-Schritten (Wert antippen) · Stereo-LED-Pegel, Skalenstriche, Kanalnummern |
| **4.5** | Tablet als Mischpult: senkrechte Fader mit Skala und Pegel, pro Kanal EQ (LO, MID, HI) mit EQ-Taste, PAN, SOLO und COMP, Apps per Tipp – Umschalter „Pult \| Liste“, alles abschaltbar |
| **4.4.1** | Fernbedienung zuverlässiger: robustere Verbindung, letzte Verbindungsversuche, Firewall-Prüfung mit „Firewall freigeben“, „Am PC testen“ |
| **4.4** | Fernbedienung vom Handy: Kanäle, Apps, Ausgang, Szenen und DUCKING im Browser – ohne App, per QR-Code, nur im Heimnetz mit Zugangscode |
| **4.3** | Ducking zeigt, wer auslöst · Halte-Taste, Soundboard als Auslöser, Vorlagen, „nur wenn …“ · Profil pro App, Kanal-Timer, Windows-Töne stumm beim Zocken, Kopfhörer-Akku · Steampunk, Arktis, Japan · Gewitter, Sternenwirbel, Glühwürmchen · Graffiti, Bücherregal, Serverraum · Plattenspieler |
| **4.2.7** | Installieren wahlweise in den Programme-Ordner (für alle Benutzer) oder nur für dich |
| **4.2.6** | „Auf GitHub“ und „Fehler melden“ direkt im Pult · die EXE baut GitHub jetzt selbst aus dem Quellcode |
| **4.2.5** | Updates automatisch installieren – neue Versionen kommen beim Start von selbst |
| **4.2.4** | Aufräumen nach Installieren und Deinstallieren ohne Hilfsbefehl im Hintergrund – weniger Fehlalarme beim Virenschutz |
| **4.2.3** | Ducking-Feinschliff: Lämpchen, kurze Geräusche ignorieren, Übergang einstellbar, MIKRO in den Ducking-Regeln |
| **4.2.2** | Ducking mit dem Mikrofon als Auslöser |
| **4.2.1** | Ducking mit mehreren Auslösern |
| **4.2** | Optik und Extras: Synthwave, Retro-Game, Cockpit, neue Hintergründe und Wände, RGB-Welle, Klang-Kunst |
| **4.1** | Einfach installieren und aktualisieren: Ein-Klick-Fenster, Update per Ziehen, Start-Schutz, Umzugs-Paket |
| **4.0** | Das große Update: parametrischer EQ, Kopfhörer-Profile, Overlay, Widget, OBS, WLED, Profi-Ton |

## Fehler gefunden oder eine Idee?

Unter **[Issues](../../issues/new/choose)** gibt es zwei kurze Formulare: **Fehler melden** und **Idee vorschlagen**. Noch schneller geht es aus dem Pult: Unter OPTIONEN → Allgemein **„GitHub-Links“** einschalten, dann öffnet **„Fehler melden“** das Formular mit schon eingetragener Version und Windows-Version. Hilfreich ist außerdem die Datei `Dokumente\Mischpult\Protokolle\fehler.log`.

Jede `Mischpult.exe` unter Releases baut GitHub selbst aus dem Quellcode hier im Projekt – nachvollziehbar unter **[Actions](../../actions)**.

---

<div align="center">

**Mischpult** · made by **D3r_Jan**

</div>
