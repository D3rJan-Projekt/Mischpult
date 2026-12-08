using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace Mischpult
{
    /// <summary>5.3: eine fertige Szenen-Vorlage („Zocken“, „Film-Abend“ …) – Lautstaerken pro Rolle statt pro Kanal.</summary>
    internal sealed class SceneStarter
    {
        public string Key, Name, Short, Glyph;
        /// <summary>Rollen (game, chat, music, video, system) und ihre Lautstaerke in dB (NegativeInfinity = stumm).</summary>
        public string[] Roles;
        public float[] Db;
        /// <summary>Ducking an/aus (null = bleibt, wie es ist).</summary>
        public bool? Duck;
    }

    /// <summary>5.3: eine Szenen-Vorlage, auf die Kanaele dieses PCs uebertragen.</summary>
    internal sealed class SceneStarterPlan
    {
        public SceneStarter S;
        /// <summary>Kanal-Id → dB (NegativeInfinity = stumm), lauteste zuerst.</summary>
        public List<KeyValuePair<string, float>> Set = new List<KeyValuePair<string, float>>();
        public List<string> Missing = new List<string>();
        public bool Ok => Set.Count >= 2;
    }

    internal sealed partial class MixerSettings
    {
        // ---- 5.3 (Einsteiger-Hilfe: Standard an, abschaltbar)
        [DataMember] public bool SceneStartersOff;   // fertige Szenen-Vorlagen aus
        // ---- 5.3 Studio-Leiste selbst zusammenstellen
        [DataMember] public List<string> StudioSideLayout;   // Bausteine und eigene Tasten (null = Standard)
        [DataMember] public bool StudioSideLeft;             // Studio-Leiste links statt rechts
        [DataMember] public bool StudioSideBlue;             // 5.3.1: Studio-Leiste im festen Blau statt in den Design-Farben

        // ---- 5.3 Replay: die letzten Sekunden als Clip speichern
        [DataMember] public bool ReplayOn;          // Replay mitschneiden (Standard aus)
        [DataMember] public int ReplaySeconds;      // 15, 30, 60, 120 (0 = 30)
        [DataMember] public bool ReplayNoMic;       // ohne das eigene Mikrofon
        [DataMember] public bool ReplayWav;         // als WAV statt MP3
        [DataMember] public bool ReplayNoClip;      // nicht in die Zwischenablage legen

        public static readonly int[] ReplayLengths = { 15, 30, 60, 120 };
        public int ReplaySecondsOrDefault => ReplayLengths.Contains(ReplaySeconds) ? ReplaySeconds : 30;

        /// <summary>5.3: Reihenfolge der Studio-Leiste aufraeumen (keine leeren, keine doppelten, hoechstens 40).</summary>
        internal void Normalize530()
        {
            if (StudioSideLayout == null) return;
            var seen = new HashSet<string>();
            StudioSideLayout = StudioSideLayout.Where(x => !string.IsNullOrWhiteSpace(x) && seen.Add(x)).Take(40).ToList();
        }

        private static float[] D(params float[] v) => v;
        private const float Stumm = float.NegativeInfinity;

        public static readonly SceneStarter[] SceneStarters =
        {
            new SceneStarter { Key = "zocken", Name = "Zocken", Glyph = "game",
                Short = "Das Spiel vorne, Freunde im Chat gut zu hören, Musik leise im Hintergrund. Ducking an.",
                Roles = new[] { "game", "chat", "music", "video", "system" }, Db = D(0f, -3f, -18f, -15f, -10f), Duck = true },
            new SceneStarter { Key = "stream", Name = "Streamen", Glyph = "mic",
                Short = "Alles etwas leiser, damit deine Stimme Platz hat – Spiel und Chat gleich laut, Musik ganz hinten.",
                Roles = new[] { "game", "chat", "music", "video", "system" }, Db = D(-6f, -6f, -20f, -15f, -15f), Duck = true },
            new SceneStarter { Key = "musik", Name = "Musik hören", Glyph = "music",
                Short = "Die Musik vorne, der Chat etwas leiser, Spiele und Browser im Hintergrund.",
                Roles = new[] { "music", "chat", "video", "game", "system" }, Db = D(0f, -6f, -10f, -15f, -10f) },
            new SceneStarter { Key = "film", Name = "Film-Abend", Glyph = "film",
                Short = "Nur der Film: Chat, Musik und Spiel sind stumm, Windows-Töne leise. Ducking aus.",
                Roles = new[] { "video", "system", "chat", "music", "game" }, Db = D(0f, -15f, Stumm, Stumm, Stumm), Duck = false },
            new SceneStarter { Key = "meeting", Name = "Meeting & Telefon", Glyph = "call",
                Short = "Die Stimmen im Chat vorne, Musik und Videos weit weg, Spiele stumm. Ducking an.",
                Roles = new[] { "chat", "system", "video", "music", "game" }, Db = D(0f, -15f, -20f, -25f, Stumm), Duck = true },
            new SceneStarter { Key = "nacht", Name = "Nachts leise", Glyph = "moon",
                Short = "Alles deutlich leiser, der Chat bleibt am besten zu hören – damit niemand aufwacht.",
                Roles = new[] { "chat", "game", "music", "video", "system" }, Db = D(-12f, -20f, -20f, -20f, -25f) },
            new SceneStarter { Key = "fokus", Name = "Konzentriert arbeiten", Glyph = "focus",
                Short = "Ruhige Musik, kein Chat und keine Spiele – zum Lernen oder Arbeiten.",
                Roles = new[] { "music", "video", "system", "chat", "game" }, Db = D(-12f, -15f, -20f, Stumm, Stumm) },
        };

        public static SceneStarter FindSceneStarter(string keyOrName) =>
            string.IsNullOrWhiteSpace(keyOrName) ? null :
            SceneStarters.FirstOrDefault(s => string.Equals(s.Key, keyOrName.Trim(), StringComparison.OrdinalIgnoreCase) || string.Equals(s.Name, keyOrName.Trim(), StringComparison.CurrentCultureIgnoreCase));

        /// <summary>Eine Szenen-Vorlage auf die Kanaele dieses PCs uebertragen (jeder Kanal nur einmal).</summary>
        public SceneStarterPlan PlanScene(SceneStarter s)
        {
            var p = new SceneStarterPlan { S = s };
            if (s == null) return p;
            var used = new HashSet<string>();
            for (int i = 0; i < s.Roles.Length; i++)
            {
                var ids = ChannelsForRole(s.Roles[i]).Where(id => id != DuckMicId && used.Add(id)).ToList();
                if (ids.Count == 0) { p.Missing.Add(DuckRoleName(s.Roles[i])); continue; }
                foreach (var id in ids) p.Set.Add(new KeyValuePair<string, float>(id, s.Db[i]));
            }
            p.Set = p.Set.OrderByDescending(kv => kv.Value).ToList();
            return p;
        }

        /// <summary>Gibt es schon eine Szene mit dem Namen dieser Vorlage?</summary>
        public Scene SceneNamed(string name) =>
            Scenes?.FirstOrDefault(x => x != null && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase));
    }
}
