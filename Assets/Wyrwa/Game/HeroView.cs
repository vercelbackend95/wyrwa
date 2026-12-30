using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>The devil, animated in code. All parts are joined into one skinned mesh at the start (one draw call); every pose reacts to speed, aim, landing and skills at once.
    /// Poses are worked out facing right with the near arm towards the camera; facing left uses a mirrored mesh, so the picture is always composed the same way.</summary>
    public sealed class HeroView : HeroBody
    {
        // Bones. Pairs: near (camera side) first, far second. Chains: cape, waist cloth, tail, collar chain.
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Jaw = 4, Arm = 5, Fore = 7, Hand = 9, Drape = 11, Thigh = 12, Shin = 14, Cannon = 16, Hoof = 18, Links = 20;
        struct ChainDef { public string mesh; public int n; public float seg, stiff, gravity, drag; }
        static readonly ChainDef[] Defs = {
            new ChainDef { mesh = "DCape", n = 4, seg = .165f, stiff = 17, gravity = 16, drag = 4.5f }, new ChainDef { mesh = "DClothF", n = 3, seg = .133f, stiff = 34, gravity = 20, drag = 5 },
            new ChainDef { mesh = "DClothB", n = 3, seg = .12f, stiff = 34, gravity = 20, drag = 5 }, new ChainDef { mesh = "DTail", n = 7, seg = .155f, stiff = 95, gravity = 3, drag = 7 }, new ChainDef { mesh = "DChain", n = 2, seg = .10f, stiff = 8, gravity = 30, drag = 2.5f } };
        static int Bones { get { int k = Links; foreach (var d in Defs) k += d.n; return k; } }
        static readonly Mesh[] bodies = new Mesh[2]; static readonly Dictionary<Mesh, Mesh> mirrored = new Dictionary<Mesh, Mesh>();

        Transform body, gun; Transform[] bone; SkinnedMeshRenderer skin; MeshFilter gunMesh; Material mat, gunMat; GameObject ring; int shownWeapon = -1, team; bool flipped, wasGround, fresh = true; Vector3[][] at, old;
        float phase, yaw = 1, idle, flash, recoil, look, lean, run, air, fall, dip, dipV, flinch, flinchV, sway, swayV, breath, cast, leap, plunge, slam, hush, cheer, heat = 1, lastVy, faceTurn; Vector2 lastPos, lastVel;
        static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), SignId = Shader.PropertyToID("_Sign"), HexId = Shader.PropertyToID("_Hex");

        static readonly Color[] Cloth = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };          // deep enough to stay cloth, close to the colours of the interface

        public override Vector3 Muzzle => gun.TransformPoint(new Vector3(1.0f, .1f, 0));
        /// <summary>Between the teeth, where the fire comes out.</summary>
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.27f, -.01f, 0));
        /// <summary>The light of his burning chest and mouth. Used by the lighting.</summary>
        public override Vector3 LampPos => bone[Head].TransformPoint(new Vector3(.22f, -.10f, 0));

        public override void Hurt() { flash = 1; flinchV += 9; }
        public override void Shoot() { recoil = 1; swayV -= 1.2f; }
        /// <summary>Hurls the cursed bolt with the free hand.</summary>
        public override void Cast() { cast = 1; swayV += 1.5f; }
        /// <summary>The slam has just hit the ground.</summary>
        public override void Slammed() { slam = 1; dipV -= 7; }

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
            Add("DPelvis", false, p => One(Pelvis)); Add("DChest", false, p => Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.02f, .17f, p.y)))); Add("DHead", false, p => One(Head)); Add("DJaw", false, p => One(Jaw)); Add("DDrape", false, p => One(Drape));
            void Pair(string mesh, int b) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Pair("DArm", Arm); Pair("DFore", Fore); Pair("DHand", Hand); Pair("DThigh", Thigh); Pair("DShin", Shin); Pair("DCannon", Cannon); Pair("DHoof", Hoof);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity; int first = Links;
            foreach (var d in Defs) { int b0 = first; for (int i = 0; i < d.n; i++) bind[b0 + i] = Matrix4x4.Translate(new Vector3(0, d.seg * i, 0)); Add(d.mesh, false, p => { float f = Mathf.Clamp(-p.y / d.seg - .5f, 0, d.n - 1); int i = Mathf.Min((int)f, d.n - 2); return Two(b0 + i, b0 + i + 1, f - i); }); first += d.n; }
            done = new Mesh { name = "Devil", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return done;
        }
        static Mesh Mirror(Mesh m)
        {
            if (mirrored.TryGetValue(m, out var r) && r) return r; r = Instantiate(m); var v = r.vertices; var n = r.normals; var t = r.triangles; for (int i = 0; i < v.Length; i++) { v[i].z = -v[i].z; n[i].z = -n[i].z; } for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); r.vertices = v; r.normals = n; r.triangles = t; return mirrored[m] = r;
        }
        protected override void Build(int team)
        {
            this.team = team; mat = new Material(Art.Toon("hero" + team, .024f, 0, 0, Cloth[team])); mat.SetColor("_LineColor", new Color(.035f, .022f, .028f)); mat.SetFloat("_Lift", .16f); mat.SetFloat(RimId, 1.15f); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false); bone = new Transform[Bones]; for (int i = 0; i < bone.Length; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            gun = new GameObject("gun").transform; gun.SetParent(body, false); gunMat = new Material(mat); gunMat.SetFloat("_Lift", .10f); gunMat.SetFloat(RimId, .8f); var g = Art.Make("Bazooka", gunMat, gun); gunMesh = g.GetComponent<MeshFilter>();
            at = new Vector3[Defs.Length][]; old = new Vector3[Defs.Length][]; for (int i = 0; i < Defs.Length; i++) { at[i] = new Vector3[Defs[i].n + 1]; old[i] = new Vector3[Defs[i].n + 1]; }
            ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(transform, false); ring.transform.localPosition = new Vector3(0, .95f, .5f); ring.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2); var m = ring.GetComponent<MeshFilter>().mesh; var col = new Color[m.vertexCount]; for (int i = 0; i < col.Length; i++) { col[i] = Color.Lerp(Art.Team[team], Color.white, .25f); col[i].a = .35f; } m.colors = col;
        }
        void OnDestroy() { if (mat) Destroy(mat); if (gunMat) Destroy(gunMat); }

        // ---- small tools
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static void Spring(ref float x, ref float v, float to, float k, float damp, float dt) { v += ((to - x) * k - v * damp) * dt; x += v * dt; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        /// <summary>Turns a part so that it hangs along d and its front looks towards x.</summary>
        static Quaternion Hang(Vector3 d, Vector3 x) { var y = -d.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        void Set(int b, Vector3 p, Quaternion q) { if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } bone[b].localPosition = p; bone[b].localRotation = q; }
        /// <summary>Middle joint of a limb with two bones, bent towards the pole. Moves the end when it is out of reach.</summary>
        static Vector3 Bend(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
        {
            var d = c - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .003f); d.Normalize(); c = a + d * L; float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); pole -= d * Vector3.Dot(pole, d); return a + d * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        }

        public override void Pose(in PlayerState p, float dt, bool celebrate)
        {
            if (!p.alive) { if (gameObject.activeSelf) gameObject.SetActive(false); return; }
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 16) { gameObject.SetActive(true); fresh = true; }
            dt = Mathf.Clamp(dt, 0, .05f); transform.position = new Vector3(pos.x, pos.y, 0); lastPos = pos; Vector2 vel = new Vector2(p.vel.x, p.vel.y); float dir = p.facing, rel = vel.x * dir, speed = Mathf.Abs(rel); bool ground = p.grounded; stepped = false; idle += dt;

            // What he is doing, as soft weights. Attacks come in fast and leave slowly.
            void Toward(ref float w, bool on, float up, float down) => w = Damp(w, on ? 1 : 0, on ? up : down, dt);
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .17f, .6f, 3.6f); flinchV += Mathf.Clamp(-lastVy * .12f, 0, 2.5f); } if (!ground && wasGround && vel.y > 5) dipV += 1.6f; wasGround = ground; lastVy = vel.y;
            Toward(ref breath, p.fire > 0, 22, 7); Toward(ref leap, p.slam == 1, 20, 14); Toward(ref plunge, p.slam == 2, 26, 12); Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground, 18, 20); fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 14, dt);
            flash = Mathf.MoveTowards(flash, 0, dt * 6); recoil = Mathf.MoveTowards(recoil, 0, dt * 4.2f); cast = Mathf.MoveTowards(cast, 0, dt * 2.1f); slam = Mathf.MoveTowards(slam, 0, dt * 1.7f);
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 210, 19, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref sway, ref swayV, 0, 120, 12, h); } dip = Mathf.Clamp(dip, -.30f, .08f); swayV += Mathf.Clamp((vel.x - lastVel.x) * dir, -4, 4) * -.18f; lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 13); bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); shownWeapon = -1; }
            faceTurn = Mathf.Lerp(Mathf.Lerp(90, 27, Mathf.Abs(yaw)), 66, leap); var toWorld = Quaternion.Euler(0, faceTurn, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - faceTurn : faceTurn, 0);
            float up = Mathf.Sin(p.aim), aim = Mathf.Atan2(up, Mathf.Abs(Mathf.Cos(p.aim))) * Mathf.Rad2Deg; look = Damp(look, aim, 18, dt); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body

            // Rising for the slam he is possessed: arms flung wide to his master, head thrown back, screaming, shaken by something stronger than himself
            float fit = leap * Mathf.Clamp01(.35f + Mathf.PerlinNoise(idle * 6.1f, 3.7f) * 1.1f), shake = Mathf.Sin(idle * 67) * fit, shudder = Mathf.Sin(idle * 41 + 1.3f) * fit;

            // ---- hips and legs: a grounded foot moves back exactly as fast as the ground
            float cycle = Mathf.Lerp(1.15f, 2.45f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } const float duty = .37f; float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4;
            float breathe = Mathf.Sin(idle * (1.7f + hush)), heavy = hush * .05f, hit = Ease(slam), hipY = .79f + dip - heavy + breathe * .006f * (1 - run) + (Mathf.Cos(a2 + .9f) * .035f - .035f) * run - hit * .27f - leap * .04f + cheer * .02f; hipY = Mathf.Max(hipY, .44f);
            float hunch = 23 + hush * 11 + run * Mathf.Clamp(rel * .95f, -13, 13) - air * 5 + fall * air * 7 + (p.wall != 0 && !ground ? -8 : 0); lean = Damp(lean, hunch, 13, dt);
            float swell = breath * Mathf.Clamp01(1 - (Tune.FireTime - p.fire) * 5) * (p.fire > 0 ? 1 : 0), chestLean = lean + dip * -70 - flinch * 16 + sway * 7 - look * .16f - recoil * recoil * 11 - swell * 20 + (breath - swell) * 10 + Ease(cast * 2.2f) * 9 - leap * 34 + shudder * 7 - plunge * 20 + hit * 22 - cheer * 24;
            var hips = new Vector3(-.03f - hit * .08f + shake * .018f, hipY + shudder * .012f, 0); float roll = Mathf.Sin(phase * Mathf.PI * 2) * run; var pelvis = Quaternion.Euler(roll * 5, roll * 9, -(chestLean * .28f + leap * -14 + fall * air * 4)); Set(Pelvis, hips, pelvis);
            Quaternion foot0 = default, foot1 = default; Vector3 Foot(int s, ref Quaternion q)
            {
                float z = s == 0 ? -.185f : .175f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .72f) * 95; } else { float t = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .34f; tip = Mathf.Lerp(62, -20, Ease(t)); }
                var go = new Vector3(x - .03f, .092f + y + tip * .0009f, z * .72f); var still = new Vector3(s == 0 ? .27f : -.27f, .092f, z); var o = Vector3.Lerp(still, go, Ease(run * 1.6f)); tip *= Ease(run * 1.6f);
                var rise = s == 0 ? new Vector3(.24f, .40f, z) : new Vector3(-.28f, .16f, z); var drop = s == 0 ? new Vector3(.20f, .13f, z) : new Vector3(-.14f, .05f, z); float k = fall * .5f + .5f; o = Vector3.Lerp(o, Vector3.Lerp(rise, drop, Ease(k)), air); tip = Mathf.Lerp(tip, Mathf.Lerp(48, 18, k), air);
                o = Vector3.Lerp(o, s == 0 ? new Vector3(-.02f + shudder * .03f, .17f, z * .75f) : new Vector3(-.20f - shudder * .04f, .27f, z * .75f), leap); o = Vector3.Lerp(o, s == 0 ? new Vector3(.05f, .06f, z * .6f) : new Vector3(-.05f, .10f, z * .6f), plunge); tip = Mathf.Lerp(tip, 66, leap); tip = Mathf.Lerp(tip, 12, plunge); o = Vector3.Lerp(o, s == 0 ? new Vector3(.30f, .092f, z * 1.25f) : new Vector3(-.34f, .092f, z * 1.2f), hit * (1 - air)); q = Tilt(tip) * Quaternion.Euler(0, s == 0 ? 10 : -14, 0); return o;
            }
            for (int s = 0; s < 2; s++)
            {
                Quaternion q = default; var o = Foot(s, ref q); if (s == 0) foot0 = q; else foot1 = q; float side = s == 0 ? -1 : 1, tip = Mathf.DeltaAngle(0, -q.eulerAngles.z); var hock = o + Quaternion.Euler(0, 0, -Mathf.Clamp(tip * .8f, -20, 60)) * new Vector3(-.092f, .20f, 0); var hip = hips + pelvis * new Vector3(0, -.04f, .115f * side);
                var kneeAt = Bend(hip, ref hock, .29f, .32f, new Vector3(1, .1f, .22f * side)); var fwd = new Vector3(1, 0, .15f * side); Set(Thigh + s, hip, Hang(kneeAt - hip, fwd)); Set(Shin + s, kneeAt, Hang(hock - kneeAt, fwd)); Set(Cannon + s, hock, Hang(o - hock, fwd)); Set(Hoof + s, o, q);
            }

            // ---- chest, head, jaw
            float twist = 20 - roll * 7 + Ease(cast * 2.2f) * 26 - cheer * 14; var chest = Quaternion.Euler(-roll * 4, twist * -1, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .055f, 0); Set(Chest, spine, chest); Set(Waist, spine, pelvis * Tilt(14)); float puff = 1 + breathe * .012f + swell * .09f + cheer * .02f; bone[Chest].localScale = new Vector3(puff, 1 + (puff - 1) * .4f, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x * puff, y, z * puff);
            var neck = On(.125f, .485f, 0) + flat * new Vector3(Mathf.Cos(look * Mathf.Deg2Rad), Mathf.Sin(look * Mathf.Deg2Rad), 0) * ((breath - swell) * .10f - swell * .06f); float gape_, nod = -look * Mathf.Lerp(.55f, 1, breath) + 11 + hush * 17 - flinch * 26 + breathe * 1.4f - swell * 14 - breath * 24 + roll * roll * 3 - run * 4 + plunge * 38 - leap * (54 - look * .55f) + shake * 13 - cheer * (30 + Mathf.Sin(idle * 13) * 2.5f) - Ease(cast * 2.2f) * 9 - hit * 30 + recoil * 5;
            // Something else pulls at him while he is possessed: short violent jerks of the head at uneven moments
            float seized = Mathf.Clamp01(Mathf.PerlinNoise(idle * 2.9f, 7.3f) * 3.2f - 1.75f) * hush, jerk = seized * Mathf.Sin(idle * 61); nod += jerk * 17 + seized * 10; gape_ = seized * 20 + fit * 24; 
            var head = Quaternion.Euler(roll * -3 + hush * 9 + seized * 24 + jerk * 9 + shudder * 15, Mathf.Lerp(-6, -faceTurn * .82f, breath), 0) * Tilt(nod); Set(Head, neck, head); float gape = 7 + gape_ + breathe * 2 + flinch * 26 + recoil * 12 + (breath - swell) * 33 + swell * 4 + plunge * 30 + leap * 8 + Ease(cast * 1.6f) * 20 + cheer * (26 + Mathf.Sin(idle * 13) * 6) + hit * 16; Set(Jaw, neck + head * new Vector3(-.005f, .008f, 0), head * Tilt(Mathf.Clamp(gape, 0, 42)));

            // ---- bazooka and arms
            float kick = recoil * recoil; var aimQ = flat * Quaternion.Euler(0, 0, look + kick * 13); var hold = new Vector3(.12f, hipY - .01f, -.31f); var grip = hold + (chest * Vector3.up - Vector3.up) * .15f + aimQ * new Vector3(.06f - kick * .22f + sway * .02f, sway * .03f, 0) + new Vector3(0, Mathf.Sin(a2 + .3f) * .018f * run, 0);
            var low = flat * Quaternion.Euler(0, 0, -38 + look * .2f); void To(float k, Vector3 g, Quaternion q) { grip = Vector3.Lerp(grip, g, k); aimQ = Quaternion.Slerp(aimQ, q, k); }                                      // other ways to carry the gun
            To(breath, hold + new Vector3(-.10f, -.10f, -.05f), low); To(hush * .5f * (1 - recoil), hold + new Vector3(-.02f, -.06f, 0), aimQ); To(Ease(cast * 2.4f), hold + new Vector3(-.08f, -.09f, -.03f), flat * Quaternion.Euler(0, 0, -30 + look * .3f)); var back = flat * Quaternion.Euler(0, 176, 0); To(leap, On(-.04f + shake * .02f, .84f + shudder * .03f, -.50f), Quaternion.Euler(0, 0, 74 + shudder * 9)); To(plunge, On(-.28f, .14f, -.40f), back * Quaternion.Euler(0, 0, 12)); To(hit, new Vector3(-.22f, hipY + .20f, -.42f), back * Quaternion.Euler(0, 0, 14));      // slam: swung back, so face, chest and fist stay in sight To(cheer, On(.05f, .60f, -.40f) + Vector3.up * Mathf.Sin(idle * 3) * .03f, flat * Quaternion.Euler(0, 0, 66));
            if (flipped) { gun.localPosition = new Vector3(grip.x, grip.y, -grip.z); gun.localRotation = new Quaternion(-aimQ.x, -aimQ.y, aimQ.z, aimQ.w); } else { gun.localPosition = grip; gun.localRotation = aimQ; } const float gs = .74f; gun.localScale = Vector3.one * gs;
            var near = grip + aimQ * new Vector3(-.075f, -.125f, -.045f) * gs; var nearQ = aimQ * Quaternion.Euler(0, 0, -8);
            var far = grip + aimQ * new Vector3(.27f, -.055f, .12f) * gs; var farQ = aimQ * Quaternion.Euler(-70, 0, 10); void Free(float k, Vector3 g, Quaternion q) { far = Vector3.Lerp(far, g, k); farQ = Quaternion.Slerp(farQ, q, k); }                                           // what the free hand does
            var thrown = flat * Quaternion.Euler(0, 0, look); Free(breath * .9f, On(-.12f, .02f, .46f), Tilt(35)); Free(Ease(cast * 2.4f), On(.05f, .43f, .06f) + thrown * new Vector3(.54f, -.13f, 0), thrown * Quaternion.Euler(80, 0, 20)); Free(leap, On(.04f - shudder * .03f, .74f + shake * .03f, .60f), Tilt(-80 + shake * 14)); Free(plunge, On(-.10f, .84f, .34f), Tilt(-80)); Free(hit, new Vector3(.40f, .13f, .20f), Tilt(62)); Free(cheer, On(.30f, .16f, .42f) + Vector3.up * Mathf.Sin(idle * 3) * .02f, Tilt(-28) * Quaternion.Euler(60, 0, 0));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var sh = On(0, .365f, .262f * side); var wr = s == 0 ? near : far; var el = Bend(sh, ref wr, .27f, .275f, new Vector3(-.55f, -.45f + (leap + plunge) * .4f, .62f * side)); var q = s == 0 ? nearQ : farQ; Set(Arm + s, sh, Hang(el - sh, Vector3.right)); Set(Fore + s, el, Hang(wr - el, Vector3.up + Vector3.right * .4f)); Set(Hand + s, wr, q); if (s == 0) Set(Drape, sh, Quaternion.Slerp(Hang(el - sh, Vector3.right), chest, .45f));
            }

            // ---- cloth, tail and chain follow on their own
            int b = Links; Root(0, ref b, spine + chest * new Vector3(-.185f, .40f, -.03f), new Vector3(-.26f, -1, 0), dt, vel, 0); Root(1, ref b, hips + pelvis * new Vector3(.158f, 0, 0), new Vector3(.12f, -1, 0), dt, vel, 0); Root(2, ref b, hips + pelvis * new Vector3(-.150f, -.01f, 0), new Vector3(-.22f, -1, 0), dt, vel, 0); Root(3, ref b, hips + pelvis * new Vector3(-.115f, -.035f, .015f), pelvis * new Vector3(-1, -.45f, .28f), dt, vel, 1); Root(4, ref b, On(.195f, .335f, 0), new Vector3(.05f, -1, 0), dt, vel, 0); fresh = false;

            // ---- material: embers, hurt flash, spawn protection
            heat = Damp(heat, (1 + breath * 1.5f + leap * (1.7f + fit * 1.2f) + plunge * 1.8f + cheer * .6f + slam * 1.2f), 14, dt); mat.SetFloat(HeatId, heat); mat.SetFloat(HexId, hush); mat.SetFloat(SignId, Mathf.Max(Ease(cast * 1.8f) * 2.6f, hush * (1.2f + Mathf.Sin(idle * 8) * .4f))); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); mat.SetColor(FlashId, hurt); gunMat.SetColor(FlashId, hurt); bool safe = p.shield > 0; mat.SetFloat(RimId, 1.15f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f);
            if (shownWeapon != p.weapon) { shownWeapon = p.weapon; var m = Art.Mesh(p.weapon > 0 && p.weapon < 4 ? "Bazooka" + p.weapon : "Bazooka"); gunMesh.sharedMesh = flipped ? Mirror(m) : m; }
        }

        /// <summary>One hanging chain: points in the world pulled by gravity, wind and their own stiffness.</summary>
        void Root(int k, ref int b, Vector3 root, Vector3 rest, float dt, Vector2 vel, int tail)
        {
            var d = Defs[k]; var x = at[k]; var o = old[k]; if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(Vector3.right); float t = Mathf.Max(dt, .0005f);
            // The tail curls up at its tip and never stops moving; cloth simply hangs
            Vector3 Rest(int i) { if (tail == 0) return rest; float f = i / (float)d.n, bendUp = Mathf.Lerp(-10, 62, f * f) * (1 - plunge * .6f) + Mathf.Sin(idle * 1.9f - f * 3.2f) * 13 * (1 + breath); var side = Vector3.Cross(Vector3.up, fwd); return Quaternion.AngleAxis(bendUp, side) * Quaternion.AngleAxis(Mathf.Sin(idle * 1.3f - f * 2.6f) * 16, Vector3.up) * rest; }
            if (fresh) { x[0] = top; for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + Rest(i) * d.seg; System.Array.Copy(x, o, x.Length); }
            float keep = Mathf.Exp(-d.drag * t); o[0] = x[0] = top;
            for (int i = 1; i <= d.n; i++) { var v = (x[i] - o[i]) * keep; o[i] = x[i]; float stiff = d.stiff * (tail == 1 ? Mathf.Lerp(1.5f, .55f, i / (float)d.n) : Mathf.Lerp(2, .6f, i / (float)d.n)); x[i] += v + (Vector3.down * d.gravity + (tail == 0 ? new Vector3(Mathf.Sin(idle * 2.3f + i) * 1.6f, 0, Mathf.Cos(idle * 1.7f + i * .8f)) : Vector3.zero)) * (t * t); x[i] = Vector3.Lerp(x[i], x[i - 1] + Rest(i) * d.seg, 1 - Mathf.Exp(-stiff * t * .35f)); }
            for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + (x[i] - x[i - 1]).normalized * d.seg;
            if (tail == 1 && wasGround) for (int i = 1; i <= d.n; i++) x[i].y = Mathf.Max(x[i].y, transform.position.y + .05f);          // the tail lies on the ground, not in it
            for (int i = 0; i < d.n; i++, b++) { bone[b].position = x[i]; bone[b].rotation = Hang(x[i + 1] - x[i], fwd); }
        }
    }
}
