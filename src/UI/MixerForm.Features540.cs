using System;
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
        private string _zgSig540;

        /// <summary>Zuege, die gerade im Pult stehen (leer, wenn der Bereich aus ist).</summary>
        private IEnumerable<Zg01Strip> ZgStrips540 => _settings.Zg01On ? (IEnumerable<Zg01Strip>)_zgStrips540 : Enumerable.Empty<Zg01Strip>();

        /// <summary>Einschalten, Port uebernehmen, ausschalten.</summary>
        private void ApplyZg540()
        {
            if (_settings.Zg01On)
            {
                if (_zg540 == null) { _zg540 = new ZgDeckClient(); _zg540.Changed += () => _zgDirty540 = true; }
                int port = _settings.Zg01PortOrDefault;
                if (_zg540.Running && _zg540.Port != port) _zg540.Stop();
                _zg540.Port = port;
                if (_zgStrips540.Count == 0)
                    foreach (var k in new[] { Zg01Strip.Kind.Mic, Zg01Strip.Kind.Voice, Zg01Strip.Kind.Game, Zg01Strip.Kind.Out })
                        _zgStrips540.Add(new Zg01Strip(this, _zg540, k) { BackColor = BodyColor });
                if (!_zg540.Running) _zg540.Start();
            }
            else _zg540?.Stop();
            _zgSig540 = null;
            try { SyncOutputs(); } catch { }
            foreach (var s in _zgStrips540) s.InvalidateChrome();
        }

        /// <summary>Aus dem UI-Takt: Pegel und – wenn sich etwas geaendert hat – den Zustand neu zeichnen.</summary>
        private void UpdateZg540(float dt)
        {
            if (!_settings.Zg01On || _zg540 == null) return;
            foreach (var s in _zgStrips540) s.Feed(dt);
            var z = _zg540;
            string sig = z.Connected + "|" + z.Device + "|" + z.Muted + "|" + z.MuteKey + "|" + z.FaderDown + "|" + z.Speaker + "|" + z.Hp + "|" + z.Sp + "|" + z.Self + "|" + z.Voice + "|" + z.Game + "|" + z.Status;
            if (!_zgDirty540 && sig == _zgSig540) return;
            _zgDirty540 = false;
            _zgSig540 = sig;
            foreach (var s in _zgStrips540) s.InvalidateChrome();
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
            m.Items.Add(new ToolStripMenuItem("ZGDeck: " + (_zg540?.Status ?? "aus")) { Enabled = false });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Einstellungen …", null, (o, e) => ShowSettings("Fenster & Verbindungen")));
            m.Items.Add(new ToolStripMenuItem("ZG01-Bereich ausblenden", null, (o, e) => { _settings.Zg01On = false; ApplyZg540(); ScheduleSave(); }));
            m.Show(at);
        }

        internal string ZgStatus540()
        {
            if (!_settings.Zg01On) return "aus";
            var z = _zg540;
            if (z == null) return "startet …";
            if (!z.Connected) return z.Status + " – ZGDeck starten (Port " + _settings.Zg01PortOrDefault.ToString(CultureInfo.InvariantCulture) + ")";
            return z.Device ? "Verbunden mit ZGDeck · " + (z.DeviceName ?? "ZG01") + (z.Muted ? " · Mikro stumm" : " · Mikro an") : "Verbunden mit ZGDeck – das ZG01 ist nicht angeschlossen";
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
        }
    }
}
