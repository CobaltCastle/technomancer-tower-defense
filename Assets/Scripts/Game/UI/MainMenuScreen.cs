using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    public sealed class MainMenuScreen : UIScreen
    {
        private UILabel _title, _subtitle, _footer, _version;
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
            _title = Label("TECHNOMANCER", 64f, UIColors.White, TextAnchor.MiddleCenter, true).WithOutline(Color.black, 0.11f);
            _subtitle = Label("T O W E R   D E F E N S E", 42f, cyan).WithOutline(Color.black, 0.18f);
            _play = Button("PLAY", cyan, () => G.StartNewRun(), 60f).WithIcon(ShapeId.IconPlay, 60f, cyan);
            _scores = Button("HIGH SCORES", C(Palette.Credits), () => M.OpenHighScores(), 48f).WithIcon(ShapeId.IconWave, 54f, C(Palette.Credits));
            _settings = Button("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this), 48f).WithIcon(ShapeId.IconTarget, 54f, C(Palette.Thumper));
            _exit = Button("EXIT", C(Palette.Lives), () => Application.Quit(), 48f).WithIcon(ShapeId.IconClose, 48f, C(Palette.Lives));
            _footer = Label("Free & open source  ·  No ads  ·  No tracking  ·  Fully offline", 32f, UIColors.Dim);
            _version = Label("v" + Application.version, 30f, UIColors.Dim);
        }

        private static bool ExitSupported =>
            Application.platform != RuntimePlatform.WebGLPlayer && Application.platform != RuntimePlatform.IPhonePlayer;

        public override void Layout()
        {
            Rect s = Safe;
            float cx = s.center.x;
            float titleY = s.yMax - s.height * 0.24f;
            for (int i = 0; i < _circle.Length; i++)
            {
                Color color = i % 2 == 0 ? C(Palette.Sniper) : C(Palette.Wave);
                _circle[i].SetShape(CircleLayers[i], color.WithAlpha(i == 3 ? 0.5f : 0.85f), 900f, 3.2f, 11f);
                _circle[i].SetPosition(new Vector2(cx, titleY - S(10)));
            }
            Cap(_title, 72f); _title.SetPosition(cx, titleY + S(34)); _title.FitWidth(s.width * 0.95f);
            Cap(_subtitle, 42f); _subtitle.SetPosition(cx, titleY - S(62)); _subtitle.FitWidth(s.width * 0.9f);

            float bw = S(720), bh = S(136), gap = S(26);
            float y = s.yMin + s.height * 0.5f - bh;
            _play.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh * 1.1f));
            y -= bh + gap;
            _scores.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _settings.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            y -= bh + gap;
            _exit.SetRect(new Rect(cx - bw * 0.5f, y, bw, bh));
            _exit.SetVisible(ExitSupported);

            Cap(_footer, 32f); _footer.SetPosition(cx, s.yMin + S(130)); _footer.Wrap(s.width * 0.94f, 2);
            Cap(_version, 30f); _version.SetPosition(cx, s.yMin + S(50));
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
            _title = new UILabel(R, "PAUSED", S(68f), UIColors.White, TextAnchor.MiddleCenter, true, 6);
            _info = new UILabel(R, "", S(36f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            Color cyan = C(Palette.Wave);
            _resume = PanelButton("RESUME", cyan, () => G.Flow.Resume());
            _restart = PanelButton("RESTART", C(Palette.Credits), () =>
                M.Confirm.Open("Restart this run?", "Your current progress will be lost.", "RESTART", () => G.StartNewRun()));
            _settings = PanelButton("SETTINGS", C(Palette.Thumper), () => M.OpenSettings(this));
            _menu = PanelButton("MAIN MENU", C(Palette.Lives), () =>
                M.Confirm.Open("Quit to main menu?", "This run will end without a high score.", "QUIT", () => G.QuitToMenu()));
        }

        protected override int SortBase => 40;

        private UIButton PanelButton(string text, Color accent, System.Action action) => Button(text, accent, action, 52f);

        public override void Layout()
        {
            Rect s = Safe;
            _overlay.SetRect(new Rect(0, 0, Screen.width, Screen.height));
            float w = S(900), h = S(980);
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            Cap(_title, 68f); _title.SetPosition(p.center.x, p.yMax - S(100));
            Cap(_info, 36f); _info.SetPosition(p.center.x, p.yMax - S(222)); _info.Wrap(w * 0.92f, 2);
            float bw = S(740), bh = S(136), gap = S(26);
            float y = p.yMax - S(440);
            foreach (var b in new[] { _resume, _restart, _settings, _menu })
            {
                b.SetRect(new Rect(p.center.x - bw * 0.5f, y, bw, bh));
                y -= bh + gap;
            }
        }

        public override void Tick(float dt)
        {
            var s = G.Session;
            if (s != null) _info.SetText("Wave " + Mathf.Max(1, s.WaveNumber) + "  ·  Score " + Thousands(s.Score.Score) + "  ·  Map " + s.Map.PatternName + " #" + s.Seed);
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
            _title = new UILabel(R, "", S(56f), UIColors.White, TextAnchor.MiddleCenter, false, 6);
            _body = new UILabel(R, "", S(38f), UIColors.Dim, TextAnchor.MiddleCenter, false, 6);
            _cancel = Button("CANCEL", UIColors.White, Hide, 46f);
            _ok = Button("CONFIRM", C(Palette.Lives), () => { Hide(); _onConfirm?.Invoke(); }, 46f);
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
            float w = S(980), h = S(560);
            Rect p = new Rect(s.center.x - w * 0.5f, s.center.y - h * 0.5f, w, h);
            _panel.SetRect(p);
            Cap(_title, 56f); _title.SetPosition(p.center.x, p.yMax - S(95)); _title.FitWidth(w * 0.92f);
            Cap(_body, 38f); _body.SetPosition(p.center.x, p.yMax - S(250)); _body.Wrap(w * 0.92f, 3);
            float bw = S(420), bh = S(136);
            _cancel.SetRect(new Rect(p.center.x - bw - S(15), p.yMin + S(40), bw, bh));
            _ok.SetRect(new Rect(p.center.x + S(15), p.yMin + S(40), bw, bh));
        }

        public override bool OnBack()
        {
            Hide();
            return true;
        }
    }
}
