using System;

namespace Wyrwa
{
    /// <summary>
    /// Player movement. Pure function of terrain, state and input: the host runs it for everyone,
    /// and a wifi client runs the same code to predict its own hero without waiting for the host.
    /// </summary>
    public static class Movement
    {
        static bool Block(Terrain t, float x, float y, bool drill) => drill ? t.SolidMetal(x, y) : t.Solid(x, y);

        /// <summary>True when a hero standing with feet at (x,y) would overlap solid ground.</summary>
        public static bool Overlaps(Terrain t, float x, float y, bool drill = false)
        {
            const float w = Tune.HalfW, h = Tune.Height;
            if (x < w + 0.3f || x > Terrain.Width - w - 0.3f || y < 0.2f || y > Terrain.HeightU + 5f) return true;
            // Rounded corners at the feet and head keep movement smooth over rubble.
            if (Block(t, x, y + 0.02f, drill) || Block(t, x - w * 0.6f, y + 0.05f, drill) || Block(t, x + w * 0.6f, y + 0.05f, drill)) return true;
            for (float yy = 0.25f; yy < h - 0.2f; yy += 0.24f)
                if (Block(t, x - w, y + yy, drill) || Block(t, x + w, y + yy, drill)) return true;
            if (Block(t, x, y + h, drill) || Block(t, x - w * 0.6f, y + h - 0.05f, drill) || Block(t, x + w * 0.6f, y + h - 0.05f, drill)) return true;
            return Block(t, x, y + 0.6f, drill) || Block(t, x, y + 1.1f, drill);
        }

        public static void Step(Terrain t, MapData map, ref PlayerState p, in PlayerInput inp, float dt)
        {
            bool jumpHit = inp.Has(Btn.Jump) && (p.prev & Btn.Jump) == 0;
            bool drillHit = inp.Has(Btn.Drill) && (p.prev & Btn.Drill) == 0;
            float mx = M.Clamp(inp.move / 100f, -1, 1);
            p.aim = inp.aim;
            float ca = (float)Math.Cos(p.aim);
            if (Math.Abs(ca) > 0.08f) p.facing = (sbyte)(ca > 0 ? 1 : -1);

            p.drillCd = Math.Max(0, p.drillCd - dt); p.stun = Math.Max(0, p.stun - dt);
            p.jumpBuffer = jumpHit ? Tune.JumpBuffer : Math.Max(0, p.jumpBuffer - dt);
            p.coyote = p.grounded ? Tune.Coyote : Math.Max(0, p.coyote - dt);

            if (drillHit && p.drillCd <= 0 && !p.Drilling)
            {
                p.drill = Tune.DrillTime; p.drillCd = Tune.DrillCooldown; p.drillDir = V2.FromAngle(p.aim);
            }

            if (p.Drilling)
            {
                p.drill -= dt; p.vel = p.drillDir * Tune.DrillSpeed; p.airJumps = Tune.AirJumps; p.grounded = false;
                if (p.drill <= 0) { p.drill = 0; p.vel = p.drillDir * 13f; }
                Move(t, ref p, dt, true);
            }
            else
            {
                Unstick(t, ref p);
                float target = mx * Tune.Run;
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

                Move(t, ref p, dt, false);
            }

            // Jump pads
            if (p.vel.y <= 1f)
                foreach (var pad in map.pads)
                    if (Math.Abs(p.pos.x - pad.x) < 1.15f && p.pos.y > pad.y - 0.3f && p.pos.y < pad.y + 0.55f)
                    { p.vel.y = Tune.PadBoost; p.grounded = false; p.coyote = 0; p.airJumps = Tune.AirJumps; p.pos.y = Math.Max(p.pos.y, pad.y); }

            p.prev = inp.buttons; p.lastSeq = inp.seq;
        }

        static void Jumped(ref PlayerState p) { p.jumpBuffer = 0; p.coyote = 0; p.grounded = false; p.stun = 0; }

        static void Move(Terrain t, ref PlayerState p, float dt, bool drill)
        {
            bool wasGrounded = p.grounded; p.grounded = false;
            // Horizontal, in short steps, climbing small bumps
            float dx = p.vel.x * dt; int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dx) / 0.15f)); float sx = dx / n;
            for (int i = 0; i < n && dx != 0; i++)
            {
                float nx = p.pos.x + sx;
                if (!Overlaps(t, nx, p.pos.y, drill)) { p.pos.x = nx; continue; }
                bool climbed = false; float max = wasGrounded ? Tune.StepUp : 0.3f;
                if (p.vel.y <= 6f)
                    for (float up = 0.05f; up <= max; up += 0.05f)
                        if (!Overlaps(t, nx, p.pos.y + up, drill)) { p.pos.x = nx; p.pos.y += up; climbed = true; break; }
                if (!climbed) { p.vel.x = 0; break; }
            }
            // Vertical
            float dy = p.vel.y * dt; n = Math.Max(1, (int)Math.Ceiling(Math.Abs(dy) / 0.15f)); float sy = dy / n;
            for (int i = 0; i < n && dy != 0; i++)
            {
                float ny = p.pos.y + sy;
                if (!Overlaps(t, p.pos.x, ny, drill)) { p.pos.y = ny; continue; }
                if (sy > 0)
                {   // slide around the corner of a ledge instead of bumping the head
                    bool slid = false;
                    for (float o = 0.08f; o <= 0.32f && !slid; o += 0.08f)
                    {
                        if (!Overlaps(t, p.pos.x + o, ny, drill)) { p.pos.x += o; p.pos.y = ny; slid = true; }
                        else if (!Overlaps(t, p.pos.x - o, ny, drill)) { p.pos.x -= o; p.pos.y = ny; slid = true; }
                    }
                    if (slid) continue;
                    p.vel.y = 0; break;
                }
                float lo = 0, hi = -sy;                              // refine the contact height
                for (int k = 0; k < 6; k++) { float mid = (lo + hi) * 0.5f; if (Overlaps(t, p.pos.x, p.pos.y - mid, drill)) hi = mid; else lo = mid; }
                p.pos.y -= lo; p.vel.y = 0; Land(ref p); break;
            }
            // Stay glued to slopes when walking downhill
            if (!p.grounded && wasGrounded && p.vel.y <= 0 && !drill)
                for (float d = 0.05f; d <= 0.45f; d += 0.05f)
                    if (Overlaps(t, p.pos.x, p.pos.y - d)) { p.pos.y -= d - 0.05f; p.vel.y = 0; Land(ref p); break; }
        }

        static void Land(ref PlayerState p) { p.grounded = true; p.airJumps = Tune.AirJumps; }

        static void Unstick(Terrain t, ref PlayerState p)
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
