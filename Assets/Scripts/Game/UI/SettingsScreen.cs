using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>Audio volumes and mutes, range display, local data reset and about/license info.</summary>
    public sealed class SettingsScreen : UIScreen
    {
        protected override int SortBase => 60;

        private UIPanel _bg;
        private UILabel _title, _musicLabel, _sfxLabel, _musicValue, _sfxValue, _rangesLabel, _dataLabel, _about;
        private UISlider _music, _sfx;
        private UIButton _musicMute, _sfxMute, _ranges, _reset, _back;
        private float _lastSfxPreview;

        protected override void Build()
        {
            Modal = true;
            _bg = new UIPanel(R, new Color(0.02f, 0.025f, 0.07f, 0.95f), Color.clear, 0f, 0f, 0);
            _title = new UILabel(R, "SETTINGS", S(66f), C(Palette.Thumper), TextAnchor.MiddleCenter, true, 6);

            _musicLabel = new UILabel(R, "MUSIC", S(42f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _musicValue = new UILabel(R, "", S(40f), UIColors.Dim, TextAnchor.MiddleRight, false, 6);
            _music = new UISlider(R, C(Palette.Wave));
            _music.OnChanged = v => { G.Settings.musicVolume = v; G.Settings.musicMuted = false; ApplyLive(); };
            Interactives.Add(_music);
            _musicMute = Button("MUTE", C(Palette.Wave), () => { G.Settings.musicMuted = !G.Settings.musicMuted; Commit(); }, 40f);

            _sfxLabel = new UILabel(R, "SOUND EFFECTS", S(42f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _sfxValue = new UILabel(R, "", S(40f), UIColors.Dim, TextAnchor.MiddleRight, false, 6);
            _sfx = new UISlider(R, C(Palette.MachineGun));
            _sfx.OnChanged = v =>
            {
                G.Settings.sfxVolume = v; G.Settings.sfxMuted = false; ApplyLive();
                if (Time.unscaledTime - _lastSfxPreview > 0.12f) { _lastSfxPreview = Time.unscaledTime; M.Click(); }
            };
            Interactives.Add(_sfx);
            _sfxMute = Button("MUTE", C(Palette.MachineGun), () => { G.Settings.sfxMuted = !G.Settings.sfxMuted; Commit(); }, 40f);

            _rangesLabel = new UILabel(R, "SHOW ALL TOWER RANGES", S(40f), UIColors.White, TextAnchor.MiddleLeft, false, 6);
            _ranges = Button("OFF", C(Palette.Sniper), () => { G.Settings.showAllRanges = !G.Settings.showAllRanges; Commit(); }, 40f);

            _dataLabel = new UILabel(R, "High scores and statistics are stored only on this device.", S(34f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _reset = Button("RESET SCORES & STATS", C(Palette.Lives), () =>
                M.Confirm.Open("Reset all records?", "High scores and statistics will be erased. Settings are kept.", "RESET",
                    () => { G.ResetRecords(); Refresh(); }), 42f);

            _about = new UILabel(R,
                "Technomancer Tower Defense v" + Application.version + "\n" +
                "Free and open source software (GPL-3.0)\n" +
                "No ads  ·  No purchases  ·  No accounts  ·  No tracking  ·  Works offline\n" +
                "Fonts: Orbitron & Rajdhani (SIL Open Font License)\n" +
                "Music and sound are synthesized on the device",
                S(31f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _back = Button("BACK", UIColors.White, () => M.CloseSettings(), 46f).WithIcon(ShapeId.IconClose, 44f, UIColors.White);
        }

        public override void OnShow() => Refresh();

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
            Cap(_title, 66f); _title.SetPosition(cx, s.yMax - S(90));

            float muteW = S(230), rowH = S(104);
            float y = s.yMax - S(230);
            Cap(_musicLabel, 42f); _musicLabel.SetPosition(left, y);
            Cap(_musicValue, 40f); _musicValue.SetPosition(right, y);
            y -= S(92);
            _music.SetRect(new Rect(left + S(20), y - rowH * 0.5f, w - muteW - S(70), rowH));
            _musicMute.SetRect(new Rect(right - muteW, y - rowH * 0.5f, muteW, rowH));

            y -= S(140);
            Cap(_sfxLabel, 42f); _sfxLabel.SetPosition(left, y);
            Cap(_sfxValue, 40f); _sfxValue.SetPosition(right, y);
            y -= S(92);
            _sfx.SetRect(new Rect(left + S(20), y - rowH * 0.5f, w - muteW - S(70), rowH));
            _sfxMute.SetRect(new Rect(right - muteW, y - rowH * 0.5f, muteW, rowH));

            y -= S(150);
            Cap(_rangesLabel, 40f); _rangesLabel.SetPosition(left, y); _rangesLabel.Wrap(w - muteW - S(30), 2);
            _ranges.SetRect(new Rect(right - muteW, y - rowH * 0.5f, muteW, rowH));

            y -= S(150);
            Cap(_dataLabel, 34f); _dataLabel.SetPosition(cx, y); _dataLabel.Wrap(w, 2);
            y -= S(140);
            _reset.SetRect(new Rect(cx - S(400), y - S(60), S(800), S(120)));

            float bh = S(120);
            float backY = s.yMin + S(40);
            Cap(_about, 31f);
            _about.SetPosition(cx, (backY + bh + y - S(60)) * 0.5f);
            _about.Wrap(w, 7);
            _back.SetRect(new Rect(cx - S(240), backY, S(480), bh));
        }

        public override void OnHide() => G.ApplySettings();

        public override bool OnBack()
        {
            M.CloseSettings();
            return true;
        }
    }
}
