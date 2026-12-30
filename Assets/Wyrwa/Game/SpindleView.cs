using System.Collections.Generic;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>Spindle, animated in code like the devil (HeroView): one skinned mesh, poses worked out facing right with the near arm towards the camera, a mirrored mesh for the other side.
    /// The near arm is the machine: it telescopes and carries the fist; the far hand always holds the detonator.
    /// As the drill bomb he is drawn by three other meshes: cutting head, bomb, and nothing else.</summary>
    public sealed class SpindleView : HeroBody
    {
        // Bones. The far arm, then the machine arm on the camera side: shoulder plate, upper arm, forearm, the ring that spins round it, two pistons and the fist. Pairs of the legs: near first. The last three hang down his back: the loose end of the scarf
        const int Pelvis = 0, Chest = 1, Waist = 2, Head = 3, Hair = 4, Pack = 5, Whip = 6, Arm = 7, Fore = 8, Hand = 9, Pad = 10, Upper = 11, Lower = 12, Rotor = 13, Sleeve = 14, Rod = 15, Fist = 16, Thigh = 17, Shin = 19, Boot = 21, Remote = 23, Tail = 24, Links = 3, Bones = Tail + Links;
        const float L1 = .300f, L2 = .285f, A1 = .225f, A2 = .220f, M1 = .235f, M2 = .262f, Wrist = .262f, Ankle = .111f, Seg = .145f;
        static readonly Mesh[] bodies = new Mesh[2];
        static readonly int FlashId = Shader.PropertyToID("_Flash"), HeatId = Shader.PropertyToID("_Heat"), RimId = Shader.PropertyToID("_Rim"), HexId = Shader.PropertyToID("_Hex");
        static readonly Color[] Paint = { new Color(.20f, .60f, .95f), new Color(.95f, .17f, .15f) };          // the plates in the colour of his team, as on the devil's cloth

        Transform body, drill, tip; Transform[] bone; SkinnedMeshRenderer skin; Material mat, steel; GameObject ring; bool flipped, wasGround, fresh = true;
        float phase, yaw = 1, idle, flash, recoil, look, lean, run, air, fall, dip, dipV, flinch, flinchV, sway, swayV, whip, whipV, hair, hairV, call, plant, cheer, hush, held, bored, spin, roll, heat = 1, lastVy, faceTurn, blowT = 9, most = 9, rotor, rotorV; int blow; Vector3 fistWas; Vector2 lastPos, lastVel;
        readonly Vector3[] at = new Vector3[Links + 1], old = new Vector3[Links + 1];

        /// <summary>The knuckles.</summary>
        public override Vector3 Muzzle => bone[Fist].TransformPoint(new Vector3(.02f, -.20f, 0));
        /// <summary>Which blow the picture shows (0 none) and how fast the fist is under way, 0 to 1: for the trail.</summary>
        public int Blow => blowT < Length[blow] ? blow : 0; public float Swing { get; private set; }
        static readonly float[] Length = { 0, .34f, .46f, .72f };
        public override Vector3 MouthPos => bone[Head].TransformPoint(new Vector3(.17f, .02f, 0));
        /// <summary>His goggles; as a drill the same two lenses on the bomb.</summary>
        public override Vector3 LampPos => drill.gameObject.activeSelf ? drill.TransformPoint(new Vector3(.1f, .3f, -.3f)) : bone[Head].TransformPoint(new Vector3(.20f, .20f, -.03f));
/// <summary>Warm, though his goggles are cyan: cyan light made his skin green.</summary>
        public override Color LampColor => new Color32(0xFF, 0xDC, 0xB6, 255);
        public override float LampPower => .6f;
        /// <summary>The glowing end of the detonator, for effects.</summary>
        public Vector3 RemotePos => bone[Remote].TransformPoint(new Vector3(0, .185f, 0));

        public override void Hurt() { flash = 1; flinchV += 9; whipV += 260; }
        public override void Shoot() => Punch(1);
        /// <summary>A blow begins: 1 punch, 2 turn of the whole arm, 3 the fist shot out on its pistons.</summary>
        public void Punch(int n) { blow = Mathf.Clamp(n, 1, 3); blowT = 0; most = 9; swayV += n == 2 ? -1.6f : .8f; whipV += n == 3 ? 260 : 150; hairV += n == 3 ? 120 : 70; }
        /// <summary>The fist has met something: it bounces and shakes.</summary>
        public void Hit(int n, Vector2 at) { most = Mathf.Max(.45f, Vector2.Distance(at, bone[Upper].position) - M1 - M2 - .10f); recoil = n == 3 ? 1 : .6f; flinchV -= n == 3 ? 3 : 1; whipV -= 120; }
        public override void Cast() => Call();
        /// <summary>Holds up the detonator and presses.</summary>
        public void Call() { call = 1; swayV += 1.2f; whipV -= 120; }
        /// <summary>Bends down and sets something on the ground.</summary>
        public void Plant() { plant = 1; dipV -= 2.2f; }

        // ---- building
        static Mesh BodyMesh(bool mirror)
        {
            ref var done = ref bodies[mirror ? 1 : 0]; if (done) return done; var b = new SkinBuilder(mirror);
            b.Add("SPelvis", false, Pelvis); b.Add("SChest", false, p => SkinBuilder.Two(Waist, Chest, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.03f, .13f, p.y)))); b.Add("SScarf", false, Chest); b.Add("SHead", false, Head); b.Add("SHair", false, p => SkinBuilder.Two(Head, Hair, Mathf.InverseLerp(.30f, .52f, p.y + Mathf.Abs(p.x) * .4f)));
            b.Add("SPack", false, Pack); b.Add("SAnt", false, Whip); b.Add("SRemote", true, Remote); b.Add("SScarfT", false, p => { float f = Mathf.Clamp(-p.y / Seg - .5f, 0, Links - 1); int i = Mathf.Min((int)f, Links - 2); return SkinBuilder.Two(Tail + i, Tail + i + 1, f - i); });
            foreach (var (mesh, k) in new[] { ("SThigh", Thigh), ("SShin", Shin), ("SBoot", Boot) }) { b.Add(mesh, false, k); b.Add(mesh, true, k + 1); } foreach (var (mesh, k) in new[] { ("SArm", Arm), ("SFore", Fore), ("SHand", Hand) }) b.Add(mesh, true, k);
            foreach (var (mesh, k) in new[] { ("MPad", Pad), ("MArm", Upper), ("MFore", Lower), ("MRotor", Rotor), ("MSleeve", Sleeve), ("MRod", Rod), ("MFist", Fist) }) b.Add(mesh, false, k);
            var bind = new Matrix4x4[Bones]; for (int i = 0; i < Bones; i++) bind[i] = i > Tail ? Matrix4x4.Translate(new Vector3(0, Seg * (i - Tail), 0)) : Matrix4x4.identity; return done = b.Done("Spindle", bind);
        }
        protected override void Build(int team)
        {
            mat = new Material(Art.Toon("spindle" + team, .024f, 0, 0, Paint[team])); mat.SetColor("_LineColor", new Color(.022f, .024f, .032f)); mat.SetFloat("_Lift", .12f); mat.SetFloat(RimId, .75f); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false); bone = new Transform[Bones]; for (int i = 0; i < Bones; i++) { bone[i] = new GameObject("b" + i).transform; bone[i].SetParent(body, false); }
            var s = new GameObject("skin"); s.transform.SetParent(transform, false); skin = s.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = BodyMesh(false); skin.bones = bone; skin.rootBone = transform; skin.localBounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); skin.sharedMaterial = mat; skin.quality = SkinQuality.Bone2; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            drill = new GameObject("drill").transform; drill.SetParent(transform, false); steel = new Material(mat); steel.SetFloat("_Line", .03f); Art.Make("SDrillBody", steel, drill); tip = new GameObject("tip").transform; tip.SetParent(drill, false); Art.Make("SDrillTip", steel, tip); drill.gameObject.SetActive(false);
            ring = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(ring.GetComponent<Collider>()); ring.transform.SetParent(transform, false); ring.transform.localPosition = new Vector3(0, .95f, .5f); ring.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2); var m = ring.GetComponent<MeshFilter>().mesh; var col = new Color[m.vertexCount]; for (int i = 0; i < col.Length; i++) { col[i] = Color.Lerp(Art.Team[team], Color.white, .25f); col[i].a = .35f; } m.colors = col;
        }
        void OnDestroy() { foreach (var m in new[] { mat, steel }) if (m) Destroy(m); }

        // ---- small tools
        static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        static void Spring(ref float x, ref float v, float to, float k, float damp, float dt) { v += ((to - x) * k - v * damp) * dt; x += v * dt; }
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// <summary>Up quickly, hold, and back: the course of a gesture whose clock runs from 1 to 0.</summary>
        static float Bump(float t) => Ease((1 - t) * 6) * Ease(t * 3.2f);
        static Quaternion Tilt(float deg) => Quaternion.Euler(0, 0, -deg);                                                  // positive leans forward
        /// <summary>Turns a part so that it hangs along d and its front looks towards x.</summary>
        public static Quaternion Hang(Vector3 d, Vector3 x) { var y = -d.normalized; x -= y * Vector3.Dot(x, y); if (x.sqrMagnitude < 1e-5f) x = Vector3.right; x.Normalize(); return Quaternion.LookRotation(Vector3.Cross(x, y), y); }
        void Set(int b, Vector3 p, Quaternion q, float stretch = 1, float thick = 1) { bone[b].localScale = new Vector3(thick, stretch, thick); if (flipped) { p.z = -p.z; q = new Quaternion(-q.x, -q.y, q.z, q.w); } bone[b].localPosition = p; bone[b].localRotation = q; }
        /// <summary>Middle joint of a limb with two bones, bent towards the pole. Moves the end when it is out of reach.</summary>
        public static Vector3 Bend(Vector3 a, ref Vector3 c, float l1, float l2, Vector3 pole)
        {
            var d = c - a; float L = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, l1 + l2 - .003f); d.Normalize(); c = a + d * L; float x = (l1 * l1 - l2 * l2 + L * L) / (2 * L); pole -= d * Vector3.Dot(pole, d); return a + d * x + pole.normalized * Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x));
        }

        public override void Pose(in PlayerState p, float dt, bool celebrate)
        {
            if (!p.alive) { if (gameObject.activeSelf) gameObject.SetActive(false); return; }
            var pos = new Vector2(p.pos.x, p.pos.y); if (!gameObject.activeSelf || (pos - lastPos).sqrMagnitude > 16) { gameObject.SetActive(true); fresh = true; }
            dt = Mathf.Clamp(dt, 0, .05f); transform.position = new Vector3(pos.x, pos.y, 0); lastPos = pos; Vector2 vel = new Vector2(p.vel.x, p.vel.y); float dir = p.facing, rel = vel.x * dir, speed = Mathf.Abs(rel); bool ground = p.grounded; stepped = false; idle += dt;
            if (Drill(p, vel, dt)) { wasGround = true; lastVy = 0; fresh = true; return; }

            // What he is doing, as soft weights
            void Toward(ref float w, bool on, float up, float down) => w = Damp(w, on ? 1 : 0, on ? up : down, dt);
            if (ground && !wasGround) { dipV -= Mathf.Clamp(-lastVy * .15f, .6f, 3.2f); flinchV += Mathf.Clamp(-lastVy * .10f, 0, 2.2f); whipV -= Mathf.Clamp(-lastVy * 16, 40, 300); hairV -= Mathf.Clamp(-lastVy * 9, 20, 150); } if (!ground && wasGround && vel.y > 5) { dipV += 1.6f; whipV += 90; } wasGround = ground; lastVy = vel.y;
            Toward(ref hush, p.silence > 0, 9, 5); Toward(ref cheer, celebrate, 7, 9); Toward(ref air, !ground && !p.Held, 18, 20); Toward(ref held, p.Held, 22, 10); fall = Damp(fall, ground ? 0 : Mathf.Clamp(-vel.y / 14, -1, 1), 12, dt); run = Damp(run, ground ? Mathf.Clamp01(speed / 8) : 0, 14, dt);
            blowT += dt; if (blowT > Length[blow]) blow = 0; flash = Mathf.MoveTowards(flash, 0, dt * 6); recoil = Mathf.MoveTowards(recoil, 0, dt * 6); call = Mathf.MoveTowards(call, 0, dt * 1.35f); plant = Mathf.MoveTowards(plant, 0, dt * 2.4f); float press = Bump(call), low = Bump(plant); if (celebrate && call <= 0) call = 1;
            for (int i = 0; i < 2; i++) { float h = dt * .5f; Spring(ref dip, ref dipV, 0, 210, 19, h); Spring(ref flinch, ref flinchV, 0, 190, 15, h); Spring(ref sway, ref swayV, 0, 120, 12, h); Spring(ref whip, ref whipV, 0, 260, 5.5f, h); Spring(ref hair, ref hairV, 0, 240, 13, h); }
            dip = Mathf.Clamp(dip, -.24f, .08f); float push = Mathf.Clamp((vel.x - lastVel.x) * dir, -4, 4); swayV -= push * .18f; whipV += push * 22 + Mathf.Clamp(vel.y - lastVel.y, -3, 3) * 6; hairV += push * 12; whip = Mathf.Clamp(whip, -48, 48); hair = Mathf.Clamp(hair, -13, 13); lastVel = vel;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 13); bool f = yaw < 0; if (f != flipped) { flipped = f; skin.sharedMesh = BodyMesh(f); }
            faceTurn = Mathf.Lerp(90, 30, Mathf.Abs(yaw)); var toWorld = Quaternion.Euler(0, faceTurn, 0); body.localRotation = Quaternion.Euler(0, f ? 180 - faceTurn : faceTurn, 0);
            float up = Mathf.Sin(p.aim), aim = Mathf.Atan2(up, Mathf.Abs(Mathf.Cos(p.aim))) * Mathf.Rad2Deg; look = Damp(look, aim, 18, dt); var flat = Quaternion.Inverse(toWorld);          // flat: the plane of the game, seen from the turned body

            // ---- the blow under way: pull (gathers strength), hit (the fist is out), turn (degrees the arm has gone round), out (how far the pistons are out). Works on the legs and chest too
            float pull = 0, hit = 0, turn = 0, round = 0, out_ = 0, bt = blowT; float S(float a, float b) => Ease((bt - a) / (b - a));
            if (blow == 1) { hit = S(.030f, .072f) * (1 - S(.15f, .34f)); pull = S(0, .03f) * (1 - S(.03f, .07f)); out_ = .72f * S(.035f, .078f) * (1 - S(.13f, .27f)); }
            else if (blow == 2) { round = S(0, .05f) * (1 - S(.34f, .46f)); turn = 360 * Mathf.Clamp01(bt / .34f * (1.25f - .25f * bt / .34f)); out_ = .40f * round; }
            else if (blow == 3) { float go = S(.140f, .180f), home = S(.36f, .70f); pull = S(0, .10f) * (1 - go); hit = go * (1 - home); out_ = (1.40f + .16f * Mathf.Sin(Mathf.Clamp01((bt - .15f) / .14f) * Mathf.PI)) * go * (1 - S(.34f, .60f)); }
            float big = blow == 3 ? 1 : .55f; rotorV = Damp(rotorV, blow == 0 ? 25 : blow == 3 ? 2600 * pull + 500 : 1500, blow == 0 ? 4 : 30, dt); rotor = Mathf.Repeat(rotor + rotorV * dt, 360);

            // ---- hips and legs: a grounded foot moves back exactly as fast as the ground. Short legs, so quick steps
            const float Duty = .30f; float cycle = Mathf.Lerp(.95f, 1.9f, run); if (ground) { float was = phase; phase += rel * dt / cycle; if (speed > 2 && Mathf.Floor(was * 2) != Mathf.Floor(phase * 2)) stepped = true; } float reach = Duty * cycle * .5f, a2 = phase * Mathf.PI * 4;
            float breathe = Mathf.Sin(idle * 2.1f), struggle = Mathf.Sin(idle * 31) * held, hipY = .622f + dip - hush * .03f - low * .19f - pull * big * .10f - hit * big * .05f - round * .04f + breathe * .005f * (1 - run) + (Mathf.Cos(a2 + .9f) * .032f - .02f) * run + cheer * Mathf.Abs(Mathf.Sin(idle * 7)) * .05f; hipY = Mathf.Max(hipY, .35f);
            float hunch = 11 + hush * 14 + run * Mathf.Clamp(rel * 1.1f, -13, 15) - air * 3 + fall * air * 8 + (p.wall != 0 && !ground ? -8 : 0); lean = Damp(lean, hunch, 13, dt); float chestLean = lean + dip * -70 - flinch * 16 + sway * 7 - look * .16f + hit * big * 16 - pull * big * 20 + round * 10 * Mathf.Sin(turn * Mathf.Deg2Rad) - recoil * 5 + low * 30 - press * 9 - cheer * 14 + struggle * 6;
            var hips = new Vector3(-.02f - low * .05f - pull * big * .07f + hit * big * .09f + struggle * .02f, hipY, 0); float sw = Mathf.Sin(phase * Mathf.PI * 2) * run; var pelvis = Quaternion.Euler(sw * 5, sw * 9, -(chestLean * .28f + fall * air * 4)); Set(Pelvis, hips, pelvis);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1 : 1, z = s == 0 ? -.165f : .165f, c = Mathf.Repeat(phase + s * .5f, 1), x, y, tp; if (c < Duty) { x = Mathf.Lerp(reach, -reach, c / Duty); y = 0; tp = Mathf.Max(0, c / Duty - .72f) * 95; } else { float t = (c - Duty) / (1 - Duty); x = Mathf.Lerp(-reach, reach, Ease(t * 1.08f)); y = Mathf.Sin(Mathf.Pow(t, .8f) * Mathf.PI) * .24f; tp = Mathf.Lerp(55, -20, Ease(t)); }
                float going = Ease(run * 1.6f); var go = new Vector3(x - .02f, Ankle + y + Mathf.Max(0, tp) * .0016f, z * .72f); var still = new Vector3(s == 0 ? -.17f - hit * big * .10f : .20f + hit * big * .06f, Ankle, z); var o = Vector3.Lerp(still, go, going); tp *= going;
                var rise = s == 1 ? new Vector3(.20f, .33f, z) : new Vector3(-.20f, .17f, z); var drop = s == 1 ? new Vector3(.18f, .17f, z) : new Vector3(-.16f, .09f, z); float k = fall * .5f + .5f; o = Vector3.Lerp(o, Vector3.Lerp(rise, drop, Ease(k)), air); tp = Mathf.Lerp(tp, Mathf.Lerp(38, 10, k), air);
                o = Vector3.Lerp(o, new Vector3(side * -.03f, Ankle, z * .45f), held); tp *= 1 - held; o = Vector3.Lerp(o, s == 1 ? new Vector3(.25f, Ankle, z) : new Vector3(-.25f, Ankle + .03f, z), low * (1 - air)); if (s == 0) tp += low * 28 * (1 - air);
                var q = Tilt(tp) * Quaternion.Euler(0, s == 0 ? 10 : -16, 0); var hip = hips + pelvis * new Vector3(0, -.035f, .066f * side); var knee = Bend(hip, ref o, L1, L2, new Vector3(1, .1f, .30f * side)); var fwd = new Vector3(1, 0, .22f * side); Set(Thigh + s, hip, Hang(knee - hip, fwd)); Set(Shin + s, knee, Hang(o - knee, fwd)); Set(Boot + s, o, q);
            }

            // ---- chest, pack with its whip, head with its hair
            float twist = 10 - sw * 8 - press * 10 + low * 14 + hit * (24 + 14 * big) - pull * big * 46 - round * 14 * Mathf.Cos(turn * Mathf.Deg2Rad); var chest = Quaternion.Euler(-sw * 4, -twist, 0) * Tilt(chestLean); var spine = hips + pelvis * new Vector3(0, .055f, 0); Set(Chest, spine, chest); Set(Waist, spine, pelvis * Tilt(8)); Vector3 On(float x, float y, float z) => spine + chest * new Vector3(x, y, z);
            var packQ = chest * Quaternion.Euler(sw * 3, 0, dip * 26 + sway * 4 + Mathf.Sin(a2) * 1.6f * run); var packAt = On(-.100f, .215f, 0); Set(Pack, packAt, packQ); Set(Whip, packAt + packQ * new Vector3(-.130f, .180f, .085f), packQ * Quaternion.Euler(whip * .35f, 0, 13 + whip + Mathf.Sin(idle * 2.7f) * 2.5f));
            var neck = On(.018f, .425f, 0); float nod = -look * .55f + 3 + hush * 20 - flinch * 24 + breathe * 1.3f - run * 3 + low * 20 - cheer * 16 - press * 6 - pull * big * 6 + hit * big * 5 + struggle * 9, glance = Mathf.Clamp01(Mathf.PerlinNoise(idle * .35f, 2.2f) * 4 - 2.5f) * (1 - run) * (1 - air) * (blow == 0 ? 1 : 0);
            var headQ = Quaternion.Euler(sw * -3 + hush * 7 - press * 6 + glance * 7, Mathf.Lerp(12, 28, glance) - press * 6, 0) * Tilt(nod); Set(Head, neck, headQ); Set(Hair, neck, headQ * Quaternion.Euler(0, 0, hair + Mathf.Sin(idle * 1.7f) * .8f));

            // ---- the far hand with the detonator: held up in front, higher to press it, down to plant something
            var bent = Quaternion.Slerp(chest, Quaternion.Euler(0, -twist * .6f, 0), .75f); var farAt = spine + bent * new Vector3(.35f, .33f, .27f) + new Vector3(-.04f, -.17f, .02f) * (Mathf.Clamp01(chestLean / 45) + Mathf.Clamp01(-look / 50) * hit) + new Vector3(sw * -.03f, Mathf.Sin(a2 + 1.2f) * .014f * run + breathe * .006f - hush * .05f, 0) + new Vector3(-.14f, .02f, .05f) * hit * big + new Vector3(.03f, .05f, 0) * pull; var farQ = Quaternion.Euler(0, 20, 0) * Tilt(-10 + sway * 5 - lean * .3f); void Free(float k, Vector3 g, Quaternion q) { farAt = Vector3.Lerp(farAt, g, k); farQ = Quaternion.Slerp(farQ, q, k); }
            Free(press, On(.25f, .50f, .24f) + Vector3.up * (.03f + cheer * .08f), Quaternion.Euler(0, 24, 0) * Tilt(-16)); Free(low, new Vector3(.32f, .20f, .12f), Tilt(58)); Free(held, On(.12f, .06f, .16f), chest * Tilt(60));
            { var sh = On(-.005f, .335f, .185f); var el = Bend(sh, ref farAt, A1, A2, new Vector3(-.6f, -.45f, .5f)); Set(Arm, sh, Hang(el - sh, Vector3.right)); Set(Fore, el, Hang(farAt - el, Vector3.up + Vector3.right * .4f)); Set(Hand, farAt, farQ); Set(Remote, farAt + farQ * new Vector3(.100f, .012f, .020f), farQ); }

            // ---- the machine arm. Guard: heavy, in front of the hip, follows the aim a little; a blow stretches it along the aim, or sends it once round the shoulder
            {
                var sh = On(-.006f, .335f, -.262f); Vector3 Way(float deg) => flat * new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad), 0); var a = Way(look); const float Full = M1 + M2 - .004f;
                var wrist = sh + new Vector3(.27f, -.29f, -.17f) + (a - Way(0)) * .20f + new Vector3(sw * .06f, Mathf.Sin(a2 + .4f) * .020f * run + breathe * .006f - hush * .09f + dip * .3f, 0) + new Vector3(-.10f, -.02f, 0) * run + new Vector3(.02f, .10f, 0) * air; void To(float k, Vector3 g) => wrist = Vector3.Lerp(wrist, g, k);
                To(press * .7f, sh + new Vector3(.16f, -.36f, -.14f)); To(low, sh + new Vector3(-.05f, -.40f, -.14f)); To(held, sh + new Vector3(.10f, -.44f, -.03f)); To(cheer * (1 - low), sh + new Vector3(.12f, .40f, -.08f));
                To(pull, sh - a * (.20f + .14f * big) + new Vector3(0, -.10f, -.10f)); To(hit, sh + a * Full + new Vector3(0, 0, -.02f)); if (round > 0) { var w = Way(look - turn) * Full + Vector3.back * .10f; var c = wrist - sh; wrist = sh + Vector3.Slerp(c, w, round); }
                if (hit > .5f || round > .5f) wrist += new Vector3(Mathf.PerlinNoise(idle * 37, 1) - .5f, Mathf.PerlinNoise(3, idle * 41) - .5f, 0) * (.02f + .05f * recoil); out_ = Mathf.Max(0, Mathf.Min(out_, most) - recoil * .08f);
                var el = Bend(sh, ref wrist, M1, M2, new Vector3(-.8f, -.5f, -.7f)); var d = (wrist - el).normalized; float straight = Mathf.Max(hit, round); if (straight > 0) d = Vector3.Slerp(d, round > 0 ? Way(look - turn) : a, straight); wrist = el + d * M2; Vector3 Front(Vector3 v) => new Vector3(-v.y, v.x, 0) + Vector3.forward * .2f; var up1 = el - sh;
                Set(Pad, sh, chest * Tilt(-10 - Mathf.Clamp(Vector3.Angle(up1, Vector3.down), 0, 150) * .38f * Mathf.Sign(up1.x + .05f))); Set(Upper, sh, Hang(up1, Front(up1))); var q = Hang(d, Front(d)); Set(Lower, el, q); Set(Rotor, el, q * Quaternion.Euler(0, rotor, 0));
                float fat = 1 + .32f * Mathf.Min(out_, 1); float s1 = (.22f + .5f * out_) / .219f, s2 = (.24f + .65f * out_) / .243f; Set(Sleeve, el + d * -.22f * (s1 - 1), q, s1, fat); Set(Rod, el - d * (.21f * s2 - .21f - .35f * out_), q, s2, fat); Set(Fist, wrist + d * out_, q * Quaternion.Euler(0, blow == 1 ? -70 * hit : 0, 0)); bone[Fist].localScale = Vector3.one * (1 + Mathf.Min(out_, 1.3f) * .28f);
            }
            var fistAt = bone[Fist].position - transform.position; Swing = fresh ? 0 : Mathf.Clamp01((fistAt - fistWas).magnitude / (dt + .001f) / 9 - .15f); fistWas = fistAt;

            Scarf(On(-.10f, .39f, .06f), dt); fresh = false;

            // ---- material: lamps, hurt flash, spawn protection
            float flicker = hush > .02f ? Mathf.Lerp(1, Mathf.PerlinNoise(idle * 14, 5) > .55f ? .75f : .12f, hush) : 1; heat = Damp(heat, 1 + press * .7f + cheer * .4f + pull * big * 1.6f + hit * big * .8f + round * .5f, 24, dt); mat.SetFloat(HeatId, heat * flicker); mat.SetFloat(HexId, hush); var hurt = new Color(1, .93f, .86f, flash * flash * .8f); mat.SetColor(FlashId, hurt); Shield(p.shield > 0);
        }
        void Shield(bool safe) { mat.SetFloat(RimId, .75f + (safe ? 1.1f + Mathf.Sin(idle * 9) * .5f : 0)); if (ring.activeSelf != safe) ring.SetActive(safe); if (safe) ring.transform.localScale = Vector3.one * (2.7f + Mathf.Sin(idle * 7) * .06f); }

        /// <summary>The other body. He folds into it within a few pictures; the cutting head turns, the bomb behind it shakes and glows more and more.</summary>
        bool Drill(in PlayerState p, Vector2 vel, float dt)
        {
            bool on = p.bore > 0; if (on != drill.gameObject.activeSelf) { drill.gameObject.SetActive(on); skin.enabled = !on; blow = 0; Swing = 0; bored = 0; roll = Mathf.Cos(p.boreDir) < 0 ? 180 : 0; if (!on) { dipV = 1.5f; call = 0; whipV = 300; hairV = 120; } } if (!on) return false;
            bored += dt; if (ring.activeSelf) ring.SetActive(false); flash = Mathf.MoveTowards(flash, 0, dt * 6); float grow = Ease(bored * 9), over = 1 + Mathf.Sin(Mathf.Clamp01(bored * 5) * Mathf.PI) * .18f, end = 1 - Mathf.Clamp01(p.bore / .7f), v = Mathf.Clamp01(vel.magnitude / Spindle.DrillSpeed); spin += dt * (700 + 900 * v);
            roll = Mathf.MoveTowards(roll, Mathf.Cos(p.boreDir) < -.05f ? 180 : Mathf.Cos(p.boreDir) > .05f ? 0 : roll, dt * 900); float shake = .012f + end * .035f; var jit = new Vector3(Mathf.PerlinNoise(idle * 31, 1) - .5f, Mathf.PerlinNoise(2, idle * 29) - .5f, 0) * shake * 2;
            var dir = new Vector3(Mathf.Cos(p.boreDir), Mathf.Sin(p.boreDir), 0); drill.localPosition = new Vector3(0, Tune.Height * .5f, 0) + dir * .12f + jit; drill.localRotation = Quaternion.Euler(0, 0, p.boreDir * Mathf.Rad2Deg) * Quaternion.Euler(roll + Mathf.Sin(idle * 23) * 4 - 14, 0, 0); drill.localScale = Vector3.one * (.90f * Mathf.Lerp(.35f, 1, grow) * over * (1 + end * end * (.05f + .05f * Mathf.Sin(idle * 40)))); tip.localRotation = Quaternion.Euler(spin, 0, 0);
            float beat = .5f + .5f * Mathf.Sin(idle * Mathf.Lerp(9, 46, end)); steel.SetFloat(HeatId, 1 + end * beat * 2.2f + (1 - grow) * 2); steel.SetColor(FlashId, Color.Lerp(new Color(1, .93f, .86f, flash * flash * .8f), new Color(1, .42f, .12f, .42f * end * beat), end)); return true;
        }

        /// <summary>The loose end of the scarf: points in the world pulled by gravity, wind and their own stiffness.</summary>
        void Scarf(Vector3 root, float dt)
        {
            var rest = new Vector3(-.75f, -.66f, .25f); if (flipped) { root.z = -root.z; rest.z = -rest.z; } var top = body.TransformPoint(root); rest = body.TransformDirection(rest).normalized; var fwd = body.TransformDirection(Vector3.back); float t = Mathf.Max(dt, .0005f), keep = Mathf.Exp(-4.5f * t);
            if (fresh) { at[0] = top; for (int i = 1; i <= Links; i++) at[i] = at[i - 1] + rest * Seg; System.Array.Copy(at, old, at.Length); } old[0] = at[0] = top;
            for (int i = 1; i <= Links; i++) { var v = (at[i] - old[i]) * keep; old[i] = at[i]; at[i] += v + (Vector3.down * 9 + new Vector3(Mathf.Sin(idle * 3.3f + i) * 3, Mathf.Sin(idle * 2.6f + i * 1.3f) * 2, Mathf.Cos(idle * 2.1f + i))) * (t * t); at[i] = Vector3.Lerp(at[i], at[i - 1] + rest * Seg, 1 - Mathf.Exp(-6 * t)); }
            for (int i = 1; i <= Links; i++) at[i] = at[i - 1] + (at[i] - at[i - 1]).normalized * Seg; for (int i = 0; i < Links; i++) { bone[Tail + i].position = at[i]; bone[Tail + i].rotation = Hang(at[i + 1] - at[i], fwd); }
        }
    }

    /// <summary>Joins models into one skinned mesh, one draw call for everything that moves together. HeroView has its own older copy.</summary>
    public sealed class SkinBuilder
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> u0 = new List<Vector2>(), u1 = new List<Vector2>(); readonly List<Vector4> rest = new List<Vector4>(); readonly List<BoneWeight> w = new List<BoneWeight>(); readonly List<int> t = new List<int>(); readonly bool mirror; float seed;
        public SkinBuilder(bool mirror = false) { this.mirror = mirror; }
        public static BoneWeight One(int b) => new BoneWeight { boneIndex0 = b, weight0 = 1 };
        public static BoneWeight Two(int a, int b, float f) => f <= .001f ? One(a) : f >= .999f ? One(b) : new BoneWeight { boneIndex0 = a, weight0 = 1 - f, boneIndex1 = b, weight1 = f };
        public void Add(string mesh, bool flip, int bone) => Add(mesh, flip, p => One(bone));
        /// <summary>flip: the other one of a pair. weight gets the point with the front towards +X.</summary>
        public void Add(string mesh, bool flip, System.Func<Vector3, BoneWeight> weight)
        {
            var m = Art.Mesh(mesh); if (!m) return; int k = v.Count; flip ^= mirror; float z = flip ? -1 : 1; var mv = m.vertices; var mn = m.normals; seed += 1.7f;
            foreach (var q in mv) { var p = new Vector3(-q.x, q.y, -q.z); w.Add(weight(p)); rest.Add(new Vector4(p.x + seed, p.y, p.z, 2)); v.Add(new Vector3(p.x, p.y, p.z * z)); }          // models arrive turned by half a turn
            foreach (var q in mn) n.Add(new Vector3(-q.x, q.y, -q.z * z)); c.AddRange(m.colors); u0.AddRange(m.uv); u1.AddRange(m.uv2); var mt = m.triangles; for (int i = 0; i < mt.Length; i += 3) { t.Add(k + mt[i]); t.Add(k + mt[flip ? i + 2 : i + 1]); t.Add(k + mt[flip ? i + 1 : i + 2]); }
        }
        public Mesh Done(string name, Matrix4x4[] bind)
        {
            var r = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; r.SetVertices(v); r.SetNormals(n); r.SetColors(c); r.SetUVs(0, u0); r.SetUVs(1, u1); r.SetUVs(2, rest); r.boneWeights = w.ToArray(); r.SetTriangles(t, 0); r.bindposes = bind; r.bounds = new Bounds(new Vector3(0, .9f, 0), Vector3.one * 4); return r;
        }
    }
}
