using System;
using System.Collections.Generic;

namespace Wyrwa
{
    /// <summary>Grok's shotgun: how the scrap flies and how it loses its force. The numbers of the four versions are in GrokRules.Guns. First proposal, meant to be tuned by playing.</summary>
    public static class ScrapTune
    {
        /// <summary>Full force up to Near, then less and less; at Reach a piece has only Weak of its force left and drops to the ground.</summary>
        public const float Near = 2.2f, Reach = 11.5f, Weak = 0.12f;
        /// <summary>Half the angle of the cone, in radians. How much slower the slowest piece is, how fast they sink, and how thick a piece is for hitting people.</summary>
        public const float Cone = 0.17f, Ragged = 0.16f, Sink = 9f, Thick = 0.13f;
        /// <summary>How hard the gun throws Grok himself back, and from which share of the full force on it also staggers the one who is hit.</summary>
        public const float Kick = 3.4f, Stagger = 0.33f;
        /// <summary>The most pieces one shot can have, and how many kinds of scrap there are to draw: nail, screw, nut, splinter of a blade.</summary>
        public const int Most = 16, Kinds = 4;

        /// <summary>Force of a piece after so much way: 1 is full.</summary>
        public static float Power(float way) { float t = M.Clamp((way - Near) / (Reach - Near), 0, 1); return Weak + (1 - Weak) * (1 - t) * (1 - t); }
    }

    /// <summary>One shot in flight: every piece of scrap in it. Where each one is follows from the number of the shot and its age, so host and guests see the same without sending every nail.
    /// left: one bit for every piece still flying.</summary>
    public struct ScrapShot
    {
        public ushort id; public sbyte owner; public byte weapon; public V2 pos; public float angle, age; public ushort left;

        uint Dice(int i, uint salt) { uint h = (uint)(id * 73856093) ^ (uint)((i + 1) * 19349663) ^ salt * 83492791u; h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h; }
        float Roll(int i, uint salt) => (Dice(i, salt) & 0xFFFF) / 65536f;
        /// <summary>Which picture this piece has.</summary>
        public int Kind(int i) => (int)(Dice(i, 7) % ScrapTune.Kinds);
        public int Pieces => GrokRules.Guns[weapon].pierce;
        /// <summary>The cone is shared out evenly, with a little disorder, so a shot never leaves a hole in the middle.</summary>
        public V2 Velocity(int i)
        {
            int n = Pieces; float at = n < 2 ? 0 : ((i + 0.15f + 0.7f * Roll(i, 1)) / n * 2 - 1) * ScrapTune.Cone; return V2.FromAngle(angle + at) * (GrokRules.Guns[weapon].speed * (1 - ScrapTune.Ragged * Roll(i, 2)));
        }
        public float Way(int i, float t) => Velocity(i).Len * t;
        public V2 At(int i, float t) { var v = Velocity(i); return pos + v * t + new V2(0, -0.5f * ScrapTune.Sink * t * t); }
    }

    public sealed partial class World
    {
        public readonly List<ScrapShot> scrap = new List<ScrapShot>();
        readonly float[] scrapSum = new float[Tune.MaxPlayers], scrapPower = new float[Tune.MaxPlayers]; readonly V2[] scrapAt = new V2[Tune.MaxPlayers]; readonly List<V2> scrapHoles = new List<V2>();

        internal void FireScrap(int i, in WeaponDef w, V2 from, V2 dir)
        {
            ref var p = ref players[i]; scrap.Add(new ScrapShot { id = nextId++, owner = (sbyte)i, weapon = p.weapon, pos = from, angle = dir.Angle, left = (ushort)((1 << Math.Min(w.pierce, ScrapTune.Most)) - 1) });
            p.vel = p.vel - dir * ScrapTune.Kick; Emit(Ev.Scrap, i, -1, from + dir * 0.9f, dir.Angle, p.weapon);
        }

        internal void StepScrap(float dt)
        {
            for (int i = scrap.Count - 1; i >= 0; i--)
            {
                var s = scrap[i]; var w = GrokRules.Guns[s.weapon]; Array.Clear(scrapSum, 0, scrapSum.Length); Array.Clear(scrapPower, 0, scrapPower.Length); scrapHoles.Clear();
                for (int q = 0; q < ScrapTune.Most; q++)
                {
                    if ((s.left & 1 << q) == 0) continue; float speed = s.Velocity(q).Len, was = speed * s.age; int n = Math.Max(1, (int)Math.Ceiling(speed * dt / 0.15f)); bool gone = false;
                    for (int k = 1; k <= n && !gone; k++)
                    {
                        float t = s.age + dt * k / n, way = speed * t; var at = s.At(q, t);
                        if (way > ScrapTune.Reach || at.x < 0 || at.x > Terrain.Width || at.y < 0) { gone = true; break; }
                        if (terrain.Solid(at)) { gone = true; Emit(Ev.ScrapWall, s.Kind(q), s.owner, at, s.Velocity(q).Angle, s.weapon); bool near = false; foreach (var h in scrapHoles) near |= (h - at).LenSq < 0.05f; if (!near) scrapHoles.Add(at); break; }
                        for (int v = 0; v < players.Length && !gone; v++)
                        {
                            if (!Rival(v, s.owner) || !Touches(players[v], at, ScrapTune.Thick)) continue;
                            float force = ScrapTune.Power(way); scrapSum[v] += w.damage * force; scrapPower[v] += force; scrapAt[v] = at; gone = true;
                        }
                    }
                    if (gone) s.left &= (ushort)~(1 << q);
                }
                // Everything that hits somebody in the same moment is one hit, so one shot is one wound and one push
                for (int v = 0; v < players.Length; v++)
                {
                    if (scrapSum[v] <= 0) continue; float share = scrapPower[v] / w.pierce; bool shove = share > ScrapTune.Stagger; var push = V2.FromAngle(s.angle) * (w.knock * share) + new V2(0, 2.5f * share);
                    Emit(Ev.ScrapHit, v, s.owner, scrapAt[v], s.angle, (byte)M.Clamp((int)(share * 100), 1, 100)); Damage(v, s.owner, scrapSum[v], push, Cause.Scrap, shove);
                }
                foreach (var h in scrapHoles) Carve(h, w.blast, s.owner);
                s.age += dt; if (s.left == 0) scrap.RemoveAt(i); else scrap[i] = s;
            }
        }
    }
}
