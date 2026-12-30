using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The ice sorceress, animated in code like the devil (HeroView): one skinned mesh, poses worked out facing right with the near arm, the one made of ice, towards the camera.
    /// She carries no gun: a spear of ice grows over her frozen hand, and she hurls it.</summary>
    public sealed class FrostView : HeroBody
    {
        // Bones. Pairs: near (camera side) first, far second. Then the chains: cape, skirt in front, behind, at the near and far side, braid.
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Arm = 4, Fore = 6, Hand = 8, Thigh = 10, Shin = 12, Foot = 14, Links = 16;
        struct Chain { public string mesh; public int n; public float seg, stiff, gravity, drag; public bool flip; }
        static readonly Chain[] Defs = {
            new Chain { mesh = "FrCape", n = 6, seg = .163f, stiff = 15, gravity = 15, drag = 4.2f }, new Chain { mesh = "FrSkirtF", n = 4, seg = .150f, stiff = 46, gravity = 18, drag = 6 }, new Chain { mesh = "FrSkirtB", n = 4, seg = .170f, stiff = 30, gravity = 18, drag = 5 },
            new Chain { mesh = "FrSkirtS", n = 4, seg = .165f, stiff = 46, gravity = 18, drag = 6 }, new Chain { mesh = "FrSkirtS", n = 4, seg = .165f, stiff = 46, gravity = 18, drag = 6, flip = true }, new Chain { mesh = "FrBraid", n = 7, seg = .160f, stiff = 13, gravity = 19, drag = 3.4f } };
        static int Bones { get { int k = Links; foreach (var d in Defs) k += d.n; return k; } }
        static readonly Mesh[] bodies = new Mesh[2]; static readonly Mesh[] spears = new Mesh[4];
        static readonly Color[] Cloth = { new Color(.22f, .66f, 1f), new Color(1f, .19f, .17f) };          // as the devil's, a little lighter to make up for the shade
        /// <summary>Snow, ice and pale skin would burn out to plain white in the evening sun; this keeps their shapes.</summary>
        static readonly Color Shade = new Color(.70f, .75f, .80f);
        static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), HexId = Shader.PropertyToID("_Hex");
        /// <summary>Everything she makes is of this colour. Blue belongs to a team, cyan to somebody else.</summary>
        public static readonly Color Ice = new Color(.78f, .96f, .94f);
        /// <summary>How big the spear in her hand and in flight is.</summary>
        public const float SpearSize = .78f; const float HeadSize = 1.17f;          // as HEAD in m_frost.py

        Transform body, spear; Transform[] bone; SkinnedMeshRenderer skin; MeshFilter spearMesh; Material mat, spearMat; GameObject ring; bool flipped, wasGround, fresh = true; Vector3[][] at, old;
        float phase, yaw = 1, idle, flash, look, lean, run, air, fall, dip, dipV, flinch, flinchV, sway, swayV, hush, cheer, heat = 1, lastVy, toss, grow, wall, call, step, hold; Vector2 lastPos, lastVel; Vector3 palm;

        public override Vector3 Muzzle => spear.position;
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.13f, .085f, 0));
        public override Vector3 LampPos => palm;
        public override Color LampColor => Ice;
        public override float LampPower => .75f;
        /// <summary>The open hand of her living arm.</summary>
        public Vector3 FreeHand => bone[Hand + 1].TransformPoint(new Vector3(.12f, 0, 0));

        public override void Hurt() { flash = 1; flinchV += 9; }
        public override void Shoot() { toss = 1; grow = 0; swayV += 2.4f; }
        public override void Cast() => Raise();
        /// <summary>Pulls a wall out of the ground.</summary>
        public void Raise() { wall = 1; dipV -= 1.5f; }
        /// <summary>Calls the icicles down.</summary>
        public void Call() { call = 1; }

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
            Add("FrPelvis", false, p => One(Pelvis)); Add("FrChest", false, p => Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.03f, .12f, p.y)))); Add("FrHead", false, p => One(Head));
            Add("FrArmI", false, p => One(Arm)); Add("FrForeI", false, p => One(Fore)); Add("FrHandI", false, p => One(Hand)); Add("FrArm", true, p => One(Arm + 1)); Add("FrFore", true, p => One(Fore + 1)); Add("FrHand", true, p => One(Hand + 1));
            void Pair(string mesh, int b) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Pair("FrThigh", Thigh); Pair("FrShin", Shin); Pair("FrFoot", Foot);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity; int first = Links;
            foreach (var d in Defs) { int b0 = first; for (int i = 0; i < d.n; i++) bind[b0 + i] = Matrix4x4.Translate(new Vector3(0, d.seg * i, 0)); Add(d.mesh, d.flip, p => { float f = Mathf.Clamp(-p.y / d.seg - .5f, 0, d.n - 1); int i = Mathf.Min((int)f, d.n - 2); return Two(b0 + i, b0 + i + 1, f - i); }); first += d.n; }
            done = new Mesh { name = "Sorceress", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return done;
        }
        /// <summary>The spear of a rarity, pointing along +x, for her hand and for the ones that fly.</summary>
        public static Mesh SpearMesh(int k)
        {
            k = Mathf.Clamp(k, 0, 3); if (spears[k]) return spears[k]; var m = Object.Instantiate(Art.Mesh(k == 0 ? "FrSpear" : "FrSpear" + k)); var v = m.vertices; var n = m.normals; for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(-v[i].x, v[i].y, -v[i].z); n[i] = new Vector3(-n[i].x, n[i].y, -n[i].z); } m.vertices = v; m.normals = n; m.RecalculateBounds(); return spears[k] = m;
        }
        protected override void Build(int team)
        {
            mat = new Material(Art.Toon("frost" + team, .024f, 0, 0, Cloth[team])); mat.SetColor("_LineColor", new Color(.022f, .030f, .040f)); mat.SetFloat("_Lift", .06f); mat.SetFloat(RimId, .55f); mat.SetColor("_Tint", Shade); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false); bone = new Transform[Bones]; for (int i = 0; i < bone.Length; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            spear = new GameObject("spear").transform; spear.SetParent(body, false); spearMat = new Material(mat); spearMat.SetFloat("_Lift", .22f); spearMesh = spear.gameObject.AddComponent<MeshFilter>(); var r = spear.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = spearMat; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            at = new Vector3[Defs.Length][]; old = new Vector3[Defs.Length][]; for (int i = 0; i < Defs.Length; i++) { at[i] = new Vector3[Defs[i].n + 1]; old[i] = new Vector3[Defs[i].n + 1]; }
            ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(transform, false); ring.transform.localPosition = new Vector3(0, .95f, .5f); ring.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2); var m = ring.GetComponent<MeshFilter>().mesh; var col = new Color[m.vertexCount]; for (int i = 0; i < col.Length; i++) { col[i] = Color.Lerp(Art.Team[team], Color.white, .25f); col[i].a = .35f; } m.colors = col;
        }
        void OnDestroy() { if (mat) Destroy(mat); if (spearMat) Destroy(spearMat); }

        // ---- small tools, as in HeroView
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static void Spring(ref float x, ref float v, float to, float k, float damp, float dt) { v += ((to - x) * k - v * damp) * dt; x += v * dt; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        /// <summary>Turns a part so that it hangs along d and its front looks towards x.</summary>
        static Quaternion Hang(Vector3 d, Vector3 x) { var y = -d.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        void Set(int b, Vector3 p, Quaternion q) { if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } bone[b].localPosition = p; bone[b].localRotation = q; }
        static Vector3 Bend(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
        {
            var d = c - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .003f); d.Normalize(); c = a + d * L; float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); pole -= d * Vector3.Dot(pole, d); return a + d * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        }

        public override void Pose(in PlayerState p, float dt, bool celebrate)
        {
            if (!p.alive) { if (gameObject.activeSelf) gameObject.SetActive(false); return; }
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 4) { gameObject.SetActive(true); fresh = true; }
            dt = Mathf.Clamp(dt, 0, .05f); transform.position = new Vector3(pos.x, pos.y, 0); lastPos = pos; Vector2 vel = new Vector2(p.vel.x, p.vel.y); float dir = p.facing, rel = vel.x * dir, speed = Mathf.Abs(rel); bool ground = p.grounded; stepped = false; idle += dt;

            void Toward(ref float w, bool on, float up, float down) => w = Damp(w, on ? 1 : 0, on ? up : down, dt);
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .14f, .5f, 3f); flinchV += Mathf.Clamp(-lastVy * .08f, 0, 1.8f); } if (!ground && wasGround && vel.y > 5) dipV += 1.6f; wasGround = ground; lastVy = vel.y;
            Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground, 16, 18); Toward(ref hold, p.Held, 20, 8); fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 14, dt);
            flash = Mathf.MoveTowards(flash, 0, dt * 6); toss = Mathf.MoveTowards(toss, 0, dt * 3.6f); wall = Mathf.MoveTowards(wall, 0, dt * 1.9f); call = Mathf.MoveTowards(call, 0, dt * 1.0f); step = Mathf.Clamp01(p.frost / FrostTune.StepBody); if (toss < .45f) grow = Mathf.MoveTowards(grow, p.silence > 0 ? .8f : 1, dt * 4.5f);
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 210, 19, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref sway, ref swayV, 0, 120, 12, h); } dip = Mathf.Clamp(dip, -.26f, .08f); swayV += Mathf.Clamp((vel.x - lastVel.x) * dir, -4, 4) * -.14f; lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 13); if (fresh) yaw = dir; bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); }
            float raise = Ease(Mathf.Sin(Mathf.Clamp01(wall) * Mathf.PI) * 1.4f), sky = Ease(Mathf.Min((1 - call) * 7, call * 3.2f)) * (call > 0 ? 1 : 0), sweep = call > 0 ? Ease(((1 - call) - .34f) * 5) : 0;
            float faceTurn = Mathf.Lerp(90, 30, Mathf.Abs(yaw)) + sky * 14, face = faceTurn; var toWorld = Quaternion.Euler(0, face, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - face : face, 0);
            float up = Mathf.Sin(p.aim), aim = Mathf.Atan2(up, Mathf.Abs(Mathf.Cos(p.aim))) * Mathf.Rad2Deg; look = Damp(look, aim, 18, dt); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body
            float thrown = Ease(toss * 1.25f), wind = Ease((1 - Mathf.Abs(toss - .30f) * 5)) * .6f;

            // ---- hips and legs. She runs light and upright; in the air one knee is drawn up and the other leg trails
            float cycle = Mathf.Lerp(1.10f, 2.55f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } const float duty = .36f; float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4;
            float breathe = Mathf.Sin(idle * (1.5f + hush)), hipY = .845f + dip - hush * .05f - raise * .06f + breathe * .006f * (1 - run) + (Mathf.Cos(a2 + .9f) * .030f - .035f) * run; hipY = Mathf.Max(hipY, .48f);
            float straight = 3 + hush * 16 + run * Mathf.Clamp(rel * 1.05f, -12, 14) - air * 2 + fall * air * 9 + (p.wall != 0 && !ground ? -8 : 0) + step * 26; lean = Damp(lean, straight, 13, dt);
            float chestLean = lean + dip * -60 - flinch * 15 + sway * 6 - look * .14f + thrown * 15 - wind * 8 - raise * 11 - sky * (13 - sweep * 24) - cheer * 9;
            var hips = new Vector3(-.01f - thrown * -.03f, hipY, 0); float roll = Mathf.Sin(phase * Mathf.PI * 2) * run; var pelvis = Quaternion.Euler(roll * 4, roll * 10 + 5 * (1 - run), -(chestLean * .30f + fall * air * 4)); Set(Pelvis, hips, pelvis);
            Vector3 lead = Vector3.down; var legs = new Vector3[2];
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, z = s == 0 ? -.105f : .115f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .72f) * 95; } else { float t = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .31f; tip = Mathf.Lerp(62, -20, Ease(t)); }
                var go = new Vector3(x - .02f, .10f + y + tip * .0009f, z * .5f); var still = new Vector3(s == 0 ? .10f + thrown * .10f : -.13f - thrown * .06f, .10f, z); var o = Vector3.Lerp(still, go, Ease(run * 1.6f)); tip *= Ease(run * 1.6f);
                var rise = s == 0 ? new Vector3(-.20f, .13f, z) : new Vector3(.17f, .40f, z); var drop = s == 0 ? new Vector3(-.10f, .07f, z) : new Vector3(.13f, .20f, z); float k = fall * .5f + .5f; o = Vector3.Lerp(o, Vector3.Lerp(rise, drop, Ease(k)) + new Vector3(0, Mathf.Sin(idle * 2.1f + s * 2) * .012f, 0), air); tip = Mathf.Lerp(tip, Mathf.Lerp(s == 0 ? 58 : 30, 22, k), air); var q = Tilt(tip) * Quaternion.Euler(0, s == 0 ? 12 : -16, 0);
                var hip = hips + pelvis * new Vector3(0, -.03f, .074f * side); var knee = Bend(hip, ref o, .36f, .37f, new Vector3(1, .05f, .14f * side)); var fwd = new Vector3(1, 0, .12f * side); Set(Thigh + s, hip, Hang(knee - hip, fwd)); Set(Shin + s, knee, Hang(o - knee, fwd)); Set(Foot + s, o, q); legs[s] = (knee - hip).normalized; if (legs[s].x > lead.x) lead = legs[s];
            }

            // ---- chest and head
            float twist = 13 - roll * 9 - thrown * 34 + wind * 26 - raise * 4 + sky * 10; var chest = Quaternion.Euler(-roll * 3, twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .060f, 0); Set(Chest, spine, chest); Set(Waist, spine, Quaternion.Slerp(pelvis, chest, .35f)); float puff = 1 + breathe * .010f + raise * .02f; bone[Chest].localScale = new Vector3(puff, 1, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x, y, z);
            float seized = Mathf.Clamp01(Mathf.PerlinNoise(idle * 2.9f, 7.3f) * 3.2f - 1.75f) * hush, nod = -look * .60f + 4 + hush * 20 - flinch * 24 + breathe * 1.2f + run * 3 + thrown * 6 - raise * 8 - sky * (30 - sweep * 46) - cheer * 13 + step * 16 + seized * Mathf.Sin(idle * 61) * 14;
            var neck = On(-.018f, .425f, 0); var head = Quaternion.Euler(roll * -2 + hush * 7 + seized * 14 + cheer * 4, 16 * (1 - sky), 0) * Tilt(nod); Set(Head, neck, head); bone[Head].localScale = Vector3.one * HeadSize;      // her face is turned towards the camera a little

            // ---- the arm of ice follows the aim, the spear hovers over its palm
            float bob = Mathf.Sin(idle * 2.3f); var aimQ = flat * Quaternion.Euler(0, 0, look); var sh0 = On(.004f, .338f, -.156f); var sh1 = On(.004f, .338f, .156f); Vector3 To(float x, float y, float z) => On(x, y + .043f, z);          // To: where a hand goes, measured from the shoulders
            var near = sh0 + aimQ * new Vector3(Mathf.Lerp(.20f, .445f, thrown) - wind * .16f - sway * .02f, Mathf.Lerp(-.16f, .015f, thrown) + wind * .14f + bob * .008f, Mathf.Lerp(-.07f, .02f, thrown)) + new Vector3(0, Mathf.Sin(a2 + .3f) * .016f * run, 0); var nearQ = aimQ * Quaternion.Euler(-62 + thrown * 40, 0, 22 - thrown * 30 + wind * 26);
            var spot = near + aimQ * new Vector3(.16f, .150f + bob * .012f, -.03f); var spotQ = aimQ * Quaternion.Euler(idle * 40, 0, 0);
            void Reach(float k, Vector3 g, Quaternion q) { near = Vector3.Lerp(near, g, k); nearQ = Quaternion.Slerp(nearQ, q, k); spot = Vector3.Lerp(spot, near + q * new Vector3(.10f, .20f, 0), k); }
            Reach(raise * .8f, To(.30f, .10f + (1 - wall) * .34f, -.24f), Tilt(-40) * Quaternion.Euler(-70, 0, 0)); Reach(hush * .4f * (1 - thrown), To(.20f, .02f, -.20f), aimQ * Quaternion.Euler(-50, 0, -20)); Reach(sky * .85f, To(.16f, .02f, -.30f), Tilt(20) * Quaternion.Euler(-60, 0, 0)); Reach(step, To(-.26f, .10f, -.24f), Tilt(150)); Reach(cheer, To(.20f, .62f + bob * .02f, -.20f), Tilt(-72));
            // ---- the living hand: loose at her side, or weaving
            var far = To(.13f - roll * .20f, -.015f + breathe * .006f, .26f) + new Vector3(0, .02f * bob, 0); var farQ = flat * Tilt(38 - roll * 26 + breathe * 3) * Quaternion.Euler(58, 0, 0); void Free(float k, Vector3 g, Quaternion q) { far = Vector3.Lerp(far, g, k); farQ = Quaternion.Slerp(farQ, q, k); }
            Free(air * .8f, To(-.10f + fall * .06f, .22f + fall * .12f, .40f), Tilt(-10 - fall * 18) * Quaternion.Euler(70, -30, 0)); Free(thrown * .8f, To(-.18f, .12f, .32f), Tilt(100) * Quaternion.Euler(40, 0, 0)); Free(raise, To(.36f, .04f + (1 - wall) * .46f, .16f), Tilt(-52) * Quaternion.Euler(62, 0, 0));
            Free(sky, Vector3.Lerp(To(.06f, .74f, .17f), To(.42f, .16f, .12f), sweep), Quaternion.Slerp(Tilt(-84), Tilt(34), sweep) * Quaternion.Euler(40, 0, 0)); Free(step, To(-.24f, .06f, .24f), Tilt(150)); Free(cheer, To(.10f, .10f, .30f), Tilt(24) * Quaternion.Euler(60, 0, 0));
            for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; var sh = s == 0 ? sh0 : sh1; var wr = s == 0 ? near : far; var el = Bend(sh, ref wr, .235f, .225f, new Vector3(-.55f, -.60f + sky * s * .7f, .55f * side)); Set(Arm + s, sh, Hang(el - sh, Vector3.right)); Set(Fore + s, el, Hang(wr - el, Vector3.up + Vector3.right * .4f)); Set(Hand + s, wr, s == 0 ? nearQ : farQ); }
            if (flipped) { spot.z = -spot.z; spotQ = new Quaternion(-spotQ.x, -spotQ.y, spotQ.z, spotQ.w); } spear.localPosition = spot; spear.localRotation = spotQ; float size = Ease(grow) * (1 - step) * (1 - raise * .6f) * (1 - hold); bool shown = size > .02f; if (spear.gameObject.activeSelf != shown) spear.gameObject.SetActive(shown); spear.localScale = new Vector3(SpearSize * Mathf.Lerp(.25f, 1, size), SpearSize * size, SpearSize * size); palm = shown ? spear.position : bone[Hand].position; var kind = SpearMesh(p.weapon); if (spearMesh.sharedMesh != kind) spearMesh.sharedMesh = kind;

            // ---- cloth and braid follow on their own; the skirt gives way to the knees
            int b = Links; var wide = new Vector3(0, 0, .30f); float flare = air * (.10f + Mathf.Max(0, fall) * .5f);
            Root(0, ref b, On(-.080f, .345f, 0), new Vector3(-.16f - run * .10f - flare, -1, 0), dt, Vector3.left); Root(1, ref b, hips + pelvis * new Vector3(.098f, .035f, 0), Vector3.Lerp(new Vector3(.06f, -1, 0), lead + Vector3.right * .18f, .80f), dt); Root(2, ref b, hips + pelvis * new Vector3(-.082f, .035f, 0), new Vector3(-.16f - flare - run * .08f, -1, 0), dt, Vector3.left);
            Root(3, ref b, hips + pelvis * new Vector3(0, .035f, -.148f), Vector3.Lerp(Vector3.down, legs[0], .62f) - wide - new Vector3(flare * .3f, 0, 0), dt, new Vector3(.25f, 0, -1)); Root(4, ref b, hips + pelvis * new Vector3(0, .035f, .148f), Vector3.Lerp(Vector3.down, legs[1], .62f) + wide - new Vector3(flare * .3f, 0, 0), dt, new Vector3(.25f, 0, 1)); Root(5, ref b, neck + head * new Vector3(-.080f, .150f, 0) * HeadSize, new Vector3(-.30f - run * .2f, -1, -.10f), dt); fresh = false;

            // ---- material: cold light in the ice, hurt flash, spawn protection, and white frost while she takes shape again after her step
            heat = Damp(heat, 1 + raise * 1.5f + sky * 1.7f + thrown * .9f + cheer * .4f + step, 14, dt); mat.SetFloat(HeatId, heat); spearMat.SetFloat(HeatId, 1 + grow * .35f + bob * .08f); mat.SetFloat(HexId, hush); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); if (step > .01f) hurt = new Color(.86f, 1, .98f, Mathf.Max(hurt.a, step)); mat.SetColor(FlashId, hurt); body.localScale = new Vector3(1 + step * .55f, 1 - step * .30f, 1 + step * .2f);
            bool safe = p.shield > 0; mat.SetFloat(RimId, 1.0f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f);
        }

        /// <summary>One hanging chain: points in the world pulled by gravity, wind and their own stiffness.</summary>
        void Root(int k, ref int b, Vector3 root, Vector3 rest, float dt, Vector3? front = null)
        {
            var d = Defs[k]; var x = at[k]; var o = old[k]; var ahead = front ?? Vector3.right; if (flipped) { root.z = -root.z; rest.z = -rest.z; ahead.z = -ahead.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(ahead); float t = Mathf.Max(dt, .0005f);
            if (fresh) { x[0] = top; for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + rest * d.seg; System.Array.Copy(x, o, x.Length); }
            float keep = Mathf.Exp(-d.drag * t); o[0] = x[0] = top;
            for (int i = 1; i <= d.n; i++) { var v = (x[i] - o[i]) * keep; o[i] = x[i]; float stiff = d.stiff * Mathf.Lerp(2, .6f, i / (float)d.n); x[i] += v + (Vector3.down * d.gravity + new Vector3(Mathf.Sin(idle * 2.3f + i) * 1.7f, 0, Mathf.Cos(idle * 1.7f + i * .8f))) * (t * t); x[i] = Vector3.Lerp(x[i], x[i - 1] + rest * d.seg, 1 - Mathf.Exp(-stiff * t * .35f)); }
            if (k == 0 || k == 5) for (int i = 1; i <= d.n; i++) { var q = body.InverseTransformPoint(x[i]); float behind = root.x - (k == 0 ? .022f : .012f) * i; if (q.x > behind) { q.x = behind; x[i] = body.TransformPoint(q); } }          // cape and braid stay behind her back
            for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + (x[i] - x[i - 1]).normalized * d.seg;
            if (wasGround) for (int i = 1; i <= d.n; i++) x[i].y = Mathf.Max(x[i].y, transform.position.y + .04f);
            for (int i = 0; i < d.n; i++, b++) { bone[b].position = x[i]; bone[b].rotation = Hang(x[i + 1] - x[i], fwd); }
        }
    }
}
