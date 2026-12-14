using UnityEngine;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Game
{
    public enum IconKind { Heart, HeartEmpty, Shield, ShieldEmpty, Coin, Crystal, Star, StarEmpty, Orange, Lock, Tick, Bolt, Paw, Clock }

    /// <summary>
    /// A small vector icon drawn with UI Toolkit's Painter2D, so the HUD and menus need no icon textures and stay
    /// crisp at every resolution. Shape carries the meaning as well as colour (hearts, shields, coins, stars).
    /// </summary>
    public sealed class UiIcon : VisualElement
    {
        private IconKind _kind;
        private Color _colour;

        public IconKind Kind { get => _kind; set { if (_kind != value) { _kind = value; MarkDirtyRepaint(); } } }
        public Color Colour { get => _colour; set { _colour = value; MarkDirtyRepaint(); } }

        public UiIcon(IconKind kind, float size = 44f, Color? colour = null)
        {
            _kind = kind;
            _colour = colour ?? DefaultColour(kind);
            style.width = size; style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public static Color DefaultColour(IconKind k)
        {
            switch (k)
            {
                case IconKind.Heart: case IconKind.HeartEmpty: return new Color(1f, 0.36f, 0.45f);
                case IconKind.Shield: case IconKind.ShieldEmpty: return new Color(0.38f, 0.84f, 1f);
                case IconKind.Coin: case IconKind.Orange: return new Color(1f, 0.62f, 0.15f);
                case IconKind.Crystal: return new Color(0.45f, 0.9f, 1f);
                case IconKind.Star: case IconKind.StarEmpty: return new Color(1f, 0.82f, 0.33f);
                case IconKind.Tick: return new Color(0.36f, 0.84f, 0.48f);
                case IconKind.Bolt: return new Color(0.4f, 0.85f, 1f);
                case IconKind.Paw: return new Color(1f, 0.6f, 0.8f);
                default: return new Color(0.8f, 0.84f, 0.95f);
            }
        }

        private void Draw(MeshGenerationContext ctx)
        {
            Rect r = contentRect;
            float w = r.width, h = r.height;
            if (w < 2f || h < 2f) return;
            Painter2D p = ctx.painter2D;
            Vector2 c = new Vector2(w * 0.5f, h * 0.5f);
            float s = Mathf.Min(w, h) * 0.5f;
            Color dark = new Color(0.04f, 0.05f, 0.14f, 0.95f);
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            p.lineWidth = Mathf.Max(2f, s * 0.14f);
            p.strokeColor = dark;
            p.fillColor = _colour;

            switch (_kind)
            {
                case IconKind.Heart:
                case IconKind.HeartEmpty:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, s * 0.82f));
                    p.BezierCurveTo(c + new Vector2(-s * 1.25f, s * 0.05f), c + new Vector2(-s * 0.75f, -s * 1.05f), c + new Vector2(0f, -s * 0.35f));
                    p.BezierCurveTo(c + new Vector2(s * 0.75f, -s * 1.05f), c + new Vector2(s * 1.25f, s * 0.05f), c + new Vector2(0f, s * 0.82f));
                    p.ClosePath();
                    FillOrOutline(p, _kind == IconKind.Heart);
                    break;

                case IconKind.Shield:
                case IconKind.ShieldEmpty:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, -s * 0.9f));
                    p.LineTo(c + new Vector2(s * 0.8f, -s * 0.55f));
                    p.BezierCurveTo(c + new Vector2(s * 0.8f, s * 0.3f), c + new Vector2(s * 0.4f, s * 0.75f), c + new Vector2(0f, s * 0.92f));
                    p.BezierCurveTo(c + new Vector2(-s * 0.4f, s * 0.75f), c + new Vector2(-s * 0.8f, s * 0.3f), c + new Vector2(-s * 0.8f, -s * 0.55f));
                    p.ClosePath();
                    FillOrOutline(p, _kind == IconKind.Shield);
                    break;

                case IconKind.Coin:
                    Disc(p, c, s * 0.86f, _colour, dark);
                    p.fillColor = new Color(1f, 0.9f, 0.6f);
                    p.BeginPath(); p.Arc(c, s * 0.42f, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
                    break;

                case IconKind.Orange:
                    Disc(p, c + new Vector2(0f, s * 0.08f), s * 0.8f, _colour, dark);
                    p.fillColor = new Color(0.4f, 0.85f, 0.35f);
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, -s * 0.72f));
                    p.BezierCurveTo(c + new Vector2(s * 0.2f, -s * 1.1f), c + new Vector2(s * 0.6f, -s * 1.05f), c + new Vector2(s * 0.62f, -s * 0.8f));
                    p.BezierCurveTo(c + new Vector2(s * 0.4f, -s * 0.6f), c + new Vector2(s * 0.15f, -s * 0.6f), c + new Vector2(0f, -s * 0.72f));
                    p.ClosePath(); p.Fill();
                    break;

                case IconKind.Crystal:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(0f, -s * 0.95f));
                    p.LineTo(c + new Vector2(s * 0.62f, -s * 0.2f));
                    p.LineTo(c + new Vector2(0f, s * 0.95f));
                    p.LineTo(c + new Vector2(-s * 0.62f, -s * 0.2f));
                    p.ClosePath();
                    FillOrOutline(p, true);
                    break;

                case IconKind.Star:
                case IconKind.StarEmpty:
                    p.BeginPath();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                        float rad = (i & 1) == 0 ? s * 0.95f : s * 0.42f;
                        Vector2 v = c + new Vector2(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad);
                        if (i == 0) p.MoveTo(v); else p.LineTo(v);
                    }
                    p.ClosePath();
                    FillOrOutline(p, _kind == IconKind.Star);
                    break;

                case IconKind.Lock:
                    p.BeginPath();
                    p.Arc(c + new Vector2(0f, -s * 0.25f), s * 0.38f, Angle.Degrees(180f), Angle.Degrees(360f));
                    p.lineWidth = s * 0.18f; p.strokeColor = _colour; p.Stroke();
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-s * 0.6f, -s * 0.2f)); p.LineTo(c + new Vector2(s * 0.6f, -s * 0.2f));
                    p.LineTo(c + new Vector2(s * 0.6f, s * 0.8f)); p.LineTo(c + new Vector2(-s * 0.6f, s * 0.8f));
                    p.ClosePath(); p.Fill();
                    break;

                case IconKind.Tick:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-s * 0.7f, 0f)); p.LineTo(c + new Vector2(-s * 0.2f, s * 0.55f)); p.LineTo(c + new Vector2(s * 0.75f, -s * 0.55f));
                    p.lineWidth = s * 0.3f; p.strokeColor = _colour; p.Stroke();
                    break;

                case IconKind.Bolt:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(s * 0.25f, -s * 0.95f)); p.LineTo(c + new Vector2(-s * 0.55f, s * 0.12f)); p.LineTo(c + new Vector2(-s * 0.05f, s * 0.12f));
                    p.LineTo(c + new Vector2(-s * 0.3f, s * 0.95f)); p.LineTo(c + new Vector2(s * 0.55f, -s * 0.18f)); p.LineTo(c + new Vector2(s * 0.05f, -s * 0.18f));
                    p.ClosePath();
                    FillOrOutline(p, true);
                    break;

                case IconKind.Paw:
                    Disc(p, c + new Vector2(0f, s * 0.3f), s * 0.46f, _colour, dark);
                    Disc(p, c + new Vector2(-s * 0.55f, -s * 0.2f), s * 0.22f, _colour, dark);
                    Disc(p, c + new Vector2(-s * 0.19f, -s * 0.55f), s * 0.22f, _colour, dark);
                    Disc(p, c + new Vector2(s * 0.19f, -s * 0.55f), s * 0.22f, _colour, dark);
                    Disc(p, c + new Vector2(s * 0.55f, -s * 0.2f), s * 0.22f, _colour, dark);
                    break;

                default:    // clock
                    Disc(p, c, s * 0.86f, new Color(0.1f, 0.12f, 0.3f), _colour);
                    p.BeginPath(); p.MoveTo(c); p.LineTo(c + new Vector2(0f, -s * 0.55f)); p.MoveTo(c); p.LineTo(c + new Vector2(s * 0.38f, s * 0.1f));
                    p.lineWidth = s * 0.14f; p.strokeColor = _colour; p.Stroke();
                    break;
            }
        }

        private void FillOrOutline(Painter2D p, bool filled)
        {
            if (filled) { p.Fill(); p.Stroke(); }
            else
            {
                p.fillColor = new Color(0.04f, 0.05f, 0.14f, 0.6f); p.Fill();
                p.strokeColor = new Color(_colour.r, _colour.g, _colour.b, 0.75f); p.Stroke();
            }
        }

        private static void Disc(Painter2D p, Vector2 c, float r, Color fill, Color stroke)
        {
            p.BeginPath();
            p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f));
            p.ClosePath();
            p.fillColor = fill; p.Fill();
            p.strokeColor = stroke; p.Stroke();
        }
    }
}
