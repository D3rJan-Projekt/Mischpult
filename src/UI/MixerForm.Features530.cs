using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.3 – fertige Szenen-Vorlagen fuer Einsteiger („Zocken“, „Streamen“, „Musik hören“, „Film-Abend“, „Meeting &amp; Telefon“,
    /// „Nachts leise“, „Konzentriert arbeiten“). Sie stellen sich selbst auf die Kanaele ein (gleiche Rollen-Erkennung wie die
    /// Ducking-Vorlagen) und legen mit einem Klick eine Szene an. Standard an (reine Hilfe), abschaltbar.
    /// </summary>
    internal sealed partial class MixerForm
    {
        private SceneStartWindow530 _sceneStartWin530;
        private bool SceneStartersOn530 => !_settings.SceneStartersOff;

        internal void ShowSceneStarters530()
        {
            if (_sceneStartWin530 != null && !_sceneStartWin530.IsDisposed) { _sceneStartWin530.Activate(); return; }
            var w = new SceneStartWindow530(_settings, ChannelById)
            {
                Create = plan => CreateStarterScene530(plan) != null,
                Load = name => { var sc = _settings.SceneNamed(name); if (sc != null) ApplyScene(sc, "Szene"); },
                Custom = () => BeginInvoke(new Action(SaveNewScene)),
            };
            w.FormClosed += (s, e) => _sceneStartWin530 = null;
            w.Location = OnScreen400(new Point(Left + (Width - w.Width) / 2, Top + Theme.Px(70)), w.Size);
            _sceneStartWin530 = w;
            w.Show(this);
        }

        /// <summary>Szene aus einer Vorlage: der jetzige Mix, nur die Lautstaerken der erkannten Kanaele nach Vorlage.</summary>
        internal Scene BuildStarterScene530(SceneStarterPlan plan)
        {
            var sc = CaptureScene(plan.S.Name);
            foreach (var kv in plan.Set)
            {
                var c = sc.Channels.Find(x => x.Id == kv.Key);
                if (c == null) continue;
                if (float.IsNegativeInfinity(kv.Value)) c.Mute = true;
                else { c.Mute = false; c.Fader = Math.Max(0f, Math.Min(1f, FaderLaw.DbToPos(kv.Value))); }
            }
            if (plan.S.Duck.HasValue) sc.DuckOn = plan.S.Duck.Value;
            return sc;
        }

        /// <summary>Anlegen – gibt es eine Szene mit dem Namen schon, wird sie ersetzt (Id bleibt, damit Hotkeys &amp; Co. weiter passen).</summary>
        private Scene CreateStarterScene530(SceneStarterPlan plan, bool quiet = false)
        {
            if (plan == null || !plan.Ok) return null;
            var sc = BuildStarterScene530(plan);
            var old = _settings.SceneNamed(sc.Name);
            if (old != null)
            {
                sc.Id = old.Id;
                sc.XfadeIdx = old.XfadeIdx;
                _settings.Scenes[_settings.Scenes.IndexOf(old)] = sc;
            }
            else _settings.Scenes.Add(sc);
            _sideSig500 = null;
            ScheduleSave();
            if (!quiet) ShowOsd(old != null ? "Szene ersetzt" : "Szene angelegt", sc.Name, -1, Theme.LedGreen);
            return sc;
        }

        // ================================================================ Einrichtungs-Assistent: „Wofür?“ und „Wie bedienen?“

        /// <summary>Wofuer: Ducking-Vorlage (Schluessel) und Szenen-Vorlagen (Schluessel). Index 0 = so lassen.</summary>
        internal static readonly string[] PurposeNames530 = { "So lassen", "Zocken mit Freunden", "Streamen & Aufnehmen", "Musik & Filme", "Arbeiten & Meetings", "Von allem etwas" };
        internal static readonly string[] PurposeDuck530 = { null, "zocken", "stream", "discord", "call", "discord" };
        internal static readonly string[][] PurposeScenes530 =
        {
            new string[0],
            new[] { "zocken", "musik", "nacht" },
            new[] { "stream", "zocken", "musik" },
            new[] { "musik", "film", "nacht" },
            new[] { "meeting", "fokus", "musik" },
            new[] { "zocken", "musik", "film", "meeting" },
        };

        private SetupWizard.Step PurposeStep530()
        {
            var hints = new List<string> { "Ducking und Szenen bleiben, wie sie sind." };
            for (int i = 1; i < PurposeNames530.Length; i++)
                hints.Add("Ducking „" + MixerSettings.FindStarter(PurposeDuck530[i]).Name + "“ · Szenen: " +
                          string.Join(", ", PurposeScenes530[i].Select(k => MixerSettings.FindSceneStarter(k).Name.Replace("Konzentriert arbeiten", "Arbeiten").Replace(" & Telefon", ""))));
            return new SetupWizard.Step
            {
                Title = "Wofür nutzt du den PC?",
                Text = "Danach stellt Mischpult das Ducking (Musik & Co. werden leiser, wenn jemand spricht) und ein paar fertige Szenen für deine Kanäle ein. Alles lässt sich später ändern – unter SZENEN und per Rechtsklick auf DUCKING.",
                Options = PurposeNames530, Hints = hints.ToArray(), Choice = 0,
            };
        }

        internal void ApplyPurpose530(int choice)
        {
            if (choice <= 0 || choice >= PurposeNames530.Length) return;
            var plan = _settings.PlanStarter(MixerSettings.FindStarter(PurposeDuck530[choice]));
            if (plan.Ok) { _settings.ApplyDuck(plan.Preset); _settings.Normalize(); _top.DuckOn = _settings.DuckOn; PushPolicy(); }
            foreach (var k in PurposeScenes530[choice])
            {
                var sp = _settings.PlanScene(MixerSettings.FindSceneStarter(k));
                if (sp.Ok && _settings.SceneNamed(sp.S.Name) == null) CreateStarterScene530(sp, true);   // vorhandene gleichen Namens bleiben
            }
            ShowOsd("Eingerichtet", PurposeNames530[choice], -1, Theme.LedGreen);
        }

        internal static readonly string[] UiNames530 = { "So lassen", "Klassisch", "Studio-Look", "Studio-Look für Touch" };

        private SetupWizard.Step UiStep530() => new SetupWizard.Step
        {
            Title = "Wie willst du bedienen?",
            Text = "Der Studio-Look hat rechts eine Leiste mit Szenen, DUCKING, AUFNAHME und OPTIONEN – die Leiste oben fällt weg. Für Touchscreens gibt es ihn mit großen Tasten.",
            Options = UiNames530,
            Hints = new[]
            {
                "Wie es gerade ist.",
                "Leiste oben mit allen Knöpfen – das bekannte Pult.",
                "Design „Digitalpult“, Studio-Leiste rechts, ohne Leiste oben. Die Leiste kannst du selbst zusammenstellen.",
                "Wie Studio-Look, mit großen Tasten zum Tippen.",
            },
            Choice = 0,
        };

        internal void ApplyUiChoice530(int choice)
        {
            if (choice <= 0) return;
            bool studio = choice >= 2;
            if (studio) { _settings.StudioUiTouch = choice == 3; _settings.StudioUiTopOn = false; }
            if (_settings.StudioUiOn != studio) SetStudioUi500(studio);
            else { ApplyStudioUi500(); ApplyTouch510(); }
            ApplyTouch510();
        }

        /// <summary>Eintrag im SZENEN-Menue.</summary>
        private void AddSceneStarterMenu530(ToolStripItemCollection items)
        {
            if (!SceneStartersOn530) return;
            items.Add(new ToolStripMenuItem("Fertige Szenen-Vorlagen …", null, (s, e) => BeginInvoke(new Action(ShowSceneStarters530)))
            { ToolTipText = "„Zocken“, „Film-Abend“, „Meeting“ … – stellen sich selbst auf deine Kanäle ein" });
        }

        // ================================================================ Vorschau (MISCHPULT_DEMO_SCENESTART=1 …)

        private void DemoShown530()
        {
            if (DemoOn("SCENESTART")) DemoLater(ShowSceneStarters530);
            if (DemoOn("SIDEOWN"))
            {
                var l = SideLayout530();
                int at = l.IndexOf("gap");
                var extra = new List<string>();
                if (_settings.Scenes.Count > 0) extra.Add("k:scene:" + _settings.Scenes[0].Id);
                var mus = _settings.Channels.FirstOrDefault(c => c.Name == "MUSIK");
                if (mus != null) extra.Add("k:mute:" + mus.Id);
                extra.Add("k:duckp:zocken");
                l.InsertRange(at >= 0 ? at + 1 : l.Count, extra);
                l.Remove("edit");
                _settings.StudioSideLayout = l;
                _settings.Normalize530();
            }
            if (DemoOn("SIDEEDIT")) DemoLater(ShowSideEditor530);
        }

        private void AddScenes530(SPage p)
        {
            p.Section("Szenen");
            p.Toggle("Fertige Szenen-Vorlagen", "Für den Anfang: Szenen mit Namen und Erklärung – „Zocken“, „Streamen“, „Musik hören“, „Film-Abend“, „Meeting & Telefon“, „Nachts leise“ und „Konzentriert arbeiten“. Mischpult erkennt deine Kanäle (CHAT, MUSIK, SPIEL, BROWSER, SYSTEM) und legt die Szene mit einem Klick an. Auch unter SZENEN.",
                () => SceneStartersOn530, v => { _settings.SceneStartersOff = !v; ScheduleSave(); });
            p.Button("Szenen-Vorlagen", "", "Auswählen …", r => ShowSceneStarters530(),
                () => _settings.Scenes.Count + (_settings.Scenes.Count == 1 ? " Szene" : " Szenen")).Visible = () => SceneStartersOn530;
        }
    }
}
