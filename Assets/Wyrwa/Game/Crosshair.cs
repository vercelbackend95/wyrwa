using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Wyrwa
{
    /// <summary>
    /// Takes the place of the mouse pointer while somebody aims with the mouse. Every light part lies on a dark, wider one, so it stands out against
    /// the bright sky and in the darkest cave. It opens with a shot, shows a cross when the shot hurt somebody and turns red over an opponent.
    /// Menus, the pause and buttons keep the normal pointer. It lies over the match display, not in it, so the arrows of AllyArrows do not avoid it.
    /// </summary>
    public sealed class Crosshair : VisualElement
    {
        /// <summary>For tests, which have no mouse: its place on the picture, 0 to 1 from the lower left corner.</summary>
        public static Vector2? Probe;
        public bool Shown { get; private set; }
        const float Half = 24, HitTime = .22f; static readonly Color Light = new Color32(255, 248, 230, 255), Dark = new Color(.05f, .04f, .06f, .92f);
        float kick, hit, cd; bool foe, kill;

        public Crosshair() { pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; style.position = Position.Absolute; style.left = style.top = -Half; style.width = style.height = Half * 2; style.display = DisplayStyle.None; generateVisualContent += c => Paint(c.painter2D, new Vector2(Half, Half), kick, hit / HitTime, kill, foe ? AllyArrows.Foe : Light); }

        /// <summary>The normal pointer is back. For every screen without a crosshair.</summary>
        public static void Free() { Cursor.visible = true; Cursor.lockState = CursorLockMode.None; }

        /// <summary>The shot of the player at this screen hurt somebody, or finished him.</summary>
        public void Hit(bool last) { if (!last && kill && hit > 0) return; hit = HitTime; kill = last; }

        /// <param name="on">He aims with the mouse right now, and it is not over a button.</param>
        public void Tick(Session s, Camera cam, bool on, float dt)
        {
            on |= Probe != null; if (on != Shown) { Shown = on; style.display = on ? DisplayStyle.Flex : DisplayStyle.None; if (on) { Cursor.visible = false; kick = hit = 0; MarkDirtyRepaint(); } else Free(); }
            var p = s.players[s.me]; float was = cd; cd = p.fireCd; if (!on) return;
            Cursor.lockState = UnityEngine.Screen.fullScreen ? CursorLockMode.Confined : CursorLockMode.None;      // with two monitors a shot must not land on the other one
            var at = Probe ?? UnityEngine.InputSystem.Mouse.current.position.ReadValue() / new Vector2(Mathf.Max(1, UnityEngine.Screen.width), Mathf.Max(1, UnityEngine.Screen.height)); var r = parent.layout; style.translate = new Translate(at.x * r.width, (1 - at.y) * r.height); style.opacity = p.alive ? 1 : .5f;
            float k = kick, h = hit; bool f = foe; kick = cd > was + .01f ? 1 : kick * Mathf.Exp(-dt * 11); if (kick < .02f) kick = 0; hit = Mathf.Max(0, hit - dt); foe = Over(s, cam, at); if (k != kick || h != hit || f != foe || hit > 0) MarkDirtyRepaint();
        }
        static bool Over(Session s, Camera cam, Vector2 at)
        {
            var ray = cam.ViewportPointToRay(at); var w = ray.GetPoint(-ray.origin.z / ray.direction.z);
            foreach (var q in s.players) if (q.used && q.alive && s.Side(q.team) != 0 && Mathf.Abs(w.x - q.pos.x) < .75f && w.y > q.pos.y - .3f && w.y < q.pos.y + 2.1f) return true;
            return false;
        }

        /// <summary>A ring broken in four, a blade in every gap pointing at the middle, and a dot in it.</summary>
        /// <param name="open">0 at rest, 1 just after a shot.</param>
        /// <param name="mark">1 when a shot has just hit, down to 0.</param>
        /// <param name="kill">That shot finished him: a longer mark.</param>
        public static void Paint(Painter2D g, Vector2 o, float open, float mark, bool kill, Color ink)
        {
            g.lineJoin = LineJoin.Round; float away = open * 4, ring = 9 + away * .5f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool under = pass == 0; var c = under ? Dark : ink; g.strokeColor = g.fillColor = c; g.lineCap = LineCap.Butt;
                for (int i = 0; i < 4; i++)
                {
                    float a = 45 + 90 * i, wide = under ? 29 : 24; g.lineWidth = under ? 4.4f : 1.7f; g.BeginPath(); g.Arc(o, ring, Angle.Degrees(a - wide), Angle.Degrees(a + wide)); g.Stroke();
                    var d = i == 0 ? Vector2.right : i == 1 ? Vector2.up : i == 2 ? Vector2.left : Vector2.down; var n = new Vector2(-d.y, d.x); Vector2 P(float x, float y) => o + d * (x + away) + n * y;
                    g.BeginPath(); g.MoveTo(P(4.4f, 0)); g.LineTo(P(8.4f, 1.55f)); g.LineTo(P(15.4f, 1.05f)); g.LineTo(P(14, -1.25f)); g.LineTo(P(8.4f, -1.55f)); g.ClosePath(); if (under) { g.lineWidth = 3; g.Stroke(); } g.Fill();
                }
                g.fillColor = under ? Dark : Light; g.BeginPath(); g.Arc(o, under ? 2.7f : 1.4f, 0, 360); g.Fill();
                if (mark <= 0) continue; float far = (kill ? 20 : 16.5f) + away * .5f; c = under ? Dark : Light; c.a *= Mathf.Clamp01(mark * 2); g.strokeColor = c; g.lineCap = LineCap.Round; g.lineWidth = under ? 4.6f : 2.1f;
                for (int i = 0; i < 4; i++) { var d = new Vector2(i % 2 == 0 ? .7071f : -.7071f, i < 2 ? .7071f : -.7071f); g.BeginPath(); g.MoveTo(o + d * (12.2f + away * .5f)); g.LineTo(o + d * far); g.Stroke(); }
            }
        }
    }
}
