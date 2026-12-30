using System;
using System.Collections.Generic;
using Wyrwa;

static partial class Program
{
    /// <summary>Whole matches between two levels. Sides are swapped halfway, so the map does not favour anyone.</summary>
    static void LevelTests(string pair = "", int matches = 24)
    {
        Console.WriteLine("bot levels " + pair);
        string Name(int l) => l == 0 ? "easy" : l == 1 ? "medium" : "hard";
        (float share, int wins) Duel(int a, int b)
        {
            int ka = 0, kb = 0, wins = 0; int[] use = new int[2], shots = new int[2]; float[] dmg = new float[2]; float time = 0;
            for (int m = 0; m < matches; m++)
            {
                int side = m % 2; var w = new World(Four(), (uint)(m * 7 + 11)); for (int i = 0; i < 4; i++) w.ReplaceWithBot(i, w.players[i].team == side ? a : b);
                int n = 0;
                while (w.phase != Phase.Ended && n++ < 60 * 400)
                {
                    w.Step();
                    foreach (var e in w.events)
                    {
                        if (e.type is Ev.Fire or Ev.Doom or Ev.Slam && e.a >= 0) use[w.players[e.a].team == side ? 0 : 1]++;
                        else if (e.type == Ev.Shot || e.type == Ev.TridentThrow) shots[w.players[e.a].team == side ? 0 : 1]++;
                        else if (e.type == Ev.Hurt && e.b >= 0 && e.a != e.b) dmg[w.players[e.b].team == side ? 0 : 1] += e.value;
                    }
                }
                ka += w.score[side]; kb += w.score[1 - side]; if (w.score[side] > w.score[1 - side]) wins++; time += w.time - 18;
            }
            float min = time / 60;
            Console.WriteLine($"  {Name(a)} {ka}:{kb} {Name(b)}, won {wins}/{matches} | per minute, both bots: shots {shots[0] / min:0} / {shots[1] / min:0}, skills {use[0] / min:0.0} / {use[1] / min:0.0}, damage {dmg[0] / min:0} / {dmg[1] / min:0}");
            return (ka / (float)Math.Max(1, ka + kb), wins);
        }
        if (pair is "" or "me") { var d = Duel(BotLevels.Medium, BotLevels.Easy); Check(d.share > 0.6f, $"medium beats easy ({d.share * 100:0}% of the points)"); }
        if (pair is "" or "hm") { var d = Duel(BotLevels.Hard, BotLevels.Medium); Check(d.share > 0.55f && d.wins > matches / 2, $"hard beats medium ({d.share * 100:0}% of the points)"); }
        if (pair is "" or "he") { var d = Duel(BotLevels.Hard, BotLevels.Easy); Check(d.share > 0.65f, $"hard beats easy ({d.share * 100:0}% of the points)"); }
        if (pair is "" or "same") { Duel(BotLevels.Easy, BotLevels.Easy); Duel(BotLevels.Hard, BotLevels.Hard); }
        var bare = new World(Four(), 3); Check(bare.botLevel == 1 && BotLevels.Get(9) == BotLevels.Get(1), "no level given means medium");
    }
}
