using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>
    /// The score at the upper edge: a keystone with the clock between two enamelled wings, ours on the left. A groove in each wing fills up on the way to victory,
    /// and under it hang the heads of the team: who is dead goes dark and counts down to his return.
    /// </summary>
    public sealed partial class Ui
    {
        sealed class Head { public int who; public VisualElement box, flag; public Face face; public Label wait; public bool down, carries; }
        readonly List<Head> heads = new List<Head>(); readonly Groove[] grooves = new Groove[2]; int goalScore;

        VisualElement ScoreBoard(VisualElement parent, Session s)
        {
            var top = El(El(parent, "fill"), "top" + (s.second >= 0 ? " two" : "")); heads.Clear(); bool flags = Arenas.Get(s.map.arena).flags; goalScore = flags ? new CaptureTheFlag().target : TeamDeathmatch.Goal;
            sa = Txt(top, "0", "points l hit"); sb = Txt(top, "0", "points r hit"); if (flags) { sa.AddToClassList("beside"); sb.AddToClassList("beside"); }
            for (int side = 0; side < 2; side++) { grooves[side] = Add(top, new Groove(side, flags ? goalScore : 0), "groove " + (side == 0 ? "l" : "r")); var row = El(top, "heads " + (side == 0 ? "l" : "r")); for (int i = 0; i < s.players.Length; i++) if (s.players[i].used && !Boss(s, i) && s.Side(s.players[i].team) == side) AddHead(row, s, i); }
            clock = Txt(top, "5:00", "clock"); Txt(top, "do " + goalScore, "until"); return top;
        }
        void AddHead(VisualElement row, Session s, int i)
        {
            var h = new Head { who = i, box = El(row, "mug") }; h.face = Add(h.box, new Face(true, s.players[i].hero) { whole = true }, "face"); h.wait = Txt(h.box, "", "back"); h.flag = Sign(h.box, "flaga", Side[1 - s.Side(s.players[i].team)], "pic flag"); h.flag.style.display = DisplayStyle.None;
            if (s.second >= 0 && s.Local(i)) h.box.Add(new VisualElement { pickingMode = PickingMode.Ignore, style = { position = Position.Absolute, left = 6, right = 6, bottom = 3, height = 2, backgroundColor = Couch.Ink[i == s.me ? 0 : 1] } });
            heads.Add(h);
        }
        void ScoreTick()
        {
            var g = game; bool live = g.phase == Phase.Playing;
            for (int side = 0; side < 2; side++) grooves[side].Show(Mathf.Clamp01(g.score[side == 0 ? g.Own : 1 - g.Own] / (float)goalScore));
            foreach (var h in heads)
            {
                ref var p = ref g.players[h.who]; h.face.Show(p.hero); bool down = live && !p.alive; if (down != h.down) { h.down = down; h.box.EnableInClassList("down", down); if (!down) Blink(h.box, "pop"); }
                Set(h.wait, down ? Mathf.CeilToInt(Mathf.Clamp(p.respawn, .01f, 99)).ToString() : ""); bool flag = p.flag && p.alive; if (flag != h.carries) { h.carries = flag; h.flag.style.display = flag ? DisplayStyle.Flex : DisplayStyle.None; }
            }
        }

        /// <summary>Light in the groove of a wing, growing from the clock outwards. With parts it is cut into as many pieces as there are points to win.</summary>
        sealed class Groove : Drawn
        {
            readonly int side, parts; float v = -1; public Groove(int side, int parts) { this.side = side; this.parts = parts; }
            public void Show(float to) { if (Mathf.Abs(to - v) < .001f) return; v = v < 0 ? to : Mathf.MoveTowards(v, to, Mathf.Max(.004f, Time.unscaledDeltaTime * .6f)); MarkDirtyRepaint(); }
            protected override void Draw(MeshGenerationContext c, float w, float h)
            {
                var p = c.painter2D; float X(float t) => side == 0 ? w - t : t; Color ink = Side[side], dim = Color.Lerp(ink, Color.black, .35f);
                void Piece(float a, float b) { if (b - a < .4f) return; Poly(p, dim, V(X(a), 0), V(X(b), 0), V(X(b), h), V(X(a), h)); Poly(p, ink, V(X(a), 0), V(X(b), 0), V(X(b), h * .55f), V(X(a), h * .55f)); }
                float to = Mathf.Max(0, v) * w; if (parts <= 0) { Piece(0, to); if (to > 1) Poly(p, Color.Lerp(ink, Color.white, .75f), V(X(to - 1.2f), 0), V(X(to), 0), V(X(to), h), V(X(to - 1.2f), h)); return; }
                for (int i = 0; i < parts; i++) { float a = w * i / parts, b = w * (i + 1) / parts - 2; Piece(a, Mathf.Min(b, to)); }
                for (int i = 1; i < parts; i++) { float a = w * i / parts - 2; Poly(p, new Color32(70, 76, 80, 255), V(X(a), 0), V(X(a + 2), 0), V(X(a + 2), h), V(X(a), h)); }
            }
        }
    }
}
