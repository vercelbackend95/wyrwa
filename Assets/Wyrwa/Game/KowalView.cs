using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The smith who owns the hoard under the mine, animated in code like the heroes: one skinned mesh, poses worked out facing right with the near arm towards the camera.
    /// He is built in the size of a hero and shown twice as big. What he does and since when comes with his state (SmithDoes), so every screen shows the same blow at the same moment.</summary>
    public sealed class KowalView : HeroBody
    {
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Arm = 4, Plate = 6, Fore = 8, Fist = 10, Thigh = 12, Shin = 14, Foot = 16, Links = 18;
        struct Chain { public string mesh; public int n; public float seg, stiff, gravity, drag; }
        static readonly Chain[] Defs = { new Chain { mesh = "SmApron", n = 4, seg = .168f, stiff = 30, gravity = 20, drag = 5 }, new Chain { mesh = "SmKeys", n = 3, seg = .100f, stiff = 12, gravity = 26, drag = 2.2f } };
        static int Bones { get { int k = Links; foreach (var d in Defs) k += d.n; return k; } }
        static readonly Mesh[] bodies = new Mesh[2]; static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim");
        /// <summary>How much bigger than a hero he is shown.</summary>
        public const float Size = 2;
        /// <summary>When the hammer meets the anvil, as a part of SmithTune.ForgeBeat, and when he lands after his jump, in seconds.</summary>
        public const float Clink = .52f, Lands = .42f;
        /// <summary>How long he falls after he was beaten.</summary>
        const float Fall = 1.75f;
        static readonly Color Fire = new Color(1, .54f, .22f);

        Transform body, hammer, ingot; Transform[] bone; SkinnedMeshRenderer skin; Material mat, hammerMat; bool flipped, fresh = true; Vector3[][] at, old;
        float phase, yaw = 1, idle, flash, lean, walk, flinch, flinchV, heat = 1, gone = 99, dip, turn = 30; Vector2 lastPos; Vector3 palm, head;

        public override Vector3 Muzzle => palm;
        public override Vector3 MouthPos => head;
        public override Vector3 LampPos => transform.position + new Vector3(0, 2.3f, 0);
        public override Color LampColor => Fire;
        public override float LampPower => 1.5f;
        /// <summary>True in the frame in which what is left of him falls to ash.</summary>
        public bool Crumbled { get; private set; }
        public override void Hurt() { flash = 1; flinchV += 2.4f; }

        // ---- building
        static Mesh BodyMesh(bool mirror)
        {
            ref var done = ref bodies[mirror ? 1 : 0]; if (done) return done;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u0 = new List<Vector2>(); var u1 = new List<Vector2>(); var rest = new List<Vector4>(); var w = new List<BoneWeight>(); var t = new List<int>(); float seed = 0;
            void Add(string mesh, bool flip, System.Func<Vector3, BoneWeight> weight)
            {
                var m = Art.Mesh(mesh); int k = v.Count; flip ^= mirror; float z = flip ? -1 : 1; var mv = m.vertices; var mn = m.normals; seed += 1.7f;
                foreach (var q in mv) { var p = new Vector3(-q.x, q.y, -q.z); w.Add(weight(p)); rest.Add(new Vector4(p.x + seed, p.y, p.z, 2)); v.Add(new Vector3(p.x, p.y, p.z * z)); }          // models arrive turned by half a turn
                foreach (var q in mn) n.Add(new Vector3(-q.x, q.y, -q.z * z)); c.AddRange(m.colors); u0.AddRange(m.uv); u1.AddRange(m.uv2); var mt = m.triangles; for (int i = 0; i < mt.Length; i += 3) { t.Add(k + mt[i]); t.Add(k + mt[flip ? i + 2 : i + 1]); t.Add(k + mt[flip ? i + 1 : i + 2]); }
            }
            BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1 }; BoneWeight Two(int a, int b, float f) => f <= .001f ? One(a) : f >= .999f ? One(b) : new BoneWeight { boneIndex0 = a, weight0 = 1 - f, boneIndex1 = b, weight1 = f };
            Add("SmPelvis", false, p => One(Pelvis)); Add("SmChest", false, p => Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.10f, .10f, p.y)))); Add("SmHead", false, p => One(Head));
            void Pair(string mesh, int b) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Pair("SmArm", Arm); Pair("SmPlate", Plate); Pair("SmFore", Fore); Pair("SmFist", Fist); Pair("SmThigh", Thigh); Pair("SmShin", Shin); Pair("SmFoot", Foot);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity; int first = Links;
            foreach (var d in Defs) { int b0 = first; for (int i = 0; i < d.n; i++) bind[b0 + i] = Matrix4x4.Translate(new Vector3(0, d.seg * i, 0)); Add(d.mesh, false, p => { float f = Mathf.Clamp(-p.y / d.seg - .5f, 0, d.n - 1); int i = Mathf.Min((int)f, d.n - 2); return Two(b0 + i, b0 + i + 1, f - i); }); first += d.n; }
            done = new Mesh { name = "Smith", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 5); return done;
        }
        /// <summary>The look of him and of everything that is his: iron, gold and embers with a fine contour.</summary>
        public static Material Look(string key, float line = .030f, float lift = .10f)
        {
            var m = Art.Toon(key, line); m.SetColor("_LineColor", new Color(.030f, .020f, .018f)); m.SetFloat("_Lift", lift); m.SetFloat(RimId, .45f); return m;
        }
        protected override void Build(int side)
        {
            mat = new Material(Look("smith")); hammerMat = new Material(mat); idle = Random.value * 9; UnityEngine.Rendering.LightProbeUsage off = UnityEngine.Rendering.LightProbeUsage.Off;
            body = new GameObject("body").transform; body.SetParent(transform, false); body.localScale = Vector3.one * Size; bone = new Transform[Bones]; for (int i = 0; i < bone.Length; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, 1.8f, 0), Vector3.one * 9); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            Transform Thing(string mesh, Material m, float size) { var g = new GameObject(mesh).transform; g.SetParent(body, false); var o = Art.Make(mesh, m, g, default, size); return g; }
            hammer = Thing("SmHammer", hammerMat, 1); ingot = Thing("SmIngotHot", hammerMat, .9f); ingot.gameObject.SetActive(false);
            at = new Vector3[Defs.Length][]; old = new Vector3[Defs.Length][]; for (int i = 0; i < Defs.Length; i++) { at[i] = new Vector3[Defs[i].n + 1]; old[i] = new Vector3[Defs[i].n + 1]; }
        }
        void OnDestroy() { if (mat) Destroy(mat); if (hammerMat) Destroy(hammerMat); }

        // ---- small tools, as in the other heroes
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        static Quaternion Hang(Vector3 d, Vector3 x) => Stand(-d, x);
        /// <summary>Turns a thing so that its own up points along y and its front looks towards x.</summary>
        static Quaternion Stand(Vector3 y, Vector3 x) { y = y.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        void Put(Transform t, Vector3 p, Quaternion q) { if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } t.localPosition = p; t.localRotation = q; }
        void Set(int b, Vector3 p, Quaternion q) => Put(bone[b], p, q);
        static Vector3 Bend(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
        {
            var d = c - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .003f); d.Normalize(); c = a + d * L; float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); pole -= d * Vector3.Dot(pole, d); return a + d * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        }

        /// <summary>One way to hold the hammer and himself: where the near fist is (x forward, y up, z away from the camera), the angle of the haft, both hands on it, how far he leans and sinks.</summary>
        struct Hold
        {
            public Vector3 g; public float a, both, lean, sink; public Hold(float x, float y, float z, float a, float both, float lean, float sink) { g = new Vector3(x, y, z); this.a = a; this.both = both; this.lean = lean; this.sink = sink; }
            public static Hold Mix(in Hold p, in Hold q, float t) => new Hold { g = Vector3.Lerp(p.g, q.g, t), a = Mathf.Lerp(p.a, q.a, t), both = Mathf.Lerp(p.both, q.both, t), lean = Mathf.Lerp(p.lean, q.lean, t), sink = Mathf.Lerp(p.sink, q.sink, t) };
        }
        static readonly Hold Carry = new Hold(.35f, .93f, -.40f, 136, 0, 9, 0), High = new Hold(.02f, 1.58f, -.10f, 166, 1, -13, .02f), Struck = new Hold(.64f, .60f, -.04f, -34, 1, 46, .17f), Roar = new Hold(.26f, 1.52f, -.44f, 78, 0, -16, .03f),
            Lift = new Hold(.20f, 1.24f, -.22f, 128, 0, 2, 0), Beat = new Hold(.44f, .84f, -.10f, -3, 0, 24, .05f), Weak = new Hold(.44f, .52f, -.36f, -20, 0, 34, .22f), Flat = new Hold(.62f, .22f, -.40f, -8, 0, 74, .42f);
        static Hold Pass(float t, params (float t, Hold h)[] k) { for (int i = 1; i < k.Length; i++) if (t < k[i].t) { float u = (t - k[i - 1].t) / (k[i].t - k[i - 1].t); return Hold.Mix(k[i - 1].h, k[i].h, k[i].h.a < k[i - 1].h.a - 60 ? Mathf.Clamp01(u * u) : Ease(u)); } return k[k.Length - 1].h; }          // a blow gathers speed, everything else eases
        static readonly (float, Hold)[] Blow = { (0, Carry), (.46f, High), (.59f, High), (SmithTune.BlowWind, Struck), (.98f, Struck), (SmithTune.BlowEnd, Carry) }, Come = { (0, High), (.30f, High), (Lands, Struck), (.82f, Struck), (1.15f, Roar), (1.62f, Roar), (SmithTune.ArriveTime, Carry) },
            Work = { (0, Beat), (.12f, Beat), (.40f, Lift), (.45f, Lift), (Clink, Beat), (.60f, new Hold(.42f, .90f, -.10f, 6, 0, 22, .04f)), (1, Beat) }, Dead = { (0, Carry), (.38f, Weak), (.85f, Weak), (1.25f, Flat), (9, Flat) };

        public override void Pose(in PlayerState p, float dt, bool celebrate)
        {
            Crumbled = false; dt = Mathf.Clamp(dt, 0, .05f);
            if (p.alive) gone = 0; else { bool was = gone < Fall; gone += dt; if (gone >= Fall) { Crumbled = was && gameObject.activeSelf; if (gameObject.activeSelf) gameObject.SetActive(false); fresh = true; return; } if (!gameObject.activeSelf) return; }
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 9) { gameObject.SetActive(true); fresh = true; }
            bool dead = !p.alive; float t = p.doesT, dir = p.facing >= 0 ? 1 : -1, speed = dead || dt <= 0 ? 0 : Mathf.Abs(pos.x - lastPos.x) / Mathf.Max(dt, .001f); if (fresh) speed = 0; lastPos = pos; stepped = false; idle += dt; bool rage = p.Raging && !dead, forge = p.does == SmithDoes.Forge && !dead;
            float drop = p.does == SmithDoes.Arrive && !dead ? Mathf.Max(0, 1 - t / Lands) : 0; transform.position = new Vector3(pos.x, pos.y + (1 - (1 - drop) * (1 - drop)) * 8.2f, 0);
            flash = Mathf.MoveTowards(flash, 0, dt * 7); flinchV += (-flinch * 150 - flinchV * 14) * dt; flinch += flinchV * dt; walk = Damp(walk, Mathf.Clamp01(speed / 3.5f), 9, dt);

            // ---- which way. At the anvil he turns away from the camera, towards his work
            yaw = Mathf.MoveTowards(yaw, dir, dt * 7); if (fresh) yaw = dir; bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); }
            turn = Damp(turn, forge ? -27 : 30, 5, dt); if (fresh) turn = forge ? -27 : 30; float face = Mathf.Lerp(90, turn, Mathf.Abs(yaw)); var toWorld = Quaternion.Euler(0, face, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - face : face, 0); var flat = forge ? Quaternion.identity : Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body

            // ---- what he is doing
            Hold h = dead ? Pass(gone, Dead) : p.does == SmithDoes.Blow ? Pass(t, Blow) : p.does == SmithDoes.Arrive ? Pass(t, Come) : forge ? Pass(Mathf.Repeat(t / SmithTune.ForgeBeat, 1), Work) : Carry;
            float throwing = p.does == SmithDoes.Throw && !dead ? Ease(t * 3) * Ease((SmithTune.ThrowEnd - t) * 4) : 0, loose = 0; if (throwing > 0) for (int i = 0; i < SmithTune.Ingots; i++) { float u = t - SmithTune.ThrowWind - i * SmithTune.ThrowGap; loose = Mathf.Max(loose, u < 0 ? Ease(1 + u / .08f) : Ease(1 - u / .15f)); }
            float breathe = Mathf.Sin(idle * (rage ? 4.2f : 1.7f)), calm = p.does == SmithDoes.Walk && !dead ? 1 : 0; lean = Damp(lean, h.lean + throwing * Mathf.Lerp(-12, 20, loose) + walk * 5, 26, dt); if (fresh) lean = h.lean; dip = Damp(dip, h.sink, 26, dt); if (fresh) dip = h.sink; float chestLean = lean - flinch * 10 + breathe * 1.2f;

            // ---- hips and legs: long, heavy strides, the weight goes from one side to the other
            const float cycle = 1.42f, duty = .60f; { float was = phase; phase += speed / Size * dt / cycle; if (speed > 1 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4, roll = Mathf.Sin(phase * Mathf.PI * 2) * walk;
            var hips = new Vector3(-.02f - dip * .35f + (dead ? Ease((gone - .85f) * 2.4f) * .10f : 0), Mathf.Max(.26f, .735f - dip + breathe * .004f + (Mathf.Cos(a2) * .022f - .015f) * walk), roll * -.03f); var pelvis = Quaternion.Euler(roll * 5, roll * 9 + 4, -chestLean * .28f); Set(Pelvis, hips, pelvis); Vector3 lead = Vector3.down;
            float kneel = dead ? Ease(gone * 2.6f) : 0;
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .75f) * 90; } else { float u = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(u)); y = Mathf.Sin(u * Mathf.PI) * .15f; tip = Mathf.Lerp(26, -16, u); }
                var go = new Vector3(x, .112f + y, .135f * side); float wide = dip * .7f; var still = new Vector3(s == 0 ? .16f + wide : -.17f - wide, .112f, .185f * side); var o = Vector3.Lerp(still, go, Ease(walk * 1.4f)); tip *= walk;
                if (kneel > 0) { o = Vector3.Lerp(o, new Vector3(s == 0 ? .20f : -.42f, s == 0 ? .112f : .13f, .16f * side), kneel); tip = Mathf.Lerp(tip, s == 0 ? 0 : 70, kneel); } if (drop > 0) { o = Vector3.Lerp(o, new Vector3(s == 0 ? .14f : -.20f, s == 0 ? .30f : .22f, .16f * side), Ease(drop * 3)); tip = Mathf.Lerp(tip, 30, Ease(drop * 3)); }
                var hip = hips + pelvis * new Vector3(0, -.05f, .125f * side); var knee = Bend(hip, ref o, .34f, .31f, new Vector3(1, .05f, .30f * side)); var fwd = new Vector3(1, 0, .25f * side); Set(Thigh + s, hip, Hang(knee - hip, fwd)); Set(Shin + s, knee, Hang(o - knee, fwd)); Set(Foot + s, o, Tilt(tip) * Quaternion.Euler(0, -14 * side, 0)); var l = (knee - hip).normalized; if (l.x > lead.x) lead = l;
            }

            // ---- chest and head
            float twist = 9 - roll * 7 + h.both * 6 + throwing * Mathf.Lerp(34, -26, loose); var chest = Quaternion.Euler(-roll * 4, twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .10f, 0); Set(Chest, spine, chest); Set(Waist, spine, Quaternion.Slerp(pelvis, chest, .4f)); float puff = 1 + breathe * (rage ? .018f : .009f); bone[Chest].localScale = new Vector3(puff, 1, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x, y, z); float roar = p.does == SmithDoes.Arrive && !dead ? Ease((t - .9f) * 5) * Ease((1.7f - t) * 5) : 0;
            var neck = On(.095f, .535f, 0); var hq = Quaternion.Euler(roll * -3 + roar * Mathf.Sin(idle * 55) * 2, 9, 0) * Tilt(chestLean * .30f + 3 - flinch * 16 + breathe - roar * 22 + (dead ? Ease(gone * 3) * 26 : 0)); Set(Head, neck, hq); 

            // ---- the hammer decides where the hands are
            float bob = calm * (Mathf.Sin(a2 + .6f) * .016f * walk + breathe * .006f), a = (h.a + breathe * calm * 1.5f) * Mathf.Deg2Rad; Vector3 Plane(Vector3 q) => flat * new Vector3(q.x, q.y, 0) + new Vector3(0, 0, q.z); if (rage && calm > 0) bob += Mathf.Sin(idle * 41) * .003f;
            var grip = Plane(h.g + new Vector3(0, bob, 0)); var haft = Plane(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0)); var strike = Plane(new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0)); var slot = new Vector3(.085f, 0, .035f);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var sh = On(0, .405f, .335f * side); Vector3 wr; Quaternion q;
                Vector3 To(Quaternion r, Vector3 g) => g - r * new Vector3(slot.x, 0, s == 0 ? slot.z : -slot.z);
                if (s == 0) { var ahead = Vector3.Lerp(strike, (grip - sh).normalized, .55f); q = Stand(haft, ahead); wr = To(q, grip); }
                else
                {   // the far hand: loose at his side, second on the haft, or full of glowing iron
                    var hang = On(.10f - roll * .16f, -.10f + breathe * .006f, .46f); var rq = Tilt(20 - roll * 16) * Quaternion.Euler(-8, 0, 0); var second = grip - haft * .27f; var gq = Stand(haft, Vector3.Lerp(strike, (second - sh).normalized, .55f)); wr = Vector3.Lerp(hang, To(gq, second), h.both); q = Quaternion.Slerp(rq, gq, h.both);
                    if (forge) { wr = Vector3.Lerp(wr, new Vector3(.62f, .70f, .20f), .9f); q = Tilt(10); }
                    if (throwing > 0) { var back = On(-.26f, .62f, .48f); var front = sh + flat * new Vector3(.52f, .16f, 0); wr = Vector3.Lerp(wr, Vector3.Lerp(back, front, loose), throwing); q = Quaternion.Slerp(q, Tilt(Mathf.Lerp(-120, 0, loose)), throwing); }
                    if (roar > 0) { wr = Vector3.Lerp(wr, On(.10f, .50f, .70f), roar); q = Quaternion.Slerp(q, Tilt(-60), roar); } if (kneel > 0) wr = Vector3.Lerp(wr, new Vector3(.40f, Mathf.Lerp(.44f, .10f, Ease((gone - .85f) * 2.6f)), .30f), kneel);
                }
                var el = Bend(sh, ref wr, .31f, .31f, new Vector3(-.55f, -.62f, .62f * side)); var up = Hang(el - sh, Vector3.right); Set(Arm + s, sh, up); Set(Plate + s, sh, Quaternion.Slerp(chest, chest * Tilt(-Mathf.Clamp((el.y - sh.y) * 160 + 30, 0, 70)), .8f)); Set(Fore + s, el, Hang(wr - el, Vector3.up + Vector3.right * .4f)); Set(Fist + s, wr, q);
                if (s == 0) { var g = wr + q * slot; Put(hammer, g, Stand(haft, strike)); } else { var g = wr + q * new Vector3(slot.x + .02f, 0, -slot.z); Put(ingot, g, q * Quaternion.Euler(0, 20, 0)); }
            }
            bool full = throwing > .5f && t < SmithTune.ThrowWind + (SmithTune.Ingots - 1) * SmithTune.ThrowGap && loose < .75f; if (ingot.gameObject.activeSelf != full) ingot.gameObject.SetActive(full); palm = bone[Fist + 1].position; head = bone[Head].TransformPoint(new Vector3(.13f, .08f, 0));

            int b = Links; Root(0, ref b, hips + pelvis * new Vector3(.215f, .01f, 0), Vector3.Lerp(new Vector3(.05f, -1, 0), lead + Vector3.right * .10f, .62f), dt); Root(1, ref b, hips + pelvis * new Vector3(.10f, .0f, -.262f), new Vector3(0, -1, -.06f), dt); fresh = false;

            // ---- fire in him: more with every wound, white hot before a blow
            float wound = p.fullHp > 0 ? 1 - Mathf.Clamp01(p.hp / p.fullHp) : 0, wind = p.does == SmithDoes.Blow && !dead ? Ease(t / SmithTune.BlowWind) * Ease((1.05f - t) * 4) : 0; heat = Damp(heat, dead ? 1.2f * (1 - Ease((gone - .9f) * 1.6f)) : .85f + wound * .8f + (rage ? .7f + .3f * Mathf.Sin(idle * 8) : 0) + roar, 12, dt); mat.SetFloat(HeatId, heat); hammerMat.SetFloat(HeatId, heat + wind * 1.6f + (forge ? .2f : 0));
            var hurt = new Color(1, .90f, .74f, flash * flash * .42f); if (rage) hurt = Color.Lerp(new Color(1, .34f, .08f, .05f + .04f * Mathf.Sin(idle * 8)), hurt, hurt.a * 2.4f); if (dead) hurt = new Color(1, .42f, .10f, Ease((gone - 1.15f) * 2) * .85f); mat.SetColor(FlashId, hurt); mat.SetFloat(RimId, .45f + (rage ? .5f : 0)); hammerMat.SetColor(FlashId, new Color(1, .55f, .18f, Mathf.Max(wind * .16f, dead ? hurt.a : 0)));
            float ash = dead ? Ease((gone - 1.35f) * 2.5f) : 0; body.localScale = new Vector3(1, 1 - ash * .55f, 1) * Size;
        }

        /// <summary>One hanging chain: points in the world pulled by gravity and their own stiffness.</summary>
        void Root(int k, ref int b, Vector3 root, Vector3 rest, float dt)
        {
            var d = Defs[k]; var x = at[k]; var o = old[k]; var ahead = Vector3.right; float seg = d.seg * Size; if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(ahead); float t = Mathf.Max(dt, .0005f);
            if (fresh) { x[0] = top; for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + rest * seg; System.Array.Copy(x, o, x.Length); }
            float keep = Mathf.Exp(-d.drag * t); o[0] = x[0] = top;
            for (int i = 1; i <= d.n; i++) { var v = (x[i] - o[i]) * keep; o[i] = x[i]; float stiff = d.stiff * Mathf.Lerp(2, .6f, i / (float)d.n); x[i] += v + Vector3.down * (d.gravity * t * t); x[i] = Vector3.Lerp(x[i], x[i - 1] + rest * seg, 1 - Mathf.Exp(-stiff * t * .35f)); }
            for (int i = 1; i <= d.n; i++) { x[i] = x[i - 1] + (x[i] - x[i - 1]).normalized * seg; x[i].y = Mathf.Max(x[i].y, transform.position.y + .06f); }
            for (int i = 0; i < d.n; i++, b++) { bone[b].position = x[i]; bone[b].rotation = Hang(x[i + 1] - x[i], fwd); }
        }
    }
}
