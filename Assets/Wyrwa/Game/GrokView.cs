using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Grok the Hooker, animated in code like the devil: one skinned mesh, poses worked out facing right with the near arm towards the camera, a mirrored mesh when he faces left.
    /// Heavy and slow in the hips, a belly that follows late, the nail shotgun in the near hand and the hook on its chain in the far one.</summary>
    public sealed class GrokView : HeroBody
    {
        // Bones. Pairs: near (camera side) first, far second. Chains: the carried hook, the cleaver on his belt, the rag on the pack, the skirt of the apron.
        const int Pelvis = 0, Chest = 1, Waist = 2, Belly = 3, Head = 4, Jaw = 5, Pack = 6, Arm = 7, Fore = 9, Hand = 11, Thigh = 13, Shin = 15, Boot = 17, Links = 19;
        struct ChainDef { public string mesh; public int n; public float seg, last, stiff, gravity, drag; public float Len(int i) => last > 0 && i == n - 1 ? last : seg; }
        const float LinkGap = .098f;
        static readonly ChainDef[] Defs = { new ChainDef { mesh = null, n = 5, seg = LinkGap, last = .40f, stiff = 3, gravity = 30, drag = 2.2f }, new ChainDef { mesh = "GDangle", n = 3, seg = .105f, stiff = 9, gravity = 30, drag = 2.5f }, new ChainDef { mesh = "GRag", n = 3, seg = .11f, stiff = 18, gravity = 15, drag = 4.5f }, new ChainDef { mesh = "GApron", n = 3, seg = .115f, stiff = 26, gravity = 24, drag = 5 } };
        static int Bones { get { int k = Links; foreach (var d in Defs) k += d.n; return k; } }
        static readonly Vector3 Gut = new Vector3(.16f, .17f, 0); const float HeadSize = 1.0f;
        static readonly Mesh[] bodies = new Mesh[2]; static readonly Dictionary<Mesh, Mesh> mirrored = new Dictionary<Mesh, Mesh>();

        Transform body, gun; Transform[] bone; SkinnedMeshRenderer skin; MeshFilter gunMesh; Material mat, gunMat; GameObject ring; int shownWeapon = -1; bool flipped, wasGround, fresh = true; Vector3[][] at, old;
        float phase, yaw = 1, idle, flash, recoil, look, lean, run, air, fall, dip, dipV, flinch, flinchV, sway, swayV, gut, gutV, gutX, gutXV, reek, out_, haul, maw, cast, shot, hush, cheer, lastVy, faceTurn, clap, near_, load; Vector2 lastPos, lastVel; int bites; Quaternion toWorld = Quaternion.identity;
        static readonly int FlashId = Shader.PropertyToID("_Flash"), RimId = Shader.PropertyToID("_Rim"), HexId = Shader.PropertyToID("_Hex");
        static readonly Color[] Cloth = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };

        /// <summary>Where the hook is while it flies; set by GrokStage, so the arm points at it.</summary>
        [System.NonSerialized] public Vector2 hookAt;
        /// <summary>How far his arms are up, 0..1: the stench comes out from under them.</summary>
        public float Reek => reek;
        public override Vector3 Muzzle => gun.TransformPoint(new Vector3(.68f, .08f, 0));
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.19f, .03f, 0));
        public override Vector3 LampPos => bone[Head].TransformPoint(new Vector3(.25f, .02f, 0));
        /// <summary>A dull lantern yellow, which turns sickly while he stinks. Not green: that would look like a pickup.</summary>
        public override Color LampColor => Color.Lerp(new Color(1, .74f, .44f), new Color(.78f, .92f, .36f), reek);
        public override float LampPower => .85f;
        /// <summary>Between the fingers of the hand that holds the chain, and the two armpits.</summary>
        public Vector3 Fist => bone[Hand + 1].TransformPoint(new Vector3(.10f, 0, 0));
        public Vector3 Armpit(int side) => bone[Chest].TransformPoint(new Vector3(.04f, .36f, (side == 0 ? -.33f : .33f) * (flipped ? -1 : 1)));

        public override void Hurt() { flash = 1; flinchV += 7; gutV += 1.2f; }
        public override void Shoot() { recoil = 1; load = 1; shot = .75f; swayV -= 2.2f; gutXV -= 3.0f; gutV += 1.4f; }
        /// <summary>Hurls the hook with the far hand.</summary>
        public override void Cast() { cast = 1; swayV += 1.6f; gutXV += 1.8f; }
        /// <summary>The teeth have just closed.</summary>
        public void Chomp() { clap = 1; bites++; gutV -= 1.5f; }
        /// <summary>The chain has gone tight.</summary>
        public void Jerk(float k) { swayV += k; gutXV += k * 1.5f; }

        // ---- building
        static Mesh BodyMesh(bool mirror)
        {
            ref var done = ref bodies[mirror ? 1 : 0]; if (done) return done;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u0 = new List<Vector2>(); var u1 = new List<Vector2>(); var rest = new List<Vector4>(); var w = new List<BoneWeight>(); var t = new List<int>(); float seed = 0;
            void Add(string mesh, bool flip, System.Func<Vector3, BoneWeight> weight, System.Func<Vector3, Vector3> turn = null, Vector3 move = default)
            {
                var m = Art.Mesh(mesh); int k = v.Count; flip ^= mirror; float z = flip ? -1 : 1; var mv = m.vertices; var mn = m.normals; seed += 1.7f; Vector3 T(Vector3 q) { q = new Vector3(-q.x, q.y, -q.z); return turn == null ? q : turn(q); }      // models arrive turned by half a turn
                foreach (var q in mv) { var p = T(q) + move; w.Add(weight(p)); rest.Add(new Vector4(p.x + seed, p.y, p.z, 2)); v.Add(new Vector3(p.x, p.y, p.z * z)); }
                foreach (var q in mn) { var p = T(q); n.Add(new Vector3(p.x, p.y, p.z * z)); } c.AddRange(m.colors); u0.AddRange(m.uv); u1.AddRange(m.uv2); var mt = m.triangles; for (int i = 0; i < mt.Length; i += 3) { t.Add(k + mt[i]); t.Add(k + mt[flip ? i + 2 : i + 1]); t.Add(k + mt[flip ? i + 1 : i + 2]); }
            }
            BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1 }; BoneWeight Two(int a, int b, float f) => f <= .001f ? One(a) : f >= .999f ? One(b) : new BoneWeight { boneIndex0 = a, weight0 = 1 - f, boneIndex1 = b, weight1 = f };
            // The torso: its lower edge follows the hips, the belly in front hangs on a bone of its own and arrives late
            BoneWeight Trunk(Vector3 p)
            {
                if (p.y < .06f) return Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.09f, .06f, p.y)));
                float soft = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.02f, .24f, p.x)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, .14f, p.y)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.40f, .24f, p.y)); return Two(Chest, Belly, soft);
            }
            Add("GPelvis", false, p => One(Pelvis)); Add("GTorso", false, Trunk); Add("GPack", false, p => One(Pack)); Add("GHead", false, p => One(Head)); Add("GJaw", false, p => One(Jaw));
            void Pair(string mesh, int b) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Pair("GArm", Arm); Add("GFore", false, p => One(Fore)); Add("GFore2", true, p => One(Fore + 1)); Add("GHand", false, p => One(Hand)); Add("GHand2", true, p => One(Hand + 1));      // rags near the camera, a chain mail glove on the hook
            Pair("GThigh", Thigh); Pair("GShin", Shin); Pair("GBoot", Boot);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity; bind[Belly] = Matrix4x4.Translate(-Gut); int first = Links;
            foreach (var d in Defs)
            {
                int b0 = first; for (int i = 0; i < d.n; i++) bind[b0 + i] = Matrix4x4.Translate(new Vector3(0, d.seg * i, 0)); first += d.n;
                if (d.mesh != null) { Add(d.mesh, false, p => { float f = Mathf.Clamp(-p.y / d.seg - .5f, 0, d.n - 1); int i = Mathf.Min((int)f, d.n - 2); return Two(b0 + i, b0 + i + 1, f - i); }); continue; }
                for (int i = 0; i < d.n - 1; i++) { int b = b0 + i; bool odd = i % 2 == 1; Add("GLink", false, p => One(b), q => odd ? new Vector3(-q.z, -q.x, q.y) : new Vector3(q.y, -q.x, q.z), new Vector3(0, -d.seg * (i + .5f), 0)); }          // links are modelled lying, here they hang
                Add("GHook", false, p => One(b0 + d.n - 1), q => new Vector3(q.y, -q.x, q.z), new Vector3(0, -d.seg * (d.n - 1) - .03f, 0));
            }
            done = new Mesh { name = "Grok", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return done;
        }
        static Mesh Mirror(Mesh m)
        {
            if (mirrored.TryGetValue(m, out var r) && r) return r; r = Instantiate(m); var v = r.vertices; var n = r.normals; var t = r.triangles; for (int i = 0; i < v.Length; i++) { v[i].z = -v[i].z; n[i].z = -n[i].z; } for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); r.vertices = v; r.normals = n; r.triangles = t; return mirrored[m] = r;
        }
        protected override void Build(int team)
        {
            mat = new Material(Art.Toon("grok" + team, .024f, 0, 0, Cloth[team])); mat.SetColor("_LineColor", new Color(.035f, .022f, .028f)); mat.SetFloat("_Lift", .05f); mat.SetFloat(RimId, .6f); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false); bone = new Transform[Bones]; for (int i = 0; i < bone.Length; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            gun = new GameObject("gun").transform; gun.SetParent(body, false); gunMat = new Material(mat); gunMat.SetFloat("_Lift", .05f); gunMat.SetFloat(RimId, .5f); var g = Art.Make("GShotgun", gunMat, gun); gunMesh = g.GetComponent<MeshFilter>();
            at = new Vector3[Defs.Length][]; old = new Vector3[Defs.Length][]; for (int i = 0; i < Defs.Length; i++) { at[i] = new Vector3[Defs[i].n + 1]; old[i] = new Vector3[Defs[i].n + 1]; }
            ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(transform, false); ring.transform.localPosition = new Vector3(0, .95f, .5f); ring.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2); var m = ring.GetComponent<MeshFilter>().mesh; var col = new Color[m.vertexCount]; for (int i = 0; i < col.Length; i++) { col[i] = Color.Lerp(Art.Team[team], Color.white, .25f); col[i].a = .35f; } m.colors = col;
        }
        void OnDestroy() { if (mat) Destroy(mat); if (gunMat) Destroy(gunMat); }

        // ---- small tools
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static void Spring(ref float x, ref float v, float to, float k, float damp, float dt) { v += ((to - x) * k - v * damp) * dt; x += v * dt; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        static Quaternion Hang(Vector3 d, Vector3 x) { var y = -d.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        void Set(int b, Vector3 p, Quaternion q) { if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } bone[b].localPosition = p; bone[b].localRotation = q; }
        static Vector3 Bend(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
        {
            var d = c - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .003f); d.Normalize(); c = a + d * L; float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); pole -= d * Vector3.Dot(pole, d); return a + d * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        }

        public override void Pose(in PlayerState p, float dt, bool celebrate)
        {
            if (!p.alive) { if (gameObject.activeSelf) gameObject.SetActive(false); return; }
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 16) { gameObject.SetActive(true); fresh = true; }
            dt = Mathf.Clamp(dt, 0, .05f); transform.position = new Vector3(pos.x, pos.y, 0); lastPos = pos; Vector2 vel = new Vector2(p.vel.x, p.vel.y); float dir = p.facing, rel = vel.x * dir, speed = Mathf.Abs(rel); bool ground = p.grounded || p.maw > 0 && Mathf.Abs(vel.y) < 1; stepped = false; idle += dt;

            // What he is doing, as soft weights
            void Toward(ref float w, bool on, float up, float down) => w = Damp(w, on ? 1 : 0, on ? up : down, dt);
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .19f, .7f, 3.8f); gutV -= Mathf.Clamp(-lastVy * .30f, 1, 5); flinchV += Mathf.Clamp(-lastVy * .10f, 0, 2.2f); } if (!ground && wasGround && vel.y > 5) { dipV += 1.4f; gutV -= 2; } wasGround = ground; lastVy = vel.y;
            shot = Mathf.Max(0, shot - dt); Toward(ref reek, p.reek, 13, 9); Toward(ref out_, p.hook != 0, 30, 9); Toward(ref haul, p.hook == 2, 20, 8); Toward(ref maw, p.maw > 0, 24, 9); Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground, 18, 20);
            fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 13, dt); flash = Mathf.MoveTowards(flash, 0, dt * 6); recoil = Mathf.MoveTowards(recoil, 0, dt * 3.6f); load = Mathf.MoveTowards(load, 0, dt * 1.45f); cast = Mathf.MoveTowards(cast, 0, dt * 4.5f); clap = Mathf.MoveTowards(clap, 0, dt * 6);
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 190, 18, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref sway, ref swayV, 0, 110, 11, h); Spring(ref gut, ref gutV, 0, 260, 9, h); Spring(ref gutX, ref gutXV, 0, 230, 9, h); }
            dip = Mathf.Clamp(dip, -.24f, .06f); gut = Mathf.Clamp(gut, -.075f, .06f); gutX = Mathf.Clamp(gutX, -.05f, .05f); float jolt = Mathf.Clamp((vel.x - lastVel.x) * dir, -4, 4); swayV += jolt * -.18f; gutXV -= jolt * .20f; lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 11); bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); shownWeapon = -1; }
            faceTurn = Mathf.Lerp(Mathf.Lerp(90, 27, Mathf.Abs(yaw)), 36, reek * (1 - maw)); faceTurn = Mathf.Lerp(faceTurn, 15, maw); toWorld = Quaternion.Euler(0, faceTurn, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - faceTurn : faceTurn, 0);
            float up = Mathf.Sin(p.aim), aim = Mathf.Atan2(up, Mathf.Abs(Mathf.Cos(p.aim))) * Mathf.Rad2Deg; look = Damp(look, aim, 18, dt); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body

            // The feast: the jaw opens wide, snaps shut with every bite and tears
            float step = GrokTune.BiteTime / GrokTune.Bites, bite = Mathf.Repeat((GrokTune.BiteTime - p.maw) / step + .35f, 1), wide = p.maw > 0 ? Ease(bite * 1.7f) * (1 - Ease((bite - .82f) * 5.6f)) : 0, tear = maw * Mathf.Sin(bite * 6.283f) * (1 - bite) * (bites % 2 == 0 ? 1 : -1), arms = reek * (1 - maw), raise = arms * (shot > 0 ? 0 : 1); near_ = Damp(near_, raise, 16, dt);

            // ---- hips and legs: short legs, wide apart, the whole weight goes from one to the other
            float cycle = Mathf.Lerp(1.0f, 2.05f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) { stepped = true; gutV -= 1.1f; } } const float duty = .36f; float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4;
            float breathe = Mathf.Sin(idle * (1.5f + hush)), hipY = .60f + dip - hush * .03f + breathe * .005f * (1 - run) + (Mathf.Cos(a2 + .9f) * .032f - .045f) * run - haul * .05f - maw * .04f + cheer * .015f * Mathf.Sin(idle * 9); hipY = Mathf.Max(hipY, .37f);
            float hunch = 7 + hush * 12 + run * Mathf.Clamp(rel * .95f, -12, 12) - air * 4 + fall * air * 6 + (p.wall != 0 && !ground ? -7 : 0); lean = Damp(lean, hunch, 12, dt);
            float yank = haul * (.6f + .4f * Mathf.Sin(idle * 17)), chestLean = lean + dip * -60 - flinch * 15 + sway * 8 - look * .12f - recoil * recoil * 9 + Ease(cast * 1.6f) * 12 - yank * 20 - arms * 9 + maw * (13 + wide * -7 + clap * 9) - cheer * 13;
            float roll = Mathf.Sin(phase * Mathf.PI * 2) * run; var hips = new Vector3(-.02f - yank * .05f, hipY, roll * .025f); var pelvis = Quaternion.Euler(roll * 7, roll * 10, -(chestLean * .25f + fall * air * 4)); Set(Pelvis, hips, pelvis);
            float knees = 0;
            Vector3 Foot(int s, out Quaternion q)
            {
                float z = s == 0 ? -.215f : .215f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .70f) * 90; } else { float t = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .20f; tip = Mathf.Lerp(52, -18, Ease(t)); }
                var go = new Vector3(x - .02f, .10f + y + tip * .0012f, z * .86f); var still = new Vector3(s == 0 ? .10f : -.07f, .10f, z); still = Vector3.Lerp(still, new Vector3(s == 0 ? .24f : -.22f, .10f, z), Mathf.Max(haul, maw * .7f)); float k = Ease(run * 1.6f); var o = Vector3.Lerp(still, go, k); tip *= k;
                var rise = s == 0 ? new Vector3(.17f, .29f, z) : new Vector3(-.20f, .15f, z); var drop = s == 0 ? new Vector3(.14f, .12f, z) : new Vector3(-.10f, .06f, z); k = fall * .5f + .5f; o = Vector3.Lerp(o, Vector3.Lerp(rise, drop, Ease(k)), air); tip = Mathf.Lerp(tip, Mathf.Lerp(38, 14, k), air); q = Tilt(tip) * Quaternion.Euler(0, s == 0 ? 16 : -16, 0); return o;
            }
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var o = Foot(s, out var q); var hip = hips + pelvis * new Vector3(0, -.055f, .14f * side); var knee = Bend(hip, ref o, .235f, .235f, new Vector3(1, .05f, .35f * side)); var fwd = new Vector3(1, 0, .2f * side); Set(Thigh + s, hip, Hang(knee - hip, fwd)); Set(Shin + s, knee, Hang(o - knee, fwd)); Set(Boot + s, o, q); knees = Mathf.Max(knees, Mathf.Max(knee.x + .13f, o.x));
            }

            // ---- trunk, belly, pack, head, jaw
            float twist = 8 - roll * 8 + Ease(cast * 1.6f) * 24 - out_ * 12 - arms * 6 - cheer * 8; var chest = Quaternion.Euler(-roll * 6, -twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .04f, 0); float puff = 1 + breathe * .010f + arms * .02f; Set(Chest, spine, chest); Set(Waist, spine, pelvis * Tilt(5)); bone[Chest].localScale = new Vector3(puff, 1, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x * puff, y, z * puff);
            Set(Belly, On(Gut.x + gutX + maw * clap * .02f, Gut.y + gut - run * .004f, 0), chest * Tilt(gut * -120)); bone[Belly].localScale = Vector3.one * (puff + breathe * .008f + Mathf.Abs(gut) * .15f); Set(Pack, On(-.20f, .34f + gut * .25f, 0), chest * Tilt(gut * 40));
            var neck = On(.135f + maw * (.03f + clap * .05f - wide * .02f), .545f, 0); float laugh = cheer * Mathf.Sin(idle * 15), nod = -look * Mathf.Lerp(.55f, .2f, maw) + 1 + hush * 17 - flinch * 24 + breathe * 1.4f - run * 3 - arms * (15 + Mathf.Sin(idle * 2.1f) * 3) + haul * 8 - Ease(cast * 1.6f) * 6 + maw * (6 - wide * 24 + clap * 20) + recoil * 5 + clap * (1 - maw) * 15 - cheer * 16 + laugh * 4;
            var head = Quaternion.Euler(roll * -4 + hush * 7 + tear * 22 + arms * Mathf.Sin(idle * 1.7f) * 5, Mathf.Lerp(9, 2, maw) + tear * 16, 0) * Tilt(nod); Set(Head, neck, head); bone[Head].localScale = Vector3.one * HeadSize;
            float gape = 7 + breathe * 2 + flinch * 22 + recoil * 10 + arms * (13 + Mathf.Sin(idle * 2.1f) * 4) + haul * 14 + Ease(cast * 1.6f) * 18 + cheer * (16 + laugh * 8); gape = Mathf.Lerp(gape, 3 + wide * 38, maw) * (1 - clap * (1 - maw)); Set(Jaw, neck + head * new Vector3(-.01f, .045f, 0) * HeadSize, head * Tilt(Mathf.Clamp(gape, 0, 42))); bone[Jaw].localScale = Vector3.one * HeadSize;

            // ---- shotgun and arms: it kicks up hard, then he shakes the next load of nails down out of the tin
            float kick = recoil * recoil, shake = Mathf.Sin(Mathf.Clamp01((.68f - load) / .50f) * Mathf.PI) * (load > 0 ? 1 : 0), rattle = shake * Mathf.Sin(load * 62); var aimQ = flat * Quaternion.Euler(0, 0, look + kick * 30 + shake * 9 + rattle * 4) * Quaternion.Euler(shake * -24, 0, 0); var hold = new Vector3(.37f, hipY + .17f, -.45f); var grip = hold + (chest * Vector3.up - Vector3.up) * .15f + aimQ * new Vector3(.05f - kick * .24f + sway * .02f, sway * .03f + shake * .03f + rattle * .02f, 0) + new Vector3(0, Mathf.Sin(a2 + .3f) * .018f * run, 0);
            void To(float k, Vector3 g, Quaternion q) { grip = Vector3.Lerp(grip, g, k); aimQ = Quaternion.Slerp(aimQ, q, k); }                                      // other ways to carry the gun
            To(hush * .5f * (1 - recoil), hold + new Vector3(-.02f, -.05f, 0), aimQ); To(near_, On(.10f, .99f + Mathf.Sin(idle * 2.1f) * .012f, -.46f), flat * Quaternion.Euler(0, 0, 66)); To(cheer, On(.10f, .92f, -.46f), flat * Quaternion.Euler(0, 0, 62 + laugh * 5)); To(maw, On(-.20f, .20f, -.38f), Quaternion.Euler(0, 0, 112));      // eating: the gun hangs at his side
            if (flipped) { gun.localPosition = new Vector3(grip.x, grip.y, -grip.z); gun.localRotation = new Quaternion(-aimQ.x, -aimQ.y, aimQ.z, aimQ.w); } else { gun.localPosition = grip; gun.localRotation = aimQ; } 
            var near = grip + aimQ * new Vector3(-.105f, -.12f, 0); var nearQ = aimQ; var far = On(.44f, .40f + Mathf.Sin(a2) * .02f * run, .10f) + new Vector3(0, breathe * .008f, .30f); var farQ = Quaternion.Euler(0, 8, -4);
            void Free(float k, Vector3 g, Quaternion q) { far = Vector3.Lerp(far, g, k); farQ = Quaternion.Slerp(farQ, q, k); }                                           // what the hand with the hook does
            Free(arms * (1 - out_), On(.10f, .92f + Mathf.Sin(idle * 2.1f + 1) * .012f, .45f), Quaternion.Euler(0, 0, 58)); Free(cheer, On(.12f, .95f, .44f), Quaternion.Euler(0, 0, 60 + laugh * 6));
            var line = hookAt - (pos + Vector2.up * 1.05f); float to = line.sqrMagnitude > .3f ? Mathf.Atan2(line.y, line.x * (f ? -1 : 1)) * Mathf.Rad2Deg : look; var along = flat * Quaternion.Euler(0, 0, to); Free(out_, On(.02f, .43f, .22f) + along * new Vector3(.53f - yank * .16f, 0, 0), along); Free(Ease((cast - .72f) * 4), On(-.22f, .80f, .34f), Quaternion.Euler(0, 0, 130));
            // Eating: both hands hold the prey in front of the teeth
            var prey = flat * new Vector3(.60f - clap * .06f, 0, 0) + Vector3.up * (hipY + .52f + wide * .03f); var hug = flat * Quaternion.Euler(0, 0, 14); near = Vector3.Lerp(near, prey + flat * new Vector3(-.02f, -.20f, -.25f), maw); nearQ = Quaternion.Slerp(nearQ, hug * Quaternion.Euler(0, -30, 0), maw); Free(maw, prey + flat * new Vector3(0, .06f, .27f), hug * Quaternion.Euler(0, 30, 0));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, high = s == 0 ? near_ : arms * (1 - out_); var sh = On(-.01f, .445f + high * .03f, .315f * side); var wr = s == 0 ? near : far; var el = Bend(sh, ref wr, .29f, .285f, new Vector3(-.55f, -.35f + high * .5f + maw * .3f, .8f * side)); Set(Arm + s, sh, Hang(el - sh, Vector3.right)); Set(Fore + s, el, Hang(wr - el, Vector3.up * .4f + Vector3.right)); Set(Hand + s, wr, s == 0 ? nearQ : farQ);
            }

            // ---- the hook in his hand, the chain on the belt and the rag follow on their own
            int b = Links; bool carried = p.hook == 0 && maw < .5f; Root(0, ref b, far + farQ * new Vector3(.10f, 0, 0), new Vector3(.03f, -1, 0), dt, carried); Root(1, ref b, hips + pelvis * new Vector3(.09f, .0f, -.325f), new Vector3(.05f, -1, 0), dt, true); Root(2, ref b, On(-.42f, .28f, 0), new Vector3(-.2f, -1, 0), dt, true);
            Root(3, ref b, On(.235f, -.06f, 0), new Vector3(Mathf.Clamp((knees - .27f) * 2.4f, .06f, 1.1f), -1, 0), dt, true); fresh = false;

            // ---- material: hurt flash, spawn protection
            mat.SetFloat(HexId, hush); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); mat.SetColor(FlashId, hurt); gunMat.SetColor(FlashId, hurt); bool safe = p.shield > 0; mat.SetFloat(RimId, .6f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f);
            if (shownWeapon != p.weapon) { shownWeapon = p.weapon; var m = Art.Mesh(p.weapon > 0 && p.weapon < 4 ? "GShotgun" + p.weapon : "GShotgun"); gunMesh.sharedMesh = flipped ? Mirror(m) : m; }
        }

        /// <summary>One hanging chain: points in the world pulled by gravity, wind and their own stiffness.</summary>
        void Root(int k, ref int b, Vector3 root, Vector3 rest, float dt, bool shown)
        {
            var d = Defs[k]; var x = at[k]; var o = old[k]; if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(Vector3.right); float t = Mathf.Max(dt, .0005f);
            if (fresh || !shown) { x[0] = top; for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + rest * d.Len(i - 1); System.Array.Copy(x, o, x.Length); }
            float keep = Mathf.Exp(-d.drag * t); o[0] = x[0] = top;
            for (int i = 1; i <= d.n; i++) { var v = (x[i] - o[i]) * keep; o[i] = x[i]; x[i] += v + (Vector3.down * d.gravity + new Vector3(Mathf.Sin(idle * 2.3f + i) * .9f, 0, Mathf.Cos(idle * 1.7f + i * .8f) * .9f)) * (t * t); x[i] = Vector3.Lerp(x[i], x[i - 1] + rest * d.Len(i - 1), 1 - Mathf.Exp(-d.stiff * Mathf.Lerp(2, .6f, i / (float)d.n) * t * .35f)); }
            for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + (x[i] - x[i - 1]).normalized * d.Len(i - 1);
            for (int i = 0; i < d.n; i++, b++) { bone[b].position = x[i]; bone[b].rotation = Hang(x[i + 1] - x[i], fwd); bone[b].localScale = shown ? Vector3.one : Vector3.zero; }
        }
    }
}
