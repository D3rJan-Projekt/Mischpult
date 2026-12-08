using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Mischpult
{
    /// <summary>5.2: eine fertige Ducking-Vorlage fuer Einsteiger („Discord &amp; Musik“, „Streamen“ …) – mit Rollen statt Kanal-Ids.</summary>
    internal sealed class DuckStarter
    {
        public string Key, Name, Short, Glyph;
        /// <summary>Rollen: mic, chat, music, game, video.</summary>
        public string[] From, To;
        public float Amount, Threshold, Hold;
        public bool MinTalkOn, FadeOn;
        public int MinTalkMs, DownMs, UpMs;
    }

    /// <summary>5.2: eine fertige Vorlage, auf die Kanaele dieses PCs uebertragen.</summary>
    internal sealed class DuckStarterPlan
    {
        public DuckStarter S;
        public List<string> Triggers = new List<string>(), Targets = new List<string>();
        /// <summary>Rollen, fuer die kein Kanal da ist (Anzeigenamen, z. B. „Spiel“).</summary>
        public List<string> Missing = new List<string>();
        public bool Ok => Triggers.Count > 0 && Targets.Count > 0;

        public DuckPreset Preset => new DuckPreset
        {
            Name = S.Name, On = true, Trigger = Triggers.Count > 0 ? Triggers[0] : null, Triggers = Triggers.Count > 1 ? Triggers.ToList() : null,
            Targets = Targets.ToList(), Amount = S.Amount, Threshold = S.Threshold, Hold = S.Hold, NoLeak = false,
            MinTalkOn = S.MinTalkOn, MinTalkMs = S.MinTalkMs > 0 ? S.MinTalkMs : 200,
            FadeOn = S.FadeOn, DownMs = S.DownMs > 0 ? S.DownMs : 100, UpMs = S.UpMs > 0 ? S.UpMs : 600,
        };
    }

    internal sealed partial class MixerSettings
    {
        // ---- 5.2 (Einsteiger-Hilfe: Standard an, abschaltbar)
        [DataMember] public bool DuckStartersOff;    // fertige Ducking-Vorlagen aus
        // ---- 5.2.1: im Studio-Look die Leiste oben ausblenden (Standard; an = Leiste oben trotzdem zeigen)
        [DataMember] public bool StudioUiTopOn;

        /// <summary>Die fertigen Vorlagen – in dieser Reihenfolge im Fenster und im Menue.</summary>
        public static readonly DuckStarter[] DuckStarters =
        {
            new DuckStarter { Key = "discord", Name = "Discord & Musik", Glyph = "chat",
                Short = "Spricht jemand im Chat, wird die Musik leiser – du verstehst jedes Wort.",
                From = new[] { "chat" }, To = new[] { "music" }, Amount = -15f, Threshold = -45f, Hold = 0.8f },
            new DuckStarter { Key = "zocken", Name = "Zocken mit Freunden", Glyph = "game",
                Short = "Deine Freunde im Chat bleiben immer gut hörbar: Spiel und Musik gehen kurz runter.",
                From = new[] { "chat" }, To = new[] { "game", "music" }, Amount = -10f, Threshold = -45f, Hold = 1.0f,
                FadeOn = true, DownMs = 100, UpMs = 1000 },
            new DuckStarter { Key = "stream", Name = "Streamen & Aufnehmen", Glyph = "mic",
                Short = "Sobald du sprichst, geht alles andere runter – deine Stimme bleibt vorne. Tippen und Klicks zählen nicht.",
                From = new[] { "mic" }, To = new[] { "music", "game", "video" }, Amount = -12f, Threshold = -40f, Hold = 1.2f,
                MinTalkOn = true, MinTalkMs = 300, FadeOn = true, DownMs = 150, UpMs = 1200 },
            new DuckStarter { Key = "call", Name = "Telefonieren & Meetings", Glyph = "call",
                Short = "Bei Anrufen und Meetings werden Musik und Videos deutlich leiser – egal, wer gerade spricht.",
                From = new[] { "chat", "mic" }, To = new[] { "music", "video" }, Amount = -20f, Threshold = -45f, Hold = 1.5f,
                MinTalkOn = true, MinTalkMs = 300 },
            new DuckStarter { Key = "film", Name = "Film & Serie", Glyph = "film",
                Short = "Spricht jemand im Chat, wird das Video im Browser leiser – so verpasst du nichts.",
                From = new[] { "chat" }, To = new[] { "video" }, Amount = -12f, Threshold = -45f, Hold = 1.0f,
                FadeOn = true, DownMs = 200, UpMs = 1500 },
            new DuckStarter { Key = "sanft", Name = "Ganz sanft", Glyph = "soft",
                Short = "Kaum zu merken: die Musik geht nur ein bisschen runter und kommt langsam zurück. Gut zum Reinschnuppern.",
                From = new[] { "chat" }, To = new[] { "music" }, Amount = -6f, Threshold = -45f, Hold = 1.5f,
                FadeOn = true, DownMs = 400, UpMs = 2500 },
            new DuckStarter { Key = "stumm", Name = "Fast stumm", Glyph = "strong",
                Short = "Spricht jemand, ist alles andere fast weg – für laute Spiele oder wenn du kein Wort verpassen willst.",
                From = new[] { "chat" }, To = new[] { "music", "game", "video" }, Amount = -30f, Threshold = -45f, Hold = 1.0f,
                FadeOn = true, DownMs = 50, UpMs = 800 },
        };

        /// <summary>Anzeigename einer Rolle.</summary>
        public static string DuckRoleName(string role)
        {
            switch (role)
            {
                case "mic": return "Mikro";
                case "chat": return "Chat";
                case "music": return "Musik";
                case "game": return "Spiel";
                case "video": return "Browser/Video";
                case "system": return "System";
                default: return role ?? "";
            }
        }

        private static readonly string[] RoleOrder520 = { "chat", "music", "game", "video" };

        private static readonly Dictionary<string, string[]> RoleWords520 = new Dictionary<string, string[]>
        {
            { "chat", new[] { "CHAT", "VOICE", "VOIP", "DISCORD", "TEAMSPEAK", "TS", "TS3", "SPRACHE", "SPRACHCHAT", "FUNK", "CALL", "CALLS", "ANRUF", "ANRUFE", "TELEFON", "TEAMS", "ZOOM", "SKYPE", "MUMBLE", "KOMMS", "COMMS" } },
            { "music", new[] { "MUSIK", "MUSIC", "SPOTIFY", "SONGS", "RADIO", "PLAYLIST", "DEEZER", "TIDAL", "BEATS" } },
            { "game", new[] { "SPIEL", "SPIELE", "GAME", "GAMES", "GAMING", "ZOCKEN", "STEAM" } },
            { "video", new[] { "BROWSER", "WEB", "INTERNET", "YOUTUBE", "VIDEO", "VIDEOS", "FILM", "FILME", "SERIE", "SERIEN", "MEDIA", "MEDIEN", "NETFLIX", "TWITCH", "TV", "KINO" } },
        };

        private static readonly Dictionary<string, string[]> RoleApps520 = new Dictionary<string, string[]>
        {
            { "chat", new[] { "discord", "teamspeak", "ts3client", "skype", "zoom", "teams", "mumble", "slack", "telegram", "signal", "whatsapp", "element", "guilded", "webex" } },
            { "music", new[] { "spotify", "applemusic", "itunes", "tidal", "deezer", "amazon music", "foobar2000", "aimp", "winamp", "musicbee", "music.ui" } },
            { "game", new string[0] },
            { "video", new[] { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "librewolf", "zen", "arc", "waterfox", "netflix", "mpc-hc", "mpc-be", "potplayer", "plex", "kodi" } },
        };

        /// <summary>Rolle eines Kanals nach seinem Namen (oder null).</summary>
        private static string RoleByName520(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var up = name.ToUpperInvariant();
            var words = up.Split(new[] { ' ', '-', '_', '&', '+', '/', '.', ',', '(', ')', '|', ':' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var role in RoleOrder520)
                foreach (var w in RoleWords520[role])
                    if (words.Contains(w) || (w.Length >= 5 && up.Contains(w))) return role;
            return null;
        }

        /// <summary>Wie viele Apps eines Kanals zu einer Rolle passen.</summary>
        private static int RoleApps520Count(ChannelConfig c, string role)
        {
            if (c.Apps == null) return 0;
            int n = 0;
            foreach (var a in c.Apps)
            {
                var k = (a ?? "").ToLowerInvariant();
                if (k.EndsWith(".exe")) k = k.Substring(0, k.Length - 4);
                foreach (var x in RoleApps520[role])
                    if (k == x || k.StartsWith(x)) { n++; break; }
            }
            return n;
        }

        /// <summary>Kanaele fuer eine Rolle: zuerst nach Namen (CHAT, MUSIK …), sonst nach den Apps darin (Discord, Spotify …).</summary>
        public List<string> ChannelsForRole(string role)
        {
            if (role == "mic") return new List<string> { DuckMicId };
            if (role == "system") return Channels.Where(c => c != null && c.IsCatchAll && c.Id != null).Select(c => c.Id).ToList();   // 5.3
            var list = new List<string>();
            if (!RoleWords520.ContainsKey(role)) return list;
            var chans = Channels.Where(c => c != null && !c.IsCatchAll && c.Id != null).ToList();
            foreach (var c in chans) if (RoleByName520(c.Name) == role) list.Add(c.Id);
            if (list.Count > 0) return list;
            if (role == "game" && GameChannel != null)
            {
                var gc = chans.FirstOrDefault(c => c.Id == GameChannel && RoleByName520(c.Name) == null);
                if (gc != null) return new List<string> { gc.Id };
            }
            foreach (var c in chans)
            {
                if (RoleByName520(c.Name) != null) continue;   // heisst schon nach etwas anderem
                int mine = RoleApps520Count(c, role);
                if (mine == 0) continue;
                bool best = RoleOrder520.All(r => r == role || RoleApps520Count(c, r) <= mine);
                if (best) list.Add(c.Id);
            }
            return list;
        }

        /// <summary>Eine fertige Vorlage auf die Kanaele dieses PCs uebertragen.</summary>
        public DuckStarterPlan PlanStarter(DuckStarter s)
        {
            var p = new DuckStarterPlan { S = s };
            if (s == null) return p;
            foreach (var r in s.From)
            {
                var ids = ChannelsForRole(r);
                if (ids.Count == 0) p.Missing.Add(DuckRoleName(r));
                foreach (var id in ids) if (!p.Triggers.Contains(id)) p.Triggers.Add(id);
            }
            // das Mikrofon zuletzt (wie im Ducking-Fenster)
            if (p.Triggers.Remove(DuckMicId)) p.Triggers.Add(DuckMicId);
            foreach (var r in s.To)
            {
                var ids = ChannelsForRole(r).Where(id => !p.Triggers.Contains(id)).ToList();
                if (ids.Count == 0) p.Missing.Add(DuckRoleName(r));
                foreach (var id in ids) if (!p.Targets.Contains(id)) p.Targets.Add(id);
            }
            return p;
        }

        public static DuckStarter FindStarter(string keyOrName) =>
            string.IsNullOrWhiteSpace(keyOrName) ? null :
            DuckStarters.FirstOrDefault(s => string.Equals(s.Key, keyOrName.Trim(), StringComparison.OrdinalIgnoreCase) || string.Equals(s.Name, keyOrName.Trim(), StringComparison.CurrentCultureIgnoreCase));

        /// <summary>Welche fertige Vorlage gerade eingestellt ist (oder null).</summary>
        public DuckStarter CurrentStarter()
        {
            if (!DuckOn) return null;
            var trig = DuckTriggerList.Where(t => t != null).ToList();
            foreach (var s in DuckStarters)
            {
                var p = PlanStarter(s);
                if (!p.Ok) continue;
                if (Math.Abs(DuckAmount - s.Amount) > 0.5f || Math.Abs(DuckHold - s.Hold) > 0.05f || DuckMinTalkOn != s.MinTalkOn || DuckFadeOn != s.FadeOn || DuckNoLeakFilter) continue;
                if (!SameSet520(trig, p.Triggers) || !SameSet520(DuckTargets ?? new List<string>(), p.Targets)) continue;
                return s;
            }
            return null;
        }

        private static bool SameSet520(List<string> a, List<string> b) => a.Count == b.Count && !a.Except(b).Any() && !b.Except(a).Any();
    }
}
