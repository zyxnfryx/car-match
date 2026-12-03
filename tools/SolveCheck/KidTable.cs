using System;
using System.Collections.Generic;

namespace CarMatch
{
    // Prints the kid-sim table. Full = one row per level; otherwise a short summary.
    static class KidTable
    {
        public static void Print(List<LevelDef> defs, bool full)
        {
            if (full) Console.WriteLine("level  score  stuck%  tight%  win<=3%  tries  peak  minPeak  tidy  idea");
            float stuckSum = 0f, scoreSum = 0f;
            int over = 0;
            var worst = new List<KeyValuePair<int, float>>();
            for (int i = 0; i < defs.Count; i++)
            {
                var d = defs[i];
                var r = KidSim.Play(d);
                stuckSum += r.StuckRate; scoreSum += r.Score;
                if (r.WinRate < 0.5f) over++;
                worst.Add(new KeyValuePair<int, float>(d.Number, r.StuckRate));
                if (!full) continue;
                int minPeak = d.Number <= 30 ? TidyRoute.MinPeak(d.Board) : -1;
                Console.WriteLine(d.Number.ToString().PadLeft(5)
                    + r.Score.ToString("0").PadLeft(7)
                    + (r.StuckRate * 100f).ToString("0").PadLeft(8)
                    + (r.TightRate * 100f).ToString("0").PadLeft(8)
                    + (r.WinRate * 100f).ToString("0").PadLeft(9)
                    + r.AvgTries.ToString("0.0").PadLeft(7)
                    + r.AvgPeak.ToString("0.0").PadLeft(6)
                    + (minPeak < 0 ? "-" : minPeak.ToString()).PadLeft(9)
                    + (d.TidyPeak > 0 ? d.TidyPeak.ToString() : "-").PadLeft(6)
                    + "  " + (d.Idea ?? "") + (d.SuperHard ? " [SH]" : "") + (d.Bait ? " [bait]" : ""));
            }
            worst.Sort((a, b) => b.Value.CompareTo(a.Value));
            Console.Write("KIDSIM " + defs.Count + " levels, mean first-try stuck " + (stuckSum / Math.Max(1, defs.Count) * 100f).ToString("0") + "%, mean score " + (scoreSum / Math.Max(1, defs.Count)).ToString("0") + ", "
                + over + " levels under 50% wins in 3 tries; hardest:");
            for (int i = 0; i < 5 && i < worst.Count; i++) Console.Write(" L" + worst[i].Key + "=" + (worst[i].Value * 100f).ToString("0") + "%");
            Console.WriteLine();
        }
    }
}
