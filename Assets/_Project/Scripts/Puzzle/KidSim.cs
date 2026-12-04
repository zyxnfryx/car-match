using System.Collections.Generic;

namespace CarMatch
{
    // A pretend new player for level tuning (Round 6, ThinkFun-style ranking). It looks about three
    // taps ahead, only weighs the few cars a kid would notice (the color already waiting in the bar
    // first), sometimes just grabs the obvious car, and remembers boards that went wrong on an earlier
    // try. It never uses boosters or Park 3 Cars. Seeded, so the same level always scores the same.
    //   StuckRate  = share of runs that fail the first try (the "how often a kid gets stuck" number).
    //   WinRate    = share of runs that win within Tries attempts.
    public static class KidSim
    {
        public static int Lookahead = 3;
        // Cars a kid weighs at the first look, and inside the look-ahead.
        public static int Width = 3;
        public static int DeepWidth = 2;
        public const int Tries = 3;
        public const int Tight = 5;
        public const int Runs = 80;
        // Share of taps that are just "the obvious car" with no look-ahead at all.
        public static double Impulse = 0.30;
        public static double Noise = 8.0;

        public struct Result
        {
            public int Runs;
            public int FirstTryStuck;
            public int WonWithinTries;
            public int TriesUsed;
            public int PeakSum;
            public int PeakRuns;
            // First tries where the bar reached Tight cars (one or two from full) even if it was won.
            public int FirstTryTight;
            public float TightRate { get { return Runs == 0 ? 0f : (float)FirstTryTight / Runs; } }
            // One number per level: stuck counts fully, a scare counts half. 0 = breezy, 100 = a wall.
            public float Score { get { return 100f * (StuckRate + 0.5f * (TightRate - StuckRate)); } }

            public float StuckRate { get { return Runs == 0 ? 0f : (float)FirstTryStuck / Runs; } }
            public float WinRate { get { return Runs == 0 ? 0f : (float)WonWithinTries / Runs; } }
            public float AvgTries { get { return Runs == 0 ? 0f : (float)TriesUsed / Runs; } }
            // Average highest bar count on winning first tries (how full the bar gets for a kid).
            public float AvgPeak { get { return PeakRuns == 0 ? 0f : (float)PeakSum / PeakRuns; } }
        }

        // Stable per-level seed from the level id, so moving a level does not change its score.
        public static int SeedFor(string id)
        {
            unchecked
            {
                int h = 23;
                if (id != null) for (int i = 0; i < id.Length; i++) h = h * 31 + id[i];
                return h & 0x7fffffff;
            }
        }

        public static Result Play(LevelDef level, int runs = Runs)
        {
            return Play(level.Board, SeedFor(level.Id), runs);
        }

        public static Result Play(Board start, int seed, int runs = Runs)
        {
            var result = new Result { Runs = runs };
            var taps = new List<Tap>(16);
            for (int run = 0; run < runs; run++)
            {
                var rng = new System.Random(seed * 7919 + run * 104729 + 17);
                var bad = new HashSet<string>();
                int tries = 0;
                bool won = false;
                for (int attempt = 0; attempt < Tries && !won; attempt++)
                {
                    tries++;
                    int peak;
                    var trail = new List<string>(64);
                    won = PlayOnce(start, rng, bad, trail, taps, out peak);
                    if (attempt == 0 && peak >= Tight) result.FirstTryTight++;
                    if (won)
                    {
                        if (attempt == 0) { result.PeakSum += peak; result.PeakRuns++; }
                        break;
                    }
                    if (attempt == 0) result.FirstTryStuck++;
                    // Remember the last few boards before the fail: next try steers away from them.
                    for (int i = trail.Count - 1; i >= 0 && i >= trail.Count - 3; i--) bad.Add(trail[i]);
                }
                if (won) result.WonWithinTries++;
                result.TriesUsed += tries;
            }
            return result;
        }

        static bool PlayOnce(Board start, System.Random rng, HashSet<string> bad, List<string> trail, List<Tap> taps, out int peak)
        {
            var b = start.Clone();
            HiddenReveal.Sweep(b);
            peak = 0;
            int guard = 0;
            while (!b.Won && !b.Failed && guard++ < 400)
            {
                var noticed = Noticed(b, taps, rng, Width);
                if (noticed.Count == 0) return false;
                Tap pick = noticed[0];
                if (rng.NextDouble() >= Impulse)
                {
                    double best = double.MinValue;
                    for (int i = 0; i < noticed.Count; i++)
                    {
                        var next = b.Clone();
                        var move = BoardRules.TryTap(next, noticed[i]);
                        if (!move.Accepted) continue;
                        double v = Look(next, Lookahead - 1, bad, taps, rng)
                                   + 6.0 * MatchClear.Count(b.Bar, ExitPath.ColorOf(b, noticed[i]))
                                   + rng.NextDouble() * Noise;
                        if (v > best) { best = v; pick = noticed[i]; }
                    }
                }
                BoardRules.TryTap(b, pick);
                if (b.Bar.Count > peak) peak = b.Bar.Count;
                trail.Add(BoardQuery.Key(b));
            }
            return b.Won || BoardQuery.IsClear(b);
        }

        static double Look(Board b, int depth, HashSet<string> bad, List<Tap> scratch, System.Random rng)
        {
            if (b.Failed) return -1000.0;
            if (b.Won || BoardQuery.IsClear(b)) return 1000.0;
            double penalty = bad.Count > 0 && bad.Contains(BoardQuery.Key(b)) ? -400.0 : 0.0;
            if (depth <= 0) return Eval(b) + penalty;
            var local = new List<Tap>(16);
            var noticed = Noticed(b, local, null, DeepWidth);
            if (noticed.Count == 0) return -1000.0;
            double best = double.MinValue;
            for (int i = 0; i < noticed.Count; i++)
            {
                var next = b.Clone();
                if (!BoardRules.TryTap(next, noticed[i]).Accepted) continue;
                double v = Look(next, depth - 1, bad, scratch, rng) * 0.98;
                if (v > best) best = v;
            }
            return (best == double.MinValue ? -1000.0 : best) + penalty;
        }

        // Board feel: an emptier bar, pairs waiting, and more open cars all look good to a kid.
        static double Eval(Board b)
        {
            int pairs = 0;
            for (int i = 1; i < b.Bar.Count; i++)
                if (b.Bar[i] == b.Bar[i - 1]) pairs++;
            var open = new List<Tap>(16);
            ExitPath.Collect(b, open);
            int n = 0;
            for (int i = 0; i < open.Count; i++) if (open[i].Kind != TapKind.Parked) n++;
            return -12.0 * b.Bar.Count + 4.0 * pairs + 2.0 * (n < 5 ? n : 5);
        }

        // The few legal cars a kid would weigh: color already in the bar first, then the rest.
        static List<Tap> Noticed(Board b, List<Tap> into, System.Random rng, int width)
        {
            ExitPath.Collect(b, into);
            var list = new List<Tap>(into.Count);
            for (int i = 0; i < into.Count; i++)
                if (into[i].Kind != TapKind.Parked) list.Add(into[i]);
            var keys = new Dictionary<int, double>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                double k = MatchClear.Count(b.Bar, ExitPath.ColorOf(b, list[i])) * 10.0 + (rng != null ? rng.NextDouble() * 3.0 : -i * 0.01);
                keys[i] = k;
            }
            var idx = new List<int>(list.Count);
            for (int i = 0; i < list.Count; i++) idx.Add(i);
            idx.Sort(delegate (int x, int y) { return keys[y].CompareTo(keys[x]); });
            var outList = new List<Tap>(width);
            for (int i = 0; i < idx.Count && i < width; i++) outList.Add(list[idx[i]]);
            return outList;
        }
    }

    // Two-fork levels (Round 6): the lowest bar peak any winning line needs. A level is a fork when a
    // tidy line (peak at or under the level's "tidy" number) exists but a kid usually wins messier.
    public static class TidyRoute
    {
        public static int MinPeak(Board start, int nodeCap = 60000)
        {
            for (int t = 1; t <= MatchClear.BarCap; t++)
                if (CanWinWithin(start, t, nodeCap)) return t;
            return MatchClear.BarCap + 1;
        }

        public static bool CanWinWithin(Board start, int peak, int nodeCap = 60000)
        {
            var root = start.Clone();
            HiddenReveal.Sweep(root);
            if (root.Bar.Count > peak) return false;
            if (root.Won || BoardQuery.IsClear(root)) return true;
            var seen = new HashSet<string> { BoardQuery.Key(root) };
            var stack = new Stack<Board>();
            stack.Push(root);
            var taps = new List<Tap>(16);
            int nodes = 0;
            while (stack.Count > 0)
            {
                if (++nodes > nodeCap) return false;
                var b = stack.Pop();
                ExitPath.Collect(b, taps);
                for (int i = 0; i < taps.Count; i++)
                {
                    if (taps[i].Kind == TapKind.Parked) continue;
                    var next = b.Clone();
                    if (!BoardRules.TryTap(next, taps[i]).Accepted || next.Failed) continue;
                    if (next.Bar.Count > peak) continue;
                    if (next.Won || BoardQuery.IsClear(next)) return true;
                    if (seen.Add(BoardQuery.Key(next))) stack.Push(next);
                }
            }
            return false;
        }
    }
}
