using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    public sealed class MainMenuScreen : UIScreen
    {
        private UILabel _title, _subtitle, _footer;
        private UIIcon[] _circle;
        private UIButton _play, _scores, _settings, _exit;

        // The summoning circle, from the outside in. Neighbouring layers turn in opposite directions.
        private static readonly ShapeId[] CircleLayers = { ShapeId.SummonRunes, ShapeId.SummonKana, ShapeId.SummonStar, ShapeId.SummonCore };
        private static readonly float[] CircleSpeeds = { -3f, 5f, -7f, 11f };

        protected override void Build()
        {
            Modal = true;
            Color cyan = C(Palette.Wave);
            _circle = new UIIcon[CircleLayers.Length];
            for (int i = 0; i < _circle.Length; i++)
                _circle[i] = new UIIcon(R, CircleLayers[i], cyan, 100f, 1);
            _title = Label("TECHNO\nMANCER", 144f, UIColors.White, TextAnchor.MiddleCenter, true).WithOutline(Color.black, 0.11f);
            _subtitle = Label("TOWER DEFENSE", 84f, cyan).WithOutline(Color.black, 0.18f);
            _play = Button("PLAY", cyan, () => G.StartNewRun(), 120f).WithIcon(ShapeId.IconPlay, 100f, cyan);
            _scores = Button("HIGH SCORES", C(Palette.Credits), () => M.OpenHighScores(), 96f).WithIcon(ShapeId.IconWave, 90f, C(Palette.Credits));
            _settings = Button("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this), 96f).WithIcon(ShapeId.IconTarget, 90f, C(Palette.Thumper));
            _exit = Button("EXIT", C(Palette.Lives), () => Application.Quit(), 96f).WithIcon(ShapeId.IconClose, 80f, C(Palette.Lives));
            _footer = Label("Free & open source\nNo ads  ·  No tracking\nFully offline  ·  v" + Application.version, 64f, UIColors.Dim);
        }

        private static bool ExitSupported =>
            Application.platform != RuntimePlatform.WebGLPlayer && Application.platform != RuntimePlatform.IPhonePlayer;

        public override void Layout()
        {
            Rect s = Safe;
            float cx = s.center.x;
            // From the bottom up: footer, buttons, and the title in the space that is left.
            Cap(_footer, 64f); _footer.Wrap(s.width * 0.94f, 3);
            float footerTop = s.yMin + S(44) + _footer.HeightPx;
            _footer.SetPosition(cx, footerTop - _footer.HeightPx * 0.5f);
            float bw = S(1000), bh = S(164), gap = S(24), buttons = bh * 4f + gap * 3f;
            float buttonsTop = Mathf.Max(footerTop + S(44) + buttons, s.yMin + s.height * 0.5f + S(40));
            float titleY = (s.yMax + buttonsTop) * 0.5f;
            // The circle keeps clear of the buttons on short screens.
            float size = Mathf.Min(900f, (s.yMax - buttonsTop) / UILayout.Scale);
            for (int i = 0; i < _circle.Length; i++)
            {
                Color color = i % 2 == 0 ? C(Palette.Sniper) : C(Palette.Wave);
                _circle[i].SetShape(CircleLayers[i], color.WithAlpha(i == 3 ? 0.5f : 0.85f), size, 3.2f, 11f);
                _circle[i].SetPosition(new Vector2(cx, titleY - S(10)));
            }
            Cap(_title, 144f); _title.Wrap(s.width * 0.96f, 2); _title.SetPosition(cx, titleY + S(74));
            Cap(_subtitle, 84f); _subtitle.SetPosition(cx, titleY - S(186)); _subtitle.FitWidth(s.width * 0.94f);

            float y = buttonsTop - bh;
            _play.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _scores.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _settings.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _exit.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            _exit.SetVisible(ExitSupported);
        }

        public override void Tick(float dt)
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < _circle.Length; i++) _circle[i].SetRotation(t * CircleSpeeds[i]);
            float pulse = 1f + 0.015f * Mathf.Sin(t * 1.5f);
            _circle[_circle.Length - 1].T.localScale = new Vector3(pulse, pulse, 1f);
        }

        public override bool OnBack()
        {
            if (ExitSupported) Application.Quit();
            return true;
        }
    }

    public sealed class PauseScreen : UIScreen
    {
        private UIPanel _overlay, _panel;
        private UILabel _title, _info;
        private UIButton _resume, _restart, _settings, _menu;

        protected override void Build()
        {
            Modal = true;
            _overlay = new UIPanel(R, UIColors.Overlay, Color.clear, 0f, 0f, 0);
            _panel = new UIPanel(R, UIColors.PanelFill, UIColors.PanelOutline, 24f, 2.5f, 2);
            _title = new UILabel(R, "PAUSED", S(136f), UIColors.White, TextAnchor.MiddleCenter, true, 6);
            _info = new UILabel(R, "", S(72f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            Color cyan = C(Palette.Wave);
            _resume = PanelButton("RESUME", cyan, () => G.Flow.Resume());
            _restart = PanelButton("RESTART", C(Palette.Credits), () =>
                M.Confirm.Open("Restart this run?", "Your current progress will be lost.", "RESTART", () => G.StartNewRun()));
            _settings = PanelButton("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this));
            _menu = PanelButton("MAIN MENU", C(Palette.Lives), () =>
                M.Confirm.Open("Quit to main menu?", "This run will end without a high score.", "QUIT", () => G.QuitToMenu()));
        }

        protected override int SortBase => 40;

        private UIButton PanelButton(string text, Color accent, System.Action action) => Button(text, accent, action, 104f);

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            const float bhRef = 164f, gapRef = 24f;
            float w = S(1040), bw = S(980), bh = S(bhRef), gap = S(gapRef);
            Cap(_info, 72f); _info.Wrap(w * 0.94f, 4);
            float h = S(60 + 136 + 60 + 60 + 30) + _info.HeightPx + (bh + gap) * 4f;
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            Cap(_title, 136f); _title.SetPosition(p.center.x, p.yMax - S(60 + 68)); _title.FitWidth(w * 0.94f);
            float infoTop = p.yMax - S(60 + 136 + 60);
            _info.SetPosition(p.center.x, infoTop - _info.HeightPx * 0.5f);
            float y = infoTop - _info.HeightPx - S(60) - bh;
            foreach (var b in new[] { _resume, _restart, _settings, _menu })
            {
                b.SetRect(new Rect(p.center.x - bw * 0.5f, y, bw, bh));
                y -= bh + gap;
            }
        }

        public override void Tick(float dt)
        {
            var s = G.Session;
            if (s == null) return;
            string info = "Wave " + Mathf.Max(1, s.WaveNumber) + "  ·  Score " + Thousands(s.Score.Score) + "  ·  Map " + s.Map.PatternName + "  ·  Seed " + s.Seed;
            if (info == _info.Text) return;
            _info.SetText(info);
            Layout();
        }

        public override bool OnBack()
        {
            G.Flow.Resume();
            return true;
        }
    }

    public sealed class ConfirmDialog : UIScreen
    {
        protected override int SortBase => 80;

        private UIPanel _overlay, _panel;
        private UILabel _title, _body;
        private UIButton _ok, _cancel;
        private System.Action _onConfirm;

        protected override void Build()
        {
            Modal = true;
            _overlay = new UIPanel(R, UIColors.Overlay, Color.clear, 0f, 0f, 0);
            _panel = new UIPanel(R, UIColors.PanelFill, C(Palette.Lives).WithAlpha(0.7f), 24f, 2.5f, 2);
            _title = new UILabel(R, "", S(112f), UIColors.White, TextAnchor.MiddleCenter, false, 6);
            _body = new UILabel(R, "", S(76f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _cancel = Button("CANCEL", UIColors.White, Hide, 92f);
            _ok = Button("CONFIRM", C(Palette.Lives), () => { Hide(); _onConfirm?.Invoke(); }, 92f);
        }

        public void Open(string title, string body, string confirmLabel, System.Action onConfirm)
        {
            _title.SetText(title);
            _body.SetText(body);
            _ok.SetText(confirmLabel);
            _onConfirm = onConfirm;
            Show();
            Layout();
        }

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float w = S(1050), bw = S(500), bh = S(164);
            Cap(_title, 112f); _title.Wrap(w * 0.94f, 2);
            Cap(_body, 76f); _body.Wrap(w * 0.94f, 5);
            float h = S(60 + 60 + 70 + 25) + _title.HeightPx + _body.HeightPx + bh;
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            float y = Stack(_title, 112f, p.center.x, p.yMax - S(60), w * 0.94f, 2);
            Stack(_body, 76f, p.center.x, y - S(60), w * 0.94f, 5);
            _cancel.SetRect(new Rect(p.center.x - bw - S(8), p.yMin + S(25), bw, bh));
            _ok.SetRect(new Rect(p.center.x + S(8), p.yMin + S(25), bw, bh));
        }

        public override bool OnBack()
        {
            Hide();
            return true;
        }
    }
}
