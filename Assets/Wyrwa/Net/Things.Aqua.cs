using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<Wave> waves = new List<Wave>(); }
    public abstract partial class Session { public readonly List<Wave> waves = new List<Wave>(); }

    /// <summary>Aqua's waves on their way to the screens. A handful at most, eleven bytes each.</summary>
    public sealed class AquaThings : HeroThings
    {
        public override void Write(BinaryWriter w, World g, int team)
        {
            int n = Math.Min(g.waves.Count, 16); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var v = g.waves[i]; w.Write(v.id); w.Write((sbyte)(v.dir * (v.owner + 1))); w.Write((byte)M.Clamp((int)(v.life * 128), 0, 255)); w.Write((short)(v.pos.x * 128)); w.Write((short)(v.pos.y * 128)); w.Write((short)(v.vy * 128)); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte();
            for (int i = 0; i < n; i++) { var v = new Wave { id = r.ReadUInt16() }; int o = r.ReadSByte(); v.dir = (sbyte)(o < 0 ? -1 : 1); v.owner = (sbyte)(Math.Abs(o) - 1); v.life = r.ReadByte() / 128f; v.pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f); v.vy = r.ReadInt16() / 128f; s.waves.Add(v); }
        }
        public override void Show(World g, Session s, float back) { s.waves.Clear(); foreach (var v in g.waves) s.waves.Add(Ahead(v, -back)); }
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s)
        {
            s.waves.Clear();
            foreach (var v in b.waves)
            {
                int i = a.waves.FindIndex(o => o.id == v.id);
                if (i < 0) { s.waves.Add(Ahead(v, lead)); continue; }
                // between two pictures: follow the ground, do not cut through a step
                var o = a.waves[i]; var q = v; q.pos = o.pos + (v.pos - o.pos) * k; q.life = o.life + (v.life - o.life) * k; s.waves.Add(q);
            }
        }
        static Wave Ahead(Wave v, float t) { v.pos += new V2(v.dir * Aqua.WaveSpeed * t, -v.vy * t); v.life -= t; return v; }
    }
}
