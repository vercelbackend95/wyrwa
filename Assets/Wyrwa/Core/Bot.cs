using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>
    /// A bot plays through the same inputs as a person. It plans on a coarse grid of the current terrain,
    /// so craters and tunnels change where it goes, and it digs when that is shorter.
    /// </summary>
    public sealed partial class Bot
    {
        const int W = 112, H = 64, Air = 8;
        readonly int me; readonly Rng rng; readonly BotTuning lv;
        readonly BotEyes eyes = new BotEyes();     // the only way to know anything about an opponent
        public float skill = 0.6f;
        int target = -1; float rethink, replan, stuckTime, jumpHold, aimErr, errTimer, fireDelay, react;
        V2 lastPos, goal; bool hasCrate; uint seq;
        readonly List<V2> path = new List<V2>(); int step; bool digging; float strafe = 1, strafeTimer, aim;

        // Shared search buffers: bots think one after another on the host
        static readonly float[] cost = new float[W * H * Air]; static readonly int[] from = new int[W * H * Air];
        static readonly int[] seen = new int[W * H * Air]; static int seenId;
        static readonly byte[] cell = new byte[W * H]; static uint cellTick = uint.MaxValue; static Terrain cellTerrain;
        static readonly List<(float f, int s)> heap = new List<(float, int)>();

        public Bot(int me, uint seed, int level = BotLevels.Medium) { this.me = me; lv = BotLevels.Get(level); rng = new Rng(seed); skill = rng.Range(lv.skillMin, lv.skillMax); rethink = rng.Value * 0.3f; replan = rng.Value * 0.5f; }

        public PlayerInput Think(World w)
        {
            const float dt = Tune.Dt; var p = w.players[me]; var inp = new PlayerInput { seq = ++seq, aim = aim };
            if (!p.alive || w.phase != Phase.Playing) { path.Clear(); eyes.Forget(); target = -1; NewLife(); return inp; }
            rethink -= dt; replan -= dt; errTimer -= dt; strafeTimer -= dt; fireDelay -= dt; jumpHold -= dt;
            if (eyes.Look(w, me) && !(target >= 0 && eyes.Sees(target))) rethink = 0;
            if (rethink <= 0) { rethink = 0.3f + rng.Value * 0.2f; Choose(w, p); }
            if (replan <= 0) { replan = 0.55f + rng.Value * 0.3f; Plan(w, p, goal); }
            if (errTimer <= 0) { errTimer = 0.35f; aimErr = rng.Range(-1f, 1f) * (0.17f * (1 - skill) + 0.02f + lv.spread); }
            if (strafeTimer <= 0) { strafeTimer = 0.4f + rng.Value * 0.9f; strafe = rng.Value < 0.5f ? -1 : 1; }

            // ---- shooting ----
            bool see = false; float dist = 99; float wantAim = p.facing > 0 ? 0 : 3.1416f;
            if (target >= 0 && !eyes.Knows(target)) { target = -1; rethink = 0; react = 0; }
            if (target >= 0)
            {
                var e = eyes.Seen(target); var c = p.Center + new V2(0, 0.1f); dist = (e.Center - c).Len;
                var wd = Weapons.Of(p); float t = Math.Min(dist / wd.speed, 0.8f);
                var at = e.Center + new V2(e.vel.x * t * skill, e.grounded ? -0.3f : e.vel.y * t * 0.3f * skill) + new V2(0, 0.5f * wd.gravity * t * t);
                wantAim = (at - c).Angle + aimErr;
                float free = w.terrain.Ray(c, (e.Center - c).Norm, dist, out bool hit); see = !hit && eyes.Sees(target);
                react = see ? react + dt : 0;
                float muzzle = w.terrain.Ray(c, V2.FromAngle(wantAim), 2.4f, out bool near);
                bool clear = !near;                                       // do not blow yourself up
                if (see && dist < 26 && clear && react > 0.28f - skill * 0.2f + lv.reaction && fireDelay <= 0) { inp.buttons |= Btn.Fire; fireDelay = 0.1f + rng.Value * (0.5f * (1 - skill)) + lv.pause * (0.5f + 0.5f * rng.Value); }
                else if (hit && eyes.Ago(target) < 2f && dist < 14 && free > 3f && dist - free < 5 && fireDelay <= 0 && w.terrain.MatAt(c.x + (e.Center - c).Norm.x * (free + 0.3f), c.y + (e.Center - c).Norm.y * (free + 0.3f)) != Mat.Metal)
                { inp.buttons |= Btn.Fire; fireDelay = 0.9f + lv.pause; }   // shoot the cover away
                // Skills: fire up close, doom on someone who can still use his own, slam on a head below
                if (p.silence <= 0 && !p.Busy && p.fire <= 0 && react > lv.skillReaction)
                {
                    var d = e.pos - p.pos;
                    if (Ready(p, SkillKind.Fire) && dist < 4.6f && Math.Abs((float)Math.IEEERemainder(wantAim - aim, Math.PI * 2)) < 0.35f && rng.Value < lv.fire) inp.buttons |= Key(p, SkillKind.Fire);
                    else if (Ready(p, SkillKind.Doom) && e.silence <= 0 && !e.Untouchable && dist > 3 && dist < 17 && rng.Value < lv.doom) { wantAim = (e.Center + e.vel * (dist / Tune.DoomSpeed * skill) - c).Angle + aimErr; inp.buttons |= Key(p, SkillKind.Doom); }
                    else if (Ready(p, SkillKind.Slam) && Math.Abs(d.x) < 2.6f && d.y < 1.2f && d.y > -13 && rng.Value < lv.slam) inp.buttons |= Key(p, SkillKind.Slam);
                }
                if (p.fire > 0) wantAim = (e.Center - p.pos - new V2(0, 1.35f)).Angle;
            }

            // ---- moving ----
            float mx = 0; bool jump = false;
            if (see && dist < 9 && !hasCrate && !errand) { mx = strafe; if (dist < 4) mx = -Math.Sign(eyes.Seen(target).pos.x - p.pos.x); if (p.grounded && rng.Value < lv.hop) jump = true; }
            else if (step < path.Count)
            {
                while (step < path.Count - 1 && (Math.Abs(path[step].x - p.pos.x) < 0.7f && Math.Abs(path[step].y - p.pos.y) < 0.9f)) step++;
                // skip ahead when a later point is already as close
                for (int k = Math.Min(path.Count - 1, step + 3); k > step; k--) if ((path[k] - p.pos).LenSq < 1.2f) { step = k; break; }
                var n = path[step]; var look = path[Math.Min(step + 2, path.Count - 1)]; float dx = n.x - p.pos.x;
                mx = Math.Abs(dx) > 0.25f ? Math.Sign(dx) : (look.y > p.pos.y + 1 ? 0 : Math.Sign(look.x - p.pos.x) * 0.6f);
                bool up = look.y > p.pos.y + 0.9f;
                if (up && (p.grounded || p.wall != 0)) jump = true; else if (up && !p.grounded && p.vel.y < 1f && p.airJumps > 0) jump = true;
                if (!p.grounded && !up && Math.Abs(look.x - p.pos.x) > 1.4f && p.vel.y < -4 && look.y > p.pos.y - 0.5f && p.airJumps > 0) jump = true;
                var dir = look - p.pos + new V2(0, 0.0f);
                if (Blocked(w, p, dir))
                {
                    var u = dir.Norm; float da = u.Angle; digging = true;
                    if (u.y < -0.75f && Ready(p, SkillKind.Slam)) inp.buttons |= Key(p, SkillKind.Slam);
                    else if (fireDelay <= 0 && !see) { wantAim = da; inp.buttons |= Btn.Fire; fireDelay = 0.5f; }
                }
                else if (!see && fireDelay <= 0 && Tight(p)) { wantAim = dir.Angle + rng.Range(-0.45f, 0.45f); inp.buttons |= Btn.Fire; fireDelay = 0.45f; }
                else digging = false;
            }
            else mx = strafe;

            if ((p.pos - lastPos).LenSq > 1f) { lastPos = p.pos; stuckTime = 0; } else stuckTime += dt;
            if (stuckTime > 1.1f) { mx = strafe; jump |= p.grounded || p.wall != 0 || p.vel.y < 0; if (stuckTime > 1.8f) { stuckTime = 0.4f; strafe = -strafe; replan = 0; if (goal.y < p.pos.y && Ready(p, SkillKind.Slam)) inp.buttons |= Key(p, SkillKind.Slam); } }

            if (p.slam != 0) { mx = 0; if (target >= 0 && eyes.Knows(target)) { float over = eyes.Seen(target).pos.x - p.pos.x; if (Math.Abs(over) > 0.4f) mx = Math.Sign(over); } }      // in the air: steer over his head
            else if (lv.dodge < 9) { int away = BotTricks.Danger(w, me, p, lv.dodge, out bool low); if (away == 0) foreach (var h in Heroes.All) if (h.rules != null && (away = h.rules.Danger(w, me, p, out low)) != 0) break; if (away != 0) { mx = away; jump |= low && (p.grounded || p.wall != 0 || p.airJumps > 0 && p.vel.y < 0); } }

            if (target < 0 && (inp.buttons & Btn.Fire) == 0 && mx != 0) wantAim = mx > 0 ? 0 : 3.1416f;      // nobody known: look ahead
            if (Heroes.Rules(p.hero) is HeroRules own)
            {
                var plan = new BotPlan { buttons = inp.buttons, move = mx, aim = wantAim, jump = jump, target = target, foe = target >= 0 ? eyes.Seen(target) : default, see = see, dist = dist, react = react, use = react > lv.skillReaction || target < 0 || !see ? lv.use : 0 };
                own.Think(this, w, p, ref plan); inp.buttons = plan.buttons; mx = plan.move; wantAim = plan.aim; jump = plan.jump;
            }
            // Aim turns at a limited speed, except when digging
            float diff = (float)Math.IEEERemainder(wantAim - aim, Math.PI * 2);
            float turn = (9 + 9 * skill) * dt * 1.6f * lv.turn; aim += M.Clamp(diff, -turn, turn);
            if ((inp.buttons & Btn.Fire) != 0 && Math.Abs(diff) > 0.3f) { inp.buttons &= ~Btn.Fire; fireDelay = 0; }
            inp.aim = aim;
            if (jump && jumpHold < -0.05f) jumpHold = 0.24f;
            if (jumpHold > 0) inp.buttons |= Btn.Jump;
            inp.move = (sbyte)(M.Clamp(mx, -1, 1) * 100); HoardKey(w, p, ref inp);
            return inp;
        }

        public bool Chance(float perTick) => rng.Value < perTick;
        public static bool Ready(in PlayerState p, SkillKind k) { int s = Heroes.Slot(p.hero, k); return s >= 0 && p.silence <= 0 && !p.Busy && p.fire <= 0 && p.Cd(s) <= 0; }
        public static Btn Key(in PlayerState p, SkillKind k) => Heroes.Button(Heroes.Slot(p.hero, k));
        static bool Blocked(World w, in PlayerState p, V2 dir)
        {
            var u = dir.Norm; var c = p.Center; if (dir.Len < 0.3f) return false;
            float d = w.terrain.Ray(c, u, 1.5f, out bool hit);
            if (!hit) return false;
            var h = c + u * (d + 0.3f); return w.terrain.MatAt(h.x, h.y) != Mat.Metal;
        }

        void Choose(World w, in PlayerState p)
        {
            float best = 1e9f; target = -1;
            for (int k = 0; k < w.players.Length; k++)
            {
                if (w.players[k].team == p.team || !eyes.Knows(k)) continue; var e = eyes.Seen(k); if (e.InHoard != p.InHoard) continue;
                var d = e.Center - p.Center; float s = d.Len + e.hp * 0.05f; if (w.IsBoss(k)) { if (p.hp < 45 || d.Len > 13) continue; s = d.Len + 12; }      // the smith only when he is near, there is nobody else, and one is well
                if (!eyes.Sees(k)) s += 10;
                if (s < best) { best = s; target = k; }
            }
            hasCrate = false; float cb = p.hp < 50 ? 26 : 15;
            foreach (var c in w.crates) if (c.revealed && !(c.content == CrateContent.Medkit && p.hp > 85 || c.content == CrateContent.Armor && p.armor)) { float d = (c.pos - p.pos).Len; if (d < cb) { cb = d; goal = c.pos; hasCrate = true; } }
            if (!hasCrate) goal = target >= 0 ? eyes.Seen(target).pos : eyes.Wander(w, p);
            FlagGoal(w, p); HoardGoal(w, p);
        }

        static void Scan(World w)
        {
            if (cellTerrain == w.terrain && w.tick - cellTick < 20) return;      // bots share one scan every third of a second
            cellTick = w.tick; cellTerrain = w.terrain; var t = w.terrain;
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int solid = 0, metal = 0;
                for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { int k = Terrain.Idx(x * 4 + i, y * 4 + j); if (t.dens[k] >= 128) { solid++; if (t.mat[k] == (byte)Mat.Metal) metal++; } }
                cell[y * W + x] = (byte)(metal > 3 ? 2 : solid > 5 ? 1 : 0);
            }
        }

        void Plan(World w, in PlayerState p, V2 to)
        {
            if (HoardPath(p, to)) return; Scan(w); path.Clear(); step = 0; bool far = w.mode.Flags; int most = far ? 26000 : 9000; float digUp = far ? 18 : 0, digAny = far ? 6.5f : 4.5f;      // castles have doors and stairs: worth a longer search and a detour
            int sx = M.Clamp((int)p.pos.x, 1, W - 2), sy = M.Clamp((int)(p.pos.y + 0.3f), 1, H - 3), gx = M.Clamp((int)to.x, 1, W - 2), gy = M.Clamp((int)(to.y + 0.3f), 1, H - 3);
            seenId++; heap.Clear(); int start = (sy * W + sx) * Air, end = -1; cost[start] = 0; from[start] = -1; seen[start] = seenId; Push(0, start);
            float bestH = 1e9f; int bestS = start, n = 0;
            while (heap.Count > 0 && n++ < most)
            {
                int s = Pop(out float f), c = s / Air, air = s % Air, x = c % W, y = c / W; float g = cost[s], h = Math.Abs(x - gx) + Math.Abs(y - gy) * 1.2f;
                if (f > g + h * 1.15f + 0.01f) continue;
                if (h < bestH) { bestH = h; bestS = s; }
                if (h < 1.5f) { end = s; break; }
                bool ground = cell[c - W] != 0, wall = cell[c - 1] == 1 || cell[c + 1] == 1 || cell[c - 1] == 2 || cell[c + 1] == 2; int a = ground ? 0 : wall ? Math.Min(air, 3) : air;
                bool pad = false; foreach (var q in w.map.pads) if (Math.Abs(q.x - x - 0.5f) < 1.6f && y >= q.y - 1.2f && y < q.y + 11) pad = true;
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue; int nx = x + dx, ny = y + dy; if (nx < 1 || ny < 1 || nx > W - 2 || ny > H - 3) continue;
                    int nc = ny * W + nx; byte b0 = cell[nc], b1 = cell[nc + W]; if (b0 == 2 || b1 == 2) continue;
                    if (dx != 0 && dy != 0 && (cell[y * W + nx] == 2 || cell[ny * W + x] == 2)) continue;
                    float stepCost = dx != 0 && dy != 0 ? 1.4f : 1f; int na = a;
                    bool dig = b0 == 1 || b1 == 1; if (dig) { stepCost += digAny + (dy > 0 ? digUp : 0); na = Math.Min(na, 3); } if (far) stepCost += Bore(nx, ny);
                    if (dy > 0) { stepCost += 0.5f; if (!pad) na++; } else if (dy == 0 && !ground) na++; else if (dy < 0 && dx == 0) na = a;
                    if (na >= Air) continue;
                    int ns = nc * Air + na; float ng = g + stepCost;
                    if (seen[ns] == seenId && cost[ns] <= ng) continue;
                    seen[ns] = seenId; cost[ns] = ng; from[ns] = s; Push(ng + (Math.Abs(nx - gx) + Math.Abs(ny - gy) * 1.2f) * 1.15f, ns);
                }
            }
            for (int s = end >= 0 ? end : bestS; s >= 0; s = from[s]) path.Add(new V2(s / Air % W + 0.5f, s / Air / W + 0.05f));
            path.Reverse(); if (path.Count > 1) step = 1;
        }

        static void Push(float f, int s)
        {
            heap.Add((f, s)); int i = heap.Count - 1;
            while (i > 0) { int q = (i - 1) / 2; if (heap[q].f <= heap[i].f) break; (heap[q], heap[i]) = (heap[i], heap[q]); i = q; }
        }
        static int Pop(out float f)
        {
            var top = heap[0]; int last = heap.Count - 1; heap[0] = heap[last]; heap.RemoveAt(last); int i = 0;
            while (true) { int l = i * 2 + 1; if (l >= last) break; if (l + 1 < last && heap[l + 1].f < heap[l].f) l++; if (heap[i].f <= heap[l].f) break; (heap[l], heap[i]) = (heap[i], heap[l]); i = l; }
            f = top.f; return top.s;
        }
    }
}
