using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Aqua the Surfer, animated in code like the devil (HeroView): one skinned mesh with his board in it, every pose reacts to speed, aim, landing and skills at once.
    /// Poses are worked out facing right with the near arm towards the camera; facing left uses a mirrored mesh.</summary>
    public sealed class AquaView : HeroBody
    {
        // Bones. Pairs: near (camera side) first, far second. Chains: two strands of water for hair.
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Arm = 4, Fore = 6, Hand = 8, Thigh = 10, Shin = 12, Foot = 14, Board = 16, Links = 17;
        struct ChainDef { public string mesh; public int n; public float seg, stiff, gravity, drag; }
        static readonly ChainDef[] Defs = { new ChainDef { mesh = "QHairA", n = 4, seg = .115f, stiff = 34, gravity = 9, drag = 5 }, new ChainDef { mesh = "QHairB", n = 3, seg = .127f, stiff = 30, gravity = 13, drag = 5 } };
        const int Bones = Links + 7;
        static readonly Mesh[] bodies = new Mesh[2]; static readonly Dictionary<Mesh, Mesh> mirrored = new Dictionary<Mesh, Mesh>();

        Transform body, gun; Transform[] bone; SkinnedMeshRenderer skin; MeshFilter gunMesh; Material mat, gunMat; GameObject ring; int shownWeapon = -1; bool flipped, wasGround, fresh = true; Vector3[][] at, old;
        float phase, yaw = 1, idle, flash, recoil, look, lean, run, air, fall, dip, dipV, flinch, flinchV, sway, swayV, cast, hush, cheer, heat = 1, lastVy, ride, block, bump, bumpV, tilt, carve; Vector2 lastPos, lastVel;
        static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), SignId = Shader.PropertyToID("_Sign"), HexId = Shader.PropertyToID("_Hex");
        static readonly Color[] Cloth = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };

        public override Vector3 Muzzle => gun.TransformPoint(new Vector3(1.0f, .1f, 0));
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.20f, .04f, 0));
        /// <summary>The faint light of his eyes and of the water he is made of: sea green, because blue and red mean teams.</summary>
        public override Vector3 LampPos => bone[Head].TransformPoint(new Vector3(.24f, .15f, 0));
        public override Color LampColor => new Color32(0x7C, 0xE6, 0xDA, 255);
        public override float LampPower => .5f + .5f * Mathf.Max(ride, block);
        /// <summary>For the water effects: the end of his hair, his far hand, his board and which way its nose points.</summary>
        public Vector3 HairTip => at[0][Defs[0].n]; public Vector3 Palm => bone[Hand + 1].position; public Vector3 BoardPos => bone[Board].position; public Vector3 Nose => bone[Board].TransformDirection(Vector3.right);
        /// <summary>How far he is into the ride and the block, 0 to 1.</summary>
        public float Riding => ride; public float Blocking => block;

        public override void Hurt() { flash = 1; flinchV += 9; }
        public override void Shoot() { recoil = 1; swayV -= 1.2f; }
        /// <summary>Sweeps the wave up from the ground with his free hand.</summary>
        public override void Cast() { cast = 1; swayV += 2; dipV -= 1.6f; }
        /// <summary>Something has hit the board.</summary>
        public void Bump() { bumpV += 7; }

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
            Add("QPelvis", false, p => One(Pelvis)); Add("QChest", false, p => Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.02f, .17f, p.y)))); Add("QHead", false, p => One(Head)); Add("QBoard", false, p => One(Board));
            void Pair(string mesh, int b) { Add(mesh, false, p => One(b)); Add(mesh, true, p => One(b + 1)); }
            Pair("QArm", Arm); Pair("QFore", Fore); Pair("QHand", Hand); Pair("QThigh", Thigh); Pair("QShin", Shin); Pair("QFoot", Foot);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.identity; int first = Links;
            foreach (var d in Defs) { int b0 = first; for (int i = 0; i < d.n; i++) bind[b0 + i] = Matrix4x4.Translate(new Vector3(0, d.seg * i, 0)); Add(d.mesh, false, p => { float f = Mathf.Clamp(-p.y / d.seg - .5f, 0, d.n - 1); int i = Mathf.Min((int)f, d.n - 2); return Two(b0 + i, b0 + i + 1, f - i); }); first += d.n; }
            done = new Mesh { name = "Aqua", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; done.SetVertices(v); done.SetNormals(n); done.SetColors(c); done.SetUVs(0, u0); done.SetUVs(1, u1); done.SetUVs(2, rest); done.boneWeights = w.ToArray(); done.SetTriangles(t, 0); done.bindposes = bind; done.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return done;
        }
        static Mesh Mirror(Mesh m)
        {
            if (mirrored.TryGetValue(m, out var r) && r) return r; r = Instantiate(m); var v = r.vertices; var n = r.normals; var t = r.triangles; for (int i = 0; i < v.Length; i++) { v[i].z = -v[i].z; n[i].z = -n[i].z; } for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); r.vertices = v; r.normals = n; r.triangles = t; return mirrored[m] = r;
        }
        protected override void Build(int team)
        {
            mat = new Material(Art.Toon("aqua" + team, .022f, 0, 0, Cloth[team])); mat.SetColor("_LineColor", new Color(.018f, .032f, .055f)); mat.SetFloat("_Lift", .16f); mat.SetFloat(RimId, 1.15f); idle = Random.value * 9;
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
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 16) { gameObject.SetActive(true); fresh = true; ride = block = 0; }
            dt = Mathf.Clamp(dt, 0, .05f); transform.position = new Vector3(pos.x, pos.y, 0); lastPos = pos; Vector2 vel = new Vector2(p.vel.x, p.vel.y); bool rides = p.ride > 0, blocks = p.block > 0; float dir = p.facing, rel = vel.x * dir, speed = Mathf.Abs(rel); bool ground = p.grounded && !rides; stepped = false; idle += dt;

            // What he is doing, as soft weights
            void Toward(ref float w, bool on, float up, float down) => w = Damp(w, on ? 1 : 0, on ? up : down, dt);
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .17f, .6f, 3.6f); flinchV += Mathf.Clamp(-lastVy * .10f, 0, 2.2f); } if (!ground && wasGround && vel.y > 5) dipV += 1.6f; wasGround = ground; lastVy = vel.y;
            Toward(ref ride, rides, 17, 11); Toward(ref block, blocks, 26, 13); Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground && !rides, 18, 20); fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 14, dt);
            flash = Mathf.MoveTowards(flash, 0, dt * 6); recoil = Mathf.MoveTowards(recoil, 0, dt * 4.2f); cast = Mathf.MoveTowards(cast, 0, dt * 1.9f);
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 210, 17, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref sway, ref swayV, 0, 120, 11, h); Spring(ref bump, ref bumpV, 0, 260, 17, h); } dip = Mathf.Clamp(dip, -.30f, .08f); swayV += Mathf.Clamp((vel.x - lastVel.x) * dir, -4, 4) * -.18f; lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 13); bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); shownWeapon = -1; }
            // On the board he stands sideways, like every surfer: chest to the camera, one foot behind the other. Behind the board he turns towards the enemy
            float faceTurn = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(90, 30, Mathf.Abs(yaw)), 58, ride), 16, block); var toWorld = Quaternion.Euler(0, faceTurn, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - faceTurn : faceTurn, 0);
            float up = Mathf.Sin(p.aim), aim = Mathf.Atan2(up, Mathf.Abs(Mathf.Cos(p.aim))) * Mathf.Rad2Deg; look = Damp(look, aim, 18, dt); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body
            // He may look back while he rides on: then the board goes backwards under him
            float going = rides ? p.rideDir * dir : 1, climb = Mathf.Clamp(Mathf.Atan2(vel.y, Mathf.Max(6, Mathf.Abs(vel.x))) * Mathf.Rad2Deg, -32, 38); tilt = Damp(tilt, rides ? climb * going : 0, 13, dt); carve = Damp(carve, rides ? going : 1, 14, dt); float surf = Mathf.Sin(idle * 9.5f), surf2 = Mathf.Sin(idle * 6.1f + 1);

            // ---- hips and legs: a grounded foot moves back exactly as fast as the ground
            const float Ankle = .122f; float cycle = Mathf.Lerp(1.2f, 2.7f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } const float duty = .34f; float reach = duty * cycle * .5f, a2 = phase * Mathf.PI * 4, sweep = Ease(cast * 2.2f);
            float breathe = Mathf.Sin(idle * (1.6f + hush)), hipY = .775f + dip - hush * .05f + breathe * .007f * (1 - run) + (Mathf.Cos(a2 + .9f) * .045f - .030f) * run + cheer * .02f - block * (.17f + bump * .3f) - sweep * .07f; hipY = Mathf.Lerp(hipY, .60f + surf * .018f + dip * .5f, ride); hipY = Mathf.Max(hipY, .42f);
            float hunch = 9 + hush * 14 + run * Mathf.Clamp(rel * 1.35f, -14, 15) - air * 3 + fall * air * 8 + (p.wall != 0 && !ground ? -8 : 0); lean = Damp(lean, hunch, 13, dt);
            float chestLean = lean + dip * -60 - flinch * 15 + sway * 7 - look * .14f - recoil * recoil * 11 + sweep * 16 - cheer * 14 + block * (17 - bump * 26); chestLean = Mathf.Lerp(chestLean, 19 - tilt * .25f + surf2 * 3 - recoil * recoil * 8 - look * .10f, ride);
            var hips = new Vector3(-.01f - block * .10f - bump * .12f, hipY, 0); hips = Vector3.Lerp(hips, flat * new Vector3(-.06f, 0, .05f) + Vector3.up * hipY, ride); float roll = Mathf.Sin(phase * Mathf.PI * 2) * run; var pelvis = Quaternion.Euler(roll * 5, roll * 11, -(chestLean * .28f + fall * air * 4)); Set(Pelvis, hips, pelvis);
            // the board under his feet: a little above the ground he would stand on, nose up, rocking on the wave
            var boardFlat = Quaternion.Euler(surf2 * 9 - 10, 0, tilt + (7 + surf * 3.5f) * going) * Quaternion.Euler(0, Mathf.Lerp(180, 0, carve * .5f + .5f), 0); var boardAt = flat * new Vector3(.02f, .055f + surf * .012f, 0); var boardQ = flat * boardFlat; Vector3 Deck(float x) => boardAt + flat * (Quaternion.Euler(0, 0, tilt + (7 + surf * 3.5f) * going) * new Vector3(x, .035f + Ankle, 0));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, z = s == 0 ? -.150f : .145f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tip; if (c < duty) { x = Mathf.Lerp(reach, -reach, c / duty); y = 0; tip = Mathf.Max(0, c / duty - .66f) * 105; } else { float t = (c - duty) / (1 - duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .36f; tip = Mathf.Lerp(68, -20, Ease(t)); }
                float go = Ease(run * 1.6f); var o = Vector3.Lerp(new Vector3(s == 0 ? .17f : -.18f, Ankle, z), new Vector3(x - .02f, Ankle + y + tip * .0007f, z * .55f), go); tip *= go;
                float k = Ease(fall * .5f + .5f); o = Vector3.Lerp(o, Vector3.Lerp(s == 0 ? new Vector3(.26f, .44f, z) : new Vector3(-.30f, .20f, z), s == 0 ? new Vector3(.20f, .17f, z) : new Vector3(-.16f, .08f, z), k), air); tip = Mathf.Lerp(tip, Mathf.Lerp(46, 16, k), air);
                o = Vector3.Lerp(o, s == 0 ? new Vector3(-.36f, Ankle, z * 1.1f) : new Vector3(.20f, Ankle, z * 1.1f), block * (1 - air) * (1 - run)); o = Vector3.Lerp(o, s == 0 ? new Vector3(-.26f, Ankle, z * 1.1f) : new Vector3(.27f, Ankle, z * 1.1f), sweep * (1 - air) * (1 - run) * (1 - block));
                var q = Tilt(tip) * Quaternion.Euler(0, s == 0 ? 14 : -16, 0); o = Vector3.Lerp(o, Deck(s == 0 ? -.33f : .31f), ride); q = Quaternion.Slerp(q, flat * Quaternion.Euler(0, 0, tilt + 7 * going) * Quaternion.Euler(0, s == 0 ? 72 : 40, 0), ride);
                var hip = hips + pelvis * new Vector3(0, -.04f, .09f * side); var kneeAt = Bend(hip, ref o, .35f, .345f, Vector3.Lerp(new Vector3(1, .1f, .20f * side), flat * new Vector3(.35f * side, .15f, -1), ride)); var fwd = Vector3.Lerp(new Vector3(1, 0, .15f * side), flat * new Vector3(.3f * side, 0, -1), ride);
                Set(Thigh + s, hip, Hang(kneeAt - hip, fwd)); Set(Shin + s, kneeAt, Hang(o - kneeAt, fwd)); Set(Foot + s, o, q);
            }

            // ---- chest and head
            float twist = 16 - roll * 10 + sweep * 30 - cheer * 8 + ride * 12 - block * 6; var chest = Quaternion.Euler(-roll * 4 + ride * surf2 * 3, -twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .06f, 0); Set(Chest, spine, chest); Set(Waist, spine, pelvis * Tilt(5)); float puff = 1 + breathe * .010f; bone[Chest].localScale = new Vector3(puff, 1 + (puff - 1) * .4f, puff);
            Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x * puff, y, z * puff);
            float nod = -look * .55f + 4 + hush * 20 - flinch * 24 + breathe * 1.2f + roll * roll * 3 - run * 3 - cheer * (12 + Mathf.Sin(idle * 9) * 3) - sweep * 6 + recoil * 4 - block * 6 + ride * 3, shiver = Mathf.Sin(idle * 47) * Mathf.Clamp01(Mathf.PerlinNoise(idle * 2.9f, 7.3f) * 3 - 1.7f) * hush;
            var neck = On(.015f, .475f, 0); Set(Head, neck, Quaternion.Euler(roll * -3 + hush * 8 + shiver * 7, Mathf.Lerp(-6, 26, ride) - block * 4, 0) * Tilt(nod + shiver * 9));

            // ---- bazooka and arms
            float kick = recoil * recoil; var aimQ = flat * Quaternion.Euler(0, 0, look + kick * 13); var hold = new Vector3(.13f, hipY + .015f, -.30f); var grip = hold + (chest * Vector3.up - Vector3.up) * .15f + aimQ * new Vector3(.06f - kick * .22f + sway * .02f, sway * .03f, 0) + new Vector3(0, Mathf.Sin(a2 + .3f) * .020f * run, 0);
            void To(float k, Vector3 g, Quaternion q) { grip = Vector3.Lerp(grip, g, k); aimQ = Quaternion.Slerp(aimQ, q, k); }                                      // other ways to carry the gun
            To(hush * .5f * (1 - recoil), hold + new Vector3(-.02f, -.06f, 0), aimQ); To(sweep, hold + new Vector3(-.12f, -.06f, -.05f), flat * Quaternion.Euler(0, 0, -34 + look * .3f)); To(ride, flat * new Vector3(.02f - kick * .2f, 0, -.34f) + Vector3.up * (hipY + .19f), aimQ); To(block, hold + new Vector3(-.26f, .02f, -.07f), flat * Quaternion.Euler(0, 0, -58)); To(cheer, On(-.02f, .16f, -.36f) + Vector3.up * Mathf.Sin(idle * 3) * .03f, flat * Quaternion.Euler(0, 0, 118));
            if (flipped) { gun.localPosition = new Vector3(grip.x, grip.y, -grip.z); gun.localRotation = new Quaternion(-aimQ.x, -aimQ.y, aimQ.z, aimQ.w); } else { gun.localPosition = grip; gun.localRotation = aimQ; } const float gs = .74f; gun.localScale = Vector3.one * gs;
            var near = grip + aimQ * new Vector3(-.075f, -.125f, -.045f) * gs; var nearQ = aimQ * Quaternion.Euler(0, 0, -8);
            var far = grip + aimQ * new Vector3(.27f, -.055f, .12f) * gs; var farQ = aimQ * Quaternion.Euler(-70, 0, 10); void Free(float k, Vector3 g, Quaternion q) { far = Vector3.Lerp(far, g, k); farQ = Quaternion.Slerp(farQ, q, k); }                                           // what the free hand does

            // ---- the board: on his back, under his feet, or upright between him and the enemy
            var backAt = On(-.300f, .18f, -.04f); var backQ = chest * Quaternion.Euler(0, 0, 73 + sway * 5 + dip * 30) * Quaternion.Euler(-48, 0, 0); var guardAt = flat * new Vector3(.47f - bump * .30f, 0, -.05f) + Vector3.up * (.86f + dip * .4f); var guardQ = flat * Quaternion.Euler(0, 0, 9 + bump * 16) * Quaternion.Euler(0, 34, 0) * Quaternion.Euler(0, 0, 90) * Quaternion.Euler(0, 0, 0);
            var standAt = flat * new Vector3(-.52f, 0, .10f) + Vector3.up * .84f; var standQ = flat * Quaternion.Euler(0, 62, 0) * Quaternion.Euler(0, 0, 94);
            var bp = Vector3.Lerp(backAt, standAt, Ease(cheer)); var bq = Quaternion.Slerp(backQ, standQ, Ease(cheer)); bp = Vector3.Lerp(bp, boardAt, ride) + flat * new Vector3(0, 0, -.55f) * (Mathf.Sin(ride * Mathf.PI) * .8f); bq = Quaternion.Slerp(bq, boardQ, ride); bp = Vector3.Lerp(bp, guardAt, block); bq = Quaternion.Slerp(bq, guardQ, block); Set(Board, bp, bq);

            Free(sweep, On(.04f, .36f, .10f) + flat * Quaternion.Euler(0, 0, Mathf.Lerp(62, -70, Ease((cast - .35f) * 1.7f))) * new Vector3(.52f, 0, 0), flat * Quaternion.Euler(0, 0, Mathf.Lerp(62, -70, Ease((cast - .35f) * 1.7f))) * Quaternion.Euler(-80, 0, 0));
            Free(ride, On(.10f, .38f, .22f) + flat * new Vector3(.40f, .10f + surf * .05f + tilt * .003f, .06f), flat * Tilt(-14 + surf * 8) * Quaternion.Euler(-85, 0, 0)); Free(block, guardAt + guardQ * new Vector3(.10f, .11f, -.05f), flat * Quaternion.Euler(0, 0, 70)); Free(cheer, On(.10f, .86f, .30f) + Vector3.up * Mathf.Sin(idle * 9) * .04f, Tilt(-85));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1; var sh = On(0, .355f, .222f * side); var wr = s == 0 ? near : far; var el = Bend(sh, ref wr, .265f, .27f, new Vector3(-.55f, -.45f, .62f * side)); Set(Arm + s, sh, Hang(el - sh, Vector3.right)); Set(Fore + s, el, Hang(wr - el, Vector3.up + Vector3.right * .4f)); Set(Hand + s, wr, s == 0 ? nearQ : farQ);
            }

            // ---- his hair is water: it streams behind him and never stands still
            var hd = bone[Head].localRotation; if (flipped) hd = new Quaternion(-hd.x, -hd.y, hd.z, hd.w); int b = Links; Root(0, ref b, neck + hd * new Vector3(-.11f, .34f, 0), hd * new Vector3(-1, -.12f, 0), dt); Root(1, ref b, neck + hd * new Vector3(-.12f, .20f, 0), hd * new Vector3(-.75f, -1, 0), dt); fresh = false;

            // ---- material: glowing eyes, hurt flash, spawn protection, wet shine while the water is with him
            heat = Damp(heat, 1 + sweep * 1.4f + Mathf.Max(ride, block) * .9f + cheer * .5f, 14, dt); mat.SetFloat(HeatId, heat); mat.SetFloat(HexId, hush); mat.SetFloat(SignId, hush * (1.2f + Mathf.Sin(idle * 8) * .4f)); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); mat.SetColor(FlashId, hurt); gunMat.SetColor(FlashId, hurt); bool safe = p.shield > 0; mat.SetFloat(RimId, 1.15f + Mathf.Max(ride, block) * .5f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f);
            if (shownWeapon != p.weapon) { shownWeapon = p.weapon; var m = Art.Mesh(p.weapon > 0 && p.weapon < 4 ? "Bazooka" + p.weapon : "Bazooka"); gunMesh.sharedMesh = flipped ? Mirror(m) : m; }
        }

        /// <summary>One strand: points in the world pulled by gravity, by waves that run down along it, and by its own stiffness.</summary>
        void Root(int k, ref int b, Vector3 root, Vector3 rest, float dt)
        {
            var d = Defs[k]; var x = at[k]; var o = old[k]; if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(Vector3.right); var side = Vector3.Cross(Vector3.up, fwd); float t = Mathf.Max(dt, .0005f);
            Vector3 Rest(int i) { float u = i / (float)d.n; return Quaternion.AngleAxis(Mathf.Sin(idle * 5.2f - u * 4.4f + k * 2) * (9 + 10 * u), side) * Quaternion.AngleAxis(Mathf.Sin(idle * 3.4f - u * 3 + k) * 12, Vector3.up) * rest; }
            if (fresh) { x[0] = top; for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + Rest(i) * d.seg; System.Array.Copy(x, o, x.Length); }
            float keep = Mathf.Exp(-d.drag * t); o[0] = x[0] = top;
            for (int i = 1; i <= d.n; i++) { var v = (x[i] - o[i]) * keep; o[i] = x[i]; x[i] += v + Vector3.down * (d.gravity * t * t); x[i] = Vector3.Lerp(x[i], x[i - 1] + Rest(i) * d.seg, 1 - Mathf.Exp(-d.stiff * Mathf.Lerp(2, .6f, i / (float)d.n) * t * .35f)); }
            for (int i = 1; i <= d.n; i++) x[i] = x[i - 1] + (x[i] - x[i - 1]).normalized * d.seg;
            for (int i = 0; i < d.n; i++, b++) { bone[b].position = x[i]; bone[b].rotation = Hang(x[i + 1] - x[i], fwd); }
        }
    }
}
