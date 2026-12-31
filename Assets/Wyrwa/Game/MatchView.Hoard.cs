using UnityEngine;

namespace Wyrwa
{
    /// <summary>The vault at the bottom of the mine: its round door, heaps of gold, chests, and the forge of the smith who guards it. Everything stands behind the play line and only shines in his firelight,
    /// so that gold in the background is never mistaken for something to stand on. What stands on the floor goes when the floor goes.</summary>
    public sealed partial class MatchView
    {
        /// <summary>The top of the anvil, for sparks and sounds.</summary>
        public Vector3 Anvil { get; private set; }

        Material Vaulted(string key, float tint) { var m = KowalView.Look(key, .022f, .02f); m.SetColor("_Tint", new Color(tint, tint * .95f, tint * .90f)); m.SetFloat("_Rim", .10f); m.SetFloat("_Heat", 1); return m; }
        void Treasury()
        {
            if (s.map.hall == null) return; float left = s.map.hall[0], y = s.map.hall[1], right = s.map.hall[2], mid = (left + right) * .5f; Material wall = Vaulted("vault wall", .52f), back = Vaulted("vault back", .66f), gold = Vaulted("vault gold", 1.15f); gold.SetColor("_Tint", new Color(1.20f, 1.16f, .80f));
            Transform Put(string m, Material mat, float x, float up, float z, float scale, float turn = 0, bool shadow = false) { var t = Art.Make(m, mat, props, new Vector3(x, y + up, z), scale, shadow).transform; t.localRotation = Quaternion.Euler(0, turn, 0) * Art.Flip; return t; }
            void Stand(string m, Material mat, float x, float z, float scale, float turn = 0) { var t = Put(m, mat, x, -.04f, z, scale, turn, true); deco.Add((t, new Vector2(x, y), true)); }

            // The door through which the gold came in, in the high vault, between two pairs of columns
            RoundDoor(props, wall, mid, y, 3.75f, 2.75f, 5.45f, false, Hex(0xFFC870)); RingBuild(); foreach (var x in new[] { mid - 4.2f, mid + 4.2f }) Put("VtPillar", wall, x, -.05f, 3.30f, 2.55f); foreach (var x in new[] { left + .9f, right - .9f }) Put("VtPillar", wall, x, -.05f, 3.32f, 2.30f);
            Glow(new Vector3(mid, y + 4.2f, 1.2f), Hex(0xFFB45A), 11, 15, .5f); Glow(new Vector3(mid + 3.2f, y + 1.8f, .2f), Hex(0xFFC060), 8, 7, .3f);

            Glow(new Vector3(right - 5.4f, y + 2.6f, -.2f), Hex(0xFFD48A), 8, 11, .3f); Glow(new Vector3(left + 2.6f, y + 2.2f, .2f), Hex(0xFFD48A), 6, 5, .3f);

            // The forge at his left, and the anvil where he stands when nobody bothers him
            float a = s.map.anvil.x; Stand("VtAnvil", back, a + 2.02f, .98f, 1.92f, -8); Anvil = new Vector3(a + 1.98f, y + 1.24f, .86f);
            Stand("VtForge", back, a - 4.0f, 2.75f, 2.05f, 10); var fire = new Vector3(a - 4.0f, y + .62f, 2.05f); Quad(Air("flame", 1), props, fire + new Vector3(-.12f, .34f, 0), .95f, 1.05f); Quad(Air("flame", 1), props, fire + new Vector3(.22f, .26f, -.05f), .75f, .85f); hot.Add(fire); Glow(fire + new Vector3(.3f, .5f, -1.5f), Hex(0xFF7A2A), 12, 30);
            Put("VtTools", wall, a - 6.4f, 1.35f, 3.36f, 1.9f);

            // His treasure: most of it at the far side of the hall, the rest wherever there was room
            Stand("VtHeapA", gold, right - 5.2f, 2.45f, 2.9f, 6); Stand("VtHeapB", gold, right - 7.8f, 1.95f, 2.5f, -14); Stand("VtHeapB", gold, right - 2.6f, 2.0f, 2.3f, 172); Stand("VtHeapC", gold, right - 6.3f, 1.35f, 2.3f, 30); Stand("VtHeapC", gold, mid + 3.0f, 1.5f, 2.2f, 80); Stand("VtHeapC", gold, left + 2.0f, 1.8f, 2.2f, 200);
            Stand("VtChestOpen", gold, right - 9.6f, 2.35f, 2.35f, 16); Stand("VtChest", back, right - 1.5f, 2.75f, 2.3f, -24); Stand("VtChest", back, right - 3.9f, 1.55f, 1.9f, 20); Stand("VtStack", gold, mid + 3.4f, 2.7f, 2.2f, -8);
            Stand("VtHeapB", gold, left + 1.9f, 2.6f, 2.6f, 8); Stand("VtChestOpen", gold, left + 3.9f, 2.2f, 2.0f, -18); Stand("VtStack", gold, left + 5.6f, 2.85f, 1.8f, 12);
        }
    }
}
