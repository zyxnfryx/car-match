using System.Collections.Generic;

namespace CarMatch
{
    // Round 6: every level names the one idea it teaches or tests ("idea" in levels.json).
    // Later levels combine earlier ideas ("combo:side-lot+lift"). A dense early level with no
    // idea of its own is flagged so it gets reworked before Level 20.
    public static class LevelIdeas
    {
        public const int DenseCars = 12;
        public const int ReworkBefore = 20;
        public const int EarlyChoiceCap = 4;
        public const int EarlyLevels = 20;

        public static readonly string[] Tiles = { "covered", "side-lot", "tunnel", "lift", "box" };

        public static List<string> TilesIn(Board b)
        {
            var list = new List<string>();
            if (BoardQuery.HasHidden(b)) list.Add("covered");
            if (b.Sides.Count > 0) list.Add("side-lot");
            if (BoardQuery.HasTunnel(b)) list.Add("tunnel");
            if (b.Garages.Count > 0) list.Add("lift");
            bool box = false;
            for (int l = 0; l < b.Lanes.Count && !box; l++)
                for (int c = 0; c < b.Lanes[l].Cells.Count; c++)
                    if (b.Lanes[l].Cells[c].Box) { box = true; break; }
            if (box) list.Add("box");
            return list;
        }

        // Levels the checker flags: no idea at all, or an early dense level tagged only as a plain combo.
        public static List<string> Flags(List<LevelDef> defs)
        {
            var flags = new List<string>();
            foreach (var d in defs)
            {
                if (string.IsNullOrEmpty(d.Idea)) { flags.Add(d.Id + " (L" + d.Number + ") has no idea tag"); continue; }
                bool dense = BoardQuery.Total(d.Board) >= DenseCars;
                bool plain = d.Idea == "combo" || d.Idea.StartsWith("combo:");
                if (dense && plain && d.Number < ReworkBefore)
                    flags.Add(d.Id + " (L" + d.Number + ") is dense with no idea of its own");
            }
            return flags;
        }
    }
}
