using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<Ingot> ingots = new List<Ingot>(); public bool hasSmith; public float smithIn; }
    public abstract partial class Session
    {
        public readonly List<Ingot> ingots = new List<Ingot>();
        /// <summary>This match has a smith, in the seat SmithTune.Seat. smithIn: seconds until he comes, 0 while he is there.</summary>
        public bool hasSmith; public float smithIn;
    }

    /// <summary>What belongs to the smith besides himself: when he comes, and his ingots in flight. Nothing here is secret.</summary>
    public sealed class SmithThings : HeroThings
    {
        public override void Write(BinaryWriter w, World g, int team)
        {
            w.Write(g.hasSmith); if (!g.hasSmith) return; w.Write((ushort)M.Clamp((int)Math.Ceiling(g.smithIn * 100), 0, 65535)); int n = Math.Min(g.ingots.Count, 12); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var q = g.ingots[i]; w.Write(q.id); w.Write(S(q.pos.x)); w.Write(S(q.pos.y)); w.Write(S(q.vel.x)); w.Write(S(q.vel.y)); }
        }
        static short S(float v) => (short)M.Clamp(v * 128, -32000, 32000);
        public override void Read(BinaryReader r, Snapshot s)
        {
            s.hasSmith = r.ReadBoolean(); if (!s.hasSmith) return; s.smithIn = r.ReadUInt16() / 100f; int n = r.ReadByte();
            for (int i = 0; i < n; i++) s.ingots.Add(new Ingot { id = r.ReadUInt16(), pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f), vel = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f) });
        }
        static void Fill(Session s, List<Ingot> from, bool on, float left, float ahead)
        {
            s.hasSmith = on; s.smithIn = left; s.ingots.Clear(); foreach (var x in from) { var q = x; q.pos = q.pos + q.vel * ahead; s.ingots.Add(q); } if (on && s.names[SmithTune.Seat] == null) s.names[SmithTune.Seat] = SmithRules.Def.name;
        }
        public override void Show(World g, Session s, float back) => Fill(s, g.ingots, g.hasSmith, g.smithIn, -back);
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s) => Fill(s, b.ingots, b.hasSmith, b.smithIn, lead);
    }
}
