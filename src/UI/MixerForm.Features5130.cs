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

        private void AddProLook5130(SPage p)
        {
            p.Toggle("Profi-Look", "Ruhig wie an einem großen Studiopult: flache, neutrale Flächen, die Kanalfarbe nur noch als Kante, Nummer und Strich auf dem Fader. Hell leuchtet nur, was wichtig ist – MUTE, SOLO, PEAK. " +
                    "Ohne Pultlampe, bunten Rand, Leuchtspuren und Saison-Deko. Legt sich über dein Design: Farbschema und Akzentfarbe gelten weiter, helle Designs bleiben hell. Aus = alles genau wie vorher.",
                () => _settings.ProLookOn, v => SetProLook5130(v));
        }

        private void AddMenu5130(ContextMenuStrip m) =>
            m.Items.Add(new ToolStripMenuItem("Profi-Look", null, (s, e) => SetProLook5130(!_settings.ProLookOn)) { Checked = _settings.ProLookOn });
    }
}
