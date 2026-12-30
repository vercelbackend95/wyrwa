using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot
    {
        public readonly List<Spear> spears = new List<Spear>(); public readonly List<IceWall> walls = new List<IceWall>(); public readonly List<IcicleRain> rains = new List<IcicleRain>(); public readonly List<Icicle> icicles = new List<Icicle>();
    }
    public abstract partial class Session
    {
        public readonly List<Spear> spears = new List<Spear>(); public readonly List<IceWall> walls = new List<IceWall>(); public readonly List<IcicleRain> rains = new List<IcicleRain>(); public readonly List<Icicle> icicles = new List<Icicle>();
    }

    /// <summary>What the ice sorceress leaves in the world, for the network and the screen. Nothing here is secret.</summary>
    public sealed class FrostThings : HeroThings
    {
        static void P(BinaryWriter w, V2 v) { w.Write((short)M.Clamp(v.x * 128, -32000, 32000)); w.Write((short)M.Clamp(v.y * 128, -32000, 32000)); }
        static V2 P(BinaryReader r) => new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f);
        static byte B(float v, float k) => (byte)M.Clamp((int)(v * k), 0, 255);
        static sbyte Who(BinaryReader r) => (sbyte)Math.Min((int)r.ReadByte(), Tune.MaxPlayers - 1);

        public override void Write(BinaryWriter w, World g, int team)
        {
            int n = Math.Min(g.spears.Count, 20); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var s = g.spears[i]; w.Write(s.id); w.Write((byte)(s.owner | s.weapon << 4)); P(w, s.pos); P(w, s.vel); }
            n = Math.Min(g.walls.Count, 20); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var s = g.walls[i]; w.Write(s.id); w.Write((byte)s.owner); P(w, s.pos); w.Write((short)(s.angle * 1000)); w.Write(B(s.half, 32)); w.Write(B(s.age, 40)); }
            n = Math.Min(g.rains.Count, 10); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var s = g.rains[i]; w.Write(s.id); w.Write((byte)s.owner); P(w, s.pos); w.Write(B(s.age, 80)); }
            n = Math.Min(g.icicles.Count, 40); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var s = g.icicles[i]; w.Write(s.id); w.Write((byte)s.owner); P(w, s.pos); w.Write(B(s.speed, 4)); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++) { ushort id = r.ReadUInt16(); byte b = r.ReadByte(); s.spears.Add(new Spear { id = id, owner = (sbyte)Math.Min(b & 15, Tune.MaxPlayers - 1), weapon = (byte)Math.Min(b >> 4, 3), pos = P(r), vel = P(r) }); }
            n = r.ReadByte(); for (int i = 0; i < n; i++) s.walls.Add(new IceWall { id = r.ReadUInt16(), owner = Who(r), pos = P(r), angle = r.ReadInt16() / 1000f, half = r.ReadByte() / 32f, age = r.ReadByte() / 40f });
            n = r.ReadByte(); for (int i = 0; i < n; i++) s.rains.Add(new IcicleRain { id = r.ReadUInt16(), owner = Who(r), pos = P(r), age = r.ReadByte() / 80f });
            n = r.ReadByte(); for (int i = 0; i < n; i++) s.icicles.Add(new Icicle { id = r.ReadUInt16(), owner = Who(r), pos = P(r), speed = r.ReadByte() / 4f });
        }
        static void Fill(Session s, List<Spear> spears, List<IceWall> walls, List<IcicleRain> rains, List<Icicle> icicles, float ahead)
        {
            s.spears.Clear(); s.walls.Clear(); s.rains.Clear(); s.icicles.Clear();
            foreach (var x in spears) { var q = x; q.pos = q.pos + q.vel * ahead; s.spears.Add(q); }
            foreach (var x in walls) { var q = x; q.age = Math.Max(0, q.age + ahead); s.walls.Add(q); }
            foreach (var x in rains) { var q = x; q.age = Math.Max(0, q.age + ahead); s.rains.Add(q); }
            foreach (var x in icicles) { var q = x; q.pos.y -= q.speed * ahead; s.icicles.Add(q); }
        }
        public override void Show(World g, Session s, float back) => Fill(s, g.spears, g.walls, g.rains, g.icicles, -back);
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s) => Fill(s, b.spears, b.walls, b.rains, b.icicles, lead);
    }
}
