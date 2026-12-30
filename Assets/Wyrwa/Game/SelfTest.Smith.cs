using System;
using System.Collections;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>"-selftest folder -plan smith": the vault at the bottom of the mine and everything its smith does, with the notices for the players. Says what it checked. "-only name,name" limits the pictures, as in the look plan.</summary>
    public sealed partial class SelfTest
    {
        IEnumerator SmithRun()
        {
            var only = Arg("-only")?.Split(','); bool Want(string n) => only == null || Array.IndexOf(only, n) >= 0; void Check(bool ok, string what) { if (ok) Debug.Log("SELFTEST ok " + what); else Debug.LogError("SELFTEST FAILED " + what); }
            yield return new WaitForSeconds(2); var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj z botami"); yield return new WaitForSeconds(.6f); if (Want("choose")) yield return Shot("choose"); yield return Click("Graj od razu"); yield return new WaitForSeconds(4);
            var w = (Current as HostSession).world; Check(w.hasSmith && w.map.hall != null, "the mine has a vault and a smith"); if (!w.hasSmith) { Quit("smith"); yield break; }
            for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4); const int S = SmithTune.Seat; float ax = w.map.anvil.x, y = w.map.hall[1];
            void Put(int i, float x, float up, int face) { ref var p = ref w.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, up); p.vel = default; p.facing = (sbyte)face; p.aim = face > 0 ? .1f : Mathf.PI - .1f; p.shield = 0; w.inputs[i] = new PlayerInput { aim = p.aim }; if (i == 0) idle = w.inputs[i]; }
            IEnumerator View(string n, float x, float up, float z) { if (!Want(n)) yield break; MatchView.Look = new Vector3(x, up, z); yield return new WaitForSeconds(.45f); yield return Shot("x_" + n); }
            IEnumerator Until(Func<bool> f, float max) { float e = Time.time + max; while (Time.time < e && !f()) yield return null; }
            bool Does(SmithDoes d, float t) => w.players[S].alive && w.players[S].does == d && w.players[S].doesT >= t;
            Put(0, 30, 41, 1); Put(1, 70, 41, -1); Put(2, 74, 41, -1); Put(3, 34, 41, 1);

            // The hall, and his coming
            yield return View("hall", 56, y + 3.6f, 27); yield return View("left", 48, y + 3.2f, 17); yield return View("right", 64, y + 3.2f, 17); MatchView.Look = null; if (Want("soon")) yield return Shot("soon");
            w.SmithNow(); yield return Until(() => Does(SmithDoes.Arrive, .44f), 3); Check(w.players[S].alive, "he comes"); MatchView.Look = new Vector3(ax, y + 2.4f, 13); if (Want("land")) yield return Shot("land"); yield return Until(() => Does(SmithDoes.Arrive, 1.3f), 3); if (Want("roar")) yield return Shot("roar");
            yield return Until(() => Does(SmithDoes.Forge, 2), 12); Check(w.players[S].does == SmithDoes.Forge, "left alone he works at the anvil"); for (int i = 0; i < 4 && Want("forge"); i++) { yield return new WaitForSeconds(.33f); yield return Shot("forge" + i); }

            // The hammer and the ingots, through the real camera
            MatchView.Look = null; int blows = 0, throws = 0; float e0 = Time.time + 14; var was = SmithDoes.Walk; bool near = true; while (Time.time < e0 && (blows < 2 || throws < 2))
            {
                float x = w.players[S].pos.x, way = x > 56 ? -1 : 1; Put(0, x + way * (near ? 3.2f : 9.5f), y + .1f, (int)-way); var d = w.players[S].does;
                if (d != was) { if (d == SmithDoes.Blow) blows++; if (d == SmithDoes.Throw) throws++; near = throws > blows; string n = d == SmithDoes.Blow ? "blow" : "throw"; if ((d == SmithDoes.Blow && blows == 1 || d == SmithDoes.Throw && throws == 1) && Want(n)) { for (int k = 0; k < 4; k++) { yield return new WaitForSeconds(.2f); yield return Shot(n + k); } } }
                was = d; yield return null;
            }
            Check(blows > 0 && throws > 0, $"he strikes ({blows}) and throws ({throws})");

            // His end, what jumps out of him, and the notices; then the time until he is back
            float dx = w.players[S].pos.x; Put(0, dx + (dx > 56 ? -5 : 5), y + .1f, dx > 56 ? 1 : -1); int before = w.score[w.players[0].team]; w.players[S].hp = .1f; idle.aim = w.players[0].aim = dx > 56 ? .25f : Mathf.PI - .25f; idle.buttons = Btn.Fire; yield return Until(() => !w.players[S].alive, 4); idle.buttons = 0; yield return new WaitForSeconds(.15f); if (Want("down")) yield return Shot("down1"); yield return new WaitForSeconds(.7f); if (Want("down")) yield return Shot("down2"); yield return new WaitForSeconds(2); if (Want("down")) yield return Shot("down3");
            Check(!w.players[S].alive && w.smithIn > 30 && w.score[w.players[0].team] == before, "beaten, he goes for a while, and it is no elimination"); w.smithIn = SmithTune.Soon + .2f; yield return new WaitForSeconds(1); if (Want("back")) yield return Shot("back"); Quit("smith");
        }
    }
}
