using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 4.9 – Stream Deck: ein eigenes Plugin fuer die Stream-Deck-Software von Elgato (Tasten fuer MUTE, SOLO, Lautstaerke –
    /// auch per Drehregler –, Szenen, DUCKING, Aufnahme, Mute-Gruppen, ALLE STUMM und Musik). Das Plugin spricht ueber den
    /// kleinen Server nur fuer diesen PC (wie das Studio-Fenster, 127.0.0.1); Port und Code stehen in
    /// %LOCALAPPDATA%\Mischpult\streamdeck.json. Schalter „Stream Deck“ (Standard aus), Knopf „Plugin installieren …“.
    /// </summary>
    internal sealed partial class MixerForm
    {
        internal const string SdPluginId490 = "com.d3rjan.mischpult";
        private string _sdCfgWritten490;

        /// <summary>Der Server nur fuer diesen PC laeuft fuers Studio-Fenster und/oder fuers Stream Deck.</summary>
        private bool LocalApiOn490 => _settings.StudioWinOn || _settings.StreamDeckOn;

        internal static string SdConfigPath490() =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mischpult", "streamdeck.json");

        /// <summary>Port und Code fuers Plugin hinschreiben (nur wenn sich etwas geaendert hat), bzw. loeschen, wenn aus.</summary>
        private void SyncSdConfig490()
        {
            string want = _settings.StreamDeckOn && _studio470 != null
                ? "{\"port\":" + _studio470.Port.ToString(CultureInfo.InvariantCulture) + ",\"code\":\"" + _settings.StudioCode + "\",\"ver\":\"" + Program.Version + "\"}"
                : null;
            if (want == _sdCfgWritten490) return;
            string p = SdConfigPath490();
            try
            {
                if (want == null) { if (File.Exists(p)) File.Delete(p); }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(p));
                    File.WriteAllText(p, want, new UTF8Encoding(false));
                }
                _sdCfgWritten490 = want;
            }
            catch { }
        }

        /// <summary>Dateien des Plugins aus der EXE (Name im Plugin-Ordner -> Inhalt).</summary>
        internal static System.Collections.Generic.List<Tuple<string, byte[]>> SdPluginFiles490()
        {
            var asm = Assembly.GetExecutingAssembly();
            var l = new System.Collections.Generic.List<Tuple<string, byte[]>>();
            foreach (var n in asm.GetManifestResourceNames().Where(x => x.StartsWith("Mischpult.sd/", StringComparison.Ordinal)).OrderBy(x => x, StringComparer.Ordinal))
                using (var s = asm.GetManifestResourceStream(n))
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    l.Add(Tuple.Create(n.Substring("Mischpult.sd/".Length).Replace('\\', '/'), ms.ToArray()));
                }
            return l;
        }

        /// <summary>Die Datei „….streamDeckPlugin“ bauen (ZIP mit dem Ordner „com.d3rjan.mischpult.sdPlugin“).</summary>
        internal static string BuildSdPlugin490(string folder)
        {
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, SdPluginId490 + ".streamDeckPlugin");
            if (File.Exists(file)) File.Delete(file);
            using (var fs = new FileStream(file, FileMode.CreateNew))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
                foreach (var f in SdPluginFiles490())
                {
                    var e = zip.CreateEntry(SdPluginId490 + ".sdPlugin/" + f.Item1, CompressionLevel.Optimal);
                    using (var w = e.Open()) w.Write(f.Item2, 0, f.Item2.Length);
                }
            return file;
        }

        private void InstallSdPlugin490()
        {
            string file;
            try { file = BuildSdPlugin490(Path.Combine(Path.GetTempPath(), "Mischpult")); }
            catch (Exception ex) { MessageBox.Show(this, "Das Plugin ließ sich nicht anlegen: " + ex.Message, "Mischpult", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (!_settings.StreamDeckOn) { _settings.StreamDeckOn = true; ScheduleSave(); StartStudio470(); SyncSdConfig490(); }
            if (_demo) { ShowOsd("Stream Deck", file, -1, Theme.Accent); return; }   // Vorschau: nur anlegen
            try
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });   // die Stream-Deck-Software installiert es
                ShowOsd("Stream Deck", "Plugin wird installiert – danach in der Stream-Deck-Software unter „Mischpult“", -1, Theme.Accent);
            }
            catch
            {
                if (MessageBox.Show(this, "Die Stream-Deck-Software von Elgato wurde nicht gefunden.\n\nBitte zuerst die Stream-Deck-Software installieren und dann nochmal „Plugin installieren …“ klicken.\n\nOrdner mit dem Plugin öffnen?",
                        "Mischpult", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    OpenUri(Path.GetDirectoryName(file));
            }
        }

        private string SdStatus490()
        {
            if (!_settings.StreamDeckOn) return "Aus.";
            if (_studio470 == null) return "Startet …";
            bool asked = (DateTime.UtcNow - _studio470.LastRequestUtc).TotalSeconds < 5;
            return "Bereit (nur dieser PC, Port " + _studio470.Port.ToString(CultureInfo.InvariantCulture) + ")" + (asked ? " – das Plugin bzw. Studio-Fenster ist verbunden." : " – noch keine Verbindung. Plugin installieren und eine Mischpult-Taste aufs Stream Deck ziehen.");
        }

        private void AddStreamDeck490(SPage p)
        {
            p.Section("Stream Deck");
            p.Toggle("Stream Deck", "Tasten fürs Stream Deck von Elgato: MUTE, SOLO, Lautstärke (auch per Drehregler beim Stream Deck +), Szenen, DUCKING, Aufnahme, Mute-Gruppen, ALLE STUMM und Musik. Die Tasten zeigen, was gerade an ist. " +
                    "Danach „Plugin installieren …“ klicken – in der Stream-Deck-Software erscheint die Gruppe „Mischpult“. Nur auf diesem PC, kein Heimnetz nötig.",
                () => _settings.StreamDeckOn, v =>
                {
                    _settings.StreamDeckOn = v;
                    if (v) StartStudio470(); else if (!LocalApiOn490) StopStudio470();
                    SyncSdConfig490();
                    ScheduleSave();
                });
            p.Button("Plugin installieren", "Legt das Mischpult-Plugin an und öffnet es mit der Stream-Deck-Software (die muss installiert sein). Nach einem Mischpult-Update am besten nochmal installieren.", "Plugin installieren …", r => InstallSdPlugin490())
                .Visible = () => _settings.StreamDeckOn;
            p.Info("Zustand", () => SdStatus490()).Visible = () => _settings.StreamDeckOn;
        }
    }
}
