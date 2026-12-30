using System;
using System.Collections;
using UnityEngine;

namespace Wyrwa
{
    /// <summary>
    /// "-selftest folder -plan castles -arena 1": the way from the menu into the second map, its rooms, everything that can happen to a flag, and how fast it runs.
    /// Says what it checked. "-only name,name" limits the pictures, as in the look plan.
    /// </summary>
    public sealed partial class SelfTest
    {
        IEnumerator CastleRun()
        {
            var only = Arg("-only")?.Split(','); bool Want(string n) => only == null || Array.IndexOf(only, n) >= 0; void Check(bool ok, string what) { if (ok) Debug.Log("SELFTEST ok " + what); else Debug.LogError("SELFTEST FAILED " + what); }
            yield return new WaitForSeconds(2); yield return Click("Graj z botami"); yield return new WaitForSeconds(.6f); if (Want("choose")) yield return Shot("choose"); yield return Click("Do walki"); yield return new WaitForSeconds(2); if (Want("select")) yield return Shot("select");
            var idle = new PlayerInput(); Drive = s => idle; yield return Click("Graj od razu"); yield return new WaitForSeconds(3.5f); var w = (Current as HostSession).world; Check(w.map.arena == Arenas.Castles && w.mode.Flags, "the match is played at the castles, for flags");
            for (int i = 0; i < 4; i++) w.ReplaceIdle(i); w.Bench(4);
            void Put(int i, float x, float y, int face) { ref var p = ref w.players[i]; p.alive = true; p.hp = Tune.MaxHp; p.pos = new V2(x, y); p.vel = default; p.facing = (sbyte)face; p.aim = face > 0 ? .1f : Mathf.PI - .1f; p.shield = 0; w.inputs[i] = new PlayerInput { aim = p.aim }; if (i == 0) idle = w.inputs[i]; }
            IEnumerator View(string n, float x, float y, float z) { if (!Want(n)) yield break; MatchView.Look = new Vector3(x, y, z); yield return new WaitForSeconds(.45f); yield return Shot("x_" + n); }
            int own = w.players[0].team; float B(int t) => w.map.flagBase[t].x; Put(0, 60, 51.6f, 1); Put(1, 64, 51.6f, 1); Put(2, 48, 51, 1); Put(3, 66, 51, 1); yield return new WaitForSeconds(1.2f);
            yield return View("wide", 56, 34, 122); yield return View("keep", 13, 40, 33); yield return View("redkeep", 99, 40, 33); yield return View("flag", 11.5f, 38.6f, 12); yield return View("redflag", 100.5f, 38.6f, 12); yield return View("hall", 11, 31, 16); yield return View("gate", 31, 36, 33); yield return View("tower", 56, 38, 33); yield return View("crag", 54, 50, 24); yield return View("cellar", 18, 20, 30); yield return View("catacombs", 40, 11, 33); yield return View("catacombs2", 18, 9, 33); yield return View("catacombs3", 84, 9, 40); yield return View("roof", 14, 53, 33);

            // One flag from start to end, through the real camera and interface
            MatchView.Look = null; Put(0, B(1 - own), 36.3f, 1); yield return new WaitForSeconds(.35f); Check(w.flags[1 - own].state == FlagState.Carried && w.flags[1 - own].by == 0, "touching the other flag takes it"); if (Want("taken")) yield return Shot("taken");
            Put(0, 87, 36.4f, -1); idle.move = -100; yield return new WaitForSeconds(.45f); if (Want("carry")) yield return Shot("carry"); idle.move = 0;
            Put(1, B(own), 36.3f, 1); yield return new WaitForSeconds(.4f); Check(w.flags[own].state == FlagState.Carried, "the enemy has ours"); Put(1, 25, 36.4f, 1); Put(0, 19, 36.4f, 1); yield return new WaitForSeconds(.8f); if (Want("both")) yield return Shot("both");
            // A real throw, so that the news goes the way it goes in a match: a trident from the bridge at the thief
            byte mine = w.players[0].hero; w.players[0].hero = 0; w.players[0].fireCd = 0; w.players[1].hp = 1; idle.aim = (w.players[1].Center - w.players[0].Center).Angle; idle.buttons = Btn.Fire; float until = Time.time + 1.5f; while (Time.time < until && w.players[1].alive) yield return null; idle.buttons = 0; w.players[0].hero = mine; yield return new WaitForSeconds(.5f);
            bool told = false; UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Label>(ui.root).ForEach(q => told |= q.text == "Wasza flaga leży, dotknij jej!"); Check(told, "the news says that our flag lies on the ground"); Check(w.flags[own].state == FlagState.Dropped, "he falls and drops it"); if (Want("dropped")) yield return Shot("dropped"); var lies = w.flags[own].pos; Put(0, lies.x, lies.y + .1f, 1); yield return new WaitForSeconds(.3f); Check(w.flags[own].state == FlagState.Home, "a touch sends ours home");
            Put(0, B(own), 36.3f, -1); yield return new WaitForSeconds(.5f); Check(w.score[own] == 0 && w.players[0].flag, "no point at the own flag itself"); if (Want("beside")) yield return Shot("beside"); Put(0, w.map.flagDrop[own].x, 36.3f, -1); yield return new WaitForSeconds(.12f); if (Want("score")) yield return Shot("score"); yield return new WaitForSeconds(.5f); if (Want("score")) yield return Shot("score2"); Check(w.score[own] == 1, "a point for it");
            // A castle after a siege
            if (Want("ruin")) { foreach (var (x, y, r) in new[] { (8f, 33f, 3f), (14f, 35f, 3f), (10f, 44f, 3f), (17f, 40f, 3f), (13f, 28f, 3f), (22f, 36f, 2.5f), (31f, 36f, 3f) }) { w.Explode(new V2(x, y), r, 1, 1, 0, Cause.Rocket); yield return new WaitForSeconds(.1f); } yield return new WaitForSeconds(1.5f); yield return View("ruin", 17, 37, 40); MatchView.Look = null; }
            // Bridges broken by real mines, first somewhere in the middle, then at both ends: every rope left needs planks under it and a post at each end
            if (Want("ropes"))
            {
                (int loose, int left) Rails()
                {
                    var l = new System.Collections.Generic.List<MeshRenderer>(); foreach (var r in FindAnyObjectByType<MatchView>().GetComponentsInChildren<MeshRenderer>()) if (r.name == "Rail") l.Add(r); int loose = 0;
                    foreach (var r in l)
                    {
                        Vector2 a = r.transform.position; var b = r.bounds; float far = b.max.x - a.x > a.x - b.min.x ? b.max.x : b.min.x; Transform end = null; foreach (var o in l) if (o != r && Mathf.Abs(o.transform.position.x - far) < .3f && Mathf.Abs(o.transform.position.y - a.y) < 1.5f) end = o.transform;
                        bool ok = end; for (int i = 1; ok && i < 10; i++) { var q = Vector2.Lerp(a, end.position, i / 10f); ok = w.terrain.Solid(q.x, q.y - .2f) || w.terrain.Solid(q.x, q.y - .5f); } if (!ok) { loose++; Debug.Log($"SELFTEST loose rope at {a.x:0.0} {a.y:0.0}"); }
                    }
                    return (loose, l.Count);
                }
                IEnumerator Mines(Func<int, float[]> at) { int k = 0; foreach (var q in w.map.bridges) for (int side = 0; side < 2; side++) { if (side == 1 && q[2] > 57) continue; k++; foreach (float u in at(k)) { float x = Mathf.Lerp(q[0], q[2], u), y = Mathf.Lerp(q[1], q[3], u) - q[4] * 4 * u * (1 - u); w.players[0].shield = 9; w.mines.Add(new Mine { id = (ushort)(61000 + k), owner = 0, team = (byte)own, pos = new V2(side == 0 ? x : Terrain.Width - x, y), fuse = .01f }); yield return new WaitForSeconds(.08f); } } yield return new WaitForSeconds(1.2f); }
                var whole = Rails(); yield return Mines(k => new[] { .3f + .1f * (k % 5) }); var half = Rails(); yield return View("ropes", 27, 46, 44); yield return View("ropes2", 85, 46, 44); yield return Mines(k => new[] { .05f, .95f }); var bare = Rails(); yield return View("ropes3", 27, 46, 44); yield return View("ropes4", 85, 46, 44); MatchView.Look = null;
                Check(half.loose + bare.loose == 0 && half.left > 0 && half.left < whole.left && bare.left < half.left, $"no rope over a hole: pieces {whole.left}, {half.left}, {bare.left}, loose {whole.loose}, {half.loose}, {bare.loose}");
            }
            // Whole matches of bots, out of sight: they carry flags to the place beside their own and nowhere else
            int taken = 0, handed = 0, astray = 0, ended = 0;
            for (int m = 0; m < 4; m++)
            {
                var l = new PlayerSetup[Teams.All]; for (int i = 0; i < l.Length; i++) l[i] = new PlayerSetup { bot = true, team = (byte)(i % 2), hero = Heroes.Playable(i + m), name = "Bot " + i }; var q = new World(l, (uint)m * 13 + 2, null, m % 3, Arenas.Castles); int n = 0;
                while (q.phase != Phase.Ended && n++ < 60 * 700) { q.Step(); foreach (var e in q.events) if (e.type == Ev.FlagTaken) taken++; else if (e.type == Ev.FlagScored) { handed++; if (Mathf.Abs(q.players[e.a].pos.x - q.map.flagDrop[e.b].x) > 1.2f) astray++; } if (n % 400 == 0) yield return null; }
                if (q.phase == Phase.Ended) ended++;
            }
            Check(ended == 4 && handed >= 3 && astray == 0, $"bots took a flag {taken} times and handed in {handed}, all in the right place, in {ended} matches");
            // Speed: bots play, the camera follows
            Auto(); yield return new WaitForSeconds(1); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; float t0 = Time.realtimeSinceStartup, worst = 0; int f0 = Time.frameCount; while (Time.realtimeSinceStartup < t0 + 10) { yield return null; if (Time.frameCount > f0 + 3) worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
            Debug.Log($"SELFTEST castles fps {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):0} worst frame {worst * 1000:0} ms"); if (Want("play")) yield return Shot("play");
            w.score[own] = 3; yield return new WaitForSeconds(3.5f); if (Want("end")) yield return Shot("end"); Quit("castles");
        }
    }
}
