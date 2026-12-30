using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<Trident> tridents = new List<Trident>(); }
    public abstract partial class Session { public readonly List<Trident> tridents = new List<Trident>(); }

    /// <summary>The devil's tridents, in flight and in the ground, for the network and the screen. Nothing here is secret.</summary>
    public sealed class DevilThings : HeroThings
    {
        static void P(BinaryWriter w, V2 v) { w.Write((short)M.Clamp(v.x * 128, -32000, 32000)); w.Write((short)M.Clamp(v.y * 128, -32000, 32000)); }
        static V2 P(BinaryReader r) => new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f);

        public override void Write(BinaryWriter w, World g, int team)
        {
            int n = Math.Min(g.tridents.Count, 24); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var t = g.tridents[i]; w.Write(t.id); w.Write((byte)(t.owner | t.weapon << 4)); P(w, t.pos); P(w, t.vel); w.Write((byte)M.Clamp((int)Math.Ceiling(t.stuck * 200), 0, 255)); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++) { ushort id = r.ReadUInt16(); byte b = r.ReadByte(); s.tridents.Add(new Trident { id = id, owner = (sbyte)Math.Min(b & 15, Tune.MaxPlayers - 1), weapon = (byte)Math.Min(b >> 4, 3), pos = P(r), vel = P(r), stuck = r.ReadByte() / 200f }); }
        }
        static void Fill(Session s, List<Trident> from, float ahead) { s.tridents.Clear(); foreach (var x in from) { var q = x; if (q.stuck <= 0) q.pos = q.pos + q.vel * ahead; s.tridents.Add(q); } }
        public override void Show(World g, Session s, float back) => Fill(s, g.tridents, -back);
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s) => Fill(s, b.tridents, lead);
    }
}
