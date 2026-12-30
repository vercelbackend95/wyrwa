using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<GrokHook> hooks = new List<GrokHook>(); }
    public abstract partial class Session { public readonly List<GrokHook> hooks = new List<GrokHook>(); }

    /// <summary>Grok's flying hook on its way to the screen.</summary>
    public sealed class GrokThings : HeroThings
    {
        static short S(float v) => (short)M.Clamp((int)Math.Round(v * 128), short.MinValue, short.MaxValue);
        public override void Write(BinaryWriter w, World g, int team)
        {
            w.Write((byte)Math.Min(g.hooks.Count, Tune.MaxPlayers)); for (int i = 0; i < g.hooks.Count && i < Tune.MaxPlayers; i++) { var h = g.hooks[i]; w.Write(h.id); w.Write(h.owner); w.Write(h.prey); w.Write(h.state); w.Write(S(h.pos.x)); w.Write(S(h.pos.y)); w.Write((short)(h.dir.Angle * 10000)); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++)
            {
                var h = new GrokHook { id = r.ReadUInt16(), owner = r.ReadSByte(), prey = r.ReadSByte(), state = r.ReadByte(), pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f), dir = V2.FromAngle(r.ReadInt16() / 10000f) };
                if (h.owner >= 0 && h.owner < Tune.MaxPlayers && h.prey >= -1 && h.prey < Tune.MaxPlayers && h.state >= 1 && h.state <= 3) s.hooks.Add(h);
            }
        }
        static V2 Speed(in GrokHook h, V2 hand) => h.state == 1 ? h.dir * GrokTune.HookSpeed : h.state == 3 ? (hand - h.pos).Norm * GrokTune.BackSpeed : default;
        public override void Show(World g, Session s, float back)
        {
            s.hooks.Clear(); foreach (var h in g.hooks) { var q = h; q.pos = q.pos - Speed(h, GrokRules.Hand(g.players[h.owner])) * back; s.hooks.Add(q); }
        }
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s)
        {
            s.hooks.Clear(); foreach (var h in b.hooks)
            {
                var q = h; bool old = false; foreach (var o in a.hooks) if (o.id == h.id) { q.pos = V2.Lerp(o.pos, h.pos, Math.Min(k, 1)); old = true; }
                if (!old) q.pos = q.pos + Speed(h, GrokRules.Hand(b.players[h.owner])) * Math.Min(lead, 0); s.hooks.Add(q);
            }
        }
    }
}
