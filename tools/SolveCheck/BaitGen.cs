using System;
using System.Collections.Generic;
using System.Text;

namespace CarMatch
{
    // --baitgen <seed> <tries>: search small boards for a friendly trap (Round 4).
    // Keeps boards that are winnable, where pure grab-the-obvious play fails, the kid-sim
    // gets stuck on its first try 30-75% of the time but almost always wins within 3 tries,
    // and no more than 3 cars are open at the start.
    static class BaitGen
    {
        static readonly string[] Names = { "coral", "teal", "amber", "lime", "violet" };

        public static int Run(int seed, int tries)
        {
            var rng = new Random(seed);
            int found = 0;
            for (int t = 0; t < tries && found < 8; t++)
            {
                int colors = 4;
                int lanes = 3;
                var bag = new List<int>();
                for (int c = 0; c < colors; c++) for (int k = 0; k < 3; k++) bag.Add(c);
                for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); int x = bag[i]; bag[i] = bag[j]; bag[j] = x; }
                var rows = new List<List<string>>();
                for (int l = 0; l < lanes; l++) rows.Add(new List<string>());
                for (int i = 0; i < bag.Count; i++) rows[i % lanes].Add(Names[bag[i]]);
                var sb = new StringBuilder("[");
                for (int l = 0; l < lanes; l++)
                {
                    if (l > 0) sb.Append(',');
                    sb.Append('[');
                    for (int c = 0; c < rows[l].Count; c++) { if (c > 0) sb.Append(','); sb.Append('"').Append(rows[l][c]).Append('"'); }
                    sb.Append(']');
                }
                sb.Append(']');
                string lanesJson = sb.ToString();
                var board = LevelJson.Parse("{\"levels\":[{\"id\":\"b\",\"title\":\"B\",\"lanes\":" + lanesJson + "}]}")[0].Board;
                var taps = new List<Tap>();
                ExitPath.Collect(board, taps);
                if (taps.Count > 3) continue;
                if (LotSolve.Search(board, 100000).Outlook != LotSolve.Outlook.Winnable) continue;
                if (GreedyWins(board)) continue;
                var r = KidSim.Play(board, t);
                if (r.StuckRate < 0.25f || r.StuckRate > 0.75f || r.WinRate < 0.9f) continue;
                found++;
                Console.WriteLine("stuck " + (r.StuckRate * 100).ToString("0") + "% win3 " + (r.WinRate * 100).ToString("0") + "% minPeak " + TidyRoute.MinPeak(board) + " trapAfter " + TrapAfter(board) + "  " + lanesJson);
            }
            return 0;
        }

        // Grab-the-obvious: the car whose color is already waiting most in the bar, else the leftmost front car.
        // How many grab-the-obvious taps until the lot can no longer be won (-1 = never).
        public static int TrapAfter(Board start)
        {
            var b = start.Clone();
            var taps = new List<Tap>();
            for (int n = 1; n < 40 && !b.Won && !b.Failed; n++)
            {
                ExitPath.Collect(b, taps);
                int best = -1; Tap pick = default;
                foreach (var tp in taps)
                {
                    if (tp.Kind == TapKind.Parked) continue;
                    int s = MatchClear.Count(b.Bar, ExitPath.ColorOf(b, tp));
                    if (s > best) { best = s; pick = tp; }
                }
                if (best < 0) return n;
                BoardRules.TryTap(b, pick);
                if (b.Failed || LotSolve.Search(b, 50000).Outlook == LotSolve.Outlook.Stuck) return n;
            }
            return -1;
        }

        public static bool GreedyWins(Board start)
        {
            var b = start.Clone();
            var taps = new List<Tap>();
            while (!b.Won && !b.Failed)
            {
                ExitPath.Collect(b, taps);
                int best = -1; Tap pick = default;
                foreach (var tp in taps)
                {
                    if (tp.Kind == TapKind.Parked) continue;
                    int s = MatchClear.Count(b.Bar, ExitPath.ColorOf(b, tp));
                    if (s > best) { best = s; pick = tp; }
                }
                if (best < 0) return false;
                BoardRules.TryTap(b, pick);
            }
            return b.Won;
        }
    }
}
