using System;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly Flag[] flags = new Flag[2]; public bool hasFlags, overtime; }
    public abstract partial class Session
    {
        /// <summary>Both flags by team, as the screen should draw them. Only when hasFlags.</summary>
        public readonly Flag[] flags = new Flag[2]; public bool hasFlags;
        /// <summary>Even when time was up: the next flag wins.</summary>
        public bool overtime;
    }

    /// <summary>The two flags of capture the flag, for the network and the screen. Nothing here is secret.</summary>
    public sealed class FlagThings : HeroThings
    {
        public override void Write(BinaryWriter w, World g, int team)
        {
            bool on = g.mode.Flags; w.Write((byte)(!on ? 0 : g.mode is CaptureTheFlag c && c.overtime ? 2 : 1)); if (!on) return;
            foreach (var f in g.flags) { w.Write((byte)((int)f.state | (f.by + 1) << 2)); if (f.state == FlagState.Carried) w.Write((byte)M.Clamp((int)Math.Ceiling(f.hold * 4), 0, 255)); if (f.state != FlagState.Dropped) continue; w.Write((short)M.Clamp(f.pos.x * 128, -32000, 32000)); w.Write((short)M.Clamp(f.pos.y * 128, -32000, 32000)); w.Write((byte)M.Clamp((int)Math.Ceiling(f.left * 10), 0, 255)); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            byte on = r.ReadByte(); s.hasFlags = on > 0; s.overtime = on == 2; if (on == 0) return;
            for (int t = 0; t < 2; t++)
            {
                byte b = r.ReadByte(); var f = new Flag { state = (FlagState)Math.Min(b & 3, 2), by = (sbyte)Math.Min((b >> 2) - 1, Tune.MaxPlayers - 1) }; if (f.state == FlagState.Carried) f.hold = r.ReadByte() / 4f; if (f.state == FlagState.Carried && f.by < 0) f.state = FlagState.Home;
                if (f.state == FlagState.Dropped) { f.pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f); f.left = r.ReadByte() / 10f; } s.flags[t] = f;
            }
        }
        /// <summary>A carried flag stands where its carrier is drawn, a flag at home on its stand.</summary>
        static void Place(Session s) { for (int t = 0; t < 2; t++) { ref var f = ref s.flags[t]; if (f.state == FlagState.Home) f.pos = s.map.flagBase[t]; else if (f.state == FlagState.Carried) { f.pos = s.players[f.by].pos; f.vel = s.players[f.by].vel; } } }
        public override void Show(World g, Session s, float back)
        {
            s.hasFlags = g.mode.Flags; if (!s.hasFlags) return; s.overtime = g.mode is CaptureTheFlag c && c.overtime;
            for (int t = 0; t < 2; t++) { s.flags[t] = g.flags[t]; if (g.flags[t].state == FlagState.Dropped) s.flags[t].pos = g.flags[t].pos - g.flags[t].vel * back; } Place(s);
        }
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s)
        {
            s.hasFlags = b.hasFlags; s.overtime = b.overtime; if (!b.hasFlags) return;
            for (int t = 0; t < 2; t++) { s.flags[t] = b.flags[t]; if (b.flags[t].state == FlagState.Dropped && a.flags[t].state == FlagState.Dropped) s.flags[t].pos = V2.Lerp(a.flags[t].pos, b.flags[t].pos, Math.Min(k, 1)); } Place(s);
        }
    }
}
