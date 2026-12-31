using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The way into the vault and the vault itself. In the back wall of the smith's hall stands a round door that rolls aside when he is beaten. Behind it, far above the sky
    /// (Core/Hoard.cs), lies a small ring of gold: posts and chains, heaps, chests. All of it stands behind the play line. Gold and nothing else, as Bart wants it: no stones.
    /// The room is drawn only while the camera is in it.</summary>
    public sealed partial class MatchView
    {
        /// <summary>A door that rolls. open: from 0 to 1.</summary>
        sealed class Roller { public Transform leaf; public Vector3 shut; public float size, way, open; public Lamp light; public float power; }
        readonly List<Roller> rollers = new List<Roller>(); readonly List<Vector3> gilded = new List<Vector3>(); GameObject ring; float gleam, flow; bool ringed;
        /// <summary>The camera is in the vault.</summary>
        public bool Ringed => ringed;
        /// <summary>The door waits this long, so that the words about the beaten smith do not cover it.</summary>
        public float hoardWait;
        /// <summary>Seconds the door takes to roll aside.</summary>
        const float Rolls = 1.5f;

        Material Gilt(string key, float tint, float rim = .20f) { var m = KowalView.Look(key, .022f, .05f); m.SetColor("_Tint", new Color(1.30f * tint, 1.14f * tint, .74f * tint)); m.SetFloat("_Rim", rim); m.SetFloat("_Heat", 1); return m; }
        /// <summary>The round door: what stays in the wall, the blaze behind it, and the leaf on its rack.</summary>
        void RoundDoor(Transform parent, Material wall, float x, float floor, float up, float size, float way, bool open, Color light)
        {
            Transform Put(string m, Material mat, float dx, float dy, float z, Vector3 scale) { var t = Art.Make(m, mat, parent, new Vector3(x + dx, floor + dy, z), 1, false).transform; t.localScale = scale; return t; }
            Put("HdFrame", wall, 0, up, 3.30f, Vector3.one * size); var blaze = KowalView.Look("vault blaze", 0, 0); blaze.SetFloat("_Rim", 0); blaze.SetFloat("_Heat", 1); Put(open ? "HdView" : "HdGlow", blaze, 0, up, 3.345f, new Vector3(size, size, size * .3f)); Put("HdRail", wall, 0, up - size * 1.10f, 3.18f, Vector3.one * size);
            float sill = up - size; if (sill > .2f) Put("HdSteps", wall, 0, -.04f, 2.66f, new Vector3(size * .70f, sill / .30f, size * .70f));
            var r = new Roller { leaf = Put("HdLeaf", wall, 0, up, 3.30f, Vector3.one * size), size = size, way = way, open = open ? 1 : 0, power = 30 }; r.shut = r.leaf.localPosition; r.light = Glow(new Vector3(x, floor + up * .8f, 1.0f), light, 9, open ? r.power : 9, .25f); rollers.Add(r); Roll(r);
        }
        static void Roll(Roller r)
        {   // first a little out of the wall, then along the rack like a coin
            float o = Mathf.Clamp01(r.open * 5), k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.14f, 1, r.open)) * r.way; r.leaf.localPosition = r.shut + new Vector3(k, 0, -.55f * Mathf.SmoothStep(0, 1, o)); r.leaf.localRotation = Quaternion.Euler(0, 0, -k / (r.size * .985f) * Mathf.Rad2Deg) * Art.Flip;
        }

        void RingBuild()
        {
            var g = new GameObject("Ring"); ring = g; var room = g.transform; room.SetParent(props, false); float mid = HoardTune.Mid, y = HoardTune.Floor, x0 = HoardTune.X0, x1 = HoardTune.X1, top = HoardTune.Ceiling;
            Material gold = Gilt("ring gold", 1.0f), heap = Gilt("ring heap", 1.0f, .12f), old = Gilt("ring old", .62f, .12f), iron = Vaulted("ring iron", .80f), near = Gilt("ring near", 1.12f, .30f);
            heap.SetColor("_Tint", new Color(1.26f, 1.24f, .86f));
            Transform Put(string m, Material mat, float x, float up, float z, float scale, float turn = 0) { if (m.StartsWith("HdHeap")) mat = heap; var t = Art.Make(m, mat, room, new Vector3(x, y + up, z), scale, false).transform; t.localRotation = Quaternion.Euler(0, turn, 0) * Art.Flip; return t; }
            void Two(string m, Material mat, float dx, float up, float z, float scale, float turn = 0) { Put(m, mat, mid - dx, up, z, scale, turn); Put(m, mat, mid + dx, up, z, scale, m.StartsWith("HdHeap") ? -turn : 180 - turn); }
            RoundDoor(room, iron, mid, y, 2.78f, 2.15f, 4.75f, true, Hex(0xFFC46A));

            // The ring: posts and chains around a floor that is kept free, with a gap in front of the door
            var posts = new[] { 6.75f, 4.75f, 2.75f }; foreach (var d in posts) Two("HdPost", near, d, -.03f, 1.75f, 2.15f);
            for (int k = 0; k < 2; k++) for (int s_ = -1; s_ <= 1; s_ += 2) for (int low = 0; low < 2; low++) { var c = Put("HdChain", near, mid + s_ * (posts[k] + posts[k + 1]) * .5f, low * -.42f, 1.75f, 2.15f); c.localScale = new Vector3(posts[k] - posts[k + 1] - .30f, 2.15f, 2.15f); }

            // Gold up to the ceiling behind the chains
            foreach (float dx in new[] { 7.05f, 3.35f }) { var a = Put("VtPillar", old, mid - dx, -.05f, 3.30f, 2.6f); a.localScale = new Vector3(2.6f, top - y + .1f, 2.6f) * 1f; a.localScale = new Vector3(2.6f, (top - y + .1f) / 2, 2.6f); var b = Put("VtPillar", old, mid + dx, -.05f, 3.30f, 2.6f); b.localScale = a.localScale; }
            Two("HdHeapA", gold, 5.7f, -.05f, 3.0f, 3.1f, 8); Two("HdHeapB", gold, 3.9f, -.05f, 2.85f, 3.0f, -20); Two("HdHeapA", gold, 7.6f, -.05f, 2.7f, 2.4f, 160); Two("HdHeapC", gold, 2.5f, -.04f, 2.5f, 2.4f, 40);
            Put("HdChestOpen", gold, mid - 4.75f, .62f, 2.6f, 2.5f, 14); Put("HdChest", gold, mid - 6.35f, .55f, 2.45f, 2.3f, -18); Put("HdChestOpen", gold, mid + 5.95f, .72f, 2.55f, 2.6f, -12); Put("HdChest", gold, mid + 4.35f, .30f, 2.45f, 2.2f, 20); Put("HdChest", gold, mid + 7.3f, .05f, 2.35f, 2.2f, 30);
            Put("HdChestOpen", gold, mid - 3.35f, -.03f, 2.35f, 2.1f, 22); Put("HdJar", gold, mid + 3.15f, -.03f, 2.45f, 2.7f); Put("HdJar", gold, mid - 7.25f, -.03f, 2.35f, 2.5f); Put("VtStack", gold, mid + 5.3f, -.03f, 2.2f, 1.9f, -8); Put("VtStack", gold, mid - 5.6f, -.03f, 2.2f, 1.9f, 10);
            Put("HdChest", gold, mid - 4.95f, 1.85f, 2.95f, 2.2f, -10); Put("HdHeapB", gold, mid - 4.95f, 3.02f, 2.95f, 1.05f, 30); Put("HdChestOpen", gold, mid - 5.95f, 1.75f, 3.0f, 2.3f, 16); Put("HdJar", gold, mid - 3.95f, 1.35f, 3.0f, 2.3f); Put("HdChest", gold, mid + 5.2f, 1.95f, 3.0f, 2.2f, 8);
            Two("HdHeapA", gold, 4.7f, -.05f, 3.4f, 2.9f, 70); Two("HdHeapB", gold, 2.75f, -.05f, 2.9f, 2.2f, 110); Put("HdCrown", gold, mid - 3.4f, 1.02f, 2.4f, 1.5f, 20); Put("VtStack", gold, mid + 3.5f, 1.0f, 2.9f, 1.7f, 25);
            Two("HdHeapC", near, 1.9f, -.04f, 1.25f, 1.9f, 80); Two("HdHeapC", near, 5.2f, -.04f, 1.15f, 2.1f, 200); Put("HdHeapC", near, mid - 3.7f, -.04f, .95f, 1.6f, 20);
            // On the ledges at both ends
            float shelf = HoardTune.LedgeY - y; Put("HdCrown", near, x0 + 1.25f, shelf - .02f, 1.9f, 3.0f); Put("HdHeapB", gold, x0 + .8f, shelf - .03f, 3.1f, 1.6f, 20); Put("HdChestOpen", near, x1 - 1.3f, shelf - .02f, 1.50f, 2.3f, -10); Put("HdHeapB", gold, x1 - .5f, shelf - .03f, 3.2f, 1.4f, 190);
            foreach (float dx in new[] { 5.0f, 2.05f }) Two("HdLamp", near, dx, top - y + .06f, 2.3f, 1.75f);
            // Two lamps are left in the picture for the fight itself; the shader lists no more than MaxLamps
            foreach (float dx in new[] { 5.0f, -5.0f }) Glow(new Vector3(mid + dx, top - 1.35f, .4f), Hex(0xFFBE62), 11, 26, .3f); Glow(new Vector3(mid - 5.6f, y + 1.3f, -.6f), Hex(0xFFCE80), 8, 10, .2f); Glow(new Vector3(mid + 5.6f, y + 1.3f, -.6f), Hex(0xFFCE80), 8, 10, .2f);
            for (int i = 0; i < 26; i++) { float a = i / 25f * 2 - 1; gilded.Add(new Vector3(mid + a * 7.1f + Mathf.Sin(i * 7.3f) * .2f, y + .3f + Mathf.Abs(Mathf.Sin(i * 3.7f)) * (1.3f + Mathf.Abs(a) * .6f), 2.1f - (i % 3) * .4f)); }
            g.SetActive(false); ground.Loft(false);
        }

        /// <summary>Called by HoardStage every frame.</summary>
        public void RingTick(float dt)
        {
            if (!ring) return; bool open = s.hoard.open; hoardWait -= dt; var hall = rollers.Count > 0 ? rollers[0] : null;
            if (hall != null)
            {
                float was = hall.open; hall.open = Mathf.MoveTowards(was, open && hoardWait <= 0 ? 1 : 0, dt / (open ? Rolls : .55f)); if (hall.open != was) { Roll(hall); var foot = hall.leaf.position + Vector3.down * hall.size; if (Close(foot) > .3f) { fx.Shake(.02f); if (Random.value < dt * 40) fx.Forged(foot + new Vector3(Random.Range(-.2f, .2f), .1f, -.4f)); } if (was > 0 && hall.open == 0) { fx.Shake(.30f * Close(foot)); fx.Dust(foot, 1.6f, new Color(.5f, .44f, .36f), 10); } }
                hall.light.power = Mathf.Lerp(9, 42, hall.open);
            }
            if ((gleam -= dt) <= 0) { gleam = Random.Range(.05f, .16f); if (ringed) fx.Glint(gilded[Random.Range(0, gilded.Count)]); else if (hall != null && hall.open > .5f) { var a = Random.insideUnitCircle * hall.size * .8f; fx.Glint(hall.shut + new Vector3(a.x, a.y, -.5f)); } }
            // The gold comes to those who are looting: more of it the closer they are to having it all
            if (!ringed || !open || s.hoard.held || s.hoard.team < 0 || s.phase != Phase.Playing) return; float k = s.hoard.time / HoardTune.Loot; flow += dt * (10 + 46 * k * k);
            for (; flow >= 1; flow--) { int n = 0, to = -1; for (int i = 0; i < SmithTune.Seat; i++) if (s.players[i].used && s.players[i].alive && s.players[i].InHoard && s.players[i].team == s.hoard.team && Random.Range(0, ++n) == 0) to = i; if (to >= 0) fx.GoldFlies(gilded[Random.Range(0, gilded.Count)], new Vector3(s.players[to].pos.x, s.players[to].pos.y + 1, -.2f)); }
        }

        /// <summary>The picture of the vault: all of it, standing still. False when the one we look at is somewhere else.</summary>
        bool RingCam()
        {
            int who = s.players[s.me].alive ? s.me : spectate >= 0 && s.players[spectate].alive ? spectate : -1; bool inside = who >= 0 ? s.players[who].InHoard : ringed; if (demo || s.phase == Phase.HeroSelect) inside = false;
            if (!inside) return false; focus = U(HoardTune.Eye); zoom = HoardTune.Half(cam.aspect) / Mathf.Tan(Fov * .5f * Mathf.Deg2Rad); Place(); return true;
        }
        /// <summary>After the camera has moved: shows the room or puts it away. True in the frame in which the camera came back to the map, where it must not travel all the way down.</summary>
        bool RingShown() { bool now = focus.y > Terrain.Loft; if (now == ringed) return false; ringed = now; if (ring) { ring.SetActive(now); ground.Loft(now); } return !now; }
    }
}
