using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>
    /// 5.3 – Studio-Leiste selbst zusammenstellen: Bausteine (Anzeige, Musik, Szenen, DUCKING …) an/aus und in eigener
    /// Reihenfolge, dazu eigene Tasten (Szene, Sound, Kanal stumm, Regel, Ducking-Vorlage) und die Leiste links oder rechts.
    /// Ohne eigene Reihenfolge sieht die Leiste aus wie bisher.
    /// </summary>
    internal sealed partial class MixerForm
    {
        /// <summary>Alle Bausteine in Standard-Reihenfolge.</summary>
        internal static readonly string[] SideBlocks530 = { "disp", "view", "media", "layers", "edit", "ab", "scenes", "zg01", "mgroups", "list", "gap", "rec", "replay", "night", "scheck", "undo", "duck", "mall", "opt" };   // 5.5: view, list; 5.11: scheck

        internal static string SideBlockName530(string id)
        {
            switch (id)
            {
                case "disp": return "Anzeige (Musik / Szene)";
                case "media": return "Musik-Tasten ⏮ ⏯ ⏭";
                case "layers": return "Ebenen (mit Gruppen)";
                case "view": return "ANSICHT: alle / Eingänge / Ausgänge";
                case "list": return "Liste aller Züge";
                case "zg01": return "ZG01: Pegel, Stumm, Stream (wenn an)";   // 5.9
                case "edit": return "EDIT (EQ-Kurve)";
                case "ab": return "A / B-Vergleich";
                case "scenes": return "Szenen";
                case "mgroups": return "Mute-Gruppen";
                case "gap": return "Lücke (schiebt den Rest nach unten)";
                case "rec": return "AUFNAHME";
                case "replay": return "REPLAY (wenn an)";
                case "night": return "NACHT";
                case "scheck": return "STREAM-CHECK (wenn an)";   // 5.11
                case "undo": return "ZURÜCK";
                case "duck": return "DUCKING";
                case "mall": return "ALLE STUMM";
                case "opt": return "OPTIONEN und ⋯";
                default: return null;
            }
        }

        /// <summary>Die Leiste, wie sie ohne eigene Reihenfolge aussieht (Musik, AUFNAHME, NACHT, OPTIONEN nur ohne Leiste oben).</summary>
        internal List<string> DefaultSideLayout530() =>
            SideBlocks530.Where(b => TopHidden521 || (b != "media" && b != "rec" && b != "replay" && b != "night" && b != "opt")).ToList();

        private bool OwnSideLayout530 => _settings.StudioSideLayout != null && _settings.StudioSideLayout.Count > 0;

        /// <summary>Die Leiste, wie sie gerade gebaut wird – OPTIONEN bleibt ohne Leiste oben immer erreichbar.</summary>
        internal List<string> SideLayout530()
        {
            var l = OwnSideLayout530 ? _settings.StudioSideLayout.ToList() : DefaultSideLayout530();
            if (TopHidden521 && !l.Contains("opt")) l.Add("opt");
            if (ZgSideShown590 && !l.Contains("zg01"))   // 5.9: eingeschaltet, aber nicht in der eigenen Reihenfolge – hinter die Szenen
            {
                int at = l.IndexOf("scenes");
                if (at < 0) at = l.IndexOf("list") - 1;
                if (at < 0) at = Math.Max(-1, l.IndexOf("gap") - 1);
                l.Insert(Math.Max(0, Math.Min(l.Count, at + 1)), "zg01");
            }
            if (_settings.StreamCheckOn && !l.Contains("scheck"))   // 5.11: eingeschaltet, aber nicht in der eigenen Reihenfolge – vor DUCKING
            {
                int at = l.IndexOf("duck");
                if (at < 0) at = l.IndexOf("mall");
                if (at < 0) at = l.IndexOf("opt");
                l.Insert(at < 0 ? l.Count : at, "scheck");
            }
            return l;
        }

        /// <summary>Einen Baustein oder eine eigene Taste in die Leiste legen.</summary>
        private void AddSideBlock530(List<StudioSide500.Item> l, string id, Scene sc, NowPlayingInfo np)
        {
            switch (id)
            {
                case "disp":
                    if (np != null && (!string.IsNullOrEmpty(np.Title) || !string.IsNullOrEmpty(np.Artist)))
                        l.Add(new StudioSide500.Item { Kind = 4, Id = TopHidden521 ? "np" : null, Small = np.Playing ? "▶ LÄUFT" : "❚❚ PAUSE", Text = string.Join(" – ", new[] { np.Artist, np.Title }.Where(x => !string.IsNullOrEmpty(x))) });
                    else l.Add(new StudioSide500.Item { Kind = 4, Small = sc != null ? "SZENE" : "MISCHPULT", Text = sc != null ? sc.Name : Environment.MachineName });
                    if (TopHidden521 && _top.StatusWarning && !string.IsNullOrEmpty(_top.Status))
                        l.Add(new StudioSide500.Item { Kind = 4, Id = "status", Warn = true, Small = "HINWEIS", Text = _top.Status });
                    break;
                case "media": AddTopItems521(l, 0, np); break;
                case "layers":
                    if (_settings.Groups.Count == 0) break;
                    l.Add(new StudioSide500.Item { Kind = 2, Text = "EBENE" });
                    l.Add(new StudioSide500.Item { Id = "lay:0", Text = "ALLE", On = _layer510 == 0 });
                    l.Add(new StudioSide500.Item { Id = "lay:1", Text = "KANÄLE", On = _layer510 == 1 });
                    l.Add(new StudioSide500.Item { Id = "lay:2", Text = "GRUPPEN", On = _layer510 == 2 });
                    break;
                case "edit": l.Add(new StudioSide500.Item { Id = "edit", Text = "EDIT ▾", Small = "EQ-Kurve" }); break;
                case "ab":
                    if (!_settings.AbOn) break;
                    l.Add(new StudioSide500.Item { Id = "ab", Text = "A / B", Small = _settings.AbA == null ? "A merken" : _settings.AbB == null ? "B merken" : _abCur510 == 1 ? "jetzt B" : _abCur510 == 0 ? "jetzt A" : "wechseln", On = _abCur510 >= 0 && _settings.AbB != null });
                    break;
                case "scenes":
                    l.Add(new StudioSide500.Item { Kind = 2, Text = "SZENEN" });
                    foreach (var s in _settings.Scenes)
                        if (s != null && !string.IsNullOrEmpty(s.Id)) l.Add(new StudioSide500.Item { Id = "sc:" + s.Id, Text = s.Name ?? "Szene", On = s.Id == _sceneLit346 });
                    l.Add(new StudioSide500.Item { Id = "scadd", Text = "＋ SPEICHERN" });
                    break;
                case "mgroups":
                    if (!_settings.MuteGroupsOn || _settings.MuteGroups == null || _settings.MuteGroups.Count == 0) break;
                    l.Add(new StudioSide500.Item { Kind = 2, Text = "MUTE-GRUPPEN" });
                    for (int i = 0; i < _settings.MuteGroups.Count; i++)
                        l.Add(new StudioSide500.Item { Id = "mg:" + i, Text = _settings.MuteGroups[i].Name ?? "Gruppe", On = _settings.MuteGroups[i].On });
                    break;
                case "gap": l.Add(new StudioSide500.Item { Kind = 3 }); break;
                case "zg01": AddZgSide590(l); break;   // 5.9
                case "rec": l.Add(new StudioSide500.Item { Id = "rec", Text = _top.RecOn ? (_top.RecText ?? "REC") : "AUFNAHME", On = _top.RecOn }); break;
                case "night": l.Add(new StudioSide500.Item { Id = "night", Text = "NACHT", On = _settings.NightMode }); break;
                case "scheck": AddSide5110(l); break;   // 5.11: Stream-Check
                case "replay":
                    if (_settings.ReplayOn) l.Add(new StudioSide500.Item { Id = "replay", Text = "REPLAY", Small = ReplaySavedRecently530 ? "gespeichert ✓" : "letzte " + _settings.ReplaySecondsOrDefault + " s", On = ReplaySavedRecently530 });
                    break;
                case "undo":
                    if (!_settings.UndoOn) break;
                    string u = UndoText500;
                    l.Add(new StudioSide500.Item { Id = "undo", Text = "↶ ZURÜCK", Small = u ?? "nichts", Off = u == null });
                    break;
                case "duck":
                    string who = _settings.DuckOn ? RemoteDuckWho440(DuckSources430(_sideNow500)) : null;
                    l.Add(new StudioSide500.Item { Id = "duck", Kind = 1, Text = "DUCKING", Small = _settings.DuckOn ? (who ?? "AN") : "AUS", On = _settings.DuckOn, Act = _settings.DuckOn && _duckActive });
                    break;
                case "mall":
                    var ch = _settings.Channels.Where(c => !c.Hidden).ToList();
                    l.Add(new StudioSide500.Item { Id = "mall", Kind = 1, Text = "ALLE\nSTUMM", On = ch.Count > 0 && ch.All(c => c.Mute) });
                    break;
                case "opt": AddTopItems521(l, 2, np); break;
                default:
                    if (AddSideBlock550(l, id)) break;   // 5.5: ANSICHT, Zug-Liste
                    var k = CustomKeyItem530(id);
                    if (k != null) l.Add(k);
                    break;
            }
        }

        // ================================================================ eigene Tasten: k:scene:<id>, k:sound:<id>, k:mute:<kanal>, k:rule:<id>, k:duckp:<name>

        private StudioSide500.Item CustomKeyItem530(string id)
        {
            if (id == null || !id.StartsWith("k:")) return null;
            int c = id.IndexOf(':', 2);
            if (c < 0) return null;
            string kind = id.Substring(2, c - 2), arg = id.Substring(c + 1);
            switch (kind)
            {
                case "scene":
                {
                    var sc = _settings.Scenes.FirstOrDefault(x => x?.Id == arg);
                    return sc == null ? null : new StudioSide500.Item { Id = id, Text = sc.Name ?? "Szene", Small = "Szene", On = sc.Id == _sceneLit346 };
                }
                case "sound":
                {
                    var sp = _settings.Sounds.FirstOrDefault(x => x?.Id == arg);
                    return sp == null ? null : new StudioSide500.Item { Id = id, Text = sp.Name ?? "Sound", Small = "▶ Sound" };
                }
                case "mute":
                {
                    var ch = ChannelById(arg);
                    return ch == null ? null : new StudioSide500.Item { Id = id, Text = ch.Name, Small = ch.Mute ? "STUMM" : "an", On = ch.Mute };
                }
                case "rule":
                {
                    var r = FindRule510(arg);
                    if (r == null) return null;
                    int i = _settings.Rules.IndexOf(r);
                    return new StudioSide500.Item { Id = id, Text = RuleLabel510(r, i), Small = r.Off || !_settings.RulesOn ? "aus" : "Regel", On = RuleActive510(r), Off = r.Off || !_settings.RulesOn };
                }
                case "duckp":
                {
                    var own = _settings.DuckPresets?.FirstOrDefault(x => string.Equals(x.Name, arg, StringComparison.CurrentCultureIgnoreCase));
                    var st = own == null ? MixerSettings.FindStarter(arg) : null;
                    if (own == null && st == null) return null;
                    string name = own?.Name ?? st.Name;
                    return new StudioSide500.Item { Id = id, Text = name, Small = "Ducking", On = DuckPresetActive530(arg) };
                }
            }
            return null;
        }

        /// <summary>Ist diese Ducking-Vorlage (eigene oder fertige) gerade eingestellt?</summary>
        internal bool DuckPresetActive530(string name)
        {
            var st = MixerSettings.FindStarter(name);
            if (st != null && _settings.CurrentStarter() == st) return true;
            var own = _settings.DuckPresets?.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
            if (own == null || !_settings.DuckOn) return false;
            var cur = _settings.CaptureDuck("");
            var ot = own.Triggers ?? new List<string> { own.Trigger };
            var ct = cur.Triggers ?? new List<string> { cur.Trigger };
            return Math.Abs(own.Amount - cur.Amount) < 0.5f && ot.OrderBy(x => x).SequenceEqual(ct.OrderBy(x => x))
                && (own.Targets ?? new List<string>()).OrderBy(x => x).SequenceEqual((cur.Targets ?? new List<string>()).OrderBy(x => x));
        }

        /// <summary>Ducking-Vorlage per Name oder Schluessel laden (eigene zuerst). null = geklappt, sonst warum nicht.</summary>
        internal string ApplyDuckByName530(string name)
        {
            var own = _settings.DuckPresetsOn ? _settings.DuckPresets?.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)) : null;
            if (own != null) { SetDuck520(own, "Ducking-Vorlage", own.Name); return null; }
            var st = StartersOn520 ? MixerSettings.FindStarter(name) : null;
            if (st == null) return "Ducking-Vorlage nicht gefunden: " + name;
            var plan = _settings.PlanStarter(st);
            if (!plan.Ok) return "Dafür fehlt ein Kanal für " + string.Join(", ", plan.Missing);
            ApplyStarter520(plan);
            return null;
        }

        // ================================================================ Handy, Stream Deck, Schnittstelle

        /// <summary>Ducking-Vorlagen, die man von aussen laden kann: eigene (wenn an), dann die fertigen, die bei dir gehen.</summary>
        internal List<KeyValuePair<string, string>> DuckPresetList530()
        {
            var l = new List<KeyValuePair<string, string>>();
            if (_settings.DuckPresetsOn && _settings.DuckPresets != null)
                foreach (var p in _settings.DuckPresets) if (!string.IsNullOrEmpty(p?.Name)) l.Add(new KeyValuePair<string, string>(p.Name, p.Name));
            if (StartersOn520)
                foreach (var s in MixerSettings.DuckStarters)
                    if (_settings.PlanStarter(s).Ok && !l.Any(x => string.Equals(x.Value, s.Name, StringComparison.CurrentCultureIgnoreCase)))
                        l.Add(new KeyValuePair<string, string>(s.Key, s.Name));
            return l;
        }

        private void AppendGlobal530(System.Text.StringBuilder sb)
        {
            if (!ROff470(_settings.RemoteScenesOff))
            {
                var l = DuckPresetList530();
                if (l.Count > 0)
                {
                    sb.Append(",\"dp\":[");
                    for (int i = 0; i < l.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        sb.Append("{\"k\":").Append(J(l[i].Key)).Append(",\"n\":").Append(J(l[i].Value)).Append(",\"on\":").Append(DuckPresetActive530(l[i].Key) ? "true" : "false").Append('}');
                    }
                    sb.Append(']');
                }
            }
            AppendReplay530(sb);
        }

        private Action RemoteCommand530(string name, Dictionary<string, string> a)
        {
            if (name == "duckp")
            {
                a.TryGetValue("k", out string k);
                if (string.IsNullOrEmpty(k)) return null;
                return () => { if (!ROff470(_settings.RemoteScenesOff)) ApplyDuckByName530(k); };
            }
            if (name == "replay") return () => SaveReplay530(a.TryGetValue("v", out string sec) ? sec : null);
            return null;
        }

        private string CustomKeyTip530(string id)
        {
            if (id == null || !id.StartsWith("k:")) return null;
            if (id.StartsWith("k:scene:")) return "Szene laden";
            if (id.StartsWith("k:sound:")) return "Sound abspielen";
            if (id.StartsWith("k:mute:")) return "Kanal stumm an/aus";
            if (id.StartsWith("k:rule:")) return "Regel ausführen (mit „danach zurück“: an/aus)";
            if (id.StartsWith("k:duckp:")) return "Ducking-Vorlage laden";
            return null;
        }

        /// <summary>Klick auf eine eigene Taste (true = erledigt). Rechtsklick = Studio-Leiste anpassen.</summary>
        private bool OnCustomKey530(string id, bool right)
        {
            if (id == null || !id.StartsWith("k:")) return false;
            if (right) { ShowSideEditor530(); return true; }
            int c = id.IndexOf(':', 2);
            string kind = id.Substring(2, c - 2), arg = id.Substring(c + 1);
            switch (kind)
            {
                case "scene": { var sc = _settings.Scenes.FirstOrDefault(x => x?.Id == arg); if (sc != null) ApplyScene(sc, "Szene"); break; }
                case "sound": { var sp = _settings.Sounds.FirstOrDefault(x => x?.Id == arg); if (sp != null) PlayPad(sp); break; }
                case "mute": { var ch = ChannelById(arg); if (ch != null) ToggleChannelMuteStatic(this, ch); break; }
                case "rule": RunRule510(FindRule510(arg)); break;
                case "duckp": { string err = ApplyDuckByName530(arg); if (err != null) ShowOsd("Ducking-Vorlage", err, -1, Theme.WarnText); break; }
            }
            return true;
        }

        /// <summary>Name fuer die Liste im Editor.</summary>
        internal string SideEntryName530(string id)
        {
            string b = SideBlockName530(id);
            if (b != null) return b;
            var it = CustomKeyItem530(id);
            if (it == null) return "(gibt es nicht mehr)";
            return (it.Small == "▶ Sound" ? "Sound" : it.Small == "STUMM" || it.Small == "an" ? "Stumm" : it.Small) + ": " + it.Text;
        }

        // ================================================================ Leiste links oder rechts

        private void ApplySideDock530()
        {
            if (_side500 == null) return;
            var want = _settings.StudioSideLeft ? DockStyle.Left : DockStyle.Right;
            if (_side500.Dock == want) return;
            SuspendLayout();
            _side500.Dock = want;
            ResumeLayout(true);
            UpdateOutputHostWidth();
            MarkBgDirty();
        }

        // ================================================================ Editor

        private SideEditWindow530 _sideEdit530;

        internal void ShowSideEditor530()
        {
            if (!_settings.StudioUiOn) { ShowOsd("Studio-Leiste", "Erst die Studio-Oberfläche einschalten", -1, Theme.WarnText); return; }
            if (_sideEdit530 != null && !_sideEdit530.IsDisposed) { _sideEdit530.Activate(); return; }
            var w = new SideEditWindow530
            {
                Entries = () => SideLayout530(),
                NameOf = SideEntryName530,
                IsOwn = () => OwnSideLayout530,
                SideIsLeft = _settings.StudioSideLeft,
            };
            w.Changed = list => { _settings.StudioSideLayout = list; _settings.Normalize530(); SideChanged530(); };
            w.Reset = () => { _settings.StudioSideLayout = null; SideChanged530(); };
            w.SideLeft = left => { _settings.StudioSideLeft = left; ApplySideDock530(); ScheduleSave(); };
            w.AddMenu = (custom, at) => ShowSideAddMenu530(w, custom, at);
            w.FormClosed += (s, e) => _sideEdit530 = null;
            w.Location = OnScreen400(new Point(_settings.StudioSideLeft ? Right - w.Width - Theme.Px(40) : Left + Theme.Px(40), Top + Theme.Px(60)), w.Size);
            _sideEdit530 = w;
            w.Show(this);
        }

        private void SideChanged530()
        {
            _sideSig500 = null; _nextSide500 = 0;
            _side500?.Changed();   // 5.8
            ScheduleSave();
            _sideEdit530?.Invalidate();
        }

        /// <summary>„＋ Baustein“ oder „＋ Eigene Taste“.</summary>
        private void ShowSideAddMenu530(SideEditWindow530 w, bool custom, Point at)
        {
            var m = NewMenu();
            m.ShowCheckMargin = false; m.ShowImageMargin = false;
            var cur = SideLayout530();
            Action<string> add = id =>
            {
                var l = SideLayout530();
                if (l.Contains(id)) return;
                int optAt = l.IndexOf("opt");
                if (optAt >= 0 && id != "opt") l.Insert(optAt, id); else l.Add(id);   // vor OPTIONEN, damit die unten bleibt
                _settings.StudioSideLayout = l; _settings.Normalize530(); SideChanged530();
            };
            if (!custom)
            {
                m.Items.Add(Header("Baustein dazu"));
                m.Items.Add(new ToolStripSeparator());
                var free = SideBlocks530.Where(b => !cur.Contains(b)).ToList();
                if (free.Count == 0) m.Items.Add(Hint("Alle Bausteine sind schon drin."));
                foreach (var b in free) { var bb = b; m.Items.Add(new ToolStripMenuItem(Amp520(SideBlockName530(b)), null, (s, e) => add(bb))); }
            }
            else
            {
                m.Items.Add(Header("Eigene Taste dazu"));
                m.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem Grp(string title, IEnumerable<KeyValuePair<string, string>> keys, string empty)
                {
                    var sub = Sub(title, false);
                    int n = 0;
                    foreach (var kv in keys)
                    {
                        var id = kv.Key;
                        sub.DropDownItems.Add(new ToolStripMenuItem(Amp520(kv.Value), null, (s, e) => add(id)) { Enabled = !cur.Contains(id) });
                        n++;
                    }
                    if (n == 0) sub.DropDownItems.Add(Hint(empty));
                    return sub;
                }
                m.Items.Add(Grp("Szene laden", _settings.Scenes.Where(x => x?.Id != null).Select(x => new KeyValuePair<string, string>("k:scene:" + x.Id, x.Name ?? "Szene")), "Noch keine Szene gespeichert."));
                m.Items.Add(Grp("Sound abspielen", _settings.Sounds.Where(x => x?.Id != null).Select(x => new KeyValuePair<string, string>("k:sound:" + x.Id, x.Name ?? "Sound")), "Noch kein Sound im Soundboard."));
                m.Items.Add(Grp("Kanal stumm an/aus", _settings.Channels.Where(x => x?.Id != null).Select(x => new KeyValuePair<string, string>("k:mute:" + x.Id, x.Name)), "Keine Kanäle."));
                var rules = _settings.Rules ?? new List<Rule500>();
                m.Items.Add(Grp("Regel ausführen", rules.Where(x => x != null).Select((x, i) =>
                {
                    if (x.Id == null) x.Id = Guid.NewGuid().ToString("N");
                    return new KeyValuePair<string, string>("k:rule:" + x.Id, RuleLabel510(x, i));
                }).ToList(), "Noch keine Regel."));
                var dps = new List<KeyValuePair<string, string>>();
                if (_settings.DuckPresetsOn && _settings.DuckPresets != null) dps.AddRange(_settings.DuckPresets.Select(x => new KeyValuePair<string, string>("k:duckp:" + x.Name, x.Name)));
                if (StartersOn520) dps.AddRange(MixerSettings.DuckStarters.Select(x => new KeyValuePair<string, string>("k:duckp:" + x.Key, x.Name)));
                m.Items.Add(Grp("Ducking-Vorlage laden", dps, "Keine Ducking-Vorlagen."));
            }
            m.Show(at);
        }

        /// <summary>Rechtsklick auf eine freie Stelle der Studio-Leiste.</summary>
        private void ShowSideMenu530()
        {
            var m = NewMenu();
            m.ShowCheckMargin = true; m.ShowImageMargin = false;
            m.Items.Add(Header("Studio-Leiste"));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(new ToolStripMenuItem("Anpassen …", null, (s, e) => BeginInvoke(new Action(ShowSideEditor530))));
            m.Items.Add(new ToolStripMenuItem("Leiste links", null, (s, e) => { _settings.StudioSideLeft = true; ApplySideDock530(); ScheduleSave(); }) { Checked = _settings.StudioSideLeft });
            m.Items.Add(new ToolStripMenuItem("Leiste rechts", null, (s, e) => { _settings.StudioSideLeft = false; ApplySideDock530(); ScheduleSave(); }) { Checked = !_settings.StudioSideLeft });
            if (_settings.Zg01On)   // 5.9.1
                m.Items.Add(new ToolStripMenuItem("ZG01 in der Leiste (Pegel, M, Stream)", null, (s, e) => SetZgSide590(!_settings.Zg01SideOn)) { Checked = _settings.Zg01SideOn });
            if (OwnSideLayout530)
                m.Items.Add(new ToolStripMenuItem("Wie am Anfang (Standard)", null, (s, e) => { _settings.StudioSideLayout = null; SideChanged530(); }));
            m.Show(Cursor.Position);
        }

        private void AddStudioSide530(SPage p)
        {
            p.Toggle("Studio-Leiste in Design-Farben", "Die Studio-Leiste passt sich dem Design an: Hintergrund wie die Kanalzüge, Tasten wie die Knöpfe im Pult, leuchtende Tasten in der Akzentfarbe, die Anzeige wie die Displays. Aus = das feste Blau wie bei einem Digitalpult.",
                () => !_settings.StudioSideBlue, v => { _settings.StudioSideBlue = !v; if (_side500 != null) { _side500.DesignColors = v; _side500.Changed(); } _sideSig500 = null; ScheduleSave(); })
                .Enabled = () => _settings.StudioUiOn;
            p.Button("Studio-Leiste anpassen", "Selbst festlegen, was in der Studio-Leiste steht und in welcher Reihenfolge – dazu eigene Tasten (Szene, Sound, Kanal stumm, Regel, Ducking-Vorlage) und ob die Leiste links oder rechts steht. Auch per Rechtsklick auf eine freie Stelle der Leiste.",
                "Anpassen …", r => ShowSideEditor530(), () => OwnSideLayout530 ? "eigene" : "Standard").Enabled = () => _settings.StudioUiOn;
        }
    }
}
