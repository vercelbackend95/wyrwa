using UnityEngine;
using UnityEngine.UIElements;

namespace Wyrwa
{
    /// <summary>
    /// Capture the flag: a disc with a flag points at the flag to take, at the own flag while it is away, and for whoever carries a flag a disc with a castle points to the place where it is handed in.
    /// At the rim while the place is outside of the picture; over the head of a carrier and over a flag on the ground otherwise. These come first: people and their pointers make room.
    /// </summary>
    public sealed partial class AllyArrows
    {
        sealed class FlagPin : VisualElement
        {
            const float Size = 34; readonly Color ink; readonly Label secs; readonly VisualElement beak; public bool shown; Vector2 at, slip; float fade;
            public FlagPin(string icon, Color ink)
            {
                this.ink = ink; pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; style.position = Position.Absolute; style.left = style.top = -Size; style.width = style.height = Size * 2; style.display = DisplayStyle.None; generateVisualContent += Disc;
                beak = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform }; beak.style.position = Position.Absolute; beak.style.left = beak.style.top = beak.style.right = beak.style.bottom = 0; beak.generateVisualContent += Beak; Add(beak);
                var sign = new VisualElement { pickingMode = PickingMode.Ignore }; sign.style.position = Position.Absolute; sign.style.left = sign.style.top = Size - 17; sign.style.width = sign.style.height = 34; sign.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("UI/ikony/" + icon)); sign.style.unityBackgroundImageTintColor = ink; Add(sign);
                secs = new Label { pickingMode = PickingMode.Ignore }; secs.style.position = Position.Absolute; secs.style.left = secs.style.right = -10; secs.style.top = Size * 2 - 8; secs.style.fontSize = 26; secs.style.unityTextAlign = TextAnchor.UpperCenter; secs.style.unityTextOutlineWidth = 1; secs.style.unityTextOutlineColor = new Color(.06f, .05f, .06f); Add(secs);
            }
            /// <summary>beat: draws attention by growing and shrinking a little.</summary>
            public void Show(Vector2 p, Vector2 to, float left, bool beat, float dt)
            {
                if (!shown) { shown = true; slip = default; fade = 0; style.display = DisplayStyle.Flex; } else if ((p - at).sqrMagnitude > 1600) slip += at - p;
                at = p; slip *= Mathf.Exp(-dt * 16); if (slip.sqrMagnitude < .1f) slip = default; fade = Mathf.Min(1, fade + dt * 8); var d = to - p - slip; float k = Mathf.Lerp(.6f, 1, fade) * (beat ? 1 + .09f * Mathf.Sin(Time.time * 7) : 1);
                style.translate = new Translate(p.x + slip.x, p.y + slip.y); style.opacity = fade; style.scale = new Scale(new Vector3(k, k, 1)); beak.style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
                string t = left > 0 ? Mathf.CeilToInt(left).ToString() : ""; if (secs.text != t) secs.text = t;
            }
            public void Hide() { if (!shown) return; shown = false; style.display = DisplayStyle.None; }
            static readonly Color Edge = new Color(.06f, .05f, .06f, .92f);
            void Disc(MeshGenerationContext c) { var g = c.painter2D; var o = new Vector2(Size, Size); void Ring(float r, Color q) { g.BeginPath(); g.Arc(o, r, 0, 360); g.fillColor = q; g.Fill(); } Ring(27, Edge); Ring(24, ink); Ring(20.5f, new Color(.09f, .11f, .12f)); }
            void Beak(MeshGenerationContext c)
            {   // drawn pointing right, outside of the disc
                var g = c.painter2D; g.lineJoin = LineJoin.Round; void Tip(float x, float h) { g.BeginPath(); g.MoveTo(new Vector2(Size + x, Size)); g.LineTo(new Vector2(Size + 24, Size + h)); g.LineTo(new Vector2(Size + 24, Size - h)); g.ClosePath(); }
                Tip(39, 12); g.lineWidth = 6; g.strokeColor = Edge; g.Stroke(); Tip(39, 12); g.fillColor = ink; g.Fill();
            }
        }

        FlagPin ours, theirs, homeward; readonly bool flags, people;
        /// <summary>For tests: whether the pins for the own flag, the other flag and the way home are on screen.</summary>
        public (bool ours, bool theirs, bool home) Pins => (ours != null && ours.shown, theirs != null && theirs.shown, homeward != null && homeward.shown);
        void MakePins() { if (!flags) return; Add(theirs = new FlagPin("flaga", Foe)); Add(ours = new FlagPin("flaga", Friend)); Add(homeward = new FlagPin("zamek", Friend)); }
        void HidePins() { ours?.Hide(); theirs?.Hide(); homeward?.Hide(); }

        void Pins_(float dt)
        {
            if (!flags) return; if (!s.hasFlags || s.phase != Phase.Playing) { HidePins(); return; }
            int own = s.Own; ref var mine = ref s.flags[own]; ref var other = ref s.flags[1 - own]; bool carry = other.state == FlagState.Carried && s.Local(other.by);
            if (carry) Pin(homeward, s.map.flagDrop[own], 2.7f, true, false, 0, dt); else homeward.Hide();
            if (mine.state != FlagState.Home) Point(ours, mine, dt); else ours.Hide();
            if (!carry) Point(theirs, other, dt); else theirs.Hide();
        }
        void Point(FlagPin pin, in Flag f, float dt) => Pin(pin, f.pos, f.state == FlagState.Carried ? 3 : 2.6f, f.state != FlagState.Home, f.state == FlagState.Carried, f.state == FlagState.Dropped ? f.left : 0, dt);
        /// <summary>over: shown above the place when it is in the picture; a flag on its stand needs no sign there. tag: somebody's name is written there, so it goes higher.</summary>
        void Pin(FlagPin pin, V2 to, float up, bool over, bool tag, float left, float dt)
        {
            var body = At(to, 1); float edge = pin.shown ? -14 : 14; bool inside = body.x > area.xMin + edge && body.x < area.xMax - edge && body.y > area.yMin + edge && body.y < area.yMax - edge;
            if (inside && !over) { pin.Hide(); return; } var head = At(to, up) + new Vector2(0, tag ? -44 : -52); bool top = inside && Free(head, 0); var at = top ? head : inside ? body : Edge(body); if (inside && !top) { pin.Hide(); return; }
            taken.Add(at); pin.Show(at, top ? at + new Vector2(0, 50) : body, left, left > 0 || pin == homeward, dt);
        }
    }
}
