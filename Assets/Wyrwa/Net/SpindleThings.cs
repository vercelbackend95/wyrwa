using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<Mine> mines = new List<Mine>(); public readonly List<Spider> spiders = new List<Spider>(); }
    public abstract partial class Session { public readonly List<Mine> mines = new List<Mine>(); public readonly List<Spider> spiders = new List<Spider>(); }

    /// <summary>Mines and spiders on their way to the screen. The other team is not told about a mine before somebody touches it.</summary>
    public sealed class SpindleThings : HeroThings
    {
        static void P(BinaryWriter w, V2 v) { w.Write((short)(v.x * 128)); w.Write((short)(v.y * 128)); }
        static V2 P(BinaryReader r) => new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f);

        public override void Write(BinaryWriter w, World g, int team)
        {
            int n = 0; foreach (var m in g.mines) if (m.Lit || m.team == team) n++; n = Math.Min(n, 32); w.Write((byte)n);
            foreach (var m in g.mines) { if (!m.Lit && m.team != team || n-- <= 0) continue; w.Write(m.id); w.Write((byte)(m.owner | m.team << 5 | (m.Lit ? 64 : 0))); if (m.Lit) w.Write((byte)Math.Min(255, m.fuse * 200)); P(w, m.pos); }
            n = Math.Min(g.spiders.Count, 10); w.Write((byte)n); for (int i = 0; i < n; i++) { var q = g.spiders[i].it; w.Write(q.id); w.Write((byte)(q.owner | q.team << 5 | (byte)q.does << 6)); w.Write(q.prey); P(w, q.pos); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++) { var m = new Mine { id = r.ReadUInt16(), fuse = -1 }; byte b = r.ReadByte(); m.owner = (sbyte)Math.Min(b & 31, Tune.MaxPlayers - 1); m.team = (byte)(b >> 5 & 1); if ((b & 64) != 0) m.fuse = r.ReadByte() / 200f; m.pos = P(r); s.mines.Add(m); }
            n = r.ReadByte(); for (int i = 0; i < n; i++) { var q = new Spider { id = r.ReadUInt16() }; byte b = r.ReadByte(); q.owner = (sbyte)Math.Min(b & 31, Tune.MaxPlayers - 1); q.team = (byte)(b >> 5 & 1); q.does = (SpiderDoes)(b >> 6); q.prey = (sbyte)M.Clamp((int)r.ReadSByte(), -1, Tune.MaxPlayers - 1); q.pos = P(r); s.spiders.Add(q); }
        }
        public override void Show(World g, Session s, float back) { s.mines.Clear(); s.mines.AddRange(g.mines); s.spiders.Clear(); foreach (var q in g.spiders) s.spiders.Add(q.it); }
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s)
        {
            s.mines.Clear(); foreach (var m in b.mines) { var q = m; if (q.Lit) q.fuse = Math.Max(0, q.fuse - lead); s.mines.Add(q); } s.spiders.Clear();
            foreach (var m in b.spiders) { var q = m; foreach (var o in a.spiders) if (o.id == q.id && (o.pos - q.pos).LenSq < 9) { q.pos = V2.Lerp(o.pos, q.pos, Math.Min(k, 1)); break; } s.spiders.Add(q); }
        }
    }
}
