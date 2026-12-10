using System.Collections.Generic;

namespace CarMatch
{
    // Round 4: a tapped car that cannot leave shows its way out as a short dotted line that stops,
    // red, at the first car in the way. Straight toward the lane mouth; side lots start at their cell.
    public static class BlockedPath
    {
        // open gets the empty cells the car would cross (nearest first). blocker is the first
        // occupied cell in the way. False when nothing in the lane blocks it (e.g. a tarp or a lift).
        public static bool Find(Board board, Tap tap, List<int> open, out int lane, out int blocker)
        {
            open.Clear();
            lane = -1;
            blocker = -1;
            if (board == null) return false;
            int from;
            if (tap.Kind == TapKind.Lane)
            {
                if ((uint)tap.Index >= (uint)board.Lanes.Count) return false;
                lane = tap.Index;
                from = tap.Cell - 1;
            }
            else if (tap.Kind == TapKind.Side)
            {
                if ((uint)tap.Index >= (uint)board.Sides.Count) return false;
                lane = board.Sides[tap.Index].Lane;
                from = board.Sides[tap.Index].Cell;
                if ((uint)lane >= (uint)board.Lanes.Count) return false;
            }
            else return false;
            var cells = board.Lanes[lane].Cells;
            for (int c = from; c >= 0; c--)
            {
                if (c >= cells.Count) continue;
                if (cells[c].Empty) { open.Add(c); continue; }
                blocker = c;
                return true;
            }
            return false;
        }
    }

    // Round 5: fixed, visible paint rewards. No mystery boxes, no random rolls, no social unlocks:
    // the home screen always shows the next one and how many levels are left.
    public static class PaintSkins
    {
        public struct Reward
        {
            public int Level;
            public string Id;
            public string Name;
        }

        public static readonly Reward[] Track =
        {
            new Reward { Level = 10, Id = "stripes", Name = "Racing Stripes" }
        };

        // levelsBeaten = how many levels the player has cleared (the next level number minus one).
        public static bool TryNext(int levelsBeaten, out Reward next)
        {
            for (int i = 0; i < Track.Length; i++)
                if (Track[i].Level > levelsBeaten) { next = Track[i]; return true; }
            next = default;
            return false;
        }

        public static bool Unlocked(int levelsBeaten, string id)
        {
            for (int i = 0; i < Track.Length; i++)
                if (Track[i].Id == id) return levelsBeaten >= Track[i].Level;
            return false;
        }

        public static string Progress(int levelsBeaten, Reward r)
        {
            int have = levelsBeaten < 0 ? 0 : (levelsBeaten > r.Level ? r.Level : levelsBeaten);
            return have + "/" + r.Level + " levels";
        }

        // Dec 9: the lock badge on the home preview shows exactly until the paint is earned.
        public static bool Locked(int levelsBeaten, string id) { return !Unlocked(levelsBeaten, id); }

        public static string OffKey(string id) { return "lotloop.skin." + id + ".off"; }
        public static string SeenKey(string id) { return "lotloop.skin." + id + ".seen"; }

        // Equipped once unlocked unless the player switched it off in Settings.
        public static bool Worn(IFlagStore store, int levelsBeaten, string id)
        {
            return Unlocked(levelsBeaten, id) && (store == null || !store.Get(OffKey(id)));
        }
    }

    // Round 6 two-fork levels: the bonus star for a tidy finish. Optional; never changes win or fail.
    public static class TidyStar
    {
        public static bool Earned(int tidyPeak, int peak, bool usedBooster)
        {
            return tidyPeak > 0 && !usedBooster && peak <= tidyPeak;
        }

        public static string Key(string levelId) { return "lotloop.star." + levelId; }

        public static string Goal(int tidyPeak)
        {
            return "Bonus star: never more than " + tidyPeak + " cars waiting";
        }
    }

    // Settings shows which build is running (Inspector b20 / Chief of Staff): "Build 23 · 1a2b3c4".
    public static class BuildStamp
    {
        public static string Format(string build, string sha)
        {
            string b = string.IsNullOrEmpty(build) ? "dev" : build;
            string s = string.IsNullOrEmpty(sha) ? "local" : (sha.Length > 7 ? sha.Substring(0, 7) : sha);
            return "Build " + b + " \u00b7 " + s;
        }

        // The stamp file holds "build|sha" (written by Editor/BuildStampWriter at build time).
        public static string FromFile(string text)
        {
            if (string.IsNullOrEmpty(text)) return Format(null, null);
            var parts = text.Trim().Split('|');
            return Format(parts[0], parts.Length > 1 ? parts[1] : null);
        }
    }
}
