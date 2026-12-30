using UnityEngine;

namespace Wyrwa
{
    /// <summary>Koper, animated in code from rigid parts: every pose reacts to speed, aim, landing and digging at once.</summary>
    public sealed class HeroView : MonoBehaviour
    {
        Transform body, torso, head, handA, handB, footA, footB, gun, drill, armA, armB, legA, legB; Material mat, gunMat; MaterialPropertyBlock mpb; Renderer[] rends; GameObject bubble;
        float phase, squash = 1, squashV, lean, yaw = 1, lookUp, flash, recoil, lastVy, land, idle, spin; bool wasGround; Vector2 lastPos; static readonly int FlashId = Shader.PropertyToID("_Flash");
        public Vector3 Muzzle => gun.TransformPoint(new Vector3(1.0f, 0.1f, 0)); public bool stepped;

        public static HeroView Create(int team, Transform parent)
        {
            var g = new GameObject("Hero"); g.transform.SetParent(parent, false); var h = g.AddComponent<HeroView>(); h.Build(team); return h;
        }
        Transform Part(string mesh, Transform p) { var h = new GameObject(mesh + " joint").transform; h.SetParent(p, false); Art.Make(mesh, mat, h); return h; }
        void Build(int team)
        {
            mat = Art.Toon("hero" + team, .028f, 0, 0, Art.Team[team]); idle = Random.value * 9;
            body = new GameObject("body").transform; body.SetParent(transform, false);
            torso = Part("Torso", body); head = Part("Head", body); footA = Part("Foot", body); footB = Part("Foot", body); gun = Part("Bazooka", body); handA = Part("Hand", body); handB = Part("Hand", body); drill = Part("Drill", body); armA = Part("Limb", body); armB = Part("Limb", body); legA = Part("Limb", body); legB = Part("Limb", body);
            rends = GetComponentsInChildren<Renderer>(); mpb = new MaterialPropertyBlock();
            bubble = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(bubble.GetComponent<Collider>()); bubble.transform.SetParent(transform, false); bubble.transform.localPosition = new Vector3(0, .9f, -.6f); bubble.transform.localScale = Vector3.one * 2.9f; bubble.GetComponent<Renderer>().sharedMaterial = Art.Fx(1, 2);
            var c = bubble.GetComponent<MeshFilter>().mesh; var col = new Color[c.vertexCount]; for (int i = 0; i < col.Length; i++) col[i] = new Color(.6f, .95f, 1, .8f); c.colors = col;
        }
        public void Hurt() => flash = 1; public void Shoot() => recoil = 1;

        static void Limb(Transform l, Vector3 a, Vector3 b, float w) { l.localPosition = a; var d = b - a; float len = d.magnitude; l.localRotation = Quaternion.FromToRotation(Vector3.up, d); l.localScale = new Vector3(w, Mathf.Max(len, .01f), w); }

        public void Pose(in PlayerState p, float dt, bool celebrate)
        {
            if (!p.alive) { if (gameObject.activeSelf) gameObject.SetActive(false); return; }
            if (!gameObject.activeSelf) { gameObject.SetActive(true); lastPos = new Vector2(p.pos.x, p.pos.y); }
            var pos = new Vector2(p.pos.x, p.pos.y); transform.position = new Vector3(pos.x, pos.y, 0);
            Vector2 vel = new Vector2(p.vel.x, p.vel.y); float speed = Mathf.Abs(vel.x), dir = p.facing; stepped = false;
            // Spring for squash and stretch
            if (p.grounded && !wasGround) { squashV -= Mathf.Clamp(-lastVy * .32f, 1.5f, 7); land = 1; } if (!p.grounded && wasGround && vel.y > 5) squashV += 5;
            wasGround = p.grounded; lastVy = vel.y; float target = p.grounded ? 1 : 1 + Mathf.Clamp(Mathf.Abs(vel.y) * .008f, 0, .16f);
            for (int i = 0; i < 2; i++) { squashV += (target - squash) * 420 * dt * .5f; squashV *= Mathf.Exp(-17 * dt * .5f); squash += squashV * dt * .5f; } squash = Mathf.Clamp(squash, .62f, 1.35f);
            flash = Mathf.MoveTowards(flash, 0, dt * 6); recoil = Mathf.MoveTowards(recoil, 0, dt * 5.5f); land = Mathf.MoveTowards(land, 0, dt * 5); idle += dt;

            yaw = Mathf.MoveTowards(yaw, dir, dt * 14);
            // A three-quarter view: the face always turns a little towards the camera
            float turn = Mathf.Lerp(152, 28, yaw * .5f + .5f), side = yaw > 0 ? 1 : -1;          // side keeps the bazooka on the camera's side
            var face = Quaternion.Euler(0, turn, 0); float local = Mathf.Cos(p.aim) * dir, up = Mathf.Sin(p.aim); float aimDeg = Mathf.Atan2(up, Mathf.Abs(local)) * Mathf.Rad2Deg;
            bool drilling = p.drill > 0; float step = 0, bob = 0;
            if (drilling)
            {
                spin += dt * 1600; var q = Quaternion.Euler(0, 0, Mathf.Atan2(p.drillDir.y, p.drillDir.x) * Mathf.Rad2Deg); body.localPosition = new Vector3(0, .85f, 0); body.localRotation = q; body.localScale = Vector3.one;
                torso.localPosition = new Vector3(-.75f, 0, 0); torso.localRotation = Quaternion.Euler(spin * .5f, 0, -90); head.localPosition = new Vector3(-.35f, -.1f, 0); head.localRotation = Quaternion.identity; drill.gameObject.SetActive(true); drill.localPosition = new Vector3(.25f, 0, 0); drill.localRotation = Quaternion.Euler(spin, 0, 0); drill.localScale = Vector3.one * 1.05f;
                footA.localPosition = new Vector3(-1.15f, .15f + .1f * Mathf.Sin(spin * .02f), -.1f); footB.localPosition = new Vector3(-1.15f, -.1f - .1f * Mathf.Sin(spin * .02f), .1f); footA.localRotation = footB.localRotation = Quaternion.Euler(0, 0, -80);
                handA.localPosition = new Vector3(.1f, .2f, -.35f); handB.localPosition = new Vector3(.1f, -.1f, .35f); gun.localPosition = new Vector3(-.7f, .2f, .45f); gun.localRotation = Quaternion.identity;
                foreach (var l in new[] { armA, armB, legA, legB }) l.localScale = Vector3.zero; Finish(p); return;
            }
            drill.gameObject.SetActive(false);
            float rel = vel.x * dir;                                                           // running backwards is fine
            if (p.grounded) { float was = phase; phase += rel * dt * 1.25f; if (speed > 2 && Mathf.Floor(was) != Mathf.Floor(phase)) stepped = true; step = Mathf.Clamp01(speed / 8); bob = Mathf.Abs(Mathf.Sin(phase * Mathf.PI)) * .10f * step; }
            else phase = Mathf.Lerp(phase, Mathf.Round(phase), dt * 5);
            lean = Mathf.Lerp(lean, Mathf.Clamp(-rel * 1.5f, -16, 16) + (p.wall != 0 && !p.grounded ? 8 : 0), 1 - Mathf.Exp(-dt * 12));
            body.localRotation = face * Quaternion.Euler(0, 0, lean); body.localPosition = new Vector3(0, bob, 0); float sq = 1 / Mathf.Sqrt(squash); body.localScale = new Vector3(sq, squash, sq);
            float breathe = Mathf.Sin(idle * 2.6f) * .015f; torso.localPosition = new Vector3(0, .40f + breathe - land * .06f, 0); torso.localRotation = Quaternion.Euler(0, Mathf.Sin(phase * Mathf.PI) * 12 * step, 0);
            lookUp = Mathf.Lerp(lookUp, aimDeg, 1 - Mathf.Exp(-dt * 16)); head.localPosition = new Vector3(.05f - lean * -.003f, .98f + breathe * 2 - land * .1f + bob * .4f, 0); head.localRotation = Quaternion.Euler(0, -turn * .0f, lookUp * .42f + Mathf.Sin(phase * Mathf.PI * 2) * 3 * step);
            // Feet: a cycle on the ground, trailing in the air
            bool onGround = p.grounded; Vector3 F(float ph, float z, float air) { if (!onGround) { float t = Mathf.Clamp(-vel.y * .02f, -.3f, .25f); return new Vector3(-.12f * air + Mathf.Clamp(-rel * .012f, -.14f, .14f), .10f + t * .5f + .14f * (air + 1) * .5f, z); } float a = ph * Mathf.PI; return new Vector3(Mathf.Cos(a) * .42f * step + (1 - step) * .06f * air, Mathf.Max(0, Mathf.Sin(a)) * .34f * step, z); }
            Vector3 fa = F(-phase, -.17f, 1), fb = F(-phase + 1, .17f, -1); footA.localPosition = fa; footB.localPosition = fb; float roll = p.grounded ? 34 * step : 26;
            footA.localRotation = Quaternion.Euler(0, 0, -fa.y * roll * 3.2f); footB.localRotation = Quaternion.Euler(0, 0, -fb.y * roll * 3.2f);
            Limb(legA, new Vector3(0, .42f, -.13f), fa + new Vector3(-.05f, .25f, 0), 1); Limb(legB, new Vector3(0, .42f, .13f), fb + new Vector3(-.05f, .25f, 0), 1);
            // Both paws hold the bazooka
            float kick = recoil * recoil; var flat = Quaternion.Inverse(body.localRotation) * (side > 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0)); var aimQ = flat * Quaternion.Euler(0, 0, aimDeg + kick * 14);
            var sh = new Vector3(.08f, .80f + breathe, -.34f * side); gun.localPosition = sh + aimQ * new Vector3(.12f - kick * .34f, 0, 0); gun.localRotation = aimQ;
            if (celebrate) { float w = Mathf.Sin(idle * 9); gun.localPosition = new Vector3(0, 1.75f + w * .12f, 0); aimQ = flat * Quaternion.Euler(0, 0, 12 * w); gun.localRotation = aimQ; }
            Vector3 ha = gun.localPosition + aimQ * new Vector3(.02f, -.16f, -.05f), hb = gun.localPosition + aimQ * new Vector3(.42f, -.12f, .06f); handA.localPosition = ha; handB.localPosition = hb; handA.localRotation = handB.localRotation = aimQ;
            Limb(armA, new Vector3(-.02f, .74f, -.26f * side), ha, .95f); Limb(armB, new Vector3(.05f, .74f, .22f * side), hb, .95f); Finish(p);
        }
        void Finish(in PlayerState p)
        {
            Color c = Color.white; c.a = flash * .85f; mpb.SetColor(FlashId, c); foreach (var r in rends) r.SetPropertyBlock(mpb);
            if (gunMat == null || shownWeapon != p.weapon) { shownWeapon = p.weapon; gunMat = p.weapon == 0 ? mat : Art.Toon("gun" + p.weapon, .035f, .15f, 0, Art.Team[p.team]); if (p.weapon > 0) gunMat.SetColor("_LineColor", Art.Rarity[p.weapon]); gun.GetComponentInChildren<MeshRenderer>().sharedMaterial = gunMat; }
            bubble.SetActive(p.shield > 0); if (p.shield > 0) bubble.transform.localScale = Vector3.one * (2.8f + Mathf.Sin(idle * 7) * .08f);
        }
        int shownWeapon = -1;
    }
}
