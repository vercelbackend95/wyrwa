using System;
using System.Collections.Generic;
using System.IO;

namespace Wyrwa
{
    public sealed partial class Snapshot { public readonly List<GrokHook> hooks = new List<GrokHook>(); public readonly List<ScrapShot> scrap = new List<ScrapShot>(); }
    public abstract partial class Session { public readonly List<GrokHook> hooks = new List<GrokHook>(); public readonly List<ScrapShot> scrap = new List<ScrapShot>(); }

    /// <summary>Grok's flying hook and the scrap from his shotgun on their way to the screen.</summary>
    public sealed class GrokThings : HeroThings
    {
        static short S(float v) => (short)M.Clamp((int)Math.Round(v * 128), short.MinValue, short.MaxValue);
        public override void Write(BinaryWriter w, World g, int team)
        {
            w.Write((byte)Math.Min(g.hooks.Count, Tune.MaxPlayers)); for (int i = 0; i < g.hooks.Count && i < Tune.MaxPlayers; i++) { var h = g.hooks[i]; w.Write(h.id); w.Write(h.owner); w.Write(h.prey); w.Write(h.state); w.Write(S(h.pos.x)); w.Write(S(h.pos.y)); w.Write((short)(h.dir.Angle * 10000)); }
            int n = Math.Min(g.scrap.Count, 20); w.Write((byte)n); for (int i = 0; i < n; i++) { var q = g.scrap[i]; w.Write(q.id); w.Write((byte)(q.owner | q.weapon << 4)); w.Write(S(q.pos.x)); w.Write(S(q.pos.y)); w.Write((short)(q.angle * 10000)); w.Write((byte)M.Clamp((int)Math.Round(q.age * 400), 0, 255)); w.Write(q.left); }
        }
        public override void Read(BinaryReader r, Snapshot s)
        {
            int n = r.ReadByte(); for (int i = 0; i < n; i++)
            {
                var h = new GrokHook { id = r.ReadUInt16(), owner = r.ReadSByte(), prey = r.ReadSByte(), state = r.ReadByte(), pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f), dir = V2.FromAngle(r.ReadInt16() / 10000f) };
                if (h.owner >= 0 && h.owner < Tune.MaxPlayers && h.prey >= -1 && h.prey < Tune.MaxPlayers && h.state >= 1 && h.state <= 3) s.hooks.Add(h);
            }
            n = r.ReadByte(); for (int i = 0; i < n; i++)
            {
                ushort id = r.ReadUInt16(); byte b = r.ReadByte(); s.scrap.Add(new ScrapShot { id = id, owner = (sbyte)Math.Min(b & 15, Tune.MaxPlayers - 1), weapon = (byte)Math.Min(b >> 4, 3), pos = new V2(r.ReadInt16() / 128f, r.ReadInt16() / 128f), angle = r.ReadInt16() / 10000f, age = r.ReadByte() / 400f, left = r.ReadUInt16() });
            }
        }
        static void Fill(Session s, List<ScrapShot> from, float ahead) { s.scrap.Clear(); foreach (var x in from) { var q = x; q.age = Math.Max(0, q.age + ahead); s.scrap.Add(q); } }
        static V2 Speed(in GrokHook h, V2 hand) => h.state == 1 ? h.dir * GrokTune.HookSpeed : h.state == 3 ? (hand - h.pos).Norm * GrokTune.BackSpeed : default;
        public override void Show(World g, Session s, float back)
        {
            Fill(s, g.scrap, -back);
            s.hooks.Clear(); foreach (var h in g.hooks) { var q = h; q.pos = q.pos - Speed(h, GrokRules.Hand(g.players[h.owner])) * back; s.hooks.Add(q); }
        }
        public override void Show(Snapshot a, Snapshot b, float k, float lead, Session s)
        {
            Fill(s, b.scrap, lead);
            s.hooks.Clear(); foreach (var h in b.hooks)
            {
                var q = h; bool old = false; foreach (var o in a.hooks) if (o.id == h.id) { q.pos = V2.Lerp(o.pos, h.pos, Math.Min(k, 1)); old = true; }
                if (!old) q.pos = q.pos + Speed(h, GrokRules.Hand(b.players[h.owner])) * Math.Min(lead, 0); s.hooks.Add(q);
            }
        }
    }
}
