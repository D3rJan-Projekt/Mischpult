using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.2 – Ducking fuer Einsteiger: fertige Vorlagen mit Namen und Erklaerung („Discord &amp; Musik“, „Zocken mit Freunden“,
    /// „Streamen &amp; Aufnehmen“ …), die sich selbst auf die Kanaele dieses PCs einstellen. Gedrueckt halten = anhoeren,
    /// „Wie vorher“, eigene Vorlagen umbenennen. Standard an (reine Einsteiger-Hilfe), abschaltbar.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private bool _duckPreview520;
        private const string ProbeId520 = "@probe";
        private DuckPreset _duckBefore520;
        private DuckStartWindow520 _duckStartWin520;

        private bool StartersOn520 => !_settings.DuckStartersOff;

        /// <summary>„&amp;“ im Menue zeigen statt als Tastenkuerzel-Zeichen zu schlucken.</summary>
        private static string Amp520(string s) => (s ?? "").Replace("&", "&&");

        // ================================================================ Fenster

        internal void ShowDuckStarters520()
        {
            if (_duckStartWin520 != null && !_duckStartWin520.IsDisposed) { _duckStartWin520.Activate(); return; }
            _duckBefore520 = null;
            var w = new DuckStartWindow520(_settings, ChannelById, false)
            {
                ApplyPlan = ApplyStarter520,
                Preview = on => _duckPreview520 = on,
                Custom = () => BeginInvoke(new Action(ShowDuckDialog)),
                CanUndo = () => _duckBefore520 != null,
                Undo = UndoStarter520,
            };
            w.FormClosed += (s, e) => { _duckPreview520 = false; _duckStartWin520 = null; };
            w.Location = OnScreen400(new Point(Left + (Width - w.Width) / 2, Top + Theme.Px(70)), w.Size);
            _duckStartWin520 = w;
            w.Show(this);
        }

        /// <summary>Aus dem Ducking-Fenster: eine Vorlage nur auswaehlen (das Ducking-Fenster uebernimmt mit OK).</summary>
        private DuckPreset PickStarter520(IWin32Window owner)
        {
            using (var w = new DuckStartWindow520(_settings, ChannelById, true))
            {
                var o = owner as Form ?? this;
                w.Location = OnScreen400(new Point(o.Left + (o.Width - w.Width) / 2, o.Top + Theme.Px(30)), w.Size);
                return w.ShowDialog(owner ?? this) == DialogResult.OK ? w.Picked : null;
            }
        }

        // ================================================================ Uebernehmen

        private void ApplyStarter520(DuckStarterPlan plan)
        {
            if (plan == null || !plan.Ok) return;
            if (_duckBefore520 == null) _duckBefore520 = _settings.CaptureDuck("vorher");
            SetDuck520(plan.Preset, "Ducking-Vorlage", plan.S.Name);
        }

        private void UndoStarter520()
        {
            var b = _duckBefore520;
            if (b == null) return;
            _duckBefore520 = null;
            SetDuck520(b, "Ducking", "wie vorher");
        }

        private void SetDuck520(DuckPreset p, string osd, string text)
        {
            BeginWhy500(osd + " „" + text + "“");
            _settings.ApplyDuck(p);
            _settings.Normalize();
            _leak.Reset(); _leaks.Clear();
            _top.DuckOn = _settings.DuckOn;
            _top.Invalidate();
            _duckActive = !_duckActive;   // Anzeige im naechsten Tick neu setzen
            _duckWhoSig430 = null;
            PushPolicy();
            ScheduleSave();
            EndWhy500();
            ShowOsd(osd, text, -1, Theme.SoloAmber);
        }

        /// <summary>Name der Kanaele einer Vorlage, z. B. „CHAT → MUSIK, SPIEL“.</summary>
        private string PlanText520(DuckStarterPlan p) =>
            string.Join(" + ", p.Triggers.Select(DuckTriggerName)) + " → " + string.Join(", ", p.Targets.Select(DuckTriggerName));

        // ================================================================ Menue (Rechtsklick auf DUCKING)

        /// <summary>„Fertige Vorlagen ▸“ fuer das DUCKING-Menue.</summary>
        private void AddStarterMenu520(ContextMenuStrip m)
        {
            if (!StartersOn520) return;
            var sub = Sub("Fertige Vorlagen");
            var cur = _settings.CurrentStarter();
            foreach (var st in MixerSettings.DuckStarters)
            {
                var plan = _settings.PlanStarter(st);
                var item = new ToolStripMenuItem(Amp520(st.Name), null, (s, e) => { _duckBefore520 = null; ApplyStarter520(plan); })
                {
                    Checked = st == cur, Enabled = plan.Ok,
                    ToolTipText = st.Short + "\n" + (plan.Ok ? "Bei dir: " + PlanText520(plan) : "Dafür fehlt bei dir ein Kanal für " + string.Join(", ", plan.Missing) + "."),
                };
                sub.DropDownItems.Add(item);
            }
            sub.DropDownItems.Add(new ToolStripSeparator());
            sub.DropDownItems.Add(new ToolStripMenuItem("Alle mit Erklärung …", null, (s, e) => BeginInvoke(new Action(ShowDuckStarters520))));
            m.Items.Add(sub);
        }

        /// <summary>„Vorlage umbenennen ▸“ fuer eigene Vorlagen.</summary>
        private void AddRenameMenu520(ContextMenuStrip m, List<DuckPreset> list)
        {
            if (list == null || list.Count == 0) return;
            var ren = Sub("Vorlage umbenennen");
            foreach (var p in list)
            {
                var pp = p;
                ren.DropDownItems.Add(new ToolStripMenuItem(Amp520(p.Name) + " …", null, (s, e) => BeginInvoke(new Action(() => RenameDuckPreset520(pp)))));
            }
            m.Items.Add(ren);
        }

        private void RenameDuckPreset520(DuckPreset p)
        {
            using (var dlg = new InputDialog("Vorlage umbenennen", "Neuer Name für „" + p.Name + "“:", p.Name, 30))
            {
                if (dlg.ShowDialog(_settingsWin ?? (IWin32Window)this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
                string n = dlg.Value;
                if (n == p.Name) return;
                if ((_settings.DuckPresets ?? new List<DuckPreset>()).Any(x => x != p && string.Equals(x.Name, n, StringComparison.CurrentCultureIgnoreCase)))
                {
                    ShowOsd("Den Namen gibt es schon", n, -1, Theme.WarnText);
                    return;
                }
                p.Name = n;
                _settings.Normalize();
                ScheduleSave();
                ShowOsd("Vorlage umbenannt", p.Name, -1, Theme.SoloAmber);
            }
        }

        // ================================================================ Einstellungen (Automatik → Ducking)

        private void AddDuck520(SPage p)
        {
            p.Toggle("Fertige Ducking-Vorlagen", "Für den Anfang: Vorlagen mit Namen und Erklärung – „Discord & Musik“, „Zocken mit Freunden“, „Streamen & Aufnehmen“, „Telefonieren & Meetings“, „Film & Serie“, „Ganz sanft“ und „Fast stumm“. Ein Klick, und das Ducking ist für deine Kanäle eingestellt. Auch im Ducking-Fenster und per Rechtsklick auf DUCKING.",
                () => StartersOn520, v => { _settings.DuckStartersOff = !v; ScheduleSave(); });
            p.Button("Vorlage wählen", "", "Auswählen …", r => ShowDuckStarters520(),
                () => !_settings.DuckOn ? "Ducking ist aus" : _settings.CurrentStarter()?.Name ?? "eigene Einstellung").Visible = () => StartersOn520;
        }

        // ================================================================ Schnittstelle: …/api/v1/duck/preset/<Name>

        private KeyValuePair<int, string> ApiDuckPreset520(string name)
        {
            var own = _settings.DuckPresetsOn ? _settings.DuckPresets?.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)) : null;
            if (own != null) { SetDuck520(own, "Ducking-Vorlage", own.Name); return R500(200, "{\"ok\":true,\"preset\":" + J(own.Name) + "}"); }
            var st = StartersOn520 ? MixerSettings.FindStarter(name) : null;
            if (st != null)
            {
                var plan = _settings.PlanStarter(st);
                if (!plan.Ok) return Err500(409, "Dafür fehlt ein Kanal für " + string.Join(", ", plan.Missing));
                ApplyStarter520(plan);
                return R500(200, "{\"ok\":true,\"preset\":" + J(st.Name) + "}");
            }
            return Err500(404, "Ducking-Vorlage nicht gefunden: " + name);
        }

        // ================================================================ Vorschau (MISCHPULT_DEMO_DUCKSTART=1 …)

        private void DemoShown520()
        {
            if (DemoOn("DUCKSTARTAPPLY"))
            {
                var st = MixerSettings.FindStarter(Environment.GetEnvironmentVariable("MISCHPULT_DEMO_DUCKSTARTKEY") ?? "zocken");
                var plan = _settings.PlanStarter(st);
                if (plan.Ok) { _settings.ApplyDuck(plan.Preset); _settings.Normalize(); _top.DuckOn = _settings.DuckOn; }
            }
            if (DemoOn("DUCKSTART")) DemoLater(ShowDuckStarters520);
            if (DemoOn("DUCKSTARTPICK")) DemoLater(ShowDuckDialog);
            if (DemoOn("DUCKSTARTMENU")) DemoLater(() =>
            {
                var m = NewMenu();
                AddStarterMenu520(m);
                ShowMenuAt(m, _top.DuckButtonScreen);
                if (m.Items.Count > 0 && m.Items[0] is ToolStripMenuItem mi) mi.ShowDropDown();
            });
        }
    }
}
