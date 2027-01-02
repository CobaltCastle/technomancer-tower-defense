using System;
using System.Collections.Generic;
using Technomancer.Core;
using UnityEngine;

namespace Technomancer.Game
{
    /// <summary>
    /// A small retained-mode UI toolkit drawn with the same neon mesh renderer as the game.
    /// Coordinates are screen pixels (origin bottom-left), rendered by the UI camera.
    /// No third-party UI framework is required.
    /// </summary>
    public static class UIFonts
    {
        public static Font Body { get; private set; }
        public static Font Title { get; private set; }
        private static float _bodyCapPerSize = 0.07f, _titleCapPerSize = 0.07f;

        public static void Init()
        {
            Body = Resources.Load<Font>("Fonts/GameText") ?? Builtin();
            Title = Resources.Load<Font>("Fonts/GameTitle") ?? Body;
            _bodyCapPerSize = Calibrate(Body);
            _titleCapPerSize = Calibrate(Title);
        }

        private static Font Builtin()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (Exception) { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (Exception) { } }
            return f;
        }

        /// <summary>Measures the cap height of "H" in world units per unit of (fontSize x characterSize).</summary>
        private static float Calibrate(Font font)
        {
            if (font == null) return 0.07f;
            var go = new GameObject("FontProbe");
            go.hideFlags = HideFlags.HideAndDontSave;
            var mr = go.AddComponent<MeshRenderer>();
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            mr.sharedMaterial = font.material;
            tm.fontSize = 100;
            tm.characterSize = 1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.text = "H";
            float h = mr.bounds.size.y;
            UnityEngine.Object.Destroy(go);
            return h > 0.5f ? h / 100f : 0.07f;
        }

        public static float CapPerSize(bool title) => title ? _titleCapPerSize : _bodyCapPerSize;
    }

    public static class UIColors
    {
        public static readonly Color PanelFill = new Color(0.035f, 0.045f, 0.11f, 0.88f);
        public static readonly Color PanelOutline = new Color(0.45f, 0.55f, 1f, 0.55f);
        public static readonly Color ButtonFill = new Color(0.07f, 0.08f, 0.18f, 0.92f);
        public static readonly Color Dim = Palette.Dim.ToColor();
        public static readonly Color White = Palette.White.ToColor();
        public static readonly Color Overlay = new Color(0.01f, 0.01f, 0.04f, 0.72f);
    }

    public interface IInteractive
    {
        bool IsInteractable { get; }
        bool Hit(Vector2 p);
        void PointerDown(Vector2 p);
        void PointerDrag(Vector2 p);
        void PointerUp(Vector2 p, bool inside);
        void PointerCancel();
    }

    public abstract class UIElement
    {
        public GameObject Go { get; }
        public Transform T => Go.transform;
        public bool Visible => Go.activeSelf;

        protected UIElement(string name, Transform parent)
        {
            Go = new GameObject(name) { layer = Layers.UI };
            Go.transform.SetParent(parent, false);
        }

        public void SetVisible(bool v)
        {
            if (Go.activeSelf != v) Go.SetActive(v);
        }

        /// <summary>True when this element and all its parents are active.</summary>
        public bool IsShown => Go.activeInHierarchy;
    }

    public sealed class UILabel : UIElement
    {
        private readonly TextMesh _tm;
        private readonly MeshRenderer _mr;
        private readonly bool _title;
        private string _text = "";
        private float _cap;
        private float _fitWidth;
        private int _wrapLines;
        private string _shown = "";
        private TextMesh[] _outline;
        private float _outlinePerCap;
        private const string Separator = "  ·  ";

        public UILabel(Transform parent, string text, float capPx, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool title = false, int sortOffset = 5)
            : base("Label", parent)
        {
            _title = title;
            _mr = Go.AddComponent<MeshRenderer>();
            _tm = Go.AddComponent<TextMesh>();
            Font f = title ? UIFonts.Title : UIFonts.Body;
            _tm.font = f;
            if (f != null) _mr.sharedMaterial = f.material;
            _mr.sortingOrder = SortOrder.UiBase + sortOffset;
            _tm.anchor = anchor;
            _tm.alignment = AlignmentFor(anchor);
            _tm.color = color;
            _tm.richText = false;
            _tm.lineSpacing = LineSpacing;
            SetCap(capPx);
            SetText(text);
        }

        private const float LineSpacing = 0.84f;

        private static TextAlignment AlignmentFor(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: case TextAnchor.MiddleLeft: case TextAnchor.LowerLeft: return TextAlignment.Left;
                case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: return TextAlignment.Right;
                default: return TextAlignment.Center;
            }
        }

        public string Text => _text;
        public float Cap => _cap;

        public void SetCap(float capPx)
        {
            capPx = Mathf.Max(4f, capPx);
            if (Mathf.Approximately(capPx, _cap)) return;
            _cap = capPx;
            int fontSize = Mathf.Clamp(Mathf.RoundToInt(capPx * 1.5f), 8, 220);
            _tm.fontSize = fontSize;
            _tm.characterSize = capPx / (UIFonts.CapPerSize(_title) * fontSize);
            SyncOutline();
            ApplyFit();
        }

        public void SetText(string text)
        {
            text = text ?? "";
            if (text == _text) return;
            _text = text;
            Display(text);
            ApplyFit();
        }

        private void Display(string shown)
        {
            if (shown == _shown) return;
            _shown = shown;
            _tm.text = shown;
            SyncOutline();
        }

        public void SetColor(Color c)
        {
            if (_tm.color != c) _tm.color = c;
        }

        public void SetAnchor(TextAnchor anchor)
        {
            _tm.anchor = anchor;
            _tm.alignment = AlignmentFor(anchor);
            SyncOutline();
        }

        /// <summary>
        /// Adds a solid border so the label stays readable on any background. The width is a fraction of the cap height.
        /// TextMesh has no outline of its own, so copies of the text are drawn in a ring behind it.
        /// </summary>
        public UILabel WithOutline(Color color, float widthPerCap)
        {
            const int copies = 16;
            _outlinePerCap = widthPerCap;
            if (_outline == null)
            {
                _outline = new TextMesh[copies];
                for (int i = 0; i < copies; i++)
                {
                    var go = new GameObject("Outline") { layer = Layers.UI };
                    go.transform.SetParent(T, false);
                    var mr = go.AddComponent<MeshRenderer>();
                    var tm = go.AddComponent<TextMesh>();
                    tm.font = _tm.font;
                    tm.richText = false;
                    mr.sharedMaterial = _mr.sharedMaterial;
                    mr.sortingOrder = _mr.sortingOrder - 1;
                    _outline[i] = tm;
                }
            }
            foreach (TextMesh tm in _outline) tm.color = color;
            SyncOutline();
            return this;
        }

        private void SyncOutline()
        {
            if (_outline == null) return;
            float radius = _cap * _outlinePerCap;
            for (int i = 0; i < _outline.Length; i++)
            {
                TextMesh tm = _outline[i];
                tm.anchor = _tm.anchor;
                tm.alignment = _tm.alignment;
                tm.fontSize = _tm.fontSize;
                tm.characterSize = _tm.characterSize;
                tm.lineSpacing = _tm.lineSpacing;
                tm.text = _shown;
                float a = i * Mathf.PI * 2f / _outline.Length;
                tm.transform.localPosition = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            }
        }

        public void SetPosition(Vector2 px) => T.localPosition = new Vector3(px.x, px.y, 0f);
        public void SetPosition(float x, float y) => T.localPosition = new Vector3(x, y, 0f);

        /// <summary>
        /// Like SetPosition, but centres the drawn letters instead of the font's line, which can sit a few pixels off.
        /// For capitals only, where two labels have to meet exactly.
        /// </summary>
        public void SetInkCenter(float x, float y)
        {
            SetPosition(x, y);
            Bounds ink = _mr.bounds;
            float off = ink.center.y - T.position.y;
            // Ignore bounds that are not ready.
            if (ink.size.y > 0f && Mathf.Abs(off) < HeightPx * 0.5f) SetPosition(x, y - off);
        }

        /// <summary>Distance between two lines of text, per cap height.</summary>
        public const float LinePitch = 1.65f;

        /// <summary>Width as shown, in pixels. Measured from the font, so it also works while the label is hidden.</summary>
        public float WidthPx
        {
            get
            {
                RequestGlyphs();
                float widest = 0f;
                foreach (string line in _shown.Split('\n')) widest = Mathf.Max(widest, MeasureLine(line));
                return widest * T.localScale.x;
            }
        }

        /// <summary>Height as shown, in pixels, from the top of the first line to the base of the last.</summary>
        public float HeightPx => _text.Length == 0 ? 0f : _cap * T.localScale.y * (1f + (_shown.Split('\n').Length - 1) * LinePitch);

        private void RequestGlyphs()
        {
            if (_tm.font != null) _tm.font.RequestCharactersInTexture(_text + " ·", _tm.fontSize, _tm.fontStyle);
        }

        /// <summary>Shrinks the label uniformly if it is wider than maxWidthPx (0 disables).</summary>
        public void FitWidth(float maxWidthPx)
        {
            _fitWidth = maxWidthPx;
            _wrapLines = 0;
            Display(_text);
            ApplyFit();
        }

        /// <summary>
        /// Breaks the text into lines no wider than maxWidthPx, at " · " separators if it has them, otherwise at spaces.
        /// Shrinks the label only if it would need more than maxLines lines.
        /// </summary>
        public void Wrap(float maxWidthPx, int maxLines)
        {
            _fitWidth = maxWidthPx;
            _wrapLines = maxLines;
            ApplyFit();
        }

        private void ApplyWrap()
        {
            RequestGlyphs();
            float k = 1f;
            string wrapped = WrapTo(_fitWidth, out int lines, out float widest);
            while ((lines > _wrapLines || widest * k > _fitWidth) && k > 0.4f)
            {
                k -= 0.04f;
                wrapped = WrapTo(_fitWidth / k, out lines, out widest);
            }
            Display(wrapped);
            T.localScale = new Vector3(k, k, 1f);
        }

        private string WrapTo(float width, out int lines, out float widest)
        {
            var sb = new System.Text.StringBuilder(_text.Length + 4);
            lines = 0;
            widest = 0f;
            foreach (string paragraph in _text.Split('\n'))
            {
                string sep = paragraph.Contains(Separator) ? Separator : " ";
                string line = null;
                foreach (string part in paragraph.Split(new[] { sep }, StringSplitOptions.None))
                {
                    string longer = line == null ? part : line + sep + part;
                    if (line == null || MeasureLine(longer) <= width) { line = longer; continue; }
                    EndLine(sb, line, ref lines, ref widest);
                    line = part;
                }
                EndLine(sb, line, ref lines, ref widest);
            }
            return sb.ToString();
        }

        private void EndLine(System.Text.StringBuilder sb, string line, ref int lines, ref float widest)
        {
            if (lines++ > 0) sb.Append('\n');
            sb.Append(line);
            widest = Mathf.Max(widest, MeasureLine(line));
        }

        /// <summary>Width of one line in pixels, before the label's own scale.</summary>
        private float MeasureLine(string line)
        {
            Font font = _tm.font;
            if (font == null) return 0f;
            float sum = 0f;
            foreach (char c in line)
                if (font.GetCharacterInfo(c, out CharacterInfo info, _tm.fontSize, _tm.fontStyle)) sum += info.advance;
            return sum * _tm.characterSize * 0.1f;
        }

        private void ApplyFit()
        {
            T.localScale = Vector3.one;
            if (_wrapLines > 0 && _fitWidth > 0f && _text.Length > 0) { ApplyWrap(); return; }
            Display(_text);
            if (_fitWidth <= 0f || string.IsNullOrEmpty(_text)) return;
            float w = WidthPx;
            if (w > _fitWidth && w > 0f)
            {
                float k = _fitWidth / w;
                T.localScale = new Vector3(k, k, 1f);
            }
        }
    }

    /// <summary>Chamfered panel with alpha fill and neon outline; tinted via a property block.</summary>
    public sealed class UIPanel : UIElement
    {
        private readonly MeshRenderer _fill, _outline;
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private Rect _rect;
        private Color _fillColor, _outlineColor;
        private float _chamfer, _line;
        private bool _dirty = true;

        public Rect Rect => _rect;

        public UIPanel(Transform parent, Color fill, Color outline, float chamferRef = 18f, float lineRef = 2.5f, int sortOffset = 0)
            : base("Panel", parent)
        {
            _fillColor = fill;
            _outlineColor = outline;
            _chamfer = chamferRef;
            _line = lineRef;
            _fill = MeshObject.Create("Fill", T, null, MaterialLibrary.Alpha, SortOrder.UiBase + sortOffset, Layers.UI);
            _outline = MeshObject.Create("Outline", T, null, MaterialLibrary.Additive, SortOrder.UiBase + sortOffset + 1, Layers.UI);
        }

        public void SetRect(Rect r)
        {
            if (r == _rect && !_dirty) return;
            _rect = r;
            Rebuild();
        }

        public void SetColors(Color fill, Color outline)
        {
            if (fill == _fillColor && outline == _outlineColor) return;
            _fillColor = fill;
            _outlineColor = outline;
            Rebuild();
        }

        public void SetTint(Color tint)
        {
            _mpb.SetColor(ColorId, tint);
            _fill.SetPropertyBlock(_mpb);
            _outline.SetPropertyBlock(_mpb);
        }

        private void Rebuild()
        {
            _dirty = false;
            float c = Mathf.Min(UILayout.S(_chamfer), Mathf.Min(_rect.width, _rect.height) * 0.3f);
            float x0 = _rect.xMin, y0 = _rect.yMin, x1 = _rect.xMax, y1 = _rect.yMax;
            var pts = new List<Vector2>
            {
                new Vector2(x0 + c, y0), new Vector2(x1, y0), new Vector2(x1, y1 - c),
                new Vector2(x1 - c, y1), new Vector2(x0, y1), new Vector2(x0, y0 + c),
            };
            var b = new NeonMeshBuilder();
            if (_fillColor.a > 0f)
            {
                AddFan(b, _rect.center, pts, _fillColor);
            }
            MeshObject.SetMesh(_fill, b.ToMesh(_fill.GetComponent<MeshFilter>().sharedMesh, "PanelFill"));
            b.Clear();
            if (_outlineColor.a > 0f)
            {
                float lw = Mathf.Max(1f, UILayout.S(_line));
                b.AddStroke(pts, true, lw, _outlineColor.Whiten(0.3f), _outlineColor.WithAlpha(_outlineColor.a * 0.4f), lw * 2.5f);
            }
            MeshObject.SetMesh(_outline, b.ToMesh(_outline.GetComponent<MeshFilter>().sharedMesh, "PanelOutline"));
        }

        private static void AddFan(NeonMeshBuilder b, Vector2 center, List<Vector2> pts, Color color)
        {
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], c2 = pts[(i + 1) % pts.Count];
                b.AddTriangle(center, a, c2, color);
            }
        }
    }

    public sealed class UIIcon : UIElement
    {
        private readonly MeshRenderer _r;

        public UIIcon(Transform parent, ShapeId shape, Color color, float sizeRef, int sortOffset = 4) : base("Icon", parent)
        {
            _r = MeshObject.Create("Mesh", T, null, MaterialLibrary.Additive, SortOrder.UiBase + sortOffset, Layers.UI);
            SetShape(shape, color, sizeRef);
        }

        public void SetShape(ShapeId shape, Color color, float sizeRef)
        {
            float size = UILayout.S(sizeRef);
            MeshObject.SetMesh(_r, ShapeMeshCache.Get(shape, color, size * 0.5f, Mathf.Max(1.5f, size * 0.07f), Mathf.Max(2f, size * 0.12f)));
        }

        /// <summary>For large, finely detailed shapes, whose lines must not grow with their size.</summary>
        public void SetShape(ShapeId shape, Color color, float sizeRef, float lineRef, float glowRef)
        {
            MeshObject.SetMesh(_r, ShapeMeshCache.Get(shape, color, UILayout.S(sizeRef) * 0.5f, Mathf.Max(1f, UILayout.S(lineRef)), Mathf.Max(2f, UILayout.S(glowRef)), 0.35f, 0.4f));
        }

        public void SetPosition(Vector2 p) => T.localPosition = new Vector3(p.x, p.y, 0f);
        public void SetRotation(float deg) => T.localRotation = Quaternion.Euler(0f, 0f, deg);
    }

    /// <summary>A still scribble of an enemy.</summary>
    public sealed class UIEnemyIcon : UIElement
    {
        private readonly MeshRenderer _r;
        private readonly EnemyType _type;
        private float _size;

        public UIEnemyIcon(Transform parent, EnemyType type, float sizeRef, int sortOffset = 4) : base("EnemyIcon", parent)
        {
            _type = type;
            _r = MeshObject.Create("Mesh", T, null, MaterialLibrary.Alpha, SortOrder.UiBase + sortOffset, Layers.UI);
            SetSize(sizeRef);
        }

        public void SetSize(float sizeRef)
        {
            float size = UILayout.S(sizeRef);
            if (size == _size) return;
            _size = size;
            var filter = _r.GetComponent<MeshFilter>();
            if (filter.sharedMesh != null) UnityEngine.Object.Destroy(filter.sharedMesh);
            filter.sharedMesh = EnemyMeshes.Build(_type, 0, size * 0.5f, size * 0.07f, size * 0.1f, Palette.ForEnemy(_type).ToColor());
        }

        public void SetPosition(Vector2 p) => T.localPosition = new Vector3(p.x, p.y, 0f);
    }

    /// <summary>Two-shape tower icon (base + head) used in the build bar and info panels.</summary>
    public sealed class UITowerIcon : UIElement
    {
        private readonly MeshRenderer _base, _head;

        public UITowerIcon(Transform parent, TowerType type, float sizeRef, int sortOffset = 4) : base("TowerIcon", parent)
        {
            _base = MeshObject.Create("Base", T, null, MaterialLibrary.Additive, SortOrder.UiBase + sortOffset, Layers.UI);
            _head = MeshObject.Create("Head", T, null, MaterialLibrary.Additive, SortOrder.UiBase + sortOffset + 1, Layers.UI);
            SetType(type, sizeRef);
        }

        public void SetType(TowerType type, float sizeRef, int level = 1)
        {
            Color c = Palette.ForTower(type).ToColor();
            float r = UILayout.S(sizeRef) * 0.5f;
            MeshObject.SetMesh(_base, ShapeMeshCache.Get(ShapeId.TowerBase, c.WithAlpha(0.8f), r, Mathf.Max(1.5f, r * 0.07f), Mathf.Max(2f, r * 0.16f), 0.2f));
            MeshObject.SetMesh(_head, ShapeMeshCache.Get(ShapeLibrary.HeadFor(type, level), c, r, Mathf.Max(1.5f, r * 0.09f), Mathf.Max(2f, r * 0.11f), 0.2f, 0.35f));
            _head.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        public void SetPosition(Vector2 p) => T.localPosition = new Vector3(p.x, p.y, 0f);
    }

    public sealed class UIButton : UIElement, IInteractive
    {
        public readonly UIPanel Panel;
        public UILabel Label { get; private set; }
        public UILabel SubLabel { get; private set; }
        public UIIcon Icon { get; private set; }
        public UITowerIcon TowerIcon { get; private set; }
        public Action OnClick;
        public Rect Rect { get; private set; }

        /// <summary>Optional drag handlers. A drag starts once the pointer has moved a little while holding the button.</summary>
        public Action OnDragStart;
        public Action<Vector2> OnDragMove;
        /// <summary>Called with true when dropped outside the button, and false when the drag was called off.</summary>
        public Action<bool> OnDragEnd;
        private const float DragThreshold = 24f; // reference pixels

        private bool _interactable = true, _pressed, _selected, _dragging;
        private Vector2 _downPosition;
        private Color _accent;

        public UIButton(Transform parent, string text, Color accent, float capRef = 30f, Action onClick = null) : base("Button", parent)
        {
            _accent = accent;
            Panel = new UIPanel(T, UIColors.ButtonFill, accent.WithAlpha(0.7f), 14f, 2.5f, 10);
            if (text != null) Label = new UILabel(T, text, UILayout.S(capRef), UIColors.White, TextAnchor.MiddleCenter, false, 15);
            OnClick = onClick;
            ApplyVisual();
        }

        public UIButton WithIcon(ShapeId shape, float sizeRef, Color color)
        {
            Icon = new UIIcon(T, shape, color, sizeRef, 14);
            return this;
        }

        public UIButton WithTowerIcon(TowerType type, float sizeRef)
        {
            TowerIcon = new UITowerIcon(T, type, sizeRef, 14);
            return this;
        }

        /// <summary>Adds a value such as a cost. It sits to the right of the label, or of the tower icon if there is one.</summary>
        public UIButton WithSubLabel(string text, float capRef, Color color)
        {
            SubLabel = new UILabel(T, text, UILayout.S(capRef), color, TextAnchor.MiddleCenter, false, 15);
            return this;
        }

        public void SetAccent(Color accent)
        {
            _accent = accent;
            ApplyVisual();
        }

        /// <summary>Positions the button; content is laid out according to which parts exist.</summary>
        public void SetRect(Rect r)
        {
            Rect = r;
            Panel.SetRect(r);
            Vector2 c = r.center;
            if (TowerIcon != null)
            {
                float top = r.yMax - r.height * 0.31f;
                TowerIcon.SetPosition(new Vector2(c.x - r.width * 0.22f, top));
                if (Label != null) { Label.SetPosition(c.x, r.yMin + r.height * 0.2f); Label.FitWidth(r.width * 0.94f); }
                if (SubLabel != null) { SubLabel.SetPosition(c.x + r.width * 0.2f, top); SubLabel.FitWidth(r.width * 0.46f); }
                return;
            }
            if (Icon != null && Label == null)
            {
                Icon.SetPosition(c);
                return;
            }
            if (Icon != null)
            {
                Icon.SetPosition(new Vector2(r.xMin + r.height * 0.5f, c.y));
                Label.SetAnchor(TextAnchor.MiddleLeft);
                Label.SetPosition(r.xMin + r.height * 0.95f, c.y);
                Label.FitWidth(r.width - r.height * 1.1f);
                return;
            }
            if (Label != null)
            {
                if (SubLabel != null) PlaceRow();
                else { Label.SetPosition(c); Label.FitWidth(r.width * 0.92f); }
            }
        }

        /// <summary>Label on the left and sub-label on the right, or the label centred while the sub-label is empty.</summary>
        private void PlaceRow()
        {
            float pad = UILayout.S(22f), y = Rect.center.y, inner = Rect.width - pad * 2f;
            bool alone = SubLabel.Text.Length == 0;
            SubLabel.SetAnchor(TextAnchor.MiddleRight);
            SubLabel.SetPosition(Rect.xMax - pad, y);
            SubLabel.FitWidth(inner * 0.6f);
            Label.SetAnchor(alone ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            Label.SetPosition(alone ? Rect.center.x : Rect.xMin + pad, y);
            Label.FitWidth(alone ? inner : inner - SubLabel.WidthPx - UILayout.S(24f));
        }

        public bool Interactable
        {
            get => _interactable;
            set { if (_interactable != value) { _interactable = value; ApplyVisual(); } }
        }

        public bool Selected
        {
            get => _selected;
            set { if (_selected != value) { _selected = value; ApplyVisual(); } }
        }

        public void SetText(string text) => Label?.SetText(text);

        private void ApplyVisual()
        {
            Color outline = _selected ? _accent.Whiten(0.4f) : _accent.WithAlpha(0.7f);
            Color fill = _selected ? Color.Lerp(UIColors.ButtonFill, _accent, 0.22f) : UIColors.ButtonFill;
            if (_pressed) fill = Color.Lerp(fill, _accent, 0.35f);
            Panel.SetColors(fill.WithAlpha(0.92f), outline);
            float a = _interactable ? 1f : 0.35f;
            Panel.SetTint(new Color(1f, 1f, 1f, a));
            Label?.SetColor(UIColors.White.WithAlpha(a));
            SubLabel?.SetColor(SubLabel != null ? new Color(1f, 1f, 1f, a) * SubColor : Color.white);
            float s = _pressed ? 0.97f : 1f;
            T.localScale = new Vector3(s, s, 1f);
            // Scale around the rect centre.
            Vector2 c = Rect.center;
            T.localPosition = new Vector3(c.x * (1f - s), c.y * (1f - s), 0f);
        }

        private Color SubColor = Color.white;

        public void SetSubLabel(string text, Color color)
        {
            if (SubLabel == null) return;
            SubColor = color;
            bool changed = text != SubLabel.Text;
            SubLabel.SetText(text);
            SubLabel.SetColor(color.WithAlpha(_interactable ? 1f : 0.35f));
            if (changed && Label != null && TowerIcon == null) PlaceRow();
        }

        // IInteractive
        public bool IsInteractable => _interactable && IsShown;
        public bool Hit(Vector2 p) => Rect.Contains(p);
        public void PointerDown(Vector2 p) { _pressed = true; _downPosition = p; ApplyVisual(); }
        public void PointerDrag(Vector2 p)
        {
            if (!_dragging && OnDragStart != null && (p - _downPosition).magnitude > UILayout.S(DragThreshold))
            {
                _dragging = true;
                OnDragStart();
            }
            if (_dragging) OnDragMove?.Invoke(p);
            bool inside = Hit(p);
            if (inside != _pressed) { _pressed = inside; ApplyVisual(); }
        }
        public void PointerUp(Vector2 p, bool inside)
        {
            _pressed = false;
            ApplyVisual();
            if (_dragging)
            {
                if (!inside) OnDragMove?.Invoke(p);
                EndDrag(!inside);
            }
            // A drag that ends on the button itself was only an unsteady tap.
            if (inside) OnClick?.Invoke();
        }
        public void PointerCancel() { _pressed = false; ApplyVisual(); EndDrag(false); }

        private void EndDrag(bool dropped)
        {
            if (!_dragging) return;
            _dragging = false;
            OnDragEnd?.Invoke(dropped);
        }
    }

    public sealed class UISlider : UIElement, IInteractive
    {
        private readonly UIPanel _track;
        private readonly MeshRenderer _fill, _knob;
        private Rect _rect;
        private float _value;
        private readonly Color _accent;
        public Action<float> OnChanged;
        public bool Enabled = true;

        public float Value => _value;

        public UISlider(Transform parent, Color accent) : base("Slider", parent)
        {
            _accent = accent;
            _track = new UIPanel(T, new Color(1f, 1f, 1f, 0.08f), accent.WithAlpha(0.4f), 4f, 1.5f, 10);
            _fill = MeshObject.Create("Fill", T, QuadMeshes.Get(accent.WithAlpha(0.6f)), MaterialLibrary.Additive, SortOrder.UiBase + 12, Layers.UI);
            _knob = MeshObject.Create("Knob", T, null, MaterialLibrary.Additive, SortOrder.UiBase + 13, Layers.UI);
        }

        public void SetRect(Rect r)
        {
            _rect = r;
            float h = r.height * 0.28f;
            _track.SetRect(new Rect(r.xMin, r.center.y - h * 0.5f, r.width, h));
            MeshObject.SetMesh(_knob, ShapeMeshCache.Get(ShapeId.IconCredits, _accent, r.height * 0.32f, Mathf.Max(1.5f, r.height * 0.04f), r.height * 0.08f));
            Apply();
        }

        public void SetValue(float v, bool notify = false)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Approximately(v, _value) && !notify) { Apply(); return; }
            _value = v;
            Apply();
            if (notify) OnChanged?.Invoke(_value);
        }

        private void Apply()
        {
            float x = _rect.xMin + _rect.width * _value;
            _fill.transform.localPosition = new Vector3(_rect.xMin, _rect.center.y, 0f);
            _fill.transform.localScale = new Vector3(Mathf.Max(0.001f, _rect.width * _value), _rect.height * 0.28f, 1f);
            _knob.transform.localPosition = new Vector3(x, _rect.center.y, 0f);
            float a = Enabled ? 1f : 0.4f;
            _track.SetTint(new Color(1f, 1f, 1f, a));
        }

        public bool IsInteractable => Enabled && IsShown;
        public bool Hit(Vector2 p) => new Rect(_rect.xMin - _rect.height * 0.5f, _rect.yMin, _rect.width + _rect.height, _rect.height).Contains(p);
        public void PointerDown(Vector2 p) => PointerDrag(p);
        public void PointerDrag(Vector2 p) => SetValue((p.x - _rect.xMin) / Mathf.Max(1f, _rect.width), true);
        public void PointerUp(Vector2 p, bool inside) { }
        public void PointerCancel() { }
    }
}
