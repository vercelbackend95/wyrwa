using UnityEngine;

namespace Wyrwa
{
    /// <summary>The vault behind the smith in the picture and in the ear: its door, who goes through it, the looting and the golden weapon. The room itself is built in MatchView.Ring.cs.</summary>
    public sealed class HoardStage : HeroStage
    {
        static Vector2 U(V2 v) => new Vector2(v.x, v.y); float chime, creak;

        public override void Tick(float dt)
        {
            if (!s.hasSmith) return; view.RingTick(dt); if (creak > 0 && (creak -= dt) <= 0 && s.hoard.open) { var d = new Vector2(HoardTune.Mid, s.map.hall[1] + 1.5f); Sfx.I.At("hoardopen", d, 1); fx.Shake(.25f * view.Close(d)); }
            for (int i = 0; i < SmithTune.Seat; i++) if (s.players[i].used && s.players[i].alive && s.players[i].Golden && view.heroes[i]) fx.Golden(view.heroes[i].Muzzle, U(s.players[i].pos), dt);
            // A coin falls for every bit of it, quicker and higher towards the end. Heard only in there
            if (!s.hoard.open || s.hoard.held || s.hoard.team < 0 || !view.Ringed || s.phase != Phase.Playing) { chime = 0; return; } float k = s.hoard.time / HoardTune.Loot; if ((chime -= dt) <= 0 && k > 0) { chime = Mathf.Lerp(.55f, .12f, k); Sfx.I.At("coin", U(HoardTune.Eye), .42f + .25f * k, -.15f + .5f * k); }
        }
        public override bool Event(in GameEvent e, Sfx sfx)
        {
            var at = U(e.pos); float close = view.Close(at);
            switch (e.type)
            {
                case Ev.HoardOpen: view.hoardWait = creak = 1.3f; return false;
                case Ev.HoardShut: sfx.At("hoardshut", at, 1); return false;
                case Ev.HoardIn: case Ev.HoardOut:
                    var door = e.type == Ev.HoardIn ? new Vector2(e.value, s.map.hall[1]) : new Vector2(e.value, HoardTune.Floor); foreach (var p in new[] { at, door }) { fx.Sparkle(p + Vector2.up, new Color(1, .80f, .42f), 16); sfx.At("hoardstep", p, .8f); } return false;
                case Ev.HoardLooted:
                    fx.Looted(at); fx.Shake(.4f * close); if (close > .5f) fx.Freeze(.05f); sfx.At("hoardlooted", at, 1); for (int i = 0; i < SmithTune.Seat; i++) if (s.players[i].used && s.players[i].alive && s.players[i].team == e.b) { fx.Blessed(U(s.players[i].pos)); if (s.Local(i) && close <= .5f) sfx.Play("hoardbless", .8f); } return false;
            }
            return false;
        }
        public override void Rumble(in GameEvent e, System.Action<int, float, float, float> shake)
        {
            if (e.type == Ev.HoardIn || e.type == Ev.HoardOut) shake(e.a, .3f, .5f, .15f); else if (e.type == Ev.HoardLooted) shake(e.a, .8f, 1, .6f);
        }
    }
}
