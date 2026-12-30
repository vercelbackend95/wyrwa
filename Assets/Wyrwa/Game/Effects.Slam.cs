using UnityEngine;

namespace Wyrwa
{
    /// <summary>The devil's slam in blood red: he rises possessed in front of his sign, and where he lands the same sign is torn open around the crater.</summary>
    public sealed partial class Effects
    {
        /// <summary>The ring around the landing, measured in blast radii: exactly as far as the blow still hurts. And how many seconds it burns.</summary>
        public const float SealSize = 1.45f, SealTime = 2.3f;
        /// <summary>Seconds until the copy in front of the players is gone; after that the sign stands only behind them and as blood on the ground.</summary>
        public const float SealFront = .30f;
        /// <summary>How long the fire of the landing burns deep below ground, compared with daylight.</summary>
        public const float SlamFireDeep = .45f;
        /// <summary>1 in daylight, 0 below ground. The surface dips to 29 in the middle of the map; lower than that, as in a crater, the way up to the sky must be free.</summary>
        float OpenSky(Vector2 at)
        {
            float free = 0; for (int i = -2; i <= 2; i++) { bool open = true; for (float y = at.y + 2.5f; y < 40 && open; y += .5f) open = !Solid(at.x + i * .8f, y); if (open) free += .2f; }
            return Mathf.Max(Mathf.InverseLerp(24, 29, at.y), Mathf.Clamp01(free * 1.7f) * Mathf.InverseLerp(10, 20, at.y));
        }
        static readonly Color32 Gore = new Color32(255, 26, 18, 255), Script = new Color32(255, 20, 200, 255);      // a sign in a colour without green burns blood red, with blue added it is drawn in thin lines of blood (Fx.shader)
        /// <summary>The ring of a sign lies at this part of the square it is drawn on.</summary>
        const float SignRing = .74f;
        readonly float[] riseT = new float[Tune.MaxPlayers], riseAt = new float[Tune.MaxPlayers], riseAcc = new float[Tune.MaxPlayers];

        /// <summary>The sign in blood red. radius: of its ring, in world units.</summary>
        ref Bit Seal(Vector2 at, float z, float radius, float rot, float points, float open, byte layer, bool thin = false) { ref var b = ref Mark(at, z, radius / SignRing, rot, points, open, Once, layer); b.c = thin ? Script : Gore; return ref b; }

        /// <summary>One frame of the possessed rise.</summary>
        void Rapture(int i, Vector2 feet, float dt)
        {
            ref float since = ref riseT[i]; if (Time.time - riseAt[i] > .2f) since = 0; riseAt[i] = Time.time; since += dt;       // guests do not get the time left of other players, so it is counted here
            float tm = Time.time, u = since / Tune.SlamRise, open = Mathf.Clamp01(u * 3.2f); var mid = feet + Vector2.up * 1.15f;
            // The sign opens behind him and grows; it stands still like an altar piece while he shakes in front of it
            Seal(mid, .95f, Mathf.Lerp(1.1f, 1.75f, Ease(u)) * (1 + .03f * Mathf.Sin(tm * 31)), 0, 5, open, 1); ref var g = ref Add(Glow, 0, V(mid, 1.1f), default, 3.1f, 3.1f, Once, Gore); g.alpha = .28f + .30f * open * Mathf.PerlinNoise(tm * 13, i);
            // Blood-red light falls on him from above
            ref var beam = ref Add(Glow, 0, V(mid + Vector2.up * 1.6f, 1.2f), default, 1.2f, 1.2f, Once, Gore); beam.wide = 2.6f; beam.alpha = .30f * open;
            ref float acc = ref riseAcc[i]; acc += dt * 120; for (; acc >= 1; acc--)
            {
                float q = Random.value, side = R(-1, 1);
                if (q < .34f) { ref var b = ref Add(Spark, 4, V(feet + new Vector2(side * .5f, R(-.1f, 1)), R(-.4f, .8f)), new Vector3(side * 1.5f, R(-13, -5), 0), .085f, .02f, R(.2f, .45f), Gore); b.heat = .10f; b.drag = 1; b.len = .10f; }       // red sparks stream off downwards
                else if (q < .72f) { var d = Dir(R(0, 6.28f)); float far = R(1.6f, 2.7f); ref var b = ref Add(Spark, 4, V(mid + d * far, R(-.6f, .8f)), V(-d * far * 3.4f, 0), .055f, .02f, .27f, Gore); b.heat = .12f; b.drag = 0; b.len = .07f; }       // embers are sucked into him
                else { ref var b = ref Add(Liquid, 3, V(feet + new Vector2(side * .4f, R(.1f, 1.3f)), R(-.5f, .3f)), new Vector3(side * 2.2f, R(-3, 2), 0), R(.025f, .06f), .02f, 1.2f, Red); b.grav = 26; b.drag = .5f; b.hit = Die; b.len = .05f; }       // and blood drips off
            }
        }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        /// <summary>Called with the landing: the blood-red ring with the five-pointed star, as wide as the blow reaches.</summary>
        void Sealed(Vector2 at, float r)
        {
            float R0 = r * SealSize; Wait(5, V(at, 0), 0, SealTime, 0, R0, Gore);
            // A ring of blood is thrown outwards and stops at the edge
            ref var ring = ref Add(Shock, 3, V(at, -1.0f), default, r * .5f, R0 * 1.12f, .34f, Gore); ring.alpha = 1; Add(Glow, 5, V(at, -1.0f), default, R0 * 1.1f, R0, .30f, new Color32(255, 22, 14, 80)).drag = 0; Blaze(V(at, -2.6f), new Color(1, .07f, .04f), 8, R0 * 2.2f, 2.5f, true);
            for (int i = 0; i < 40; i++)
            {
                float a = i * .15708f + R(-.07f, .07f); var d = Dir(a); var p = at + d * r * .5f; if (Solid(p.x, p.y)) continue; ref var b = ref Add(Liquid, 3, V(p, R(-.7f, .3f)), V(d * R(9, 17) + Vector2.up * 4, 0), R(.05f, .12f), .05f, 2, Red); b.drag = 1.2f; b.grav = 30; b.hit = Wet; b.len = .06f; b.soft = i % 3;
            }
            // Sparks leap from the five points
            for (int k = 0; k < 5; k++) { var tip = at + Dir(1.5708f + k * 1.25664f) * R0; if (Solid(tip.x, tip.y)) continue; Embers(tip, 9, 7, default, .7f, .06f, Gore, .25f); }
        }
        /// <summary>One frame of the sign around the crater. age, left: seconds.</summary>
        void SealBurns(Vector2 at, float radius, float age, float left)
        {
            float open = Mathf.Clamp01(age / .11f), points = 5 * Mathf.Clamp01(left / 1.0f), size = radius * (1 + .10f * Mathf.Exp(-age * 9)), front = Mathf.Clamp01((SealFront - age) / .12f);
            if (age > SealFront - .12f) Seal(at, 1.0f, size, 0, points, open, 1, true).alpha = 1 - front;                                                              // behind the players it stays, one point after the other goes out
            if (front > 0) Seal(at, -1.0f, size, 0, points, open, 4, true).alpha = front;      // in front of them only for a moment, so it never hides the fight
            ref var g = ref Add(Glow, 0, V(at, 1.2f), default, radius * 1.3f, radius * 1.3f, Once, Gore); g.alpha = .06f * Mathf.Clamp01(left);
        }
    }
}
