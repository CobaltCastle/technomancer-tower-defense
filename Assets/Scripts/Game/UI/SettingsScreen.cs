using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>Audio volumes and mutes, range display, local data reset and about/license info.</summary>
    public sealed class SettingsScreen : UIScreen
    {
        protected override int SortBase => 60;

        private UIPanel _bg;
        private UILabel _title, _musicLabel, _sfxLabel, _musicValue, _sfxValue, _rangesLabel, _dataLabel, _aboutText;
        private UISlider _music, _sfx;
        private UIButton _musicMute, _sfxMute, _ranges, _reset, _about, _back;
        private float _lastSfxPreview;
        private bool _showAbout;

        protected override void Build()
        {
            Modal = true;
            _bg = new UIPanel(R, new Color(0.02f, 0.025f, 0.07f, 0.95f), Color.clear, 0f, 0f, 0);
            _title = new UILabel(R, "SETTINGS", S(99f), C(Palette.Thumper), TextAnchor.MiddleCenter, true, 6);

            _musicLabel = new UILabel(R, "MUSIC", S(63f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _musicValue = new UILabel(R, "", S(60f), UIColors.Dim, TextAnchor.MiddleRight, false, 6);
            _music = new UISlider(R, C(Palette.Wave));
            _music.OnChanged = v => { G.Settings.musicVolume = v; G.Settings.musicMuted = false; ApplyLive(); };
            Interactives.Add(_music);
            _musicMute = Button("MUTE", C(Palette.Wave), () => { G.Settings.musicMuted = !G.Settings.musicMuted; Commit(); }, 60f);

            _sfxLabel = new UILabel(R, "SOUND EFFECTS", S(63f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _sfxValue = new UILabel(R, "", S(60f), UIColors.Dim, TextAnchor.MiddleRight, false, 6);
            _sfx = new UISlider(R, C(Palette.Autocannon));
            _sfx.OnChanged = v =>
            {
                G.Settings.sfxVolume = v; G.Settings.sfxMuted = false; ApplyLive();
                if (Time.unscaledTime - _lastSfxPreview > 0.12f) { _lastSfxPreview = Time.unscaledTime; M.Click(); }
            };
            Interactives.Add(_sfx);
            _sfxMute = Button("MUTE", C(Palette.Autocannon), () => { G.Settings.sfxMuted = !G.Settings.sfxMuted; Commit(); }, 60f);

            _rangesLabel = new UILabel(R, "SHOW ALL TOWER RANGES", S(60f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _ranges = Button("OFF", C(Palette.Sniper), () => { G.Settings.showAllRanges = !G.Settings.showAllRanges; Commit(); }, 60f);

            _dataLabel = new UILabel(R, "Scores and stats are stored only on this device.", S(51f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _reset = Button("RESET SCORES & STATS", C(Palette.Lives), () =>
                M.Confirm.Open("Reset records?", "High scores and statistics will be erased. Settings are kept.", "RESET",
                    () => { G.ResetRecords(); Refresh(); }), 63f);

            _aboutText = new UILabel(R,
                "Technomancer Tower Defense v" + Application.version + "\n" +
                "Free and open source software (GPL-3.0)\n" +
                "No ads  ·  No purchases  ·  No accounts  ·  No tracking  ·  Works offline\n" +
                "Fonts: Orbitron & Rajdhani (SIL Open Font License)\n" +
                "Music and sound are synthesized on the device",
                S(46f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _back = Button("BACK", UIColors.White, () => OnBack(), 69f);
            _about = Button("ABOUT", C(Palette.Wave), () => ShowAbout(true), 69f);
        }

        public override void OnShow()
        {
            Refresh();
            ShowAbout(false);
        }

        /// <summary>The app and license information has a page of its own, because it does not fit below the settings.</summary>
        private void ShowAbout(bool about)
        {
            _showAbout = about;
            _title.SetText(about ? "ABOUT" : "SETTINGS");
            foreach (var e in new UIElement[] { _musicLabel, _musicValue, _music, _musicMute, _sfxLabel, _sfxValue, _sfx, _sfxMute,
                                                _rangesLabel, _ranges, _dataLabel, _reset, _about })
                e.SetVisible(!about);
            _aboutText.SetVisible(about);
            Layout();
        }

        /// <summary>Applies volume changes immediately; saving waits until the screen closes.</summary>
        private void ApplyLive()
        {
            G.Audio.ApplySettings(G.Settings);
            RefreshLabels();
        }

        private void Commit()
        {
            G.ApplySettings();
            Refresh();
        }

        private void Refresh()
        {
            var st = G.Settings;
            _music.SetValue(st.musicVolume);
            _sfx.SetValue(st.sfxVolume);
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            var st = G.Settings;
            _musicValue.SetText(st.musicMuted ? "MUTED" : Mathf.RoundToInt(st.musicVolume * 100f) + "%");
            _sfxValue.SetText(st.sfxMuted ? "MUTED" : Mathf.RoundToInt(st.sfxVolume * 100f) + "%");
            _musicMute.Selected = st.musicMuted;
            _musicMute.SetText(st.musicMuted ? "MUTED" : "MUTE");
            _sfxMute.Selected = st.sfxMuted;
            _sfxMute.SetText(st.sfxMuted ? "MUTED" : "MUTE");
            _ranges.Selected = st.showAllRanges;
            _ranges.SetText(st.showAllRanges ? "ON" : "OFF");
        }

        public override void Layout()
        {
            Rect s = Safe;
            _bg.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float cx = s.center.x;
            float w = Mathf.Min(S(1000), s.width * 0.93f);
            float left = cx - w * 0.5f, right = cx + w * 0.5f;
            Cap(_title, 99f); _title.SetPosition(cx, s.yMax - S(90)); _title.FitWidth(w);

            float bh = S(136), backY = s.yMin + S(27), half = (w - S(15)) * 0.5f;
            _about.SetRect(new Rect(left, backY, half, bh));
            _back.SetRect(_showAbout ? new Rect(cx - half * 0.5f, backY, half, bh) : new Rect(right - half, backY, half, bh));
            float top = s.yMax - S(180), bottom = backY + bh + S(30);
            Cap(_aboutText, 46f); _aboutText.Wrap(w, 14); _aboutText.SetPosition(cx, (top + bottom) * 0.5f);

            // The rows spread over tall screens, up to a comfortable distance.
            float muteW = S(255), rowH = S(105), y = top;
            Cap(_dataLabel, 51f); _dataLabel.Wrap(w, 3);
            float content = (S(63 + 18) + rowH) * 2f + S(172) + _dataLabel.HeightPx + S(124);
            float gap = Mathf.Clamp((top - bottom - content) / 4f, S(20), S(120));
            PlaceVolume(_musicLabel, _musicValue, _music, _musicMute, ref y);
            y -= gap;
            PlaceVolume(_sfxLabel, _sfxValue, _sfx, _sfxMute, ref y);
            y -= gap;
            Cap(_rangesLabel, 60f); _rangesLabel.Wrap(w - muteW - S(22), 2); _rangesLabel.SetPosition(left, y - S(86));
            _ranges.SetRect(new Rect(right - muteW, y - S(86) - rowH * 0.5f, muteW, rowH));
            y -= S(172) + gap;
            _dataLabel.SetPosition(cx, y - _dataLabel.HeightPx * 0.5f);
            y -= _dataLabel.HeightPx + gap;
            _reset.SetRect(new Rect(cx - S(490), y - S(124), S(980), S(124)));

            void PlaceVolume(UILabel name, UILabel value, UISlider slider, UIButton mute, ref float rowTop)
            {
                float line = rowTop - S(32);
                Cap(name, 63f); name.SetPosition(left, line);
                Cap(value, 60f); value.SetPosition(right, line);
                rowTop -= S(63 + 18) + rowH;
                slider.SetRect(new Rect(left + S(24), rowTop, w - muteW - S(74), rowH));
                mute.SetRect(new Rect(right - muteW, rowTop, muteW, rowH));
            }
        }

        public override void OnHide() => G.ApplySettings();

        public override bool OnBack()
        {
            if (_showAbout) ShowAbout(false);
            else M.CloseSettings();
            return true;
        }
    }
}
