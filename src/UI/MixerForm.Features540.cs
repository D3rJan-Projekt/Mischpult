using System;
using Mischpult.Audio;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Mischpult.Native;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.4: Yamaha ZG01 im Pult – ueber ZGDeck (das Steuer-Programm fuers ZG01). Eigener Bereich rechts bei den
    /// Ausgaengen: Mikro (Mute + Selbst-Hoeren), Voice und Game im Kopfhoerer, Kopfhoerer/Lautsprecher.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private ZgDeckClient _zg540;
        private readonly List<Zg01Strip> _zgStrips540 = new List<Zg01Strip>();
        private volatile bool _zgDirty540;
        private long _zgSig540 = long.MinValue;
        private readonly List<Zg01Strip> _zgGone570 = new List<Zg01Strip>();

        /// <summary>Zuege, die gerade im Pult stehen (leer, wenn der Bereich aus ist).</summary>
        private IEnumerable<Zg01Strip> ZgStrips540 => _settings.Zg01On ? (IEnumerable<Zg01Strip>)_zgStrips540 : Enumerable.Empty<Zg01Strip>();

        /// <summary>Einschalten, Port uebernehmen, ausschalten.</summary>
        private void ApplyZg540()
        {
            ZgDeckClient.Smooth583 = !_settings.Zg01SmoothOff && !_settings.MeterNowOn;   // 5.8.3
            if (_settings.Zg01On)
            {
                // 5.8.1: eine Zustands-Nachricht zeichnet nur noch die Zuege neu, bei denen sich etwas geaendert hat
                // („Nur Geaendertes neu zeichnen“ aus = wie bis 5.8 alle ZG01-Zuege)
                if (_zg540 == null) { _zg540 = new ZgDeckClient(); _zg540.Changed += () => { if (!StripBase.PartialChrome) _zgDirty540 = true; }; }
                int port = _settings.Zg01PortOrDefault;
                if (_zg540.Running && _zg540.Port != port) _zg540.Stop();
                _zg540.Port = port;
                // 5.7: Zug „ZG01 FX“ gleich hinter dem Mikro (Standard aus)
                var want = new List<Zg01Strip.Kind> { Zg01Strip.Kind.Mic };
                if (_settings.Zg01FxOn) want.Add(Zg01Strip.Kind.Fx);
                want.AddRange(new[] { Zg01Strip.Kind.Voice, Zg01Strip.Kind.Game, Zg01Strip.Kind.Out });
                if (!_zgStrips540.Select(z => z.What).SequenceEqual(want))
                {
                    var old = _zgStrips540.ToList();
                    _zgStrips540.Clear();
                    foreach (var k in want) _zgStrips540.Add(old.FirstOrDefault(z => z.What == k) ?? new Zg01Strip(this, _zg540, k) { BackColor = BodyColor });
                    _zgGone570.AddRange(old.Where(z => !_zgStrips540.Contains(z)));
                    var ord = _settings.OutputOrder;
                    if (want.Contains(Zg01Strip.Kind.Fx) && ord != null && ord.Count > 0 && !ord.Contains("zg:fx", StringComparer.OrdinalIgnoreCase))
                    {
                        int at = ord.FindIndex(k => string.Equals(k, "zg:mic", StringComparison.OrdinalIgnoreCase));
                        if (at >= 0) ord.Insert(at + 1, "zg:fx");
                    }
                }
                if (!_zg540.Running) _zg540.Start();
            }
            else _zg540?.Stop();
            _zgSig540 = long.MinValue;
            try { SyncOutputs(); } catch { }
            foreach (var s in _zgGone570) { try { s.Parent?.Controls.Remove(s); s.Dispose(); } catch { } }   // 5.7: abgeschalteter FX-Zug
            _zgGone570.Clear();
            foreach (var s in _zgStrips540) s.InvalidateChrome();
        }

        /// <summary>Aus dem UI-Takt: Pegel und – wenn sich etwas geaendert hat – den Zustand neu zeichnen.</summary>
        private void UpdateZg540(float dt)
        {
            if (!_settings.Zg01On || _zg540 == null) return;
            _zg540.Take581(LevelFlow.Seamless);   // 5.8.1: Pegel lueckenlos (hoechste Spitze seit dem letzten Bild)
            Note581(_zg540);                      // 5.8.1: Takt fuer die Bild-Statistik
            Now592(_clock.Elapsed.TotalSeconds);  // 5.9.2: ZG01-Pegel sofort (vom Windows-Pegel vorgezogen)
            foreach (var s in _zgStrips540) s.Feed(dt);
            TickSide590();   // 5.9: ZG01-Pegel in der Studio-Leiste
            var z = _zg540;
            // 5.6: Zahl statt Text – jedes Bild, ohne Muell fuer den Speicher
            int f = (z.Connected ? 1 : 0) | (z.Device ? 2 : 0) | (z.Muted ? 4 : 0) | (z.MuteKey ? 8 : 0) | (z.FaderDown ? 16 : 0) | (z.Speaker ? 32 : 0);
            long sig = ((((((long)f * 131 + z.Hp) * 131 + z.Sp) * 131 + z.Self) * 131 + z.Voice) * 131 + z.Game) * 31 + (z.Status?.GetHashCode() ?? 0);
            sig = sig * 1000003 + z.StateSerial;   // 5.7: Szenen, Effekte, Stream-Stumm
            if (!_zgDirty540 && sig == _zgSig540) return;
            bool force = _zgDirty540;
            _zgDirty540 = false;
            _zgSig540 = sig;
            foreach (var s in _zgStrips540) s.Refresh580(force);   // 5.8: nur der Zug, der sich geaendert hat
        }

        private void CleanupZg540()
        {
            try { _zg540?.Dispose(); } catch { }
            _zg540 = null;
        }

        private void RestyleZg540()
        {
            foreach (var s in _zgStrips540) { s.BackColor = BodyColor; s.InvalidateChrome(); }
        }

        /// <summary>Rechtsklick auf einen ZG01-Zug.</summary>
        internal void ShowZgMenu540(Zg01Strip strip, Point at)
        {
            var m = NewMenu();
            if (strip.What == Zg01Strip.Kind.Fx) { ShowZgFxMenu570(strip, at); return; }   // 5.7
            m.Items.Add(new ToolStripMenuItem("ZGDeck: " + (_zg540?.Status ?? "aus")) { Enabled = false });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Einstellungen …", null, (o, e) => ShowSettings("Fenster & Verbindungen")));
            AddZgStream570(m.Items, strip);          // 5.7: im Stream stumm
            AddZgShow590(m.Items);                   // 5.9.1: Leiste und Meterbridge an/aus
            AddDescItem550(m.Items, strip);          // 5.5: Beschreibung
            AddOutputMoveItems550(m.Items, strip);   // 5.5: nach links/rechts
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Diesen Zug ausblenden", null, (o, e) => ToggleHidden550(strip.BridgeKey))
            { ToolTipText = "Wieder einblenden: Studio-Leiste → Liste (Auge) oder hier im Menü eines anderen ZG01-Zugs" });
            var hid = _zgStrips540.Where(z => z != strip && StripHidden550(z)).ToList();
            foreach (var z in hid) { var zz = z; m.Items.Add(new ToolStripMenuItem("„" + zz.DisplayName + "“ wieder einblenden", null, (o, e) => ToggleHidden550(zz.BridgeKey))); }
            m.Items.Add(new ToolStripMenuItem("ZG01-Bereich ausblenden", null, (o, e) => { _settings.Zg01On = false; ApplyZg540(); ScheduleSave(); }));
            m.Show(at);
        }

        internal string ZgStatus540()
        {
            if (!_settings.Zg01On) return "aus";
            var z = _zg540;
            if (z == null) return "startet …";
            if (!z.Connected) return z.Status + " – ZGDeck starten (Port " + _settings.Zg01PortOrDefault.ToString(CultureInfo.InvariantCulture) + ")";
            string lv = !z.Device || !ZgDeckClient.Smooth583 ? "" : " · Pegel weich, " + Math.Round(1000.0 / Math.Max(1, z.Interval583)).ToString(CultureInfo.InvariantCulture) + " Messungen/s, " +
                Math.Round(z.Delay583).ToString(CultureInfo.InvariantCulture) + " ms später" + (z.HasTime583 ? "" : " (ZGDeck ab 0.19.2 für genaue Zeiten)");   // 5.8.3
            return z.Device ? "Verbunden mit ZGDeck · " + (z.DeviceName ?? "ZG01") + (z.Muted ? " · Mikro stumm" : " · Mikro an") + lv : "Verbunden mit ZGDeck – das ZG01 ist nicht angeschlossen";
        }

        private void AskZgPort540()
        {
            using (var d = new InputDialog("ZG01 (ZGDeck)", "Port von ZGDeck (1024 bis 65535, Standard 47812):", _settings.Zg01PortOrDefault.ToString(CultureInfo.InvariantCulture), 5))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (!int.TryParse(d.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int port) || port < 1024 || port > 65535)
                {
                    ShowOsd("ZG01", "Ungültiger Port", -1, Theme.MuteRed);
                    return;
                }
                _settings.Zg01Port = port;
                ApplyZg540();
                ScheduleSave();
            }
        }

        // ================================================================ 5.4.1: Schnittstelle „mix“ – Kanaele mit Pegeln fuer ein zweites Pult

        private static string Num541(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "null" : Math.Round(v, 1).ToString("0.0", CultureInfo.InvariantCulture);
        private static string PkDb541(float lin) => lin <= 1e-6f ? "-90.0" : Num541(Math.Max(-90f, 20f * (float)Math.Log10(lin)));
        private static string Hex541(int argb) => "#" + (argb & 0xffffff).ToString("x6", CultureInfo.InvariantCulture);

        /// <summary>
        /// GET …/api/v1/mix – Kanaele, Gruppen und Ausgang mit Fader, MUTE, SOLO, Farbe und Pegel (dB, links/rechts).
        /// Fuer ZGDeck, das die Kanaele des Pults mit anzeigt. Fader: pos 0..1 (wie …/volume/NN%), db = Lautstaerke.
        /// </summary>
        private string ApiMix540()
        {
            var sb = new System.Text.StringBuilder(4096);
            sb.Append("{\"ok\":true,\"version\":").Append(J(Program.Version)).Append(",\"curve\":[");
            var cp = FaderLaw.CurvePos;
            for (int i = 0; i < cp.Length; i++) sb.Append(i > 0 ? "," : "").Append(cp[i].ToString("0.###", CultureInfo.InvariantCulture));
            sb.Append("],\"curveDb\":[-90,-60,-40,-30,-20,-10,-5,0],\"channels\":[");
            bool first = true;
            foreach (var c in _settings.Channels.Where(x => !x.Hidden))
            {
                float[] pk = _channelPeak.TryGetValue(c.Id, out var p4) ? p4 : null;
                sb.Append(first ? "" : ",").Append("{\"id\":").Append(J("ch:" + c.Id)).Append(",\"name\":").Append(J(c.Name)).Append(",\"color\":").Append(J(Hex541(c.Color)))
                  .Append(",\"pos\":").Append(c.Fader.ToString("0.####", CultureInfo.InvariantCulture)).Append(",\"db\":").Append(Db500(c.Fader))
                  .Append(",\"mute\":").Append(c.Mute ? "true" : "false").Append(",\"solo\":").Append(c.Solo ? "true" : "false").Append(",\"lock\":").Append(c.FaderLock ? "true" : "false")
                  .Append(",\"l\":").Append(PkDb541(pk != null ? pk[0] : 0f)).Append(",\"r\":").Append(PkDb541(pk != null ? pk[1] : 0f)).Append('}');
                first = false;
            }
            sb.Append("],\"groups\":[");
            first = true;
            foreach (var g in _settings.Groups)
            {
                var pk = GroupPeak(g);
                sb.Append(first ? "" : ",").Append("{\"id\":").Append(J("grp:" + g.Id)).Append(",\"name\":").Append(J(g.Name)).Append(",\"color\":").Append(J(Hex541(g.Color)))
                  .Append(",\"pos\":").Append(g.Fader.ToString("0.####", CultureInfo.InvariantCulture)).Append(",\"db\":").Append(Db500(g.Fader))
                  .Append(",\"mute\":").Append(g.Mute ? "true" : "false").Append(",\"l\":").Append(PkDb541(pk != null && pk.Length > 0 ? pk[0] : 0f)).Append(",\"r\":").Append(PkDb541(pk != null && pk.Length > 1 ? pk[1] : 0f)).Append('}');
                first = false;
            }
            sb.Append(']');
            var d = DefaultDevice;
            if (d != null)
                sb.Append(",\"master\":{\"name\":").Append(J(d.Name)).Append(",\"percent\":").Append(((int)Math.Round(d.Volume * 100)).ToString(CultureInfo.InvariantCulture))
                  .Append(",\"mute\":").Append(d.Mute ? "true" : "false").Append(",\"l\":").Append(PkDb541(_master?.LastPeakL ?? 0f)).Append(",\"r\":").Append(PkDb541(_master?.LastPeakR ?? 0f)).Append('}');
            sb.Append(",\"duck\":").Append(_settings.DuckOn ? "true" : "false").Append('}');
            return sb.ToString();
        }

        // ================================================================ Einstellungen (Fenster & Verbindungen)

        private void AddZg540(SPage p)
        {
            p.Section("Yamaha ZG01 (ZGDeck)");
            p.Toggle("ZG01 (ZGDeck)", "Zeigt dein Yamaha ZG01 als eigenen Bereich im Pult: Mikro mit ON AIR / STUMM (auch wenn der Mic-Regler am ZG01 ganz unten ist), " +
                    "Selbst-Hören, Voice und Game im Kopfhörer und die Kopfhörer- bzw. Lautsprecher-Lautstärke – mit Pegeln. Braucht ZGDeck (ab 0.17), das im Hintergrund läuft. Nur auf diesem PC.",
                () => _settings.Zg01On, v => { _settings.Zg01On = v; ApplyZg540(); ScheduleSave(); });
            p.Button("Port", "Nur ändern, wenn du in ZGDeck einen anderen Port eingestellt hast. Standard ist 47812.", "Ändern …", r => AskZgPort540(),
                () => _settings.Zg01PortOrDefault.ToString(CultureInfo.InvariantCulture)).Visible = () => _settings.Zg01On;
            p.Info("Zustand", () => ZgStatus540()).Visible = () => _settings.Zg01On;
            p.Toggle("ZG01-Pegel weich", "Die ZG01-Pegel laufen so flüssig wie die anderen: Mischpult merkt sich jede Messung mit ihrer Zeit und zeigt in jedem Bild den passenden Zwischenwert. " +   // 5.8.3
                    "Dafür laufen sie ein paar Millisekunden hinterher (steht oben bei „Zustand“). Am besten mit ZGDeck ab 0.19.2 – das schickt jede Messung sofort mit genauer Zeit.",
                () => !_settings.Zg01SmoothOff, v => { _settings.Zg01SmoothOff = !v; ZgDeckClient.Smooth583 = v && !_settings.MeterNowOn; _zg540?.Subscribe583(); ScheduleSave(); }).Visible = () => _settings.Zg01On;
            p.Toggle("ZG01-Pegel sofort", () => "Die ZG01-Pegel kommen über ZGDeck und laufen darum sichtbar hinter den Windows-Pegeln her. Denselben Ton gibt es am PC schon früher: am Windows-Gerät des ZG01 " +   // 5.9.2
                    "(Lautsprecher = GAME, Voice = VOICE, Mikrofon = MIC). Mischpult misst laufend, wie viel später und wie viel lauter oder leiser der ZG01-Pegel ist, und lässt ihn dann sofort " +
                    "mit dem Windows-Pegel anspringen – was nur am ZG01 ankommt (Line-In, Konsole …), zeigt weiter der ZG01-Pegel. Nur wenn beide sicher zusammenpassen; nach Regler- oder " +
                    "Lautstärke-Änderung wird ein paar Sekunden neu gemessen (Ton muss laufen). Aus = nur, was ZGDeck schickt.\nGerade: " + ZgNowText592(),
                () => !_settings.Zg01NowOff, v => SetZgNow592(v)).Visible = () => _settings.Zg01On;
            AddZgDuck5110(p);   // 5.11: ZG01 im Ducking
            p.Toggle("ZG01: Effekte & Szenen", "Zusätzlicher Zug „ZG01 FX“ gleich hinter dem Mikro: Effekt aus ZGDeck wählen und an/aus, Szenen 1–16 (Bank A–D) laden, " +   // 5.7
                    "Stimm-Verwandler, Radio/Tremolo und Hall einzeln schalten, Fader = Hall-Anteil, Pegel = Mikro nach den Effekten. Braucht ZGDeck ab 0.19.1.",
                () => _settings.Zg01FxOn, v => { _settings.Zg01FxOn = v; ApplyZg540(); _sideSig500 = null; ScheduleSave(); }).Visible = () => _settings.Zg01On;
            p.Toggle("ZG01 in der Meterbridge", "Die ZG01-Spalten oben in der Meterbridge zeigen rechts neben dem Namen ein rotes MUTE, wenn der Kanal stumm ist, " +   // 5.9
                    "und ein Stream-Licht: rot = geht in den Stream, Ring mit Strich = im Stream stumm. Beim Zeigen auf die Spalte steht es auch als Text. Standard aus.",
                () => _settings.Zg01BridgeOn, v => SetZgBridge590(v)).Visible = () => _settings.Zg01On;
            p.Toggle("ZG01 in der Studio-Leiste", "Baustein „ZG01“ in der Leiste rechts (Studio-Oberfläche): je Kanal (MIC, VOICE, GAME, Kopfhörer) eine Zeile mit Pegel, " +   // 5.9
                    "M-Taste (stumm an/aus) und Stream-Licht (Klick: im Stream stumm an/aus). Klick auf den Namen springt zum Zug. Steht hinter den Szenen; " +
                    "in der eigenen Leisten-Reihenfolge kannst du ihn verschieben. Standard aus.",
                () => _settings.Zg01SideOn, v => SetZgSide590(v)).Visible = () => _settings.Zg01On;
            p.Button("Ausgeblendete ZG01-Züge", "Wieder ins Pult holen, was du per Rechtsklick → „Diesen Zug ausblenden“ weggenommen hast.", "Einblenden", r =>   // 5.5
            {
                _settings.HiddenStrips.RemoveAll(k => k.StartsWith("zg:", StringComparison.OrdinalIgnoreCase));
                SyncOutputs();
                _sideSig500 = null;
                ScheduleSave();
            }).Visible = () => _settings.Zg01On && _settings.HiddenStrips.Any(k => k.StartsWith("zg:", StringComparison.OrdinalIgnoreCase));
        }
    }
}
