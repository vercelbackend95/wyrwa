using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The Agent, animated in code like the others: one skinned mesh, poses worked out facing right with the near side towards the camera. The rifle is a part of its own: it points exactly where he aims,
    /// and both hands go to it. For the knife and the needle the near hand lets go of it.</summary>
    public sealed class AgentView : HeroBody
    {
        // Bones. Pairs: near (camera side) first, far second. Then the loose end of the scarf
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Arm = 4, Fore = 6, Hand = 8, Thigh = 10, Shin = 12, Foot = 14, Links = 16, Scarf = 5, Bones = Links + Scarf; const float Seg = .118f;
        static readonly Mesh[] bodies = new Mesh[2]; static readonly Dictionary<string, Mesh> things = new Dictionary<string, Mesh>();
        static readonly Color[] Cloth = { new Color(.16f, .52f, .92f), new Color(.92f, .15f, .13f) };
        static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), HexId = Shader.PropertyToID("_Hex");
        /// <summary>The colour of the medicine: clean green, no team, no poison.</summary>
        public static readonly Color Cure = new Color(.48f, 1f, .66f);
        const float Size = 1.08f, HeadSize = 1.12f, Upper = .255f, Lower = .245f; static readonly float[] Barrel = { .610f, .650f, .690f, .730f };       // of the rifle, his head and his arms; how far the muzzle is from the grip

        Transform body, rifle, blade, pen; Transform[] bone; SkinnedMeshRenderer skin; MeshFilter rifleMesh; Material mat; GameObject ring; bool flipped, wasGround, fresh = true; readonly Vector3[] at = new Vector3[Scarf + 1], old = new Vector3[Scarf + 1];
        float phase, yaw = 1, idle, flash, look, lean, run, air, fall, dip, dipV, flinch, flinchV, rec, recV, climb, climbV, hush, cheer, heat = 1, lastVy, load, hold, stab, dose, slide, flare; Vector2 lastPos, lastVel; int kind;

        public override Vector3 Muzzle => rifle.TransformPoint(new Vector3(Barrel[kind], .086f, 0));
        /// <summary>The mouth of the launcher, the place where cartridge cases come out, and the point of the knife.</summary>
        public Vector3 Tube => rifle.TransformPoint(new Vector3(.43f, .026f, 0));
        public Vector3 Port => rifle.TransformPoint(new Vector3(.04f, .095f, -.03f));
        public Vector3 Point => blade.TransformPoint(new Vector3(0, .27f, 0));
        public Vector3 Wound => pen.TransformPoint(new Vector3(0, -.10f, 0));
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.15f, .11f, 0));
        public override Vector3 LampPos => rifle.TransformPoint(new Vector3(.36f, .09f, 0));
        public override Color LampColor => new Color(1, .93f, .80f);
        public override float LampPower => .85f + flare * .8f;
        /// <summary>1 in the moment in which the knife shoots forward, for the streak behind it.</summary>
        public float Thrust { get; private set; }

        public override void Hurt() { flash = 1; flinchV += 7; }
        public override void Shoot() { recV += 3.2f; climbV += 26; flare = 1; }
        /// <summary>The launcher goes off: a hard kick, then his free hand pushes in a new grenade.</summary>
        public override void Cast() { recV += 9; climbV += 190; flinchV += 4; load = 1; flare = 1; }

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
            Add("AgPelvis", false, p => One(Pelvis)); Add("AgChest", false, p => Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.04f, .08f, p.y)))); Add("AgHead", false, p => One(Head)); Add("AgThighN", false, p => One(Thigh)); Add("AgThighF", true, p => One(Thigh + 1));
            foreach (var (mesh, b) in new[] { ("AgArm", Arm), ("AgFore", Fore), ("AgHand", Hand), ("AgShin", Shin), ("AgFoot", Foot) }) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Add("AgScarf", false, p => { float f = Mathf.Clamp(-p.y / Seg - .5f, 0, Scarf - 1); int i = Mathf.Min((int)f, Scarf - 2); return Two(Links + i, Links + i + 1, f - i); });
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < Bones; i++) bind[i] = i < Links ? Matrix4x4.identity : Matrix4x4.Translate(new Vector3(0, Seg * (i - Links), 0));
            done = new Mesh { name = "Agent", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return done;
        }
        /// <summary>A thing he uses, turned so that it points along +x (the knife and the needle: stand along y).</summary>
        public static Mesh Thing(string name)
        {
            if (things.TryGetValue(name, out var m) && m) return m; m = Object.Instantiate(Art.Mesh(name)); var v = m.vertices; var n = m.normals; for (int i = 0; i < v.Length; i++) { v[i] = new Vector3(-v[i].x, v[i].y, -v[i].z); n[i] = new Vector3(-n[i].x, n[i].y, -n[i].z); } m.vertices = v; m.normals = n; m.RecalculateBounds(); return things[name] = m;
        }
        public static Mesh RifleMesh(int k) { k = Mathf.Clamp(k, 0, 3); return Thing(k == 0 ? "AgRifle" : "AgRifle" + k); }
        Transform Held(string name, Mesh mesh)
        {
            var g = new GameObject(name); g.transform.SetParent(body, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g.transform;
        }
        protected override void Build(int team)
        {
            mat = new Material(Art.Toon("agent" + team, .022f, 0, 0, Cloth[team])); mat.SetColor("_LineColor", new Color(.020f, .022f, .024f)); mat.SetFloat("_Lift", .10f); mat.SetFloat(RimId, .8f); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false); bone = new Transform[Bones]; for (int i = 0; i < Bones; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            rifle = Held("rifle", RifleMesh(0)); rifleMesh = rifle.gameObject.GetComponent<MeshFilter>(); rifle.localScale = Vector3.one * Size; blade = Held("knife", Thing("AgKnife")); blade.localScale = Vector3.one * 1.25f; pen = Held("needle", Thing("AgNeedle")); pen.localScale = Vector3.one * 1.25f; blade.gameObject.SetActive(false); pen.gameObject.SetActive(false);
            ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(transform, false); ring.transform.localPosition = new Vector3(0, .95f, .5f); ring.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2); var m = ring.GetComponent<MeshFilter>().mesh; var col = new Color[m.vertexCount]; for (int i = 0; i < col.Length; i++) { col[i] = Color.Lerp(Art.Team[team], Color.white, .25f); col[i].a = .35f; } m.colors = col;
        }
        void OnDestroy() { if (mat) Destroy(mat); }

        // ---- small tools, as in HeroView
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static void Spring(ref float x, ref float v, float to, float k, float damp, float dt) { v += ((to - x) * k - v * damp) * dt; x += v * dt; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        /// <summary>Turns a part so that it hangs along d and its front looks towards x.</summary>
        static Quaternion Hang(Vector3 d, Vector3 x) { var y = -d.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        /// <summary>A fist round a rod: which way the rod goes past the thumb, and where the knuckles point.</summary>
        static Quaternion Fist(Vector3 rod, Vector3 knuckles) { var y = rod.normalized; knuckles -= y * Vector3.Dot(knuckles, y); knuckles.Normalize(); return Quaternion.LookRotation(Vector3.Cross(knuckles, y), y); }
        static Vector3 Palm(int s) => new Vector3(.072f, 0, s == 0 ? .026f : -.026f);
        void Set(int b, Vector3 p, Quaternion q) => Place(bone[b], p, q);
        void Place(Transform t, Vector3 p, Quaternion q) { if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } t.localPosition = p; t.localRotation = q; }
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
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .15f, .5f, 3.2f); climbV -= Mathf.Clamp(-lastVy * 3, 0, 50); } if (!ground && wasGround && vel.y > 5) dipV += 1.6f; wasGround = ground; lastVy = vel.y;
            Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground, 16, 18); Toward(ref hold, p.Held, 20, 8); Toward(ref stab, p.knife > 0, 55, 14); bool prick = AgentRules.Injecting(p); Toward(ref dose, prick, 22, 11); fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 14, dt);
            flash = Mathf.MoveTowards(flash, 0, dt * 6); load = Mathf.MoveTowards(load, 0, dt * 1.15f); flare = Mathf.MoveTowards(flare, 0, dt * 12);
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 210, 19, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref rec, ref recV, 0, 420, 30, h); Spring(ref climb, ref climbV, 0, 260, 24, h); } dip = Mathf.Clamp(dip, -.28f, .08f); rec = Mathf.Clamp(rec, -.03f, .16f); climb = Mathf.Clamp(climb, -10, 26); lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 14); if (fresh) yaw = dir; bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); }
            float face = Mathf.Lerp(90, 30, Mathf.Abs(yaw)); var toWorld = Quaternion.Euler(0, face, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - face : face, 0); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body
            float Up(float a) => Mathf.Atan2(Mathf.Sin(a), Mathf.Abs(Mathf.Cos(a))) * Mathf.Rad2Deg; look = Damp(look, Up(p.aim), 22, dt);
            // the thrust: drawn back, straight out along its way, back again
            float gone = p.knife > 0 ? 1 - p.knife / AgentTune.KnifeTime : 1, cut = Ease((gone - .08f) * 5.5f) * (1 - .45f * Ease((gone - .62f) * 2.6f)), lunge = stab * cut; Thrust = p.knife > 0 ? Mathf.Clamp01(1 - Mathf.Abs(gone - .22f) * 5) : 0; if (p.knife > 0) slide = Up(p.knifeAim);
            float since = AgentTune.HealTime - p.mend, press = prick ? Ease((since - .16f) * 9) : 1;

            // ---- hips and legs: a soldier's run, low and heavy; standing he has one foot in front
            float cycle = Mathf.Lerp(1.05f, 2.45f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } const float duty = .38f; float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4;
            float breathe = Mathf.Sin(idle * (1.7f + hush)), hipY = .815f + dip - hush * .07f - lunge * .13f - dose * .04f + breathe * .006f * (1 - run) + (Mathf.Cos(a2 + .9f) * .034f - .045f) * run; hipY = Mathf.Max(hipY, .46f);
            float straight = 7 + hush * 14 + run * Mathf.Clamp(rel * 1.3f, -10, 15) - air * 1 + fall * air * 9 + (p.wall != 0 && !ground ? -8 : 0) + lunge * 17; lean = Damp(lean, straight, 15, dt);
            float chestLean = lean + dip * -55 - flinch * 13 - rec * 45 - look * .20f + dose * 12 - cheer * 10; var hips = new Vector3(lunge * .06f - rec * .10f, hipY, 0); float roll = Mathf.Sin(phase * Mathf.PI * 2) * run; var pelvis = Quaternion.Euler(roll * 4, roll * 9 + 12 * (1 - run), -(chestLean * .32f + fall * air * 4)); Set(Pelvis, hips, pelvis);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, z = s == 0 ? -.125f : .135f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .72f) * 95; } else { float t = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .29f; tip = Mathf.Lerp(62, -20, Ease(t)); }
                var go = new Vector3(x - .02f, .10f + y + tip * .0009f, z * .6f); var still = new Vector3(s == 0 ? -.17f : .17f, .10f, z); var o = Vector3.Lerp(still, go, Ease(run * 1.6f)); tip *= Ease(run * 1.6f);
                var rise = s == 0 ? new Vector3(-.22f, .15f, z) : new Vector3(.18f, .38f, z); var drop = s == 0 ? new Vector3(-.10f, .08f, z) : new Vector3(.14f, .20f, z); float k = fall * .5f + .5f; o = Vector3.Lerp(o, Vector3.Lerp(rise, drop, Ease(k)) + new Vector3(0, Mathf.Sin(idle * 2.1f + s * 2) * .012f, 0), air); tip = Mathf.Lerp(tip, Mathf.Lerp(s == 0 ? 55 : 26, 20, k), air);
                o = Vector3.Lerp(o, s == 0 ? new Vector3(.40f, .10f + air * .12f, z) : new Vector3(-.42f, .13f + air * .08f, z), lunge); tip = Mathf.Lerp(tip, s == 0 ? -6 : 48, lunge); var q = Tilt(tip) * Quaternion.Euler(0, s == 0 ? 16 : -14, 0);
                var hip = hips + pelvis * new Vector3(0, -.03f, .088f * side); var knee = Bend(hip, ref o, .36f, .37f, new Vector3(1, .05f, .22f * side)); var fwd = new Vector3(1, 0, .16f * side); Set(Thigh + s, hip, Hang(knee - hip, fwd)); Set(Shin + s, knee, Hang(o - knee, fwd)); Set(Foot + s, o, q);
            }

            // ---- chest and head. Shoulder to the rifle: the far one in front; the thrust turns him round
            float twist = 25 - roll * 6 - lunge * 62 - load * 6 + dose * 10; var chest = Quaternion.Euler(-roll * 3, twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .060f, 0); Set(Chest, spine, chest); Set(Waist, spine, Quaternion.Slerp(pelvis, chest, .35f)); float puff = 1 + breathe * .010f; bone[Chest].localScale = new Vector3(puff, 1, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x, y, z);
            float seized = Mathf.Clamp01(Mathf.PerlinNoise(idle * 2.9f, 7.3f) * 3.2f - 1.75f) * hush, nod = -look * .62f + 3 + hush * 22 - flinch * 20 + breathe * 1.0f + run * 2 + dose * 16 + rec * 30 - cheer * 14 + seized * Mathf.Sin(idle * 61) * 14;
            var neck = On(-.004f, .455f, 0); Set(Head, neck, Quaternion.Euler(roll * -2 + hush * 7 + seized * 14 - 5 * (1 - stab), 8 - dose * 14, 0) * Tilt(nod)); bone[Head].localScale = Vector3.one * HeadSize;

            // ---- the rifle turns round his shoulder. While one hand is busy it hangs from the other with its muzzle down
            float free = Mathf.Max(stab, dose), aimed = Mathf.Lerp(look + climb, 78, cheer); aimed = Mathf.Lerp(aimed, -48, hush * .45f); var aimQ = flat * Quaternion.Euler(0, 0, aimed); var pivot = On(.02f, .340f, -.125f);
            var grip = pivot + aimQ * new Vector3(.165f - rec * .55f, -.075f + Mathf.Sin(idle * 1.7f) * .003f, 0) + new Vector3(0, Mathf.Sin(a2 + .3f) * .012f * run, 0); var low = Tilt(38) * Quaternion.Euler(0, -26, 0); grip = Vector3.Lerp(grip, On(.10f, .12f, .10f), free); var gunQ = Quaternion.Slerp(aimQ, low, free); gunQ = Quaternion.Slerp(gunQ, gunQ * Quaternion.Euler(-24, 0, 0), Ease(load * 3) * Ease((1 - load) * 5));
            if (cheer > .01f) grip = Vector3.Lerp(grip, On(.10f, .70f + Mathf.Sin(idle * 9) * .035f, -.27f), cheer);
            Place(rifle, grip, gunQ); kind = Mathf.Clamp(p.weapon, 0, 3); var mesh = RifleMesh(kind); if (rifleMesh.sharedMesh != mesh) rifleMesh.sharedMesh = mesh;

            // ---- hands
            var sh0 = On(.0f, .360f, -.196f); var sh1 = On(.0f, .360f, .196f); var q0 = gunQ * Fist(new Vector3(-.25f, 1, 0), new Vector3(1, .10f, .10f)); var w0 = grip + gunQ * new Vector3(-.004f, .002f, 0) * Size - q0 * Palm(0);
            var q1 = gunQ * Fist(new Vector3(1, 0, .30f), new Vector3(.45f, .62f, -.62f)); var w1 = grip + gunQ * new Vector3(.285f, .020f, 0) * Size - q1 * Palm(1);
            // a new grenade from the strap into the tube
            float fetch = load > 0 ? Ease(Mathf.Min((1 - load - .16f) * 6, (load - .10f) * 5)) : 0; if (fetch > 0) { w1 = Vector3.Lerp(w1, On(.21f, .24f, .03f), fetch); q1 = Quaternion.Slerp(q1, chest * Fist(new Vector3(.2f, 1, 0), new Vector3(.3f, 0, -1)), fetch); }
            var knifeQ = flat * Quaternion.Euler(0, 0, slide); if (stab > .01f)
            {   // thumb side forward; the arm winds up behind his ribs and shoots out
                var qk = knifeQ * Fist(new Vector3(1, .02f, 0), new Vector3(.25f, -1, .15f)); var back = On(-.14f, .24f, -.27f); var far = pivot + knifeQ * new Vector3(.50f, -.05f, 0); w0 = Vector3.Lerp(w0, Vector3.Lerp(back, far, cut), stab); q0 = Quaternion.Slerp(q0, qk, stab);
            }
            if (dose > .01f)
            {   // into the thigh, from in front and above
                var into = hips + pelvis * new Vector3(.10f, -.14f, -.14f); var from = new Vector3(.62f, .70f, -.36f).normalized; var qd = Fist(from, new Vector3(.4f, -.6f, .5f)); var rod = into + from * Mathf.Lerp(.36f, .135f, press); w0 = Vector3.Lerp(w0, rod - qd * Palm(0), dose); q0 = Quaternion.Slerp(q0, qd, dose);
            }
            if (cheer > .01f) { w1 = Vector3.Lerp(w1, On(.05f, .05f, .34f), cheer); q1 = Quaternion.Slerp(q1, chest * Fist(new Vector3(.2f, 0, 1), new Vector3(.7f, -.6f, -.3f)), cheer); }
            w0 = Vector3.Lerp(w0, On(.16f, .02f, -.26f), hold); w1 = Vector3.Lerp(w1, On(.18f, .06f, .24f), hold);
            for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; var sh = s == 0 ? sh0 : sh1; var wr = s == 0 ? w0 : w1; var el = Bend(sh, ref wr, Upper, Lower, s == 0 ? new Vector3(-.5f, -.75f, -.75f) : new Vector3(-.1f, -1, .45f)); Set(Arm + s, sh, Hang(el - sh, Vector3.right)); Set(Fore + s, el, Hang(wr - el, Vector3.up + Vector3.right * .4f)); Set(Hand + s, wr, s == 0 ? q0 : q1); if (s == 0) { Place(blade, wr + q0 * Palm(0), q0); Place(pen, wr + q0 * Palm(0), q0); } }
            void Show(Transform t, bool on) { if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); } Show(blade, stab > .25f); Show(pen, dose > .30f && stab <= .25f);

            Tail(On(-.085f, .425f, .055f), new Vector3(-.55f - run * .5f - air * .3f, -1 + Mathf.Max(0, fall) * air * .9f, .10f), dt); fresh = false;

            // ---- material: hurt flash, spawn protection, and a green breath while the medicine works
            heat = Damp(heat, 1 + flare * .5f, 14, dt); mat.SetFloat(HeatId, heat); mat.SetFloat(HexId, hush); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); if (p.mend > 0 && !prick) { float glow = .07f + .05f * Mathf.Sin(idle * 9); if (glow > hurt.a) hurt = new Color(Cure.r, Cure.g, Cure.b, glow * Mathf.Clamp01(p.mend * 4)); } mat.SetColor(FlashId, hurt);
            bool safe = p.shield > 0; mat.SetFloat(RimId, .8f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f);
        }

        /// <summary>The loose end of the scarf: points in the world pulled by gravity, wind and their own stiffness. It stays behind his back.</summary>
        void Tail(Vector3 root, Vector3 rest, float dt)
        {
            float back = root.x; if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(Vector3.left); float t = Mathf.Max(dt, .0005f);
            if (fresh) { at[0] = top; for (int i = 1; i <= Scarf; i++) at[i] = at[i - 1] + rest * Seg; System.Array.Copy(at, old, at.Length); }
            float keep = Mathf.Exp(-3.6f * t); old[0] = at[0] = top;
            for (int i = 1; i <= Scarf; i++) { var v = (at[i] - old[i]) * keep; old[i] = at[i]; at[i] += v + (Vector3.down * 13 + new Vector3(Mathf.Sin(idle * 2.3f + i) * 2.2f, 0, Mathf.Cos(idle * 1.7f + i * .8f))) * (t * t); at[i] = Vector3.Lerp(at[i], at[i - 1] + rest * Seg, 1 - Mathf.Exp(-15 * Mathf.Lerp(2, .6f, i / (float)Scarf) * t * .35f)); }
            for (int i = 1; i <= Scarf; i++) { var q = body.InverseTransformPoint(at[i]); float behind = back - .11f - .020f * i; if (q.x > behind) { q.x = behind; at[i] = body.TransformPoint(q); } }
            for (int i = 1; i <= Scarf; i++) at[i] = at[i - 1] + (at[i] - at[i - 1]).normalized * Seg;
            for (int i = 0; i < Scarf; i++) { bone[Links + i].position = at[i]; bone[Links + i].rotation = Hang(at[i + 1] - at[i], fwd); }
        }
    }
}
