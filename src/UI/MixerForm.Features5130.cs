using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.13: Profi-Look an/aus. Das gewaehlte Design, Lampe, Rand und Leucht-Effekte bleiben gemerkt und kommen beim Ausschalten zurueck.</summary>
    internal sealed partial class MixerForm
    {
        internal void SetProLook5130(bool on)
        {
            _settings.ProLookOn = on;
            Theme.ProLook = on;
            SetScheme(_settings.ColorScheme, _settings.AccentColor, _settings.UiStyle);   // Farben, alle Zuege, Fenster; speichert auch
            ApplyFxStatics(false);
            UpdateLamp(true);
            _top.DecoMode = on ? 1 : _settings.SeasonMode;
            _ambiShownA = -1;
            _ambiL?.Invalidate(); _ambiR?.Invalidate(); _ambiB?.Invalidate();
            RelayoutAllStrips();
            _sideSig500 = null; _nextSide500 = 0;
            Invalidate(true);
        }

        /// <summary>5.14: Art des Profi-Looks – „Pult“ (false) oder „Flach“ (true).</summary>
        internal void SetProFlat5140(bool flat)
        {
            _settings.ProFlatOn = flat;
            Theme.ProFlat = flat;
            SetProLook5130(_settings.ProLookOn);
        }

        private void AddProLook5130(SPage p)
        {
            p.Toggle("Profi-Look", "Sieht aus wie ein echtes Profipult. Hell leuchtet nur, was wichtig ist – MUTE, SOLO, PEAK. Ohne Pultlampe, bunten Rand, Leuchtspuren und Saison-Deko. " +
                    "Legt sich über dein Design: Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell. Aus = alles genau wie vorher.",
                () => _settings.ProLookOn, v => SetProLook5130(v));
            AddDeskGallery5160(p);   // 5.16: fertige Pulte
            p.Choice("Art", () => _settings.ProFlatOn ? "Glatte, ruhige Flächen ohne Tiefe, die Kanalfarbe nur als feine Linie." : "Wie echte Hardware: Metall, eingelassene Displays, Tasten mit Leuchtbalken, Regler mit Lichtkranz, hohe Fader-Kappen, Blindplatten.",
                new[] { "Pult", "Flach" }, () => _settings.ProFlatOn ? 1 : 0, i => SetProFlat5140(i == 1)).Visible = () => _settings.ProLookOn;   // 5.14
            AddDesk5150(p);   // 5.15: Pult selbst zusammenstellen
        }

        private void AddMenu5130(ContextMenuStrip m) =>
            m.Items.Add(new ToolStripMenuItem("Profi-Look", null, (s, e) => SetProLook5130(!_settings.ProLookOn)) { Checked = _settings.ProLookOn });
    }
}
