using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>
    /// Blue pointers to team mates and, beside them, red pointers to opponents those team mates see. Colours are relative:
    /// on everyone's own screen friends are blue and opponents red. Add it to the match display right after the layer with
    /// the name tags: it updates itself, disappears with the display, and keeps clear of everything added after it.
    /// </summary>
    public sealed partial class AllyArrows : VisualElement
    {
        public static readonly Color Friend = new Color32(0x6C, 0xC4, 0xF2, 255), Foe = new Color32(0xFF, 0x4A, 0x45, 255);
        const float Margin = 48, Radius = 32, Beside = 60, Gap = 12;          // in panel units, the screen is 900 high

        sealed class Pointer : VisualElement
        {
            public bool shown, onHead; public Vector2 at, slip, side; public float fade; readonly bool foe;
            public Pointer(bool foe)
            {
                this.foe = foe; pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; style.position = Position.Absolute; style.left = style.top = -Radius; style.width = style.height = Radius * 2; style.display = DisplayStyle.None; generateVisualContent += Draw;
            }
            /// <summary>Follows the given spot exactly, but slides there after a jump.</summary>
            public void Show(Vector2 p, Vector2 to, float dt)
            {
                if (!shown) { shown = true; slip = default; fade = 0; style.display = DisplayStyle.Flex; } else if ((p - at).sqrMagnitude > 1600) slip += at - p;
                at = p; slip *= Mathf.Exp(-dt * 16); if (slip.sqrMagnitude < .1f) slip = default; fade = Mathf.Min(1, fade + dt * 10); var d = to - p - slip;
                style.translate = new Translate(p.x + slip.x, p.y + slip.y); style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)); style.opacity = fade; style.scale = new Scale(Vector3.one * Mathf.Lerp(.7f, 1, fade));
            }
            public void Hide() { if (!shown) return; shown = false; style.display = DisplayStyle.None; }
            void Draw(MeshGenerationContext c)
            {   // drawn pointing right. A friend is a round pin, an opponent a barbed arrowhead, so shape tells them apart too
                var g = c.painter2D; g.lineJoin = LineJoin.Round;
                void Shape()
                {
                    g.BeginPath(); var o = new Vector2(Radius, Radius);
                    if (foe) { g.MoveTo(o + new Vector2(24, 0)); g.LineTo(o + new Vector2(-18, 20)); g.LineTo(o + new Vector2(-8, 0)); g.LineTo(o + new Vector2(-18, -20)); g.ClosePath(); }
                    else { g.MoveTo(o + new Vector2(25, 0)); g.Arc(o + new Vector2(-6, 0), 17, Angle.Degrees(57), Angle.Degrees(303)); g.ClosePath(); }
                }
                Shape(); g.lineWidth = 9; g.strokeColor = new Color(.06f, .05f, .06f, .85f); g.Stroke(); Shape(); g.lineWidth = 4; g.strokeColor = new Color(.96f, .93f, .86f); g.Stroke(); Shape(); g.fillColor = foe ? Foe : Friend; g.Fill();
                if (!foe) { g.BeginPath(); g.Arc(new Vector2(Radius - 6, Radius), 6.5f, 0, 360); g.fillColor = new Color(.07f, .16f, .24f); g.Fill(); }
            }
        }

        readonly Camera cam; readonly Session s; readonly AllySight sight = new AllySight(); readonly Pointer[] friends = new Pointer[Tune.MaxPlayers], foes = new Pointer[Tune.MaxPlayers];
        readonly List<Rect> blocks = new List<Rect>(); readonly List<Vector2> taken = new List<Vector2>(); Rect area; float scan;

        /// <param name="flags">Point at the flags too, see AllyArrows.Flags.cs.</param>
        /// <param name="people">False: only at the flags. Two people at one screen have pointers of their own.</param>
        public AllyArrows(VisualElement hud, Camera cam, Session s, bool flags = false, bool people = true)
        {
            this.cam = cam; this.s = s; this.flags = flags; this.people = people; pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = style.right = style.top = style.bottom = 0;
            for (int i = 0; i < foes.Length; i++) Add(foes[i] = new Pointer(true)); for (int i = 0; i < friends.Length; i++) Add(friends[i] = new Pointer(false)); MakePins();
            hud.Add(this); schedule.Execute(() => Tick(Time.deltaTime)).Every(0);
        }
        /// <summary>For tests: how many blue and red pointers are on screen.</summary>
        public (int friends, int foes) Count { get { int a = 0, b = 0; foreach (var p in friends) if (p.shown) a++; foreach (var p in foes) if (p.shown) b++; return (a, b); } }

        Vector2 At(V2 w, float up = 0) { w = Through(w); var v = cam.WorldToViewportPoint(new Vector3(w.x, w.y + up, 0)); return new Vector2(v.x * layout.width, (1 - v.y) * layout.height); }

        void Tick(float dt)
        {
            if (!(layout.width > 1) || cam == null) return; bool live = s.phase == Phase.DropIn || s.phase == Phase.Playing;
            if (!live || s.me < 0) { sight.marks.Clear(); HidePins(); foreach (var p in friends) p.Hide(); foreach (var p in foes) p.Hide(); return; }
            if ((scan -= dt) <= 0) { scan = .2f; Scan(); } taken.Clear(); Pins_(dt); if (!people) return; sight.Update(s.terrain, s.real, s.me, dt, s.players); byte team = s.players[s.me].team;
            for (int i = 0; i < friends.Length; i++)
            {
                var p = s.players[i]; var f = friends[i]; if (i == s.me || !p.used || !p.alive || p.team != team) { f.Hide(); continue; }
                var body = At(p.pos, 1); var head = At(p.pos, 3) + new Vector2(0, -Radius + 4); float edge = f.onHead ? -14 : 14; if (flags && p.flag) head.y -= Beside + 4;      // the flag has the place right over his head
                f.onHead = body.x > area.xMin + edge && body.x < area.xMax - edge && body.y > area.yMin + edge && body.y < area.yMax - edge && Free(head, 0);
                var at = f.onHead ? head : Edge(body); taken.Add(at); f.Show(at, f.onHead ? at + new Vector2(0, 50) : body, dt);
            }
            for (int k = 0; k < foes.Length; k++)
            {
                int i = sight.marks.FindIndex(m => m.enemy == k); if (i < 0 || !friends[sight.marks[i].ally].shown) { foes[k].Hide(); continue; }
                var f = friends[sight.marks[i].ally]; var e = foes[k]; var to = At(sight.marks[i].pos); if (!e.shown) e.side = default; var at = Next(f.at, to, f.onHead, ref e.side); taken.Add(at); e.Show(at, to, dt);
            }
        }

        /// <summary>The place at the rim, in line with the target. Goes inwards past buttons, so the direction stays true.</summary>
        Vector2 Edge(Vector2 to)
        {
            var c = area.center; var d = to - c; float full = d.magnitude; if (full < 1) return c; d /= full;
            float r = Mathf.Min(Mathf.Abs(d.x) > .001f ? area.width * .5f / Mathf.Abs(d.x) : 1e6f, Mathf.Abs(d.y) > .001f ? area.height * .5f / Mathf.Abs(d.y) : 1e6f); r = Mathf.Min(r, full);
            for (float q = r; q > r * .3f; q -= 8) if (Free(c + d * q, 0) && Alone(c + d * q)) return c + d * q;
            return c + d * r;
        }
        static readonly Vector2[] sides = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        /// <summary>A free place beside the team mate's pointer, on the side the opponent is on when there is room.</summary>
        Vector2 Next(Vector2 from, Vector2 to, bool onHead, ref Vector2 side)
        {
            var d = (to - from).normalized; float best = -99; var r = from + Vector2.right * Beside; var old = side;
            for (int n = 1; n <= 3; n++) foreach (var q in sides)
            {
                if (onHead && q.x == 0) continue; var p = from + q * (Beside * n); if (!Free(p, 0) || !Alone(p)) continue;
                float v = Vector2.Dot(q, d) - n * 2 + (q * n == old ? .5f : 0); if (v > best) { best = v; r = p; side = q * n; }
            }
            return r;
        }
        bool Alone(Vector2 p) { foreach (var t in taken) if ((t - p).sqrMagnitude < (Beside - 4) * (Beside - 4)) return false; return true; }
        bool Free(Vector2 p, float more)
        {
            if (p.x < area.xMin - 1 || p.x > area.xMax + 1 || p.y < area.yMin - 1 || p.y > area.yMax + 1) return false;
            float r = Radius + Gap + more; foreach (var b in blocks) if (p.x > b.xMin - r && p.x < b.xMax + r && p.y > b.yMin - r && p.y < b.yMax + r) return false; return true;
        }

        /// <summary>Finds the safe area and everything in the match display that was added after this element: buttons, sticks, score.</summary>
        void Scan()
        {
            float w = layout.width, h = layout.height; var q = UnityEngine.Screen.safeArea; float sw = Mathf.Max(1, UnityEngine.Screen.width), sh = Mathf.Max(1, UnityEngine.Screen.height);
            area = Rect.MinMaxRect(q.xMin / sw * w + Margin, (1 - q.yMax / sh) * h + Margin, q.xMax / sw * w - Margin, (1 - q.yMin / sh) * h - Margin); if (area.width < 200 || area.height < 200) area = new Rect(Margin, Margin, w - 2 * Margin, h - 2 * Margin);
            blocks.Clear(); if (parent != null) for (int i = parent.IndexOf(this) + 1; i < parent.childCount; i++) Block(parent[i], w, h);
        }
        void Block(VisualElement e, float w, float h)
        {
            if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f || e.resolvedStyle.visibility == Visibility.Hidden) return; var r = this.WorldToLocal(e.worldBound); if (float.IsNaN(r.width)) return;
            if (r.width > w * .5f || r.height > h * .7f) { foreach (var c in e.Children()) Block(c, w, h); } else if (r.width > 4 && r.height > 4) blocks.Add(r);
        }
    }
}
