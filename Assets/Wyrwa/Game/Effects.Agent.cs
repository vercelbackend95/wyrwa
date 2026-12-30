using UnityEngine;

namespace Wyrwa
{
    /// <summary>The Agent's fire: short and hard, and never so much of it that the fight disappears behind it. Ten rounds a second go through here.</summary>
    public sealed partial class Effects
    {
        static readonly Color32 Heal = new Color32(122, 255, 168, 255), Brass = new Color32(226, 172, 84, 255);
        static Color Powder(int weapon) => weapon > 0 ? Color.Lerp(Art.Rarity[Mathf.Min(weapon, 3)], new Color(1, .70f, .32f), .45f) : new Color(1, .70f, .32f);

        /// <summary>One round leaves the barrel: a star of fire that is gone at once, a lick through the muzzle brake to each side, a little smoke.</summary>
        public void RifleFire(Vector3 at, Vector2 dir, int weapon)
        {
            float big = 1 + .10f * weapon, aim = Mathf.Atan2(dir.y, dir.x), dim = Budget(); Vector2 up = new Vector2(-dir.y, dir.x); Color32 hot = Powder(weapon);
            Blaze(at + Out * 1.1f, Powder(weapon), 5.0f * big * dim, 8, 24); ref var c = ref Add(Core, 5, at + (Vector3)dir * .10f + Out * .5f, default, .30f * big, .20f, .035f, White); c.drag = 0; hot.a = 170; Add(Glow, 5, at + (Vector3)dir * .22f + Out * .4f, default, .95f * big, .6f, .06f, hot);
            for (int i = 0; i < 4; i++) { ref var b = ref Add(Smoke, 2, at, V(Dir(aim + R(-.10f, .10f)) * R(4, 17), 0), .07f * big, R(.15f, .27f) * big, R(.04f, .09f), Oil); b.heat = 1.2f; b.drag = 9; b.soft = .1f; b.hit = Lick; }
            for (int i = -1; i <= 1; i += 2) { ref var b = ref Add(Smoke, 2, at - (Vector3)dir * .05f, V((up * i + dir * .5f) * R(3, 6), 0), .05f, R(.11f, .17f) * big, R(.04f, .07f), Oil); b.heat = 1.2f; b.drag = 9; b.soft = .1f; }
            if (Random.value < .55f) { ref var b = ref Add(Smoke, 0, at + Vector3.forward * .8f, V(dir * R(1.5f, 4) + Vector2.up * R(.2f, .9f), 0), .12f, R(.32f, .55f), R(.35f, .7f), new Color32(116, 112, 108, 255)); b.drag = 4; b.alpha = .34f; b.soft = .9f; }
            for (int i = 0; i < 3; i++) { ref var b = ref Add(Spark, 4, at, V(Dir(aim + R(-.35f, .35f)) * R(8, 24), R(-2, 2)), .040f, .014f, R(.07f, .20f), Amber); b.heat = 1; b.len = .045f; b.grav = 14; b.drag = 1.8f; b.hit = Bounce; }
        }
        /// <summary>An empty cartridge flies out to the back and jumps over the ground.</summary>
        public void Case(Vector3 at, Vector2 dir)
        {
            ref var b = ref Add(Spark, 3, at, new Vector3(-dir.x * R(1.5f, 4) + R(-.6f, .6f), R(3.5f, 6), R(-3, -.6f)), .040f, .036f, R(.6f, 1.1f), Brass); b.heat = .22f; b.len = .018f; b.grav = 26; b.drag = .5f; b.hit = Bounce;
        }
        /// <summary>The bullet for one picture: a needle of light. Every third one burns brighter.</summary>
        public void Tracer(Vector2 at, Vector2 dir, float speed, int weapon, bool bright)
        {
            float w = (bright ? .058f : .038f) * (1 + .12f * weapon); Vector3 v = dir * speed; ref var b = ref Add(Spark, 4, V(at - dir * .5f, -.25f), v, w, w, Once, Powder(weapon)); b.drag = 0; b.heat = bright ? .9f : .45f; b.len = bright ? .024f : .015f; b.alpha = bright ? 1 : .75f;
            if (!bright) return; Color32 h = Powder(weapon); h.a = 90; ref var g = ref Add(Glow, 5, V(at, -.3f), default, .5f, .5f, Once, h); g.drag = 0;
        }
        /// <summary>A bullet meets stone, earth, metal or a shield.</summary>
        public void Ricochet(Vector2 at, Vector2 dir)
        {
            var m = t.MatAt(at.x + dir.x * .25f, at.y + dir.y * .25f); var back = Normal(at); var c = Art.MatColor(m, at.y); Embers(at - dir * .08f, 3, 4, back * 6 - dir * 3, .28f, .035f, Amber);
            for (int i = 0; i < 2; i++) { ref var b = ref Add(Smoke, (byte)(i == 0 ? 3 : 0), V(at - dir * .1f, i == 0 ? -.5f : .5f), V(back * R(2, 5) + Random.insideUnitCircle, 0), .07f, R(.22f, .38f), R(.22f, .45f), Earth(c, 1.1f)); b.drag = 6; b.alpha = .55f; b.soft = .8f; }
        }
        /// <summary>A bullet meets somebody: a short puff of red out of his back, a few drops.</summary>
        public void Pierced(Vector2 at, Vector2 dir)
        {
            Embers(at - dir * .15f, 2, 4, -dir * 4, .22f, .035f, Amber); if (FxTune.BloodAmount <= 0) return;
            for (int i = 0; i < 2; i++) { ref var b = ref Add(Smoke, 3, V(at + dir * .1f, -.65f), V(dir * R(3, 8) + Random.insideUnitCircle * 1.6f, 0), .06f, R(.17f, .30f), R(.10f, .22f), new Color32(118, 10, 20, 255)); b.drag = 7; b.alpha = .8f; b.soft = .4f; }
            for (int i = 0; i < 4; i++) { ref var b = ref Add(Liquid, 3, V(at, R(-.55f, .1f)), V((dir + Random.insideUnitCircle * .45f) * R(4, 13) + Vector2.up * R(0, 2.5f), R(-1, 5)), R(.03f, .06f), .026f, 1.5f, Red); b.drag = .8f; b.grav = 28; b.hit = Wet; b.len = .05f; b.soft = i % 3; }
        }
        /// <summary>The launcher under the barrel: a dull flash and a thick ring of smoke pushed out of the tube.</summary>
        public void TubeFire(Vector3 at, Vector2 dir)
        {
            float aim = Mathf.Atan2(dir.y, dir.x); Vector2 up = new Vector2(-dir.y, dir.x); Blaze(at + Out * 1.2f, new Color(1, .62f, .30f), 7, 9, 13); ref var c = ref Add(Core, 5, at + Out * .5f, default, .55f, .35f, .05f, White); c.drag = 0; Add(Glow, 5, at + (Vector3)dir * .2f + Out * .4f, default, 1.4f, 1.0f, .10f, new Color32(255, 150, 60, 190));
            for (int i = 0; i < 6; i++) { ref var b = ref Add(Smoke, 2, at, V(Dir(aim + R(-.22f, .22f)) * R(4, 14), 0), .11f, R(.24f, .40f), R(.07f, .15f), Oil); b.heat = 1.1f; b.drag = 8; b.soft = .1f; b.hit = Lick; }
            for (int i = 0; i < 14; i++) { float a = i * .4488f; ref var b = ref Add(Smoke, (byte)(i % 3 == 0 ? 3 : 0), at + (Vector3)(up * (Mathf.Cos(a) * .10f)) + Vector3.forward * (Mathf.Sin(a) * .5f), V(dir * R(3.5f, 6) + up * (Mathf.Cos(a) * 2.6f), Mathf.Sin(a) * 2), .13f, R(.34f, .56f), R(.4f, .8f), new Color32(134, 128, 120, 255)); b.drag = 3.6f; b.alpha = .5f; b.soft = .8f; }
            Embers(at, 8, 4, dir * 12, .35f, .045f, Amber);
        }
        /// <summary>Thin grey smoke behind the grenade, evenly spaced however fast the pictures follow.</summary>
        public void GrenadeTail(Vector2 a, Vector2 at, ref float left)
        {
            const float Gap = .22f; var d = at - a; float len = d.magnitude; if (len > 4) return; var u = len > 1e-4f ? d / len : Vector2.up; for (left += len; left >= Gap; left -= Gap) { ref var b = ref Add(Smoke, 0, V(at - u * (left - Gap), .35f), V(u * 1.2f + Random.insideUnitCircle * .3f + Vector2.up * .3f, 0), .09f, R(.20f, .30f), R(.35f, .65f), new Color32(156, 150, 142, 255)); b.alpha = .55f; b.soft = .8f; b.drag = 3; }
            ref var g = ref Add(Glow, 5, V(at, -.3f), default, .55f, .55f, Once, new Color32(255, 150, 70, 120)); g.drag = 0;
        }
        /// <summary>The white streak that the blade leaves in the air.</summary>
        public void BladeRuns(Vector3 at, Vector2 dir, float power)
        {
            ref var b = ref Add(Spark, 4, at - (Vector3)dir * .35f, (Vector3)dir * 30, .075f * power, .012f, .10f, new Color32(226, 240, 250, 255)); b.drag = 9; b.heat = .8f; b.len = .034f; b.alpha = power; ref var g = ref Add(Glow, 5, at, default, .40f, .40f, Once, new Color32(200, 224, 255, (byte)(130 * power))); g.drag = 0;
        }
        /// <summary>The knife goes in up to the hilt.</summary>
        public void Stabbed(Vector2 at, Vector2 dir)
        {
            ref var c = ref Add(Core, 5, V(at, -.9f), default, .20f, .10f, .040f, White); c.drag = 0; ref var r = ref Add(Shock, 3, V(at, -.8f), default, .2f, 1.0f, .15f, new Color32(240, 224, 214, 255)); r.alpha = .45f; Embers(at, 8, 6, dir * 7, .3f, .045f, Amber); Blaze(V(at, -1.5f), new Color(1, .80f, .66f), 2.5f, 5, 14);
            Vector2 up = new Vector2(-dir.y, dir.x); for (int i = -1; i <= 1; i++) { ref var b = ref Add(Spark, 5, V(at - dir * .1f + up * (i * .07f), -.85f), (Vector3)(dir * 22 + up * (i * 5)), .040f, .008f, .09f, White); b.drag = 10; b.heat = .8f; b.len = .035f; }
            for (int i = 0; i < 10 && FxTune.BloodAmount > 0; i++) { ref var b = ref Add(Liquid, 3, V(at, R(-.7f, -.1f)), V((dir + Random.insideUnitCircle * .3f) * R(9, 20) + Vector2.up * R(0, 3), R(-1, 3)), R(.05f, .09f), .03f, 1.6f, Red); b.drag = .9f; b.grav = 28; b.hit = Wet; b.len = .06f; b.soft = i % 3; }      // the rest of the blood comes with the harm itself
        }
        /// <summary>One frame of healing: motes of green rise round him.</summary>
        public void Mends(Vector2 feet, Vector2 vel, float power, float dt, ref float acc)
        {
            ref var g = ref Add(Glow, 0, V(feet + Vector2.up * .9f, .6f), default, 1.7f, 1.7f, Once, new Color32(90, 255, 150, 255)); g.alpha = .16f * power; g.drag = 0;
            for (acc += dt * 40 * power; acc >= 1; acc--)
            {
                var p = feet + new Vector2(R(-.55f, .55f), R(.05f, 1.3f)); float z = Random.value < .5f ? -.75f : .5f; var v = new Vector3(vel.x * .5f + R(-.2f, .2f), R(1.1f, 2.2f), 0);
                ref var b = ref Add(Spark, 4, V(p, z), v, R(.030f, .055f), .010f, R(.4f, .9f), Heal); b.heat = .35f; b.len = .04f; b.drag = 1; if (Random.value < .25f) { Color32 h = Heal; h.a = 110; Add(Glow, 5, V(p, z), v, .32f, .12f, .5f, h).drag = 1; }
            }
        }
    }
}
