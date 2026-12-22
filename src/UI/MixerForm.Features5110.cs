using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.11: „Nur Geändertes“ in den OPTIONEN – links unten ein Schalter, der auf jeder Seite (und in der Suche) nur zeigt,
    /// was anders ist als beim ersten Start, mit dem Standardwert dabei. Rechtsklick auf eine Einstellung: „Auf Standard zurück“.
    /// Nutzt die Standardwerte der Uebersicht „Was ist eingeschaltet“ (4.1).
    /// </summary>
    internal sealed partial class MixerForm
    {
        private void Changed5110(SettingsWindow w)
        {
            if (w == null || w.IsDisposed) return;
            if (_settings.ChangedFilterOff)
            {
                w.SetChangedOnly(false);
                w.IsChanged = null; w.DefaultText = null; w.ResetAll = null; w.RowMenu = null;
                w.Invalidate(true);
                return;
            }
            w.IsChanged = r => Changed410(r.Source ?? r, Defaults410(w.Pages));
            w.DefaultText = r => DefaultText5110(r.Source ?? r, Defaults410(w.Pages));
            w.ResetAll = rows => ResetRows5110(rows);
            w.RowMenu = (row, pt) => RowMenu5110(w, row, pt);
            w.Invalidate(true);
            if (_demo && Environment.GetEnvironmentVariable("MISCHPULT_DEMO_CHANGED") == "1") w.SetChangedOnly(true);
        }

        /// <summary>Standardwert einer Zeile als Text (an/aus, Auswahl, Reglerwert).</summary>
        internal static string DefaultText5110(SRow r, Dictionary<SRow, object> def)
        {
            if (r == null || !def.TryGetValue(r, out object d) || d == null) return null;
            if (r is SToggle) return d is bool b ? (b ? "an" : "aus") : null;
            if (r is SChoice c && d is int i)
            {
                var opts = c.OptionsFunc?.Invoke() ?? c.Options;
                return opts != null && i >= 0 && i < opts.Length ? opts[i] : null;
            }
            if (r is SSlider s && d is float f) return s.Format != null ? s.Format(f) : f.ToString("0.##");
            return null;
        }

        /// <summary>Eine Zeile auf den Standardwert stellen.</summary>
        private bool ResetRow5110(SRow r, Dictionary<SRow, object> def)
        {
            if (r == null || !def.TryGetValue(r, out object d) || d == null || !Changed410(r, def)) return false;
            try
            {
                if (r is SToggle t && d is bool b) t.Set(b);
                else if (r is SChoice c && d is int i) c.Set(i);
                else if (r is SSlider s && d is float f) s.Set(f, true);
                else return false;
                return true;
            }
            catch { return false; }
        }

        private void RowMenu5110(SettingsWindow w, SRow row, Point screen)
        {
            if (w == null || w.IsDisposed || row == null) return;
            var src = row.Source ?? row;
            var def = Defaults410(w.Pages);
            if (!def.ContainsKey(src)) return;   // Knoepfe, Hinweise: kein Standardwert
            var m = NewMenu();
            bool changed = Changed410(src, def);
            string dt = DefaultText5110(src, def);
            var it = new ToolStripMenuItem(changed ? "Auf Standard zurück" + (dt != null ? " (" + dt + ")" : "") : "Steht auf Standard" + (dt != null ? " (" + dt + ")" : ""));
            it.Enabled = changed;
            it.Click += (s, e) =>
            {
                if (ResetRow5110(src, def)) { ScheduleSave(); ShowOsd("Auf Standard", src.Label, -1, Theme.Accent); }
                w.Invalidate(true);
            };
            m.Items.Add(it);
            if (!w.ChangedOnly)
            {
                var only = new ToolStripMenuItem("Nur Geändertes zeigen");
                only.Click += (s, e) => w.SetChangedOnly(true);
                m.Items.Add(only);
            }
            m.Show(screen);
        }

        /// <summary>„Alles hier auf Standard“: nachfragen, sichern, zuruecksetzen.</summary>
        private void ResetRows5110(List<SRow> rows)
        {
            var w = _settingsWin;
            if (w == null || rows == null) return;
            var def = Defaults410(w.Pages);
            rows = rows.Where(r => Changed410(r, def)).Distinct().ToList();
            if (rows.Count == 0) { ShowOsd("Standard", "Hier ist schon alles Standard", -1, Theme.Accent); return; }
            if (!_demo || Environment.GetEnvironmentVariable("MISCHPULT_DEMO_NOASK") != "1")
                if (MessageBox.Show(w, (rows.Count == 1 ? "1 Einstellung" : rows.Count + " Einstellungen") + " auf Standard stellen?\n\n" +
                        string.Join("\n", rows.Take(12).Select(r => "• " + r.Label + (DefaultText5110(r, def) is string d ? " → " + d : ""))) +
                        (rows.Count > 12 ? "\n• … und " + (rows.Count - 12) + " weitere" : "") +
                        "\n\nVorher wird gesichert (OPTIONEN → Sichern → Sicherung zurückholen).", "Mischpult", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            if (!_demo) { RememberWindow(); _settings.Save(); Update410.BackupSettings("vor-standard"); }
            int n = 0;
            foreach (var r in rows) if (ResetRow5110(r, def)) n++;
            ScheduleSave();
            w.Invalidate(true);
            ShowOsd("Auf Standard", n + (n == 1 ? " Einstellung" : " Einstellungen") + " zurückgestellt", -1, Theme.LedGreen);
        }

        /// <summary>Seite Allgemein (bei der Uebersicht).</summary>
        private void AddChanged5110(SPage p)
        {
            p.Toggle("„Nur Geändertes“ in den OPTIONEN", "Links unten ein Schalter „Nur Geändertes“: Jede Seite – und die Suche – zeigt dann nur, was anders ist als beim ersten Start, mit dem Standardwert dabei. " +
                    "Links an den Seiten steht, wie viel dort geändert ist. Rechtsklick auf eine Einstellung: „Auf Standard zurück“. Ändert selbst nichts.",
                () => !_settings.ChangedFilterOff, v => { _settings.ChangedFilterOff = !v; ScheduleSave(); Changed5110(_settingsWin); });
        }
    }
}
