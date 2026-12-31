using System;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public HoardState hoard; }
    public abstract partial class Session
    {
        /// <summary>The vault behind the smith as everybody may know it.</summary>
        public HoardState hoard;
    }

    /// <summary>open: one can go in. team: who is looting, -1 nobody, and time how long already. held: both teams are inside.</summary>
    public struct HoardState { public bool open, held; public sbyte team; public float time; }

    public sealed class HoardThings : HeroThings
    {
        public override void Write(BinaryWriter w, World g, int team)
        {
            byte b = (byte)((g.hoardOpen ? 1 : 0) | (g.hoardHeld ? 2 : 0) | (g.hoardTeam + 1) << 2); w.Write(b); if (g.hoardOpen) w.Write((byte)M.Clamp((int)Math.Round(g.hoardTime * 20), 0, 255));
        }
        public override void Read(BinaryReader r, Snapshot s) { byte b = r.ReadByte(); s.hoard = new HoardState { open = (b & 1) != 0, held = (b & 2) != 0, team = (sbyte)Math.Min((b >> 2 & 3) - 1, 1) }; if (s.hoard.open) s.hoard.time = r.ReadByte() / 20f; }
        public override void Show(World g, Session s, float back) => s.hoard = new HoardState { open = g.hoardOpen, held = g.hoardHeld, team = g.hoardTeam, time = g.hoardTime };
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s) { s.hoard = b.hoard; if (b.hoard.open && a.hoard.open && a.hoard.team == b.hoard.team) s.hoard.time = a.hoard.time + (b.hoard.time - a.hoard.time) * Math.Min(k, 1); }
    }
}
