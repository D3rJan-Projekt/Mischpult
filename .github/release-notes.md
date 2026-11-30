**Mischpult 4.9.1** – App-Audio-Mixer für Windows, made by D3r_Jan

**Herunterladen:** unten bei „Assets“ auf `Mischpult.exe` klicken, dann starten – das Ein-Klick-Fenster fragt: installieren oder nur ausprobieren. Ein Update geht genauso: neue EXE starten → „Aktualisieren“, deine Einstellungen bleiben.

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
