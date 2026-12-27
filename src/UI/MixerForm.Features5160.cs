using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Mischpult.UI
{
    /// <summary>5.16: Dienste starten auch ohne sichtbares Fenster; fertige Pulte zum Anklicken.</summary>
    internal sealed partial class MixerForm
    {
        // ================================================================ Versteckter Start
        // „Mit Windows starten“ startet versteckt: OnShown kommt dann erst, wenn man das Pult oeffnet. Alles, was kein sichtbares
        // Fenster braucht, startet deshalb hier – genau einmal, egal ob versteckt oder mit Fenster.
        private bool _services5160;

        private void StartServices5160(bool hidden)
        {
            if (_services5160) return;
            _services5160 = true;
            Safe5160(ApplyGamepad350);
            Safe5160(PushNoise);
            Safe5160(PushMirror);
            Safe5160(LoadStartScene);
            Safe5160(RunStartCommand5160);
            Safe5160(ApplyTrayWheel);          // Mausrad am Symbol, ueber Fenstern, heisse Ecke
            Safe5160(HookWindows400);          // Statistik, Widget, Mini-Player
            Safe5160(HookExtern400);
            if (_settings.WallpaperOn) Safe5160(() => SetWallpaper400(true, false));
            if (hidden && _settings.DrawerOn && !_settings.MiniOn) Safe5160(RestoreFromTray);   // die Schublade ist das Pult selbst: gleich an den Rand
        }

        private static void Safe5160(Action a) { try { a(); } catch { } }   // ein Dienst darf die anderen nicht aufhalten

        private void RunStartCommand5160()
        {
            if (Program.StartCommand == null) return;
            string c = Program.StartCommand;
            Program.StartCommand = null;
            var t = new Timer { Interval = 1500 };   // erst wenn Geraete und Apps da sind
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); RunCommand346(c); };
            t.Start();
        }

        // ================================================================ Fertige Pulte
        private DeskGallery5160 _deskGal5160;

        internal void SetDeskPreset5160(DeskPreset5160 d)
        {
            _settings.ProLookOn = true;
            _settings.ProFlatOn = false;
            Theme.ProFlat = false;
            SetDesk5150(s => { s.DeskMetal = d.Metal; s.DeskCap = d.Cap; s.DeskRedMasterOff = !d.RedMaster; s.DeskLitOn = d.Lit; });
        }

        /// <summary>Welches fertige Pult gerade eingestellt ist (-1 = eigene Mischung oder Profi-Look aus).</summary>
        internal int DeskPresetNow5160() => !DeskShown5150() ? -1 : Array.FindIndex(DeskPreset5160.All, d =>
            d.Metal == _settings.DeskMetal && d.Cap == _settings.DeskCap && d.RedMaster == !_settings.DeskRedMasterOff && d.Lit == _settings.DeskLitOn);

        private void AddDeskGallery5160(SPage p) =>
            p.Button("Fertige Pulte", "Metall, Kappen und Displays passend zusammengestellt – ein Klick genügt, der Profi-Look geht dabei an. Danach kannst du alles einzeln weiter ändern, und im Fenster führt „Wie vorher“ zurück.",
                "Ansehen …", r => ShowDeskGallery5160(),
                () => { int i = DeskPresetNow5160(); return i >= 0 ? DeskPreset5160.All[i].Name : _settings.ProLookOn ? (_settings.ProFlatOn ? "Art: Flach" : "Eigene Mischung") : ""; });

        internal void ShowDeskGallery5160()
        {
            if (_deskGal5160 != null && !_deskGal5160.IsDisposed) { _deskGal5160.Activate(); return; }
            // Stand beim Oeffnen: „Wie vorher“
            bool pro = _settings.ProLookOn, flat = _settings.ProFlatOn, redOff = _settings.DeskRedMasterOff, lit = _settings.DeskLitOn;
            int metal = _settings.DeskMetal, cap = _settings.DeskCap;
            var w = new DeskGallery5160 { TopMost = TopMost, Current = DeskPresetNow5160 };
            w.Scheme = () => { bool lt = Theme.BaseStyleOf(_settings.UiStyle) == Theme.StyleLight; return new System.Collections.Generic.KeyValuePair<Color, bool>(Theme.DeskSchemeMetal(_settings.ColorScheme, lt), lt); };
            w.Pick += i => { SetDeskPreset5160(DeskPreset5160.All[i]); w.Invalidate(); };
            w.Back += () =>
            {
                _settings.ProFlatOn = flat;
                Theme.ProFlat = flat;
                _settings.DeskMetal = metal; _settings.DeskCap = cap; _settings.DeskRedMasterOff = redOff; _settings.DeskLitOn = lit;
                ApplyDeskStatics5150(_settings);
                SetProLook5130(pro);
                _mini?.Invalidate();
                w.Invalidate();
            };
            w.FormClosed += (s, e) => { if (_deskGal5160 == w) _deskGal5160 = null; };
            var wa = Screen.FromControl(this).WorkingArea;
            w.Location = new Point(wa.Left + (wa.Width - w.Width) / 2, wa.Top + (wa.Height - w.Height) / 2);
            _deskGal5160 = w;
            w.Show(_settingsWin ?? (IWin32Window)this);
        }

        private void AddMenu5160(ContextMenuStrip m) => m.Items.Add(new ToolStripMenuItem("Fertige Pulte …", null, (s, e) => ShowDeskGallery5160()));
    }
}
