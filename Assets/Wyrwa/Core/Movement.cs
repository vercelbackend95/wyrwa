using System;

namespace Wyrwa
{
    /// <summary>
    /// Player movement. Pure function of terrain, state and input: the host runs it for everyone,
    /// and a wifi client runs the same code to predict its own hero without waiting for the host.
    /// </summary>
    public static partial class Movement
    {
        static bool Block(Terrain t, float x, float y) => t.Solid(x, y);

        /// <summary>True when a hero standing with feet at (x,y) would overlap solid ground.</summary>
        public static bool Overlaps(Terrain t, float x, float y)
        {
            const float w = Tune.HalfW, h = Tune.Height;
            if (x < w + 0.3f || x > Terrain.Width - w - 0.3f || y < 0.2f || y > Terrain.HeightU + 5f && y < Terrain.Loft) return true;
            // Rounded corners at the feet and head keep movement smooth over rubble.
            if (Block(t, x, y + 0.02f) || Block(t, x - w * 0.6f, y + 0.05f) || Block(t, x + w * 0.6f, y + 0.05f)) return true;
            for (float yy = 0.25f; yy < h - 0.2f; yy += 0.24f)
                if (Block(t, x - w, y + yy) || Block(t, x + w, y + yy)) return true;
            if (Block(t, x, y + h) || Block(t, x - w * 0.6f, y + h - 0.05f) || Block(t, x + w * 0.6f, y + h - 0.05f)) return true;
            return Block(t, x, y + 0.6f) || Block(t, x, y + 1.1f);
        }

        public static void Step(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            bool jumpHit = inp.Has(Btn.Jump) && (p.prev & Btn.Jump) == 0;
            float mx = M.Clamp(inp.move / 100f, -1, 1);
            p.aim = inp.aim;
            float ca = (float)Math.Cos(p.aim);
            if (Math.Abs(ca) > 0.08f) p.facing = (sbyte)(ca > 0 ? 1 : -1);

            p.cd1 = Math.Max(0, p.cd1 - dt); p.cd2 = Math.Max(0, p.cd2 - dt); p.cd3 = Math.Max(0, p.cd3 - dt); p.silence = Math.Max(0, p.silence - dt); p.stun = Math.Max(0, p.stun - dt); p.slow = Math.Max(0, p.slow - dt); p.frenzy = Math.Max(0, p.frenzy - dt);
            var rules = Heroes.Rules(p.hero); if (p.Held) { Haul(t, ref p, dt); p.prev = inp.buttons; p.lastSeq = inp.seq; return; }
            p.jumpBuffer = jumpHit ? Tune.JumpBuffer : Math.Max(0, p.jumpBuffer - dt);
            p.coyote = p.grounded ? Tune.Coyote : Math.Max(0, p.coyote - dt);

            if (rules != null && rules.Move(t, map, ref p, inp, dt)) { p.prev = inp.buttons; p.lastSeq = inp.seq; return; }
            if (p.Uses(SkillKind.Slam, inp.buttons, out int slot))
            { p.SetCd(slot, Heroes.All[p.hero].skills[slot].cooldown); p.slam = 1; p.slamTime = Tune.SlamRise; p.vel = new V2(p.vel.x * 0.4f, 3 * Tune.SlamLeap / Tune.SlamRise); p.grounded = false; p.shield = 0; }

            bool slamming = p.slam != 0;
            if (slamming)
            {   // up with a little steering: fast at first, then he hangs in the air (or under a ceiling) until the time is over; then straight down until something solid stops it
                p.slamTime -= dt; p.wall = 0; p.vel.x = M.Approach(p.vel.x, mx * 6f, 60f * dt);
                if (p.slam == 1) { float left = p.slamTime / Tune.SlamRise; if (left <= 0) p.slam = 2; else p.vel.y = Math.Max(0.4f, 3 * Tune.SlamLeap / Tune.SlamRise * left * left); }
                if (p.slam == 2) p.vel = new V2(M.Clamp(p.vel.x, -3f, 3f), -Tune.SlamFall);
                Unstick(t, ref p); Move(t, ref p, dt);
                if (p.slam == 2 && p.grounded) { p.slam = 0; p.vel.x = 0; }
            }
            else
            {
                Unstick(t, ref p);
                float target = mx * Tune.Run * (rules?.Run(p) ?? 1) * (p.slow > 0 ? p.slowTo : 1) * (p.frenzy > 0 ? Tune.FrenzyRun : 1) * (p.flag ? Tune.FlagRun : 1);
                if (p.stun <= 0)
                {
                    if (p.grounded)
                        p.vel.x = M.Approach(p.vel.x, target, (Math.Abs(mx) > 0.1f && Math.Sign(mx) == Math.Sign(p.vel.x + mx * 0.01f) ? Tune.AccGround : Tune.Friction + Tune.AccGround * 0.3f) * dt);
                    else if (Math.Abs(mx) > 0.1f)
                    {
                        // Keep blast momentum: steering never slows a hero who is already flying faster that way.
                        bool faster = Math.Sign(mx) == Math.Sign(p.vel.x) && Math.Abs(p.vel.x) > Math.Abs(target);
                        p.vel.x = M.Approach(p.vel.x, target, (faster ? Tune.AirDrag : Tune.AccAir) * dt);
                    }
                    else p.vel.x = M.Approach(p.vel.x, 0, Tune.AirDrag * dt);
                }

                // Walls
                p.wall = 0;
                if (!p.grounded)
                {
                    bool l = t.Solid(p.pos.x - Tune.HalfW - 0.14f, p.pos.y + 0.9f), r = t.Solid(p.pos.x + Tune.HalfW + 0.14f, p.pos.y + 0.9f);
                    if (l && mx < 0.1f) p.wall = -1; else if (r && mx > -0.1f) p.wall = 1; else if (l) p.wall = -1; else if (r) p.wall = 1;
                }

                if (p.jumpBuffer > 0)
                {
                    if (p.coyote > 0) { p.vel.y = Tune.Jump; Jumped(ref p); }
                    else if (p.wall != 0) { p.vel = new V2(-p.wall * Tune.WallJumpX, Tune.WallJumpY); p.airJumps = Tune.AirJumps; Jumped(ref p); }
                    else if (p.airJumps > 0) { p.airJumps--; p.vel.y = Tune.AirJump; Jumped(ref p); }
                }

                bool holding = inp.Has(Btn.Jump), down = inp.Has(Btn.Down);
                float g = p.vel.y > 0 ? (holding || p.stun > 0 || p.vel.y > Tune.Jump ? Tune.GravUp : Tune.GravUp * 1.9f) : Tune.GravDown;
                float maxFall = down ? Tune.FastFall : Tune.MaxFall;
                if (down) g *= 1.8f;
                p.vel.y = Math.Max(p.vel.y - g * dt, -maxFall);
                if (p.wall != 0 && !down && p.vel.y < -Tune.WallSlide && Math.Sign(mx) == p.wall && Math.Abs(mx) > 0.3f)
                    p.vel.y = M.Approach(p.vel.y, -Tune.WallSlide, 160f * dt);

                Move(t, ref p, dt);
            }

            // Jump pads
            if (p.vel.y <= 1f && !slamming)
                foreach (var pad in map.pads)
                    if (Math.Abs(p.pos.x - pad.x) < 1.15f && p.pos.y > pad.y - 0.3f && p.pos.y < pad.y + 0.55f)
                    { p.vel.y = Tune.PadBoost; p.grounded = false; p.coyote = 0; p.airJumps = Tune.AirJumps; p.pos.y = Math.Max(p.pos.y, pad.y); }

            p.prev = inp.buttons; p.lastSeq = inp.seq;
        }

        static void Jumped(ref PlayerState p) { p.jumpBuffer = 0; p.coyote = 0; p.grounded = false; p.stun = 0; }

        /// <summary>Somebody has him: he hangs where he is, or is pulled straight to a point. Solid ground stops him, he slides along it when he can.</summary>
        static void Haul(Terrain t, ref PlayerState p, float dt)
        {
            p.wall = 0; p.jumpBuffer = p.coyote = 0; p.vel = default; p.bind = Math.Max(0, p.bind - dt); if (p.drag <= 0) { p.grounded = Overlaps(t, p.pos.x, p.pos.y - 0.06f); return; }
            p.drag = Math.Max(0, p.drag - dt); p.grounded = false; p.airJumps = Tune.AirJumps; var was = p.pos; var d = p.dragTo - p.pos; float len = Math.Min(d.Len, p.dragSpeed * dt); if (len < 1e-4f) return; int n = Math.Max(1, (int)Math.Ceiling(len / 0.12f)); var s = d.Norm * (len / n); bool inside = Overlaps(t, p.pos.x, p.pos.y);
            for (int i = 0; i < n; i++)
            {
                if (inside || !Overlaps(t, p.pos.x + s.x, p.pos.y + s.y)) { p.pos = p.pos + s; continue; }
                float side = Math.Abs(s.x) + Math.Abs(s.y); bool x = Math.Abs(d.x) > 0.05f && !Overlaps(t, p.pos.x + Math.Sign(d.x) * side, p.pos.y); if (x) p.pos.x += Math.Sign(d.x) * Math.Min(side, Math.Abs(d.x)); else if (Math.Abs(d.y) > 0.05f && !Overlaps(t, p.pos.x, p.pos.y + Math.Sign(d.y) * side)) p.pos.y += Math.Sign(d.y) * Math.Min(side, Math.Abs(d.y)); else break;
            }
            p.vel = (p.pos - was) * (1 / dt);
        }

        internal static void Move(Terrain t, ref PlayerState p, float dt)
        {
            bool wasGrounded = p.grounded; p.grounded = false;
            // Horizontal, in short steps, climbing small bumps
            float dx = p.vel.x * dt; int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dx) / 0.15f)); float sx = dx / n;
            for (int i = 0; i < n && dx != 0; i++)
            {
                float nx = p.pos.x + sx;
                if (!Overlaps(t, nx, p.pos.y)) { p.pos.x = nx; continue; }
                bool climbed = false; float max = wasGrounded ? Tune.StepUp : 0.3f;
                if (p.vel.y <= 6f)
                    for (float up = 0.05f; up <= max; up += 0.05f)
                        if (!Overlaps(t, nx, p.pos.y + up)) { p.pos.x = nx; p.pos.y += up; climbed = true; break; }
                if (!climbed) { p.vel.x = 0; break; }
            }
            // Vertical
            float dy = p.vel.y * dt; n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dy) / 0.15f)); float sy = dy / n;
            for (int i = 0; i < n && dy != 0; i++)
            {
                float ny = p.pos.y + sy;
                if (!Overlaps(t, p.pos.x, ny)) { p.pos.y = ny; continue; }
                if (sy > 0)
                {   // slide around the corner of a ledge instead of bumping the head
                    bool slid = false;
                    for (float o = 0.08f; o <= 0.32f && !slid; o += 0.08f)
                    {
                        if (!Overlaps(t, p.pos.x + o, ny)) { p.pos.x += o; p.pos.y = ny; slid = true; }
                        else if (!Overlaps(t, p.pos.x - o, ny)) { p.pos.x -= o; p.pos.y = ny; slid = true; }
                    }
                    if (slid) continue;
                    p.vel.y = 0; break;
                }
                float lo = 0, hi = -sy;                              // refine the contact height
                for (int k = 0; k < 6; k++) { float mid = (lo + hi) * 0.5f; if (Overlaps(t, p.pos.x, p.pos.y - mid)) hi = mid; else lo = mid; }
                p.pos.y -= lo; p.vel.y = 0; Land(ref p); break;
            }
            // Stay glued to slopes when walking downhill
            if (!p.grounded && wasGrounded && p.vel.y <= 0)
                for (float d = 0.05f; d <= 0.45f; d += 0.05f)
                    if (Overlaps(t, p.pos.x, p.pos.y - d)) { p.pos.y -= d - 0.05f; p.vel.y = 0; Land(ref p); break; }
        }

        static void Land(ref PlayerState p) { p.grounded = true; p.airJumps = Tune.AirJumps; }

        internal static void Unstick(Terrain t, ref PlayerState p)
        {
            if (!Overlaps(t, p.pos.x, p.pos.y)) return;
            for (float r = 0.1f; r <= 1.8f; r += 0.1f)
                for (int k = 0; k < 8; k++)
                {
                    float a = (float)(Math.PI / 2 + (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * Math.PI / 4);
                    float x = p.pos.x + (float)Math.Cos(a) * r, y = p.pos.y + (float)Math.Sin(a) * r;
                    if (!Overlaps(t, x, y)) { p.pos = new V2(x, y); return; }
                }
        }
    }
}
