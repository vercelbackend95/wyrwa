using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<Grenade> grenades = new List<Grenade>(); }
    public abstract partial class Session { public readonly List<Grenade> grenades = new List<Grenade>(); }

    /// <summary>The Agent's grenades in flight, for the network and the screen. His bullets are only events: they are too fast for anything else.</summary>
    public sealed class AgentThings : HeroThings
    {
        static void P(BinaryWriter w, V2 v) { w.Write((short)M.Clamp(v.x * 128, -32000, 32000)); w.Write((short)M.Clamp(v.y * 128, -32000, 32000)); }
        static V2 P(BinaryReader r) => new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f);

        public override void Write(BinaryWriter w, World g, int team)
        {
            int n = Math.Min(g.grenades.Count, 16); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var q = g.grenades[i]; w.Write(q.id); w.Write((byte)q.owner); P(w, q.pos); P(w, q.vel); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++) s.grenades.Add(new Grenade { id = r.ReadUInt16(), owner = (sbyte)Math.Min((int)r.ReadByte(), Tune.MaxPlayers - 1), pos = P(r), vel = P(r) });
        }
        static void Fill(Session s, List<Grenade> from, float ahead) { s.grenades.Clear(); foreach (var x in from) { var q = x; q.pos = q.pos + q.vel * ahead; s.grenades.Add(q); } }
        public override void Show(World g, Session s, float back) => Fill(s, g.grenades, -back);
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s) => Fill(s, b.grenades, lead);
    }
}
