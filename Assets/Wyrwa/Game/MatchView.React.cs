using UnityEngine;

namespace Wyrwa
{
    /// <summary>What a game event looks and sounds like.</summary>
    public sealed partial class MatchView
    {
        Vector2 blastAt; float blastR, blastT = -9, burnT; bool slammed;                   // the last explosion: tells from which side a hit came
        /// <summary>Dust in the colour of the ground a point stands on.</summary>
        Color Pale(Vector2 p) => Art.MatColor(s.terrain.MatAt(p.x, p.y - .3f), p.y) * 1.15f;
        Vector2 Push(int victim, int by, Vector2 at)
        {
            Vector2 d = default; if (Time.time - blastT < .1f && Vector2.Distance(blastAt, at) < blastR * 2) d = at - blastAt + Vector2.up * .3f; else if (by >= 0 && by != victim) d = at - P(by) - Vector2.up * .85f;
            if (d.sqrMagnitude < .05f) d = U(s.players[victim].vel); return d.sqrMagnitude < .05f ? Vector2.up : d.normalized;
        }
        void React(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); float close = Mathf.Clamp01(1.2f - Vector2.Distance(at, focus) / 26); bool mine = s.Local(e.a), two = s.second >= 0;
            foreach (var h in stages) if (h.Event(e, sfx)) return;
            switch (e.type)
            {
                case Ev.TerrainOp:
                {
                    float r = e.op.Radius; bool grown = e.op.kind == OpKind.Foam, blast = !grown && Time.time - blastT < .1f && Vector2.Distance(blastAt, at) < .5f; fx.stains.Ground(at, r, blast, grown); if (slammed && blast) { slammed = false; fx.stains.Cracks(at, r * .9f, r * 2.1f, 15); fx.stains.Seal(at, r * Effects.SealSize); }
                    if (grown) fx.Dust(at, 1, new Color(.62f, .55f, .42f), 5);
                    else { var m = s.terrain.MatAt(at.x, at.y); if (m == Mat.Metal) m = s.terrain.MatAt(at.x, at.y - r); if (m != Mat.Metal) fx.Debris(at, r, (int)(4 + r * r * (blast ? 4.5f : 3)), m); }
                    Fell(); break;
                }
                case Ev.Boom:
                {
                    bool bomb = e.kind == (byte)Cause.Bomb; blastAt = at; blastR = e.value; blastT = Time.time; fx.Boom(at, e.value, bomb); sfx.At("boom", at, .95f, (bomb ? -.16f : 0) + (e.value > 2.6f ? -.10f : 0)); fx.Shake((.24f + e.value * .10f) * close, focus - at); break;
                }
                case Ev.Shot: { var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); if (e.a >= 0 && heroes[e.a]) heroes[e.a].Shoot(); fx.Muzzle(new Vector3(at.x, at.y, -.4f), d); sfx.At("shot", at, mine ? .6f : .45f); if (mine) fx.Shake(.07f, -d); break; }
                case Ev.Hurt:
                {
                    if (e.b >= 0 && e.b != e.a && s.players[e.b].fire > 0 && e.value <= Tune.FireDamage + .01f)
                    {   // flames bite ten times a second, so each bite stays small
                        fx.Singe(at); if (Time.time - burnT > .3f) { burnT = Time.time; if (e.a >= 0 && heroes[e.a]) heroes[e.a].Hurt(); sfx.At("hurt", at, mine ? .5f : .3f, .1f); } if (mine) { fx.hurt = Mathf.Max(fx.hurt, two ? .2f : .5f); fx.Shake(.03f); } break;
                    }
                    if (e.a >= 0 && heroes[e.a]) heroes[e.a].Hurt(); var d = Push(e.a, e.b, at); fx.Blood(at, d, Mathf.Clamp01(e.value / 55)); sfx.At("wet", at, .55f); sfx.At("hurt", at, mine ? .7f : .4f);
                    if (mine) { fx.hurt = Mathf.Max(fx.hurt, Mathf.Clamp01(.45f + e.value / 50) * (two ? .45f : 1));      // two people share the screen edge, so it glows less
                        fx.Shake(.16f + e.value * .005f, d); } if (e.value >= 30 && close > .5f) fx.Freeze(.035f); break;
                }
                case Ev.Kill: fx.Remains(at, Push(e.b, e.a, at), s.Side(s.players[e.b].team)); fx.Shake(.18f * close); sfx.At("kill", at, mine || s.Local(e.b) ? .9f : .5f); if (s.Local(e.b)) { fx.hurt = two ? .5f : 1; spectate = e.a; } break;
                case Ev.Spawn: fx.Rise(at); sfx.At("rubble", at, .4f, .25f); if (mine && !demo) { if (!two) focus = at + Vector2.up; sfx.Play("go", .5f); } break;
                case Ev.Reveal: fx.Sparkle(at, Art.Rarity[Mathf.Min(e.kind, (byte)3)], 8 + e.kind * 4); sfx.At("reveal", at, .6f); break;
                case Ev.Pickup: fx.Sparkle(at, Art.Rarity[Mathf.Min(e.kind, (byte)3)], 12 + e.kind * 5); if (e.b != (sbyte)CrateContent.Bomb) sfx.At("pickup", at, .7f); break;
                case Ev.IslandFall:
                    fx.Debris(at, e.value * 1.2f, (int)(6 + e.value * 9), (Mat)e.kind); if (e.a != 1) fx.stains.Ground(at, e.value * 1.4f, false, false);
                    if (e.value > .5f) { fx.Dust(at, 1.2f + e.value * .5f, Art.MatColor((Mat)e.kind, at.y), 9); sfx.At("rubble", at, .8f); if (e.a == 1) fx.Shake(.2f * close, Vector2.down); } Fell(); break;
                case Ev.Drill: sfx.At("drill", at, .55f); break;
                case Ev.Foam: sfx.At("foam", at, .7f); break;
                case Ev.Pad: sfx.At("pad", at, .6f); fx.Clang(at); if (mine) fx.Shake(.08f, Vector2.down); for (int i = 0; i < pads.Count; i++) if (Vector2.Distance(pads[i].t.position, at) < 3) pads[i] = (pads[i].t, 1); break;
                case Ev.Fire: { var h = e.a >= 0 ? heroes[e.a] : null; fx.FireStart(h ? h.MouthPos : (Vector3)at, e.value); sfx.At("roar", at, .85f); break; }
                case Ev.Doom: { var d = new Vector2(Mathf.Cos(e.value), Mathf.Sin(e.value)); if (e.a >= 0 && heroes[e.a]) heroes[e.a].Cast(); fx.DoomCast(at + d * .8f, d); sfx.At("doom", at, .8f); break; }
                case Ev.Doomed: fx.DoomHit(at); sfx.At("doomed", at, 1); sfx.At("breath", at, .8f); if (mine) { fx.hurt = two ? .5f : 1; fx.Shake(.35f); } else fx.Shake(.12f * close); break;
                case Ev.DoomEnd: fx.DoomFizzle(at); sfx.At("fizzle", at, .5f); break;
                case Ev.SlamUp: fx.SlamUp(at); sfx.At("leap", at, .8f); sfx.At("roar", at, .7f, -.22f); break;
                case Ev.Slam: slammed = true; blastAt = at; blastR = e.value; blastT = Time.time; if (e.a >= 0 && heroes[e.a]) heroes[e.a].Slammed(); fx.Slam(at, e.value); sfx.At("slam", at, 1); fx.Shake(.95f * close, Vector2.down); break;
            }
        }
    }
}
