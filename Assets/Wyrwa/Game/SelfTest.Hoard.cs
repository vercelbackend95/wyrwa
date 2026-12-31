using System;
using System.Collections;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>"-selftest folder -plan hoard": the vault behind the smith as a player lives it: its door opens, he goes in, is disturbed, loots it, and has the golden weapon until he dies. Says what it checked. "-only name,name" limits the pictures.</summary>
    public sealed partial class SelfTest
    {
        IEnumerator HoardRun()
        {
            var only = Arg("-only")?.Split(','); bool Want(string n) => only == null || Array.IndexOf(only, n) >= 0; void Check(bool ok, string what) { if (ok) Debug.Log("SELFTEST ok " + what); else Debug.LogError("SELFTEST FAILED " + what); }
            yield return new WaitForSeconds(2); var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj z botami"); yield return new WaitForSeconds(.6f); yield return Click("Graj od razu"); yield return new WaitForSeconds(4);
            var w = (Current as HostSession).world; for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4); const int S = SmithTune.Seat; float y = w.map.hall[1], mid = HoardTune.Mid; int foe = w.players[1].team != w.players[0].team ? 1 : 2, mate = foe == 1 ? 2 : 1;
            void Put(int i, float x, float up, int face) { ref var p = ref w.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, up); p.vel = default; p.facing = (sbyte)face; p.aim = face > 0 ? .1f : Mathf.PI - .1f; p.shield = 0; w.inputs[i] = new PlayerInput { aim = p.aim }; if (i == 0) idle = w.inputs[i]; }
            IEnumerator View(string n, float x, float up, float z) { if (!Want(n)) yield break; MatchView.Look = new Vector3(x, up, z); yield return new WaitForSeconds(.45f); yield return Shot("x_" + n); MatchView.Look = null; }
            IEnumerator Until(Func<bool> f, float max) { float e = Time.time + max; while (Time.time < e && !f()) yield return null; }
            IEnumerator Down() { idle.buttons = Btn.Down; yield return new WaitForSeconds(.12f); idle.buttons = 0; yield return new WaitForSeconds(.08f); }
            Put(0, 60, y + .1f, -1); Put(1, 70, 41, -1); Put(2, 74, 41, -1); Put(3, 34, 41, 1); yield return View("shut", mid, y + 3.8f, 21);

            // The smith falls and the door rolls aside
            w.SmithNow(); yield return Until(() => w.players[S].alive, 3); w.players[0].shield = 9; yield return new WaitForSeconds(2.2f); w.Damage(S, 0, 99999, default, Cause.Trident); Check(w.hoardOpen, "the vault opens when the smith is beaten"); yield return new WaitForSeconds(2.1f); if (Want("opens")) yield return Shot("opens"); yield return new WaitForSeconds(1.6f);
            yield return View("open", mid + 1.5f, y + 3.8f, 22); Put(0, mid + .4f, y + .1f, -1); yield return new WaitForSeconds(3); if (Want("door")) yield return Shot("door");

            // Inside
            yield return Down(); Check(w.players[0].InHoard, "Down goes in"); yield return new WaitForSeconds(.8f); if (Want("ring")) yield return Shot("ring"); yield return View("room", mid, HoardTune.Floor + 3.05f, 17.6f); yield return View("gold", mid - 4.4f, HoardTune.Floor + 2.2f, 9); yield return View("gold2", mid + 4.4f, HoardTune.Floor + 2.2f, 9);
            Put(mate, mid - 4, HoardTune.Floor + .1f, 1); w.players[mate].hp = 45; w.players[mate].cd1 = 9; w.players[0].hp = 38; w.players[0].cd1 = 9; yield return new WaitForSeconds(2); if (Want("loot")) yield return Shot("loot");
            Put(foe, mid + 5, HoardTune.Floor + .1f, -1); w.players[foe].shield = 9; yield return new WaitForSeconds(1.2f); float had = w.hoardTime; if (Want("held")) yield return Shot("held"); yield return new WaitForSeconds(.5f); Check(w.hoardHeld && Mathf.Abs(w.hoardTime - had) < .01f, $"an enemy inside stops it at {had:0.0} s"); Put(foe, 70, 41, -1);
            w.hoardTime = Mathf.Max(w.hoardTime, HoardTune.Loot - 1.6f); yield return new WaitForSeconds(1); if (Want("almost")) yield return Shot("almost"); yield return Until(() => !w.hoardOpen, 14); Check(!w.hoardOpen && w.players[0].Golden && !w.players[0].InHoard, "looted: he stands in the hall with the golden weapon"); Check(w.players[mate].hp == Tune.MaxHp && w.players[mate].cd1 == 0 && w.players[0].hp == Tune.MaxHp, "and his team is healed and ready"); yield return new WaitForSeconds(.35f); if (Want("done")) for (int i = 0; i < 3; i++) { yield return Shot("done" + i); yield return new WaitForSeconds(.8f); }

            // What the weapon does; and for every hero how it looks
            Put(0, mid - 3, y + .1f, 1); Put(foe, mid + 4, y + .1f, -1); w.players[foe].shield = 0; w.players[foe].hp = 100; idle = new PlayerInput { aim = .06f, buttons = Btn.Fire }; yield return new WaitForSeconds(.35f); if (Want("fight")) for (int i = 0; i < 3; i++) { yield return Shot("fight" + i); yield return new WaitForSeconds(.25f); } idle = new PlayerInput();
            w.players[0].shield = 0; w.Damage(0, foe, 9999, default, Cause.Trident); yield return Until(() => w.players[0].alive, 8); yield return new WaitForSeconds(.2f); Check(w.players[0].alive && !w.players[0].Golden, "death takes it"); Quit("hoard");
        }
    }
}
