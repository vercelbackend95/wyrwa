using System;

namespace Wyrwa
{
    /// <summary>
    /// What a bot does about the vault behind the smith. That its door is open, and which team is looting, everybody is told (Ui.Hoard), so this file reads World.hoard....
    /// It never reads an opponent: whether somebody is in there he finds out like anybody else, by going in.
    /// </summary>
    public sealed partial class Bot
    {
        /// <summary>So many bots of one team go there.</summary>
        const int Looters = 2;
        /// <summary>He is on his way to the vault or in it.</summary>
        bool looting;

        /// <summary>Changes the goal that Choose has set.</summary>
        void HoardGoal(World w, in PlayerState p)
        {
            looting = false; if (!w.hoardOpen || p.flag) return;
            if (p.InHoard)
            {   // in there: whoever is around has to go, otherwise walk up and down and wait
                looting = true; hasCrate = false; errand = false; if (target < 0) goal = new V2(HoardTune.Mid + strafe * 4, HoardTune.Floor); return;
            }
            var door = w.HoardDoor; float way = (door - p.pos).Len, need = way / (Tune.Run * 0.55f) + (w.hoardTeam == p.team ? HoardTune.Loot - w.hoardTime : HoardTune.Loot * 0.6f); if (p.hp < 35 || way > 70 || need > w.smithIn) return;
            int before = 0; for (int k = 0; k < SmithTune.Seat; k++) if (k != me && w.players[k].used && w.players[k].alive && w.players[k].team == p.team) { float d = w.players[k].InHoard ? 0 : (w.players[k].pos - door).Len; if (d < way || d == way && k < me) before++; }
            if (before >= Looters) return; float fight = target >= 0 && eyes.Sees(target) ? (eyes.Seen(target).pos - p.pos).Len : 99; looting = true; hasCrate = false; errand = fight > 6 || way < 6; goal = door;
        }

        /// <summary>The bots' map ends below the vault, and it is only one room: straight there, and over the ledges by jumping.</summary>
        bool HoardPath(in PlayerState p, V2 to) { if (!p.InHoard) return false; path.Clear(); step = 0; path.Add(HoardTune.Inside(to) ? to : p.pos); return true; }
        /// <summary>In front of the door: go through. Pressed for a moment only, because holding it does nothing.</summary>
        void HoardKey(World w, in PlayerState p, ref PlayerInput inp)
        {
            inp.buttons &= ~Btn.Down; if (looting && !p.InHoard && p.grounded && World.AtDoor(w.map, p.pos) && w.tick % 12 < 3) inp.buttons |= Btn.Down;
        }
    }
}
