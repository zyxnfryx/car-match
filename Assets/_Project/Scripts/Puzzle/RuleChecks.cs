using System.Collections.Generic;

namespace CarMatch
{
    // One check suite. EditMode tests and tools/SolveCheck both call these,
    // so a rule change is proved in the editor and from the command line.
    public static class RuleChecks
    {
        public static void MatchThreeClears()
        {
            var bar = new List<CarColor>();
            var first = MatchClear.Push(bar, CarColor.Coral);
            var second = MatchClear.Push(bar, CarColor.Coral);
            Expect(!first.Matched && !second.Matched && bar.Count == 2, "pair should sit in the bar");
            var third = MatchClear.Push(bar, CarColor.Coral);
            Expect(third.Matched && bar.Count == 0, "three coral should clear");
            MatchClear.Push(bar, CarColor.Teal);
            var mixed = MatchClear.Push(bar, CarColor.Coral);
            Expect(!mixed.Matched && bar.Count == 2, "different colors stay");
        }

        public static void BarKeepsColorsGrouped()
        {
            var bar = new List<CarColor>();
            MatchClear.Push(bar, CarColor.Coral);
            MatchClear.Push(bar, CarColor.Teal);
            MatchClear.Push(bar, CarColor.Lime);
            var r = MatchClear.Push(bar, CarColor.Coral);
            Expect(r.Index == 1, "second coral goes right after the first, got " + r.Index);
            Expect(bar.Count == 4 && bar[0] == CarColor.Coral && bar[1] == CarColor.Coral && bar[2] == CarColor.Teal && bar[3] == CarColor.Lime, "teal and lime slide right");
            var t = MatchClear.Push(bar, CarColor.Teal);
            Expect(t.Index == 3 && bar[3] == CarColor.Teal && bar[4] == CarColor.Lime, "teal joins teal");
            var amber = MatchClear.Push(bar, CarColor.Amber);
            Expect(amber.Index == 5 && bar[5] == CarColor.Amber, "a new color goes to the end");
            var third = MatchClear.Push(bar, CarColor.Coral);
            Expect(third.Matched && third.Index == 2 && third.ClearedFrom == 0, "three coral clear from slot 0");
            Expect(bar.Count == 4 && bar[0] == CarColor.Teal && bar[1] == CarColor.Teal && bar[2] == CarColor.Lime && bar[3] == CarColor.Amber, "the rest slide left");
            // Undo restores the exact grouped order.
            var board = Tiny("[[\"coral\",\"coral\"],[\"teal\"],[\"coral\"],[\"teal\",\"teal\"]]");
            var history = new List<Board>();
            BoardRules.Play(board, history, new Tap(TapKind.Lane, 0, 0));
            BoardRules.Play(board, history, new Tap(TapKind.Lane, 1, 0));
            BoardRules.Play(board, history, new Tap(TapKind.Lane, 2, 0));
            Expect(board.Bar.Count == 3 && board.Bar[0] == CarColor.Coral && board.Bar[1] == CarColor.Coral && board.Bar[2] == CarColor.Teal, "board bar groups coral");
            Board back;
            BoosterKit.Undo(history, out back);
            Expect(back.Bar.Count == 2 && back.Bar[0] == CarColor.Coral && back.Bar[1] == CarColor.Teal, "undo restores the bar order");
        }

        public static void ProgressionNeverSkips()
        {
            int saved = 0;
            for (int i = 0; i < 99; i++)
            {
                saved = Progress.AfterWin(saved, saved, 100);
                Expect(saved == i + 1, "win on level " + (i + 1) + " should open " + (i + 2) + ", got " + (saved + 1));
                // A second settle of the same win, or a stale win on an older level, changes nothing.
                Expect(Progress.AfterWin(saved, saved - 1, 100) == saved, "repeat win must not advance");
                Expect(Progress.AfterWin(saved, 0, 100) == saved, "replay of level 1 must not advance");
            }
            Expect(Progress.AfterWin(99, 99, 100) == 99, "the last level stays put");
            Expect(Progress.AfterWin(250, 3, 100) == 99, "out-of-range saves clamp");
        }

        public static void SeventhCarFails()
        {
            var board = Tiny("[[\"coral\"],[\"coral\"],[\"amber\"],[\"amber\"],[\"lime\"],[\"lime\"],[\"violet\",\"teal\"]]");
            var history = new List<Board>();
            for (int i = 0; i < 7; i++)
            {
                var move = BoardRules.Play(board, history, new Tap(TapKind.Lane, i, 0));
                Expect(move.Accepted, "lane " + i + " should accept");
            }
            Expect(board.Failed && !board.Won, "the seventh car, a new color, fills the bar");
            Expect(board.Bar.Count == MatchClear.BarCap, "bar should be full");
            Expect(!BoardQuery.IsClear(board), "a teal is still behind the violet");
        }

        public static void MatchOnSeventhDoesNotFail()
        {
            var board = Tiny("[[\"coral\"],[\"coral\"],[\"coral\"],[\"amber\"],[\"amber\"],[\"lime\"],[\"lime\"]]");
            int[] order = { 0, 1, 3, 4, 5, 6, 2 };
            for (int i = 0; i < order.Length; i++)
            {
                var move = BoardRules.Play(board, null, new Tap(TapKind.Lane, order[i], 0));
                Expect(move.Accepted, "tap " + i + " should accept");
            }
            Expect(!board.Failed, "the seventh car completes a match, so the bar never stays full");
            Expect(board.Won, "that sequence also clears the lot");
            Expect(board.Bar.Count == 4, "two amber and two lime remain after coral clears");
        }

        public static void HiddenRevealsWhenUncovered()
        {
            // Teal parks at the back so the '?' cars are covered from both ends.
            var board = Tiny("[[\"coral\",\"?amber\",\"?lime\",\"teal\"]]");
            Expect(!FrontHidden(board, 0), "the exit car is uncovered on load");
            var covered = board.Lanes[0].Cells[1].Car;
            Expect(covered.Hidden && covered.Color == CarColor.Amber, "the car behind stays a '?'");
            var move = BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(move.Accepted && !board.Lanes[0].Cells[1].Car.Hidden, "amber reveals when the car in front leaves");
            Expect(board.Lanes[0].Cells[2].Car.Hidden, "lime stays hidden while amber still covers it");
        }

        public static void TunnelBlocksUntilEmpty()
        {
            var board = Tiny("[[\"tunnel:coral,coral,coral\",\"lime\",\"lime\",\"lime\"]]");
            Expect(board.Lanes[0].Cells[0].TunnelCount == 3, "tunnel shows 3");
            var taps = new List<Tap>();
            ExitPath.Collect(board, taps);
            Expect(taps.Count == 1 && taps[0].Cell == 0, "only the tunnel mouth is open; the back lime is walled in");
            BoardRules.Play(board, null, taps[0]);
            Expect(board.Lanes[0].Cells[0].TunnelCount == 2, "count drops when a car leaves");
            Expect(!ExitPath.LaneOpen(board, 0, 1), "lime stays blocked");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(board.Lanes[0].Cells[0].Empty, "the tunnel is gone");
            Expect(ExitPath.LaneOpen(board, 0, 1), "lime can leave once the tunnel is empty");
            Expect(board.Bar.Count == 0, "three coral matched as they came out");
        }

        public static void SideLotWaitsForAClearPath()
        {
            var board = Tiny("[[\"coral\",\"coral\"]]", "[{\"lane\":0,\"at\":0,\"cars\":[\"lime\",\"lime\",\"lime\"]}]");
            Expect(!SideLotGate.IsOpen(board, 0), "the curb is blocked by the front car");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(SideLotGate.IsOpen(board, 0), "the curb opens when the mouth cell is empty");
            var move = BoardRules.Play(board, null, new Tap(TapKind.Side, 0, 0));
            Expect(move.Accepted && board.Sides[0].Queue.Count == 2, "one side car left");
            Expect(board.Bar.Count == 2, "coral and lime are both in the bar");
        }

        public static void UndoRestoresThePreviousBoard()
        {
            var board = Tiny("[[\"coral\",\"teal\"],[\"teal\",\"coral\"]]");
            string before = BoardQuery.Key(board);
            var history = new List<Board>();
            BoardRules.Play(board, history, new Tap(TapKind.Lane, 0, 0));
            Expect(BoardQuery.Key(board) != before && history.Count == 1, "the tap changed the board");
            Board restored;
            Expect(BoosterKit.Undo(history, out restored), "undo should apply");
            Expect(BoardQuery.Key(restored) == before && history.Count == 0, "undo puts the car back");
        }

        public static void SuperUndoReturnsThreeCars()
        {
            var board = Tiny("[[\"coral\"],[\"teal\"],[\"amber\"],[\"lime\"]]");
            var history = new List<Board>();
            string start = BoardQuery.Key(board);
            for (int i = 0; i < 3; i++)
                BoardRules.Play(board, history, new Tap(TapKind.Lane, i, 0));
            Expect(board.Bar.Count == 3 && history.Count == 3, "three cars reached the bar");
            Board restored;
            Expect(BoosterKit.SuperUndo(history, out restored), "super undo should apply");
            Expect(history.Count == 0, "three snapshots were consumed");
            Expect(BoardQuery.Key(restored) == start, "all three cars are back on the lot");
            Expect(!restored.Failed && restored.Bar.Count == 0, "the bar is empty again");
        }

        public static void ContinueUndoesAFullBar()
        {
            var board = Tiny("[[\"coral\"],[\"coral\"],[\"amber\"],[\"amber\"],[\"lime\"],[\"lime\"],[\"violet\",\"teal\"]]");
            var history = new List<Board>();
            for (int i = 0; i < 7; i++)
                BoardRules.Play(board, history, new Tap(TapKind.Lane, i, 0));
            Expect(board.Failed && history.Count == 7, "the lot failed with history intact");
            var only = new List<Tap>();
            ExitPath.Collect(board, only);
            Expect(only.Count == 1 && only[0].Kind == TapKind.Parked && only[0].Cell < 0, "on a full bar the only move is park");
            string lot = BoardQuery.Key(board);
            Expect(ParkStrip.TakeCount(board) == 3, "a full bar can park three");
            var move = BoardRules.Play(board, history, ParkStrip.ContinueTap);
            Expect(move.Accepted && !board.Failed, "continue parks instead of rewinding");
            Expect(board.Bar.Count == 4 && board.Parked.Count == 3 && board.StripOpen, "three cars sit in the strip");
            Expect(board.Parked[0] == CarColor.Lime && board.Parked[1] == CarColor.Lime && board.Parked[2] == CarColor.Violet, "the right-hand three leave the bar");
            Expect(board.Lanes[6].Cells[0].Empty, "they do not go back to their old stalls");
            Expect(history[history.Count - 1].Failed && history[history.Count - 1].Parked.Count == 0, "undo still remembers the full bar");
            var back = BoardRules.Play(board, history, new Tap(TapKind.Parked, 0, 2));
            Expect(back.Accepted && board.Parked.Count == 2, "a tap sends one car back");
            Expect(MatchClear.Count(board.Bar, CarColor.Violet) == 1, "it re-enters the bar");
            // Two of a color already in the bar do not pull the third out of the strip.
            var sit = Tiny("[[\"teal\"]]");
            sit.Bar.Add(CarColor.Coral);
            sit.Bar.Add(CarColor.Coral);
            sit.Parked.Add(CarColor.Coral);
            sit.StripOpen = true;
            Expect(sit.Bar.Count == 2 && sit.Parked.Count == 1, "a parked car stays put until it is tapped");
            var sitting = new List<Tap>();
            ExitPath.Collect(sit, sitting);
            bool canReturn = false;
            for (int i = 0; i < sitting.Count; i++)
                if (sitting[i].Kind == TapKind.Parked && sitting[i].Cell == 0) canReturn = true;
            Expect(canReturn, "the parked coral can be tapped back");
            // Fill the strip, then a second full bar cannot park.
            board.Parked.Clear();
            board.Parked.Add(CarColor.Coral);
            board.Parked.Add(CarColor.Amber);
            board.Parked.Add(CarColor.Teal);
            board.Failed = true;
            Expect(!ParkStrip.CanReceive(board) && !ExitPath.IsLegal(board, ParkStrip.ContinueTap), "a full strip refuses another continue");
            Expect(ContinueOffer.Face(true, true, false) == ContinueFace.Unavailable, "VIP still cannot park into a full strip");
            Expect(ContinueOffer.Face(false, true, true) == ContinueFace.Ad, "a loaded ad shows the play badge");
            Expect(ContinueOffer.Face(true, false, true) == ContinueFace.Crown, "VIP skips the ad");
            Expect(ContinueOffer.Face(false, false, true) == ContinueFace.Unavailable && !ContinueOffer.CanPress(ContinueFace.Unavailable), "no fill greys the button");
            // A parked car that completes a set clears, same as any arrival.
            var match = Tiny("[[\"coral\"]]");
            match.Bar.Add(CarColor.Coral);
            match.Bar.Add(CarColor.Coral);
            match.Parked.Add(CarColor.Coral);
            match.StripOpen = true;
            var cleared = BoardRules.Play(match, null, new Tap(TapKind.Parked, 0, 0));
            Expect(cleared.Accepted && cleared.Matched && match.Parked.Count == 0 && match.Bar.Count == 0, "tapping the third coral clears the set");
            Expect(lot.Length > 0, "the failed lot was recorded");
            // One spot left: only that car leaves, and the bar is playable again.
            var tight = Tiny("[[\"coral\"],[\"teal\"],[\"amber\"],[\"lime\"],[\"violet\"],[\"coral\"],[\"teal\",\"amber\"]]");
            var tightHist = new List<Board>();
            for (int i = 0; i < 7; i++)
                BoardRules.Play(tight, tightHist, new Tap(TapKind.Lane, i, 0));
            tight.Parked.Add(CarColor.Amber);
            tight.Parked.Add(CarColor.Lime);
            tight.StripOpen = true;
            Expect(tight.Failed && ParkStrip.Room(tight) == 1 && ParkStrip.TakeCount(tight) == 1, "a second continue parks only the open spot");
            var parkedOne = BoardRules.Play(tight, tightHist, ParkStrip.ContinueTap);
            Expect(parkedOne.Accepted && !tight.Failed && tight.Bar.Count == 6 && tight.Parked.Count == 3, "one car un-fails the bar");
            Expect(tight.StripOpen, "the strip stays up after it is emptied of room");
        }

        public static void SolverSkipsTheParkingStrip()
        {
            var board = Tiny("[[\"coral\"],[\"teal\"],[\"amber\"],[\"lime\"],[\"violet\"],[\"coral\"],[\"teal\",\"amber\"]]");
            for (int i = 0; i < 7; i++)
                BoardRules.Play(board, null, new Tap(TapKind.Lane, i, 0));
            Expect(board.Failed, "the search starts from a full bar");
            var report = LotSolve.Search(board, 5000);
            Expect(report.Outlook == LotSolve.Outlook.Stuck, "parking is not a way through a failed lot");
            Expect(report.Nodes < 20, "the search does not walk cars back out of the strip");
        }

        public static void ShuffleKeepsColorCounts()
        {
            var board = Tiny("[[\"coral\",\"?coral\",\"teal\"],[\"teal\",\"amber\",\"amber\"]]");
            var before = BoardQuery.Histogram(board);
            int hiddenBefore = HiddenCount(board);
            string shape = Shape(board);
            var rng = new System.Random(2);
            Expect(BoosterKit.Shuffle(board, rng), "shuffle should apply");
            var after = BoardQuery.Histogram(board);
            for (int i = 0; i < before.Length; i++)
                Expect(before[i] == after[i], "color " + i + " count changed");
            Expect(Shape(board) == shape, "tunnels, slots, and hidden flags stay put");
            Expect(HiddenCount(board) == hiddenBefore, "hidden flags were not dropped");
            Expect(!board.Failed && !board.Won, "shuffle does not finish the lot");
        }

        // A shuffle that cannot change anything is unavailable: the button greys out,
        // Shuffle() refuses, and neither coins nor the free use are spent.
        public static void ShuffleRefusesWhenNothingCanChange()
        {
            var mono = Tiny("[[\"coral\",\"coral\"],[\"?coral\",\"coral\"]]");
            string key = BoardQuery.Key(mono);
            Expect(!BoosterKit.CanShuffle(mono), "one color left cannot be shuffled");
            Expect(!BoosterKit.Shuffle(mono, new System.Random(1)), "shuffle refuses a one-color lot");
            Expect(BoardQuery.Key(mono) == key, "a refused shuffle leaves the lot untouched");
            var single = Tiny("[[\"teal\"]]");
            Expect(!BoosterKit.CanShuffle(single), "one car cannot be shuffled");
            Expect(!BoosterKit.CanShuffle(null), "no board, no shuffle");

            var flags = new MemoryFlags();
            Expect(FreeBoosters.IsFree(flags, "Shuffle"), "shuffle starts with a free use");
            int purse = 1000;
            System.Func<int, bool> spend = c => { if (purse < c) return false; purse -= c; return true; };
            // The HUD only pays after a shuffle applied, mirroring CarMatchApp.OnShuffle.
            if (BoosterKit.CanShuffle(mono) && BoosterKit.Shuffle(mono, new System.Random(1)))
                FreeBoosters.Pay(flags, "Shuffle", Economy.ShuffleCost, spend);
            Expect(FreeBoosters.IsFree(flags, "Shuffle"), "the free use is kept");
            Expect(purse == 1000, "no coins charged");

            // Two colors: every shuffle actually changes the layout (never a wasted deal).
            for (int seed = 0; seed < 50; seed++)
            {
                var two = Tiny("[[\"coral\",\"teal\"]]");
                string k2 = BoardQuery.Key(two);
                Expect(BoosterKit.CanShuffle(two), "two colors can shuffle");
                Expect(BoosterKit.Shuffle(two, new System.Random(seed)), "shuffle applies");
                Expect(BoardQuery.Key(two) != k2, "seed " + seed + ": shuffle changed the layout");
            }
        }

        // Rapid taps: each tap applies to the board at once (the car leaves its spot at tap time),
        // so the car behind it is tappable on the very next tap, with no waiting on a drive.
        public static void RapidMultiTap()
        {
            var board = Tiny("[[\"coral\",\"teal\",\"amber\"],[\"coral\",\"teal\"],[\"coral\",\"amber\"],[\"teal\"]]");
            var history = new List<Board>();
            var legal = new LegalMoves();
            var bar = new BarReservations();
            bar.Reset(board.Bar);
            var flying = new List<BarEntry>();
            Tap[] taps =
            {
                new Tap(TapKind.Lane, 0, 0), new Tap(TapKind.Lane, 0, 1), new Tap(TapKind.Lane, 1, 0),
                new Tap(TapKind.Lane, 2, 0), new Tap(TapKind.Lane, 1, 1), new Tap(TapKind.Lane, 3, 0),
            };
            for (int i = 0; i < taps.Length; i++)
            {
                legal.Rebuild(board);
                Expect(legal.IsLegal(taps[i]), "tap " + i + " is legal immediately (no landing needed)");
                Expect(legal.IsLegal(taps[i]) == ExitPath.IsLegal(board, taps[i]), "cache agrees with ExitPath");
                var color = ExitPath.ColorOf(board, taps[i]);
                var move = BoardRules.Play(board, history, taps[i]);
                Expect(move.Accepted, "tap " + i + " accepted");
                flying.Add(bar.Reserve(color, move.Matched));
            }
            Expect(bar.InFlight == 6, "six cars in flight at once");
            Expect(history.Count == 6, "every tap is undoable");
            // Blocked taps are simply refused and do not disturb anything.
            legal.Rebuild(board);
            Expect(!legal.IsLegal(new Tap(TapKind.Lane, 2, 1)) || ExitPath.IsLegal(board, new Tap(TapKind.Lane, 2, 1)), "cache matches rules for blocked cars");
            // Two sets were made (coral x3, teal x3); the lot's cars are all gone except amber x2.
            Expect(BoardQuery.Count(board, CarColor.Coral) == 0 && BoardQuery.Count(board, CarColor.Teal) == 0, "coral and teal cleared logically");
            for (int i = flying.Count - 1; i >= 0; i--) bar.Land(flying[i]);
            Expect(bar.Settled, "everything landed and popped");
            ExpectSame(bar.Remaining(), board.Bar, "view bar equals board bar after rapid taps");
        }

        // Reserved slots: a set pops only when all three of its cars have parked, sets pop in
        // the order they were made, and arrivals out of order never break color grouping.
        public static void ReservedSlotsMatchInOrder()
        {
            var bar = new BarReservations();
            bar.Reset(new List<CarColor> { CarColor.Amber });
            var c1 = bar.Reserve(CarColor.Coral, false);
            var t1 = bar.Reserve(CarColor.Teal, false);
            var c2 = bar.Reserve(CarColor.Coral, false);
            Expect(bar.IndexOf(c2) == bar.IndexOf(c1) + 1, "second coral parks next to the first");
            var t2 = bar.Reserve(CarColor.Teal, false);
            var c3 = bar.Reserve(CarColor.Coral, true);   // coral set (group 0)
            var t3 = bar.Reserve(CarColor.Teal, true);    // teal set (group 1)
            Expect(c3.Group == 0 && c1.Group == 0 && c2.Group == 0, "three corals share set 0");
            Expect(t3.Group == 1 && t1.Group == 1 && t2.Group == 1, "three teals share set 1");
            var c4 = bar.Reserve(CarColor.Coral, false);
            Expect(c4.Group < 0, "a fourth coral starts a new group");
            Expect(bar.IndexOf(c4) == bar.Entries.Count - 1, "a coral after a promised set goes to the end");
            // Teal lands completely first, but must wait for the coral set (made first).
            Expect(bar.Land(t3).Count == 0, "teal 3 landed");
            Expect(bar.Land(t1).Count == 0, "teal 1 landed");
            Expect(bar.Land(t2).Count == 0, "teal set complete but waits for the coral set");
            Expect(bar.Land(c3).Count == 0, "coral 3 landed first, out of order");
            Expect(bar.Land(c1).Count == 0, "coral 1 landed");
            var popped = bar.Land(c2);
            Expect(popped.Count == 2, "coral set then teal set pop together, in order");
            Expect(popped[0][0].Color == CarColor.Coral && popped[1][0].Color == CarColor.Teal, "sets pop in the order they were made");
            Expect(!bar.Settled, "coral 4 still driving");
            bar.Land(c4);
            Expect(bar.Settled, "settled");
            ExpectSame(bar.Remaining(), new List<CarColor> { CarColor.Amber, CarColor.Coral }, "amber and the last coral remain");
        }

        // Fail check counts reserved slots: seven different colors tapped in a burst fail the lot
        // at the seventh tap, before any of them has parked, and further taps are refused.
        public static void ReservedSlotsCountTowardFail()
        {
            var board = Tiny("[[\"coral\"],[\"rose\"],[\"amber\"],[\"gold\"],[\"lime\"],[\"teal\"],[\"sky\"],[\"violet\"]]");
            var history = new List<Board>();
            var bar = new BarReservations();
            bar.Reset(board.Bar);
            for (int i = 0; i < 7; i++)
            {
                var tap = new Tap(TapKind.Lane, i, 0);
                var move = BoardRules.Play(board, history, tap);
                Expect(move.Accepted, "burst tap " + i + " accepted");
                bar.Reserve(board.Bar[board.Bar.Count - 1], move.Matched);
                Expect(move.Failed == (i == 6), "only the seventh reserved slot fails the lot");
            }
            Expect(bar.InFlight == 7, "all seven still driving");
            Expect(board.Failed, "the lot failed on reserved slots");
            Expect(!ExitPath.IsLegal(board, new Tap(TapKind.Lane, 7, 0)), "no taps after the bar is full");
        }

        static void ExpectSame(IList<CarColor> a, IList<CarColor> b, string what)
        {
            bool same = a.Count == b.Count;
            for (int i = 0; same && i < a.Count; i++) same = a[i] == b[i];
            Expect(same, what);
        }

        static Board Garaged(string lanes, string garages)
        {
            string json = "{\"levels\":[{\"id\":\"t\",\"title\":\"T\",\"lanes\":" + lanes + ",\"garages\":" + garages + "}]}";
            return LevelJson.Parse(json)[0].Board;
        }

        // Underground garage: the hatch under spots (0,1)-(0,2) opens only when both are empty,
        // then queued cars come up hidden into those spots; the lot is not clear until it is empty.
        public static void GarageRefillsWhenSpotsClear()
        {
            var board = Garaged("[[\"teal\",\"coral\",\"amber\",\"lime\"],[\"coral\",\"coral\"]]",
                "[{\"lane\":0,\"cells\":[1,2],\"cars\":[\"amber\",\"amber\",\"teal\"]}]");
            var g = board.Garages[0];
            Expect(g.Queue.Count == 3, "three cars wait underground");
            Expect(!BoardQuery.IsClear(board), "garage cars count");
            Expect(BoardQuery.Count(board, CarColor.Amber) == 3, "amber counted underground too");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0)); // teal (front)
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 1)); // coral leaves spot 1
            Expect(g.Queue.Count == 3 && g.Opens == 0, "hatch stays shut while spot 2 is taken");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 2)); // amber leaves spot 2
            Expect(g.Opens == 1 && g.Queue.Count == 1, "hatch opened and two cars came up");
            var up = board.Lanes[0].Cells[1];
            Expect(!up.Empty && up.Car.Color == CarColor.Amber, "first queued car parks on the first spot");
            Expect(!up.Car.Hidden, "the arrival at the open front is revealed");
            Expect(board.Lanes[0].Cells[2].Car.Hidden, "the one behind stays a '?' (lime still parks behind it)");
            var r = LotSolve.Search(board);
            Expect(r.Outlook == LotSolve.Outlook.Winnable, "the solver plays through the garage");
            var copy = board.Clone();
            Expect(copy.Garages.Count == 1 && copy.Garages[0].Queue.Count == 1, "clone keeps the garage");
            Expect(BoardQuery.Key(copy) == BoardQuery.Key(board), "key includes the garage");
        }

        public static void MagnetPullsASetOfThree()
        {
            var board = Tiny("[[\"coral\",\"teal\"],[\"coral\"],[\"coral\",\"amber\"]]");
            Expect(board.Bar.Count == 0, "bar starts empty");
            Expect(BoosterKit.Magnet(board), "magnet should find coral");
            Expect(BoardQuery.Count(board, CarColor.Coral) == 0, "three coral left the lot");
            Expect(BoardQuery.Count(board, CarColor.Teal) == 1, "teal stays");
            Expect(BoardQuery.Count(board, CarColor.Amber) == 1, "amber stays");
            Expect(board.Bar.Count == 0, "a magnet set does not fill the bar");
            Expect(!board.Won, "other cars remain");

            var shortBoard = Tiny("[[\"coral\",\"coral\",\"teal\"]]");
            string key = BoardQuery.Key(shortBoard);
            Expect(!BoosterKit.Magnet(shortBoard), "two coral is not a set");
            Expect(BoardQuery.Key(shortBoard) == key, "a refused magnet changes nothing");
        }

        public static void OnlyWinsPay()
        {
            Expect(Economy.Pay(true) == 20 && Economy.WinPayFor(false) == 20, "a win pays 20");
            Expect(Economy.Pay(false) == 0 && Economy.FailPay == 0, "a fail pays 0 coins");
            Expect(Economy.UndoCost == 300 && Economy.ShuffleCost == 300, "undo and shuffle cost 300");
            Expect(Economy.SuperUndoCost == 900 && Economy.MagnetCost == 600, "super undo is 900 and magnet is 600");
            var wallet = Economy.NewWallet();
            Expect(wallet.Coins == Economy.StartCoins && wallet.Lives == Economy.MaxLives, "a new purse is full");
            Expect(Economy.TrySpend(ref wallet, Economy.UndoCost), "undo is affordable at the start");
            Expect(wallet.Coins == Economy.StartCoins - Economy.UndoCost, "coins dropped by the undo price");
            int coins = wallet.Coins;
            Economy.Grant(ref wallet, Economy.Pay(true));
            Expect(wallet.Coins == coins + 20, "a win still adds 20");
        }

        public static void LoseGivesNoCoins()
        {
            var wallet = Economy.NewWallet();
            int coins = wallet.Coins, lives = wallet.Lives;
            Expect(Economy.SettleFail(ref wallet, 1000), "a fail with lives left is accepted");
            Expect(wallet.Coins == coins, "losing gives 0 coins");
            Expect(wallet.Lives == lives - 1, "losing still costs one heart");
            Economy.Grant(ref wallet, Economy.Pay(false));
            Expect(wallet.Coins == coins, "the fail pay grants nothing");
        }

        public static void LivesSpendAndRegen()
        {
            var wallet = Economy.NewWallet();
            long now = 1_000_000;
            Expect(Economy.TrySpendLife(ref wallet, now), "a full purse can spend a life");
            Expect(wallet.Lives == Economy.MaxLives - 1, "one life is gone");
            Expect(Economy.SecondsUntilLife(wallet, now) == Economy.LifeRegenSeconds, "the next life is on the regen clock");
            Economy.Tick(ref wallet, now + Economy.LifeRegenSeconds);
            Expect(wallet.Lives == Economy.MaxLives && wallet.NextLifeUnix == 0, "one interval refills the last life");

            wallet.Lives = 0;
            wallet.NextLifeUnix = now + 10;
            Economy.Tick(ref wallet, now + 10 + Economy.LifeRegenSeconds);
            Expect(wallet.Lives == 2, "two intervals return two lives");
            Expect(!Economy.TrySpend(ref wallet, 999999), "the purse cannot go negative");
        }

        // Alive idle: awake trucks look around, blink, bounce and puff; blocked ones only breathe.
        // The loop is pure view state: ticking it never changes legality, and a tap is accepted
        // on the very same frame (no lock, no wait for an idle beat to finish).
        public static void IdleLoopNeverBlocksInput()
        {
            var board = Tiny("[[\"teal\",\"teal\",\"coral\"],[\"amber\",\"coral\",\"amber\"]]");
            var legal = new LegalMoves();
            legal.Rebuild(board);
            var idles = new AliveIdle[6];
            for (int l = 0, k = 0; l < 2; l++)
                for (int c = 0; c < 3; c++, k++)
                    idles[k] = AliveIdle.Create((uint)(k + 1), legal.IsLegal(new Tap(TapKind.Lane, l, c)));
            int puffs = 0, calmPuffs = 0, blinks = 0, squints = 0, wide = 0;
            var seen = new bool[5];
            float maxCalm = 0f, maxAwake = 0f;
            var prev = new IdleEyes[6];
            var prevHop = new float[6]; float maxStep = 0f;
            for (int f = 0; f < 60 * 30; f++)
            {
                for (int k = 0; k < idles.Length; k++)
                {
                    idles[k].Tick(1f / 60f);
                    var a = idles[k];
                    float dev = a.HopY;
                    Expect(a.HopY >= 0f && a.HopY <= AliveIdle.BreathAmp + 1e-6f, "the idle breathe stays within about 1 px");
                    Expect(a.ScaleX == 1f && a.ScaleY == 1f && a.JitterX == 0f, "no scale pulse and no jitter while idling");
                    if (f > 0) { float step = System.Math.Abs(a.HopY - prevHop[k]); if (step > maxStep) maxStep = step; }
                    prevHop[k] = a.HopY;
                    if (a.Awake)
                    {
                        if (a.PuffNow) puffs++;
                        if (dev > maxAwake) maxAwake = dev;
                        seen[(int)AliveIdle.Classify(a.Look, a.LookUp, a.LookDown)] = true;
                        if (a.Eyes == IdleEyes.Squint && prev[k] != IdleEyes.Squint) squints++;
                        if (a.Eyes == IdleEyes.Wide) wide++;
                    }
                    else
                    {
                        if (a.PuffNow) calmPuffs++;
                        if (dev > maxCalm) maxCalm = dev;
                        Expect(a.Look == 0f && a.LookUp == 0f && a.LookDown == 0f, "blocked trucks keep still eyes");
                    }
                    if (a.Eyes == IdleEyes.Blink && prev[k] != IdleEyes.Blink) blinks++;
                    prev[k] = a.Eyes;
                }
                // Legality is untouched by the idle loop, every frame.
                if (f % 97 == 0)
                    for (int l = 0; l < 2; l++)
                        for (int c = 0; c < 3; c++)
                        {
                            var t = new Tap(TapKind.Lane, l, c);
                            Expect(legal.IsLegal(t) == ExitPath.IsLegal(board, t), "idle never changes legality");
                        }
            }
            Expect(puffs >= 2 * 30 / 3 - 2, "awake trucks puff every 1.5-3 s (" + puffs + ")");
            Expect(calmPuffs == 0, "blocked trucks never puff");
            Expect(seen[0] && seen[1] && seen[2] && seen[3] && seen[4], "looks ahead, left, right, at the player and at the bar");
            Expect(blinks >= 6 * 30 / 5, "blinks every 2-5 s (" + blinks + ")");
            Expect(squints > 0 && wide > 0, "happy squints and wide eye contact happen");
            Expect(maxAwake > AliveIdle.BreathAmp * 0.9f && maxAwake <= AliveIdle.BreathAmp + 1e-6f, "awake trucks breathe gently (" + maxAwake + ")");
            Expect(maxCalm == 0f, "sleeping trucks never move (" + maxCalm + ")");
            // Slow and smooth: the largest per-frame change at 60 fps stays far below the old 55-95 ms hops.
            float slowest = AliveIdle.BreathAmp * 3.14159265f / AliveIdle.BreathPeriodMin / 60f * 1.1f;
            Expect(maxStep <= slowest, "the breathe changes slowly (" + maxStep + " per frame, limit " + slowest + ")");
            var a0 = AliveIdle.Create(1, true); var a1 = AliveIdle.Create(2, true);
            bool diff = false;
            for (int f = 0; f < 120; f++) { a0.Tick(1f / 60f); a1.Tick(1f / 60f); if (System.Math.Abs(a0.HopY - a1.HopY) > 1e-4f) diff = true; }
            Expect(diff, "trucks breathe out of sync");
            // A tap mid-idle (mid-blink, mid-look) is accepted immediately. The back of the lane is a wall.
            var frontTap = new Tap(TapKind.Lane, 0, 0);
            Expect(legal.IsLegal(frontTap), "the front teal is tappable while idling");
            Expect(!legal.IsLegal(new Tap(TapKind.Lane, 0, 2)), "the back coral stays walled in while idling");
            var move = BoardRules.Play(board, null, frontTap);
            Expect(move.Accepted && board.Bar.Count == 1, "the tap lands on the same frame");
            legal.Rebuild(board);
            Expect(legal.IsLegal(new Tap(TapKind.Lane, 0, 1)), "the next car is tappable right away");
            Expect(!legal.IsLegal(new Tap(TapKind.Lane, 0, 2)), "the car behind that one stays blocked");
            idles[4].SetAwake(true);
            idles[4].Tick(1f / 60f);
            Expect(idles[4].Awake, "a newly unblocked truck wakes into the alive loop");
            // Live-eye layers: pupils never leave the travel ellipse; faced-away headings use baked frames.
            for (int h = 0; h < 16; h++)
            {
                var lay = EyeLayout.For(h);
                Expect(lay.Valid == (h < 6 || h > 10), "eye layers exist except h06-h10 (h" + h + ")");
                if (!lay.Valid) continue;
                for (int k = 0; k < 64; k++)
                {
                    float ang = k * 0.0982f, mag = 0.5f + (k % 4) * 0.5f;
                    float ox, oy;
                    lay.PupilOffset((float)System.Math.Cos(ang) * mag, (float)System.Math.Sin(ang) * mag, out ox, out oy);
                    // A zero travel axis (side headings) means the pupil must not move on that axis at all.
                    if (lay.TravelX <= 0f) Expect(ox == 0f, "no horizontal pupil travel when the art allows none");
                    if (lay.TravelY <= 0f) Expect(oy == 0f, "no vertical pupil travel when the art allows none");
                    float e = (lay.TravelX > 0f ? (ox * ox) / (lay.TravelX * lay.TravelX) : 0f)
                        + (lay.TravelY > 0f ? (oy * oy) / (lay.TravelY * lay.TravelY) : 0f);
                    Expect(e <= 1.0001f, "pupil stays inside the travel ellipse");
                }
            }
        }

        // The back of every lane is a wall. A car with open road behind it still cannot leave,
        // and it is drawn asleep. Only a clear path toward the bar is an exit.
        public static void BackOfLaneCannotExit()
        {
            var board = Tiny("[[\"teal\",\"teal\",\"coral\"],[\"amber\",\"coral\",\"amber\"]]");
            var back = new Tap(TapKind.Lane, 0, 2);
            Expect(ExitPath.BackClear(board.Lanes[0], 2), "the road behind the back car is open");
            Expect(!ExitPath.IsLegal(board, back), "and it still cannot leave");
            Expect(!EyeState.IsOpen(board, back), "so it is drawn asleep");
            Expect(!ExitPath.ExitsBack(board, back), "a lane tap never drives out the rear");
            Expect(ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 0)), "the front teal can leave");
            Expect(!ExitPath.ExitsBack(board, new Tap(TapKind.Lane, 0, 0)), "the front car uses the front");
            Expect(!ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 1)), "a middle car is blocked");
            Expect(!ExitPath.IsLegal(board, new Tap(TapKind.Lane, 1, 1)), "the middle coral is blocked");
            Expect(!ExitPath.IsLegal(board, new Tap(TapKind.Lane, 1, 2)), "the back amber is walled in");
            Expect(!EyeState.IsOpen(board, new Tap(TapKind.Lane, 1, 2)), "the back amber is asleep");
            var taps = new List<Tap>();
            ExitPath.Collect(board, taps);
            Expect(taps.Count == 2 && taps[0].Cell == 0 && taps[1].Cell == 0, "only the front car of each lane is offered");
            var legal = new LegalMoves();
            legal.Rebuild(board);
            for (int l = 0; l < board.Lanes.Count; l++)
                for (int c = 0; c < board.Lanes[l].Cells.Count; c++)
                {
                    var t = new Tap(TapKind.Lane, l, c);
                    Expect(legal.IsLegal(t) == ExitPath.IsLegal(board, t), "cache matches the rule at " + l + "," + c);
                    Expect(legal.IsLegal(t) == EyeState.IsOpen(board, t), "eyes match the rule at " + l + "," + c);
                }
            var refused = BoardRules.Play(board, null, back);
            Expect(!refused.Accepted && board.Bar.Count == 0, "a rear tap does not reach the bar");
            Expect(board.Lanes[0].Cells[2].Car.Color == CarColor.Coral, "the back coral stays parked");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(!ExitPath.IsLegal(board, back), "the back car stays blocked while a car sits in front");
            Expect(!ExitPath.ExitsBack(board, new Tap(TapKind.Lane, 0, 1)), "the next opening is still a front exit");
            Expect(ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 1)), "the next car opens toward the bar");
            Expect(EyeState.IsOpen(board, new Tap(TapKind.Lane, 0, 1)), "and that car wakes up");

            // A side car may enter its cell and leave only when the front of the lane is clear.
            var side = Tiny("[[\"coral\",\"teal\"]]", "[{\"lane\":0,\"at\":1,\"cars\":[\"amber\",\"amber\",\"amber\"]}]");
            var curb = new Tap(TapKind.Side, 0, 1);
            Expect(ExitPath.BackClear(side.Lanes[0], 1), "the side cell has open road behind it");
            Expect(!SideLotGate.IsOpen(side, 0), "the side car cannot leave out the back");
            Expect(!ExitPath.ExitsBack(side, curb), "a side tap never takes the rear path");
            Expect(!EyeState.IsOpen(side, curb), "the side car stays asleep");
            BoardRules.Play(side, null, new Tap(TapKind.Lane, 0, 0));
            Expect(!SideLotGate.IsOpen(side, 0), "the side cell is still full");
            BoardRules.Play(side, null, new Tap(TapKind.Lane, 0, 1));
            Expect(SideLotGate.IsOpen(side, 0) && SideLotGate.FrontOpen(side, 0), "the side car leaves only once the front path is clear");
            Expect(!ExitPath.ExitsBack(side, curb), "that leave is toward the bar");
            Expect(EyeState.IsOpen(side, curb), "the side car wakes when the front path is clear");
        }

        public static void OpenEyesOnlyOnAClearExit()
        {
            // Gold parks at the back so teal is covered from both ends.
            var stacked = Tiny("[[\"coral\",\"teal\",\"gold\"]]");
            var front = new Tap(TapKind.Lane, 0, 0);
            var behind = new Tap(TapKind.Lane, 0, 1);
            Expect(EyeState.IsOpen(stacked, front), "the mouth car is open");
            Expect(!EyeState.IsOpen(stacked, behind), "the car behind it is closed");
            var history = new List<Board>();
            BoardRules.Play(stacked, history, front);
            Expect(!EyeState.IsOpen(stacked, front), "the empty mouth is not a car");
            Expect(EyeState.IsOpen(stacked, behind), "teal opens after the car in front leaves");
            Board restored;
            Expect(BoosterKit.Undo(history, out restored), "undo should apply");
            Expect(EyeState.IsOpen(restored, front), "undo opens the mouth again");
            Expect(!EyeState.IsOpen(restored, behind), "undo closes the car that is covered again");

            var covered = Tiny("[[\"coral\",\"?amber\",\"gold\"]]");
            Expect(covered.Lanes[0].Cells[1].Car.Hidden, "amber starts hidden");
            Expect(!EyeState.IsOpen(covered, new Tap(TapKind.Lane, 0, 1)), "a covered car is closed");
            BoardRules.Play(covered, null, new Tap(TapKind.Lane, 0, 0));
            Expect(!covered.Lanes[0].Cells[1].Car.Hidden, "amber is revealed when the cell in front empties");
            Expect(EyeState.IsOpen(covered, new Tap(TapKind.Lane, 0, 1)), "the revealed car is open");

            var tube = Tiny("[[\"tunnel:coral,coral\",\"lime\",\"gold\"]]");
            Expect(EyeState.IsOpen(tube, new Tap(TapKind.Lane, 0, 0)), "a tunnel mouth with a clear exit is open");
            Expect(!EyeState.IsOpen(tube, new Tap(TapKind.Lane, 0, 1)), "lime behind the tunnel is closed");
            BoardRules.Play(tube, null, new Tap(TapKind.Lane, 0, 0));
            BoardRules.Play(tube, null, new Tap(TapKind.Lane, 0, 0));
            Expect(tube.Lanes[0].Cells[0].Empty, "the tunnel is gone");
            Expect(EyeState.IsOpen(tube, new Tap(TapKind.Lane, 0, 1)), "lime opens once the tunnel has left");

            var side = Tiny("[[\"coral\"]]", "[{\"lane\":0,\"at\":0,\"cars\":[\"?lime\"]}]");
            var curb = new Tap(TapKind.Side, 0, 0);
            Expect(!EyeState.IsOpen(side, curb), "the side lot is closed while its cell is full");
            Expect(side.Sides[0].Queue[0].Hidden, "the side mouth stays covered until it can exit");
            BoardRules.Play(side, null, new Tap(TapKind.Lane, 0, 0));
            Expect(!side.Sides[0].Queue[0].Hidden, "the side mouth reveals when the path opens");
            Expect(EyeState.IsOpen(side, curb), "the side lot is open once the path is clear");

            var mix = Tiny("[[\"coral\",\"teal\",\"amber\"],[\"lime\"]]");
            Expect(BoosterKit.Shuffle(mix, new System.Random(3)), "shuffle should apply");
            Expect(EyeState.IsOpen(mix, new Tap(TapKind.Lane, 0, 0)), "a shuffle leaves the mouth open");
            Expect(!EyeState.IsOpen(mix, new Tap(TapKind.Lane, 0, 1)), "a shuffle leaves a blocked slot closed");
            Expect(!EyeState.IsOpen(mix, new Tap(TapKind.Lane, 0, 2)), "the back of the lane stays closed behind the wall");
            Expect(EyeState.IsOpen(mix, new Tap(TapKind.Lane, 1, 0)), "an open lane stays open after a shuffle");
            Expect(!EyeState.IsOpen(mix, new Tap(TapKind.Lane, 9, 0)), "a missing lane is closed");
            Expect(!EyeState.IsOpen(mix, new Tap(TapKind.Side, 0, 0)), "a missing side lot is closed");
            Expect(!EyeState.IsOpen(null, front), "a missing board is closed");

            var failed = Tiny("[[\"coral\"],[\"coral\"],[\"amber\"],[\"amber\"],[\"lime\"],[\"lime\"],[\"violet\",\"teal\",\"gold\"]]");
            var failHistory = new List<Board>();
            for (int i = 0; i < 7; i++)
                BoardRules.Play(failed, failHistory, new Tap(TapKind.Lane, i, 0));
            Expect(failed.Failed, "the bar filled");
            Expect(!EyeState.IsOpen(failed, new Tap(TapKind.Lane, 6, 1)), "a failed lot closes the leftover car");
            Board continued;
            Expect(BoosterKit.SuperUndo(failHistory, out continued), "continue restores a snapshot");
            Expect(EyeState.IsOpen(continued, new Tap(TapKind.Lane, 6, 0)), "the restored mouth is open");
            Expect(!EyeState.IsOpen(continued, new Tap(TapKind.Lane, 6, 1)), "the car behind the restored mouth stays closed");

            string[] art = { "red", "yellow", "green", "teal", "purple", "red", "blue", "yellow" };
            var distinct = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < art.Length; i++)
            {
                var color = (CarColor)i;
                distinct.Add(art[i]);
                Expect(EyeState.Token(color) == art[i], color + " maps to " + art[i]);
                Expect(EyeState.SpriteFile(color, true) == "car_" + art[i] + "_open.png", color + " open file");
                Expect(EyeState.SpriteFile(color, false) == "car_" + art[i] + "_closed.png", color + " closed file");
            }
            Expect(distinct.Count == 6, "the eight game colors share six painted sets");
        }

        public static void HeadingUsesTheNearestDirection()
        {
            CarFacing facing;
            Expect(!EyeState.TryNearest(0f, 0f, out facing), "a zero move has no heading");
            Expect(EyeState.TryNearest(0f, 1f, out facing) && facing == CarFacing.N, "up is N");
            Expect(EyeState.TryNearest(1f, 1f, out facing) && facing == CarFacing.NE, "up-right is NE");
            Expect(EyeState.TryNearest(1f, 0f, out facing) && facing == CarFacing.E, "right is E");
            Expect(EyeState.TryNearest(1f, -1f, out facing) && facing == CarFacing.SE, "down-right is SE");
            Expect(EyeState.TryNearest(0f, -1f, out facing) && facing == CarFacing.S, "down is S");
            Expect(EyeState.TryNearest(-1f, -1f, out facing) && facing == CarFacing.SW, "down-left is SW");
            Expect(EyeState.TryNearest(-1f, 0f, out facing) && facing == CarFacing.W, "left is W");
            Expect(EyeState.TryNearest(-1f, 1f, out facing) && facing == CarFacing.NW, "up-left is NW");
            Expect(FacingAt(20f) == CarFacing.E, "20 degrees stays east");
            Expect(FacingAt(25f) == CarFacing.NE, "25 degrees is northeast");
            Expect(FacingAt(-20f) == CarFacing.E, "20 degrees south of east stays east");
            Expect(FacingAt(-25f) == CarFacing.SE, "25 degrees south of east is southeast");
            Expect(FacingAt(90f) == CarFacing.N, "90 degrees is north");
            Expect(FacingAt(180f) == CarFacing.W, "180 degrees is west");
            Expect(FacingAt(-90f) == CarFacing.S, "-90 degrees is south");
            Expect(FacingAt(135f) == CarFacing.NW, "135 degrees is northwest");
            Expect(FacingAt(-135f) == CarFacing.SW, "-135 degrees is southwest");
            Expect(FacingAt(45f) == CarFacing.NE, "45 degrees is northeast");
            Expect(FacingAt(-45f) == CarFacing.SE, "-45 degrees is southeast");

            string[] dirs = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            Expect(dirs.Length == EyeState.FacingCount, "eight headings");
            for (int c = 0; c < Palette.Count; c++)
            {
                var color = (CarColor)c;
                for (int d = 0; d < dirs.Length; d++)
                {
                    var file = EyeState.SpriteFile(color, (CarFacing)d);
                    Expect(file == "car_" + EyeState.Token(color) + "_open_" + dirs[d] + ".png", file);
                }
            }
        }

        // Every lane cell is occupied when the level loads. A '-' or blank token is an empty spot.
        public static void NoEmptyStartingCells(string json)
        {
            var levels = LevelJson.Parse(json);
            for (int i = 0; i < levels.Count; i++)
            {
                var board = levels[i].Board;
                for (int l = 0; l < board.Lanes.Count; l++)
                {
                    var cells = board.Lanes[l].Cells;
                    Expect(cells.Count > 0, levels[i].Id + " lane " + l + " has no cells");
                    for (int c = 0; c < cells.Count; c++)
                        Expect(!cells[c].Empty, levels[i].Id + " lane " + l + " cell " + c + " starts empty");
                }
            }
        }

        public static void AllLevelsSolvable(string json)
        {
            var levels = LevelJson.Parse(json);
            Expect(levels.Count >= 10, "need at least 10 hand-authored levels, found " + levels.Count);
            bool anyHidden = false;
            bool anyTunnel = false;
            bool anySide = false;
            for (int i = 0; i < levels.Count; i++)
            {
                var level = levels[i];
                Expect(level.Number == i + 1, "level numbers follow the file");
                Expect(!string.IsNullOrEmpty(level.Id) && !string.IsNullOrEmpty(level.Title), "level " + level.Number + " needs an id and title");
                var hist = BoardQuery.Histogram(level.Board);
                int cars = 0;
                for (int c = 0; c < hist.Length; c++)
                {
                    cars += hist[c];
                    Expect(hist[c] % MatchClear.Set == 0, level.Id + " color " + (CarColor)c + " is not a multiple of 3 (" + hist[c] + ")");
                }
                Expect(cars > 0 && cars % MatchClear.Set == 0, level.Id + " has no matching set of cars");
                if (BoardQuery.HasHidden(level.Board)) anyHidden = true;
                if (BoardQuery.HasTunnel(level.Board)) anyTunnel = true;
                if (level.Board.Sides.Count > 0) anySide = true;
                var report = LotSolve.Search(level.Board, 200000);
                Expect(report.Outlook == LotSolve.Outlook.Winnable,
                    level.Id + " outlook " + report.Outlook + " nodes " + report.Nodes + " moves " + report.Moves);
            }
            Expect(anyHidden, "the pack needs a hidden '?' car");
            Expect(anyTunnel, "the pack needs a tunnel");
            Expect(anySide, "the pack needs a side lot");
        }

        public static void LookMarkerIsTheFlockFivePin()
        {
            float[] scales = { 1f, 1.5f, 2f };
            for (int s = 0; s < scales.Length; s++)
            {
                float k = scales[s];
                float h = LookMarker.Height * k, w = LookMarker.Width * k;
                Expect(Abs(LookMarker.HalfWidth(0f, k) * 2f - w) < 0.02f, "flat top is full width k=" + k);
                Expect(LookMarker.HalfWidth(h, k) < 0.01f, "point at the bottom k=" + k);
                Expect(Abs(LookMarker.HalfWidth(LookMarker.Shoulder * k, k) * 2f - w) < 0.02f, "shoulder is still full width k=" + k);
                Expect(LookMarker.HalfWidth(LookMarker.Shoulder * k + 0.5f, k) < w * 0.5f - 0.1f, "tapers after the shoulder k=" + k);
                float prev = 1e9f;
                bool mono = true;
                for (float d = 0f; d <= h; d += 0.5f)
                {
                    float hw = LookMarker.HalfWidth(d, k);
                    if (hw > prev + 0.0001f) mono = false;
                    prev = hw;
                }
                Expect(mono, "solid marker, width never grows going down k=" + k);
                Expect(LookMarker.HalfWidth(h * 0.25f, k) > w * 0.45f, "no narrow stem k=" + k);
                Expect(LookMarker.Region(0f, 0f, k, LookMarker.Outline) == 2, "top center is fill k=" + k);
                Expect(LookMarker.Region(0f, w * 0.5f + 1f, k, LookMarker.Outline) == 1, "just outside the top is outline k=" + k);
                Expect(LookMarker.Region(0f, w * 0.5f + LookMarker.Outline * k + 1.2f, k, LookMarker.Outline) == 0, "past the rim is empty k=" + k);
                Expect(LookMarker.Region(-LookMarker.Outline * k * 0.5f, 0f, k, LookMarker.Outline) == 1, "rim above the flat top k=" + k);
                Expect(LookMarker.Region(h * 0.5f, 0f, k, LookMarker.Outline) == 2, "the body is solid k=" + k);
                float g = LookMarker.Outline * k;
                Expect(LookMarker.Region(h + g * 0.25f, 0f, k, LookMarker.Outline) == 1, "outline runs to the point k=" + k);
                Expect(LookMarker.Region(h + g * 0.85f, g * 0.8f, k, LookMarker.Outline) == 0, "the point is not a flat nub k=" + k);
            }
            Expect(LookMarker.GoldR == 255 && LookMarker.GoldG == 219 && LookMarker.GoldB == 77, "gold is 255,219,77");
            Expect(LookMarker.InkR == 26 && LookMarker.InkG == 15 && LookMarker.InkB == 5, "outline is 26,15,5");
            Expect(LookMarker.BobPeriod >= 1f && LookMarker.BobPeriod <= 1.5f, "bob period is about 1.2 s");
            Expect(LookMarker.BobAmp >= 4f && LookMarker.BobAmp <= 8f, "bob is a gentle hover");
            float max = 0f, min = 0f, p = LookMarker.BobPeriod;
            for (float t = 0f; t < p; t += p / 200f)
            {
                float o = LookMarker.Bob(t, 1f);
                if (o > max) max = o;
                if (o < min) min = o;
            }
            Expect(Abs(max - LookMarker.BobAmp) < 0.05f && Abs(min + LookMarker.BobAmp) < 0.05f, "bob swings both ways");
            Expect(Abs(LookMarker.Bob(0.3f, 1f) - LookMarker.Bob(0.3f + p, 1f)) < 0.001f, "bob repeats every period");
        }

        // iPhone 402x874, iPad 820x1180, Samsung 412x892 and 412x915. Side bay, hint label,
        // undo button and the glove on it stay inside the visible canvas.
        public static void HintLessonsStayInsidePortraitScreens()
        {
            CheckPortrait("iPhone", 402f, 874f);
            CheckPortrait("iPad", 820f, 1180f);
            CheckPortrait("Samsung", 412f, 892f);
            CheckPortrait("Samsung tall", 412f, 915f);
        }

        static void CheckPortrait(string name, float screenW, float screenH)
        {
            float width, height;
            PortraitFit.CanvasSize(screenW, screenH, out width, out height);
            float half = width * 0.5f;
            float piece = PortraitFit.LotPiece(3, 2, 1, half, 130f, 6f, 0.70f, 0.88f, 426f, 930f, PortraitFit.BayScale);
            float outer = PortraitFit.SideOuter(3, 1, piece, 0.70f, PortraitFit.BayScale);
            Expect(outer <= half - PortraitFit.EdgePad + 0.6f, name + " L5 side bay " + outer.ToString("0.0") + " past " + half.ToString("0.0"));
            float btn, gap, x0;
            PortraitFit.FitBoosters(half, 18f, 220f, 40f, 12f, 4, out btn, out gap, out x0);
            float left = x0 - btn * 0.5f;
            float right = x0 + 3f * (btn + gap) + btn * 0.5f;
            Expect(left >= -half + 12f, name + " undo button " + left.ToString("0.0"));
            Expect(right <= half - 12f, name + " magnet button " + right.ToString("0.0"));
            float wide = PortraitFit.Wide(screenW, screenH);
            float gh = PortraitFit.GloveHeight(height, wide);
            float yMin = -height * 0.5f;
            float targetY = yMin + 140f;
            float deg = PortraitFit.SideDegrees(true);
            const float tipU = 0.391f, tipV = 0.866f, aspect = 220f / 300f;
            float mirror = PortraitFit.GloveMirror(x0, gh, aspect, tipU, tipV, deg, -half + 8f, half - 8f, 1f);
            float minX, maxX, minY, maxY;
            float tx, ty;
            PortraitFit.BoosterTip(x0, targetY, btn, 156f, true, out tx, out ty);
            PortraitFit.GloveBounds(gh, aspect, tipU, tipV, mirror, deg, out minX, out maxX, out minY, out maxY);
            Expect(tx + minX >= -half + 2f, name + " glove left " + (tx + minX).ToString("0.0"));
            Expect(tx + maxX <= half - 2f, name + " glove right " + (tx + maxX).ToString("0.0"));
            // Texture above the fingertip is transparent margin, so the tip is the hand's leading edge.
            // Contact stays within 5% of the button width from its edge (Inspector: <=15%, ideally <=5%).
            Expect(tx >= x0 + btn * 0.5f - btn * 0.05f, name + " undo hand stays off its icon");
            float xRight = x0 + 3f * (btn + gap);
            float degR = PortraitFit.SideDegrees(false);
            float mirrorR = PortraitFit.GloveMirror(xRight, gh, aspect, tipU, tipV, degR, -half + 8f, half - 8f, -1f);
            float minR, maxR, iy, ay;
            float rx, ry;
            PortraitFit.BoosterTip(xRight, targetY, btn, 156f, false, out rx, out ry);
            PortraitFit.GloveBounds(gh, aspect, tipU, tipV, mirrorR, degR, out minR, out maxR, out iy, out ay);
            Expect(rx + minR >= -half + 2f && rx + maxR <= half - 2f, name + " magnet glove " + (rx + minR).ToString("0.0") + " " + (rx + maxR).ToString("0.0"));
            Expect(rx <= xRight - btn * 0.5f + btn * 0.05f, name + " magnet hand stays off its icon");
            string label = LotCoach.HintLabel(CoachHint.SideLot);
            float labelW = PortraitFit.LabelWidth(label, half, 24f, 26f, 80f, 760f);
            float lx = PortraitFit.LabelX(-outer + piece * 0.5f, labelW, half, 20f);
            Expect(lx - labelW * 0.5f >= -half + 8f, name + " hint label left " + (lx - labelW * 0.5f).ToString("0.0"));
            Expect(lx + labelW * 0.5f <= half - 8f, name + " hint label right");
            float cap = PortraitFit.LabelWidth(LotCoach.Caption(CoachLesson.Shuffle), half, 24f, 30f, 120f, 1200f);
            Expect(cap <= half * 2f - 40f, name + " shuffle caption width");
        }

        static float Abs(float v) { return v < 0f ? -v : v; }

        // Level 13 bait marker: design-sized pin that stays out of tray slot 1 / a parked tray car.
        public static void BaitMarkerFitsBetweenTrayAndUndo()
        {
            const float undoY = -820f, undoH = 200f, barY = -620f, carH = 100f, carScale = 1.12f;
            float undoTop = undoY + undoH * 0.5f;
            float ceiling = barY - carH * 0.5f * carScale - 8f;
            float tipY;
            float shape = PortraitFit.BaitMarkerHeight(undoTop, ceiling, out tipY);
            float peak = tipY + shape * PortraitFit.MarkerFitScale();
            Expect(peak <= ceiling + 0.05f, "bait marker peak stays under the tray car, peak=" + peak.ToString("0.0") + " ceiling=" + ceiling.ToString("0.0"));
            Expect(shape >= PortraitFit.BaitMarkerMin - 0.05f, "bait marker stays readable, shape=" + shape.ToString("0.0"));
            Expect(shape <= PortraitFit.BaitMarkerPrefer * 1.25f + 0.05f, "bait marker is not the large lesson size, shape=" + shape.ToString("0.0"));
            Expect(tipY <= undoTop + PortraitFit.BaitTipGapPrefer + 0.05f, "tip is not above the preferred gap");
            Expect(tipY >= undoY, "tip stays on the upper half of Undo, tipY=" + tipY.ToString("0.0"));
        }

        public static void TopInsetClearsThePhoneNotch()
        {
            float cw, ch;
            PortraitFit.CanvasSize(402f, 874f, out cw, out ch);
            float expect = PortraitFit.PhoneTopInsetPx / 874f * ch;
            float iPhone = PortraitFit.TopInset(402f, 874f, 0f, ch);
            Expect(Abs(iPhone - expect) < 1f, "iPhone web/preview reserves the 59px notch, got " + iPhone.ToString("0.0"));
            float real = PortraitFit.TopInset(402f, 874f, 59f, ch);
            Expect(Abs(real - expect) < 1f, "a real iPhone uses the reported 59px inset");
            PortraitFit.CanvasSize(412f, 892f, out cw, out ch);
            float sam = PortraitFit.TopInset(412f, 892f, 24f, ch);
            float samExpect = 24f / 892f * ch;
            Expect(Abs(sam - samExpect) < 1f, "Samsung keeps its own 24px inset, got " + sam.ToString("0.0"));
            float samWeb = PortraitFit.TopInset(412f, 892f, 0f, ch);
            Expect(samWeb > samExpect, "Samsung web/preview with no inset still clears a phone notch");
            PortraitFit.CanvasSize(820f, 1180f, out cw, out ch);
            float ipad = PortraitFit.TopInset(820f, 1180f, 0f, ch);
            Expect(ipad < 1f, "iPad preview is not given a phone notch, got " + ipad.ToString("0.0"));
            float ipadBar = PortraitFit.TopInset(820f, 1180f, 20f, ch);
            Expect(Abs(ipadBar - 20f / 1180f * ch) < 1f, "iPad uses its status-bar inset");
            Expect(PortraitFit.PhoneLayout(402f, 874f) && PortraitFit.PhoneLayout(412f, 892f), "402 and 412 are phone layouts");
            Expect(!PortraitFit.PhoneLayout(820f, 1180f), "820 is not a phone layout");
        }

        public static void RunAll(string json)
        {
            MatchThreeClears();
            BarKeepsColorsGrouped();
            ProgressionNeverSkips();
            SeventhCarFails();
            MatchOnSeventhDoesNotFail();
            HiddenRevealsWhenUncovered();
            TunnelBlocksUntilEmpty();
            SideLotWaitsForAClearPath();
            UndoRestoresThePreviousBoard();
            SuperUndoReturnsThreeCars();
            ContinueUndoesAFullBar();
            SolverSkipsTheParkingStrip();
            ShuffleKeepsColorCounts();
            ShuffleRefusesWhenNothingCanChange();
            RapidMultiTap();
            GarageRefillsWhenSpotsClear();
            BackOfLaneCannotExit();
            IdleLoopNeverBlocksInput();
            ReservedSlotsMatchInOrder();
            ReservedSlotsCountTowardFail();
            MagnetPullsASetOfThree();
            OpenEyesOnlyOnAClearExit();
            HeadingUsesTheNearestDirection();
            OnlyWinsPay();
            LoseGivesNoCoins();
            LivesSpendAndRegen();
            NoEmptyStartingCells(json);
            AllLevelsSolvable(json);
            SidewaysExitWhenTheNextStallIsOpen();
            BackwardPathStaysBlocked();
            Level1TutorialMatchesThreeThenReleases(json);
            CoachLessonsTriggerOnTheirLevels();
            LookMarkerIsTheFlockFivePin();
            HintLessonsStayInsidePortraitScreens();
            EarlyLevelsStayOnTheFrontRow(json);
            GloveStaysInsidePortraitScreens();
            TapTargetsClearThe44PtBar();
            UsaPlaneFliesOncePerLocalDay();
            Level11ShorterLaneGateIsNotAnExit(json);
            DrivewayLiftDropsThenRises();
            SideLotsSitOutsideTheLot(json);
            UndergroundLiftIsTaughtOnItsLevel(json);
            EveryLessonHasACaption();
            Level4PointsAtTheFrontCarFirst(json);
            BoostersArriveWithTheirLessons();
            BlockedPathStopsAtTheBlocker();
            PaintSkinIsAFixedVisibleGoal();
            BaitLevelIsFriendly(json);
            TwoForkLevelsHaveATidyRoute(json);
            OneIdeaPerLevel(json);
            SawtoothCurve(json);
            SuperHardLevelsEarnTheLabel(json);
            DifficultyCurveRises(json);
            InterstitialPlanChecks();
            BoostersOnEveryLevel(json);
            LevelsAreUnique(json);
            EachBoosterOnceFree();
            LevelsForGapCheck.Clear();
            foreach (var d in LevelJson.Parse(json)) LevelsForGapCheck.Add(d.Board);
            MagnetClosesLaneGaps();
            SuperClearsASet();
            MysteryBoxBreaksNextToAMatch();
            SuperHardEveryTenth(json);
            ComboWindowAccumulatesAndExpires();
            ComboPitchClamps();
            PayoffMachineCompletesWithoutDeadlock();
            ComboCalloutClearsHudAndTitle();
            ComboPillAndFirstCaption();
            ComboWinTransitionCancelsPayoffs();
            SettingsPrivacyAndRestore();
        }

        // Car and action rects share the safe bottom centre. Settings alone uses the left corner.
        static void CheckHomeCars(GateRect[] cars, float width, float height, string tag, List<string> failures)
        {
            var pill = HomeLayout.Settings;
            pill.X -= width / 2f;
            var safe = new GateRect(0f, height / 2f, width, height);
            if (cars.Length < 2) failures.Add(tag + "missing Home cars");
            for (int i = 0; i < cars.Length; i++)
            {
                var car = cars[i];
                // Require a 16-unit gutter around the full sprite, including transparent corners.
                var padded = new GateRect(car.X, car.Y, car.W + 32f, car.H + 32f);
                if (!safe.Contains(car, 16f) || car.W <= 0f || car.H <= 0f)
                    failures.Add(tag + "Home car " + i + " clips");
                if (padded.Overlaps(HomeLayout.Play)) failures.Add(tag + "Home car " + i + " crowds Level");
                if (padded.Overlaps(HomeLayout.Goal)) failures.Add(tag + "Home car " + i + " crowds paint");
                if (padded.Overlaps(pill)) failures.Add(tag + "Home car " + i + " crowds Settings");
                for (int j = 0; j < i; j++)
                    if (padded.Overlaps(cars[j])) failures.Add(tag + "Home cars crowd each other");
            }
        }

        public static void HomeAndSettingsControls()
        {
            var failures = new List<string>();
            if (typeof(SettingsCopy).GetField("RestoreButton") != null ||
                System.Array.IndexOf(SettingsCopy.UserFacingCopy(), "Restore Purchases") >= 0)
                failures.Add("retired Restore Purchases label remains");

            float[,] sizes = { { 402, 874 }, { 412, 915 }, { 820, 1180 } };
            for (int i = 0; i < sizes.GetLength(0); ++i)
            {
                float w = sizes[i, 0], h = sizes[i, 1];
                PortraitFit.CanvasSize(w, h, out float cw, out float ch);
                string tag = w + "x" + h + " ";
                float scale = h / ch;
                var settings = HomeLayout.Settings;
                float bottom = HomeLayout.MinBottomPx + settings.Bottom * scale;
                if (bottom < 34f || settings.Left < 0f || settings.Right > cw ||
                    settings.W < 2f * settings.H || settings.H < LotCoach.MinTapUnits || HomeLayout.SettingsFont * scale < 16f)
                    failures.Add(tag + "Home Settings pill does not fit above the home indicator");
                var goal = HomeLayout.Goal;
                var play = HomeLayout.Play;
                if (goal.X != play.X) failures.Add(tag + "paint card off centre");
                CheckHomeCars(HomeLayout.ParkedCars(cw), cw, ch - (59f + 48f) / scale, tag, failures);
                if (settings.Top >= goal.Bottom || goal.Top >= play.Bottom ||
                    goal.Left < -cw / 2f || goal.Right > cw / 2f || play.Left < -cw / 2f || play.Right > cw / 2f)
                    failures.Add(tag + "Home controls overlap or clip");

                // Also leave room for the full 90-unit badge and the mascot at its lowest bob,
                // even when the device supplies a larger bottom inset than the fallback.
                float badgeTop = System.Math.Max(48f, HomeLayout.MinBottomPx) / scale + HomeLayout.SuperHardY + 47f;
                if (badgeTop >= ch / 2f - 180f)
                    failures.Add(tag + "Super Hard badge reaches the mascot");

                var safe = new GateRect(0f, (34f - 59f) / (2f * scale), cw, ch - (34f + 59f) / scale);
                if (!safe.Contains(SettingsLayout.Panel(cw, true), 0f) ||
                    !safe.Contains(PrivacyConfirmLayout.Panel(cw, ch), 0f))
                    failures.Add(tag + "Settings or confirm outside safe area");
                float row = SettingsLayout.SoundLocal(cw, false).W;
                var open = PrivacyConfirmLayout.Open(cw, ch);
                var cancel = PrivacyConfirmLayout.Cancel(cw, ch);
                var close = SettingsLayout.CloseLocal(cw, false);
                // btn_green.png is 256px tall with 76.8px top and bottom slices.
                foreach (float height in new[] { open.H, close.H })
                {
                    float multiplier = SettingsLayout.BorderMultiplier(256f, height);
                    float middle = height - 2f * 76.8f / multiplier;
                    if (System.Math.Abs(middle / height - 0.4f) > 0.001f)
                        failures.Add(tag + "green button loses its centre band");
                    float greenMiddle = height - 2f * SettingsLayout.GreenBorderY(height) / SettingsLayout.GreenMultiplier;
                    if (System.Math.Abs(greenMiddle / height - 0.4f) > 0.001f ||
                        System.Math.Abs(79.8f / SettingsLayout.GreenMultiplier - 58.8f) > 0.01f)
                        failures.Add(tag + "green actions must keep their centre band and match blue cap radius");
                }
                if (open.W != row || cancel.W != row || close.W != row ||
                    SettingsLayout.Close(cw, true).W != row)
                    failures.Add(tag + "Open/Cancel/Close widths " + open.W + "/" + cancel.W + "/" + close.W + " expected " + row);
            }
            Expect(failures.Count == 0, string.Join(", ", failures));
        }

        public static void SettingsPrivacyAndRestore()
        {
            foreach (var line in SettingsCopy.UserFacingCopy())
            {
                Expect(!CopyAudit.ContainsBannedPhrase(line), "settings copy stays calm: " + line);
                Expect(!CopyAudit.LooksLikeEasyMathGate(line), "settings copy is not a math gate: " + line);
            }
            Expect(SettingsCopy.PrivacyConfirm == "Open privacy policy in your browser?", "privacy confirm asks before leaving");
            Expect(SettingsCopy.OpenButton == "Open" && SettingsCopy.CancelButton == "Cancel", "privacy confirm uses Open and Cancel");
            Expect(SettingsCopy.PrivacyUrl == "https://zyxnfryx.github.io/zfx-legal/lot-loop-privacy.html", "privacy URL is the published policy");

            float[,] viewports =
            {
                { 375f, 667f },
                { 402f, 874f },
                { 412f, 915f },
                { 820f, 1180f }
            };
            for (int i = 0; i < viewports.GetLength(0); i++)
            {
                float canvasW, canvasH;
                PrivacyConfirmLayout.CanvasSize(viewports[i, 0], viewports[i, 1], out canvasW, out canvasH);
                Expect(PrivacyConfirmLayout.ButtonsInsidePanel(canvasW, canvasH), viewports[i, 0] + "x" + viewports[i, 1] + " privacy confirm stays inside the panel");
                Expect(PrivacyConfirmLayout.OpenClearOfCancel(canvasW, canvasH), viewports[i, 0] + "x" + viewports[i, 1] + " Open stays clear of Cancel");
                Expect(SettingsLayout.RowsPacked(canvasW, false), viewports[i, 0] + "x" + viewports[i, 1] + " Settings rows stay packed");
                Expect(SettingsLayout.RowsPacked(canvasW, true), viewports[i, 0] + "x" + viewports[i, 1] + " striped Settings rows stay packed");
                Expect(SettingsLayout.RestoreToastClearOfSettings(canvasW, false), viewports[i, 0] + "x" + viewports[i, 1] + " settings toast clears Settings");
                Expect(SettingsLayout.RestoreToastClearOfSettings(canvasW, true), viewports[i, 0] + "x" + viewports[i, 1] + " settings toast clears striped Settings");
            }

            HomeAndSettingsControls();

            var session = new SettingsSession();
            session.OpenSettings();
            Expect(session.HasCoreButtons(), "fresh Settings has Sound, Privacy, Close");
            Expect(!session.HasRestorePurchases(), "Settings has no Restore Purchases entry");
            session.OpenPrivacyConfirm();
            Expect(session.PrivacyConfirmOpen && session.SettingsOpen, "privacy confirm sits over Settings");
            session.CancelPrivacyConfirm();
            Expect(!session.PrivacyConfirmOpen && session.HasCoreButtons(), "Cancel returns to the full Settings set");
            Expect(!session.HasRestorePurchases(), "Cancel does not bring back Restore Purchases");
            session.OpenPrivacyConfirm();
            session.ConfirmOpenPrivacy();
            Expect(!session.PrivacyConfirmOpen && session.HasCoreButtons(), "Open leaves Settings in place");
            Expect(!session.HasRestorePurchases(), "Settings still has no Restore Purchases entry");
        }

        public static void ComboWindowAccumulatesAndExpires()
        {
            var combo = new ComboTracker();
            Expect(combo.NoteClear() == 1 && !combo.ShowCallout, "first clear is 1x and stays quiet");
            combo.Tick(0.4f);
            Expect(combo.NoteClear() == 2 && combo.ShowCallout, "a second clear inside the window is 2x");
            combo.Tick(0.4f);
            Expect(combo.NoteClear() == 3, "third clear inside the window is 3x");
            Expect(ComboTracker.CalloutText(3) == "3x", "callout reads 3x");
            combo.Tick(ComboTracker.WindowSeconds + 0.05f);
            Expect(!combo.Live && combo.Streak == 0, "the streak expires after the combo window");
            Expect(combo.NoteClear() == 1, "a clear after expiry starts a fresh streak");
            combo.NoteClear();
            combo.Reset();
            Expect(combo.Streak == 0 && !combo.ShowCallout, "undo, shuffle, fail, and a new lot reset the streak");
        }

        public static void ComboPitchClamps()
        {
            Expect(ComboTracker.PitchFor(1) == ComboTracker.PitchBase, "the first clear plays at base pitch");
            Expect(ComboTracker.PitchFor(2) > ComboTracker.PitchFor(1), "each streak step raises pitch");
            Expect(ComboTracker.PitchFor(99) == ComboTracker.PitchMax, "pitch never climbs past the clamp");
            Expect(ComboTracker.PitchFor(0) == ComboTracker.PitchMin, "pitch never drops under the floor");
            Expect(ComboTracker.ConfettiCount(1) < ComboTracker.ConfettiCount(4), "higher streaks throw richer confetti");
            Expect(ComboTracker.ConfettiCount(99) <= 28, "confetti count stays capped");
        }

        public static void PayoffMachineCompletesWithoutDeadlock()
        {
            var machine = new PayoffMachine();
            machine.BeginTrio();
            Expect(machine.Running && !machine.LocksInput, "a tray trio never takes the busy lock");
            Expect(PayoffMachine.UndoLit(true, false, false), "Undo stays lit while a trio plays");
            Expect(PayoffMachine.HomeLit(), "Home stays lit while a trio plays");
            int guard = 0;
            while (machine.Running && guard++ < 200) machine.Tick(0.02f);
            Expect(machine.Complete && !machine.Running && !machine.LocksInput, "the trio payoff finishes and frees input");
            Expect(guard < 200, "the trio payoff cannot spin forever");
            machine.BeginBooster();
            Expect(machine.LocksInput, "a booster payoff holds the busy lock");
            Expect(PayoffMachine.UndoLit(true, false, false), "Undo keeps its history look during a booster");
            Expect(PayoffMachine.HomeLit(), "Home keeps its normal look during a booster");
            guard = 0;
            while (machine.Running && guard++ < 200) machine.Tick(0.02f);
            Expect(machine.Complete && !machine.LocksInput, "the booster payoff releases the busy lock");
            machine.BeginBooster();
            machine.Finish();
            Expect(machine.Complete && !machine.LocksInput, "Finish never leaves the payoff hung");
            Expect(!PayoffMachine.UndoLit(false, false, false), "Undo stays dim when there is nothing to undo");
            Expect(!PayoffMachine.BoosterLit(true, true, false), "boosters dim only when the lot is over");
        }

        public static void ComboCalloutClearsHudAndTitle()
        {
            float[][] screens =
            {
                new float[] { 375f, 667f, 59f },
                new float[] { 390f, 844f, 59f },
                new float[] { 402f, 874f, 59f },
                new float[] { 430f, 932f, 59f },
                new float[] { 820f, 1180f, 0f },
                new float[] { 820f, 1180f, 24f }
            };
            for (int i = 0; i < screens.Length; i++)
            {
                float w = screens[i][0], h = screens[i][1], inset = screens[i][2];
                PortraitFit.CanvasSize(w, h, out float canvasW, out _);
                bool phone = PortraitFit.PhoneLayout(w, h);
                foreach (bool caption in new[] { false, true })
                {
                    string screen = w + "x" + h + (caption ? " with caption" : " without caption");
                    float tray = ComboTracker.DefaultTrayY;
                    ComboTracker.CalloutLayout(w, h, inset, tray, caption, out float x, out float y, out float cw, out float ch);
                    float pillH = ch - (caption ? ComboTracker.CaptionH : 0f);
                    Expect(cw >= (phone ? 320f : 296f) && pillH >= (phone ? 102f : 96f), "combo pill size on " + screen);
                    Expect(ComboTracker.CalloutClearOfChrome(w, h, inset, tray, caption), "combo clears HUD on " + screen);
                    float top = y + ch * 0.5f;
                    Expect(top <= ComboTracker.TitleY - ComboTracker.TitleH * 0.5f - ComboTracker.CalloutGap &&
                           top <= ComboTracker.SuperHardY - ComboTracker.SuperHardH * 0.5f - ComboTracker.CalloutGap,
                        "combo stays below title and badge on " + screen);
                    // CarMatchApp extends the caption 20 units per side and offsets it 4 units down.
                    Expect(y - ch * 0.5f - (caption ? 4f : 0f) >= tray + 78f, "combo leaves a tray gap on " + screen);
                    Expect(System.Math.Abs(x) + cw * 0.5f + (caption ? 20f : 0f) <= canvasW * 0.5f - 16f,
                        "combo respects side margins on " + screen);
                }
            }
            Expect(PortraitFit.PhoneLayout(375f, 667f) && PortraitFit.PhoneLayout(430f, 932f), "the listed iPhones use the phone layout");
            Expect(!PortraitFit.PhoneLayout(820f, 1180f), "iPad is the wide exception");
        }

        public static void ComboPillAndFirstCaption()
        {
            Expect(ComboTracker.PillRim >= 4f, "the pill keeps a visible gold rim");
            Expect(ComboTracker.FirstCaption == "Combo! Two matches in a row.", "first-combo caption is the teaching line");
            Expect(ComboTracker.ShouldShowFirstCaption(false, 2), "the first 2x of a save shows the caption");
            Expect(ComboTracker.ShouldShowFirstCaption(false, 4), "a first streak past 2x still teaches once");
            Expect(!ComboTracker.ShouldShowFirstCaption(true, 2), "later combos skip the one-time caption");
            Expect(!ComboTracker.ShouldShowFirstCaption(false, 1), "a single clear does not show the caption");
            float x, y, w, h, cx, cy, cw, ch;
            ComboTracker.CalloutLayout(402f, 874f, 59f, ComboTracker.DefaultTrayY, false, out x, out y, out w, out h);
            ComboTracker.CalloutLayout(402f, 874f, 59f, ComboTracker.DefaultTrayY, true, out cx, out cy, out cw, out ch);
            Expect(ch > h, "the first-combo caption adds height under the pill");
            Expect(cw >= w - 0.01f, "the caption keeps the pill width");
            Expect(cy - ch * 0.5f >= ComboTracker.DefaultTrayY + 64f, "caption stays above the holding tray");
        }

        public static void ComboWinTransitionCancelsPayoffs()
        {
            var combo = new ComboTracker();
            var machine = new PayoffMachine();
            var guard = new PayoffGuard();
            Expect(combo.NoteClear() == 1, "the first winning-lot clear starts the streak");
            combo.Tick(0.3f);
            Expect(combo.NoteClear() == 2 && combo.ShowCallout, "Level 9 combo can land on the winning match");
            int stamp = guard.Stamp();
            machine.BeginTrio();
            Expect(guard.Alive(stamp), "the combo payoff is live while the tray clear plays");
            int steps = 0;
            while (machine.Running && steps++ < 200) machine.Tick(0.02f);
            Expect(machine.Complete && !machine.LocksInput, "the winning trio payoff finishes without locking input");
            // Win transition: reset the streak, cancel the generation, finish the machine.
            combo.Reset();
            guard.Cancel();
            machine.Finish();
            Expect(combo.Streak == 0 && !combo.ShowCallout, "win clears the combo readout");
            Expect(!guard.Alive(stamp), "a stale combo/slide stamp is dead after the win teardown");
            Expect(guard.Alive(guard.Stamp()), "the new generation is the live one for the win ribbon");
            Expect(machine.Complete && !machine.LocksInput, "cancel never leaves the payoff machine hung");
            int mid = guard.Stamp();
            machine.BeginTrio();
            machine.Tick(0.05f);
            Expect(machine.Running, "a payoff can be mid-animation");
            guard.Cancel();
            machine.Finish();
            Expect(!guard.Alive(mid), "tearing the screen down mid-animation invalidates the old stamp");
            Expect(machine.Complete && !machine.LocksInput, "mid-animation cancel still releases the machine");
        }

        static Board Tiny(string lanes, string sides = null)
        {
            string sideJson = sides ?? "[]";
            string json = "{\"levels\":[{\"id\":\"t\",\"title\":\"T\",\"lanes\":" + lanes + ",\"sides\":" + sideJson + "}]}";
            return LevelJson.Parse(json)[0].Board;
        }

        static bool FrontHidden(Board board, int lane)
        {
            var slot = board.Lanes[lane].Cells[0];
            return !slot.Empty && !slot.Tunnel && slot.Car.Hidden;
        }

        static int HiddenCount(Board board)
        {
            int n = 0;
            BoardQuery.Each(board, delegate (Car car) { if (car.Hidden) n++; });
            return n;
        }

        static string Shape(Board board)
        {
            var sb = new System.Text.StringBuilder();
            for (int l = 0; l < board.Lanes.Count; l++)
            {
                var cells = board.Lanes[l].Cells;
                for (int c = 0; c < cells.Count; c++)
                {
                    var slot = cells[c];
                    if (slot.Tunnel) sb.Append('T').Append(slot.TunnelCount);
                    else if (slot.Empty) sb.Append('_');
                    else sb.Append(slot.Car.Hidden ? '?' : 'c');
                }
                sb.Append('|');
            }
            return sb.ToString();
        }

        static CarFacing FacingAt(float degrees)
        {
            double rad = degrees * (System.Math.PI / 180.0);
            CarFacing facing;
            bool ok = EyeState.TryNearest((float)System.Math.Cos(rad), (float)System.Math.Sin(rad), out facing);
            if (!ok) throw new System.InvalidOperationException("no heading at " + degrees);
            return facing;
        }

        static void Expect(bool ok, string message)
        {
            if (!ok) throw new System.InvalidOperationException(message);
        }

        // Shuffle, Super Undo and Magnet on every level, at the start and after a few moves:
        // color totals (board + bar) stay whole sets, Super puts cars back, a failed booster leaves the board untouched.
        public static void BoostersOnEveryLevel(string json)
        {
            var rng = new System.Random(7);
            var defs = LevelJson.Parse(json);
            var taps = new List<Tap>(16);
            foreach (var def in defs)
            {
                for (int moves = 0; moves <= 4; moves += 2)
                {
                    var board = def.Board.Clone();
                    var history = new List<Board>();
                    for (int m = 0; m < moves && !board.Won && !board.Failed; m++)
                    {
                        taps.Clear();
                        ExitPath.Collect(board, taps);
                        if (taps.Count == 0) break;
                        BoardRules.Play(board, history, taps[rng.Next(taps.Count)]);
                    }
                    if (board.Won || board.Failed) continue;
                    string tag = "level " + def.Number + " after " + moves + ": ";
                    int[] before = Totals(board);

                    var sh = board.Clone();
                    if (BoosterKit.Shuffle(sh, rng))
                    {
                        int[] after = Totals(sh);
                        for (int i = 0; i < after.Length; i++)
                            Ensure(after[i] == before[i], tag + "shuffle changed color counts");
                        Ensure(BoardQuery.Total(sh) == BoardQuery.Total(board), tag + "shuffle changed car count");
                    }

                    var mg = board.Clone();
                    string key = BoardQuery.Key(mg);
                    if (BoosterKit.Magnet(mg))
                    {
                        Ensure(BoardQuery.Total(mg) == BoardQuery.Total(board) - MatchClear.Set, tag + "magnet did not pull exactly three");
                        int[] after = Totals(mg);
                        for (int i = 0; i < after.Length; i++)
                            Ensure(after[i] % MatchClear.Set == before[i] % MatchClear.Set, tag + "magnet broke a color set");
                        Ensure(!mg.Won || (BoardQuery.IsClear(mg) && mg.Bar.Count == 0), tag + "magnet won with cars left");
                    }
                    else Ensure(BoardQuery.Key(mg) == key, tag + "failed magnet changed the board");

                    var sp = board.Clone();
                    CarColor sc; int sb;
                    if (BoosterKit.Super(sp, null, out sc, out sb))
                    {
                        Ensure(BoardQuery.Total(sp) == BoardQuery.Total(board) - (MatchClear.Set - sb), tag + "super removed the wrong number of lot cars");
                        int[] after = Totals(sp);
                        for (int i = 0; i < after.Length; i++)
                            Ensure(after[i] % MatchClear.Set == before[i] % MatchClear.Set, tag + "super broke a color set");
                    }

                    if (history.Count > 0)
                    {
                        var hist = new List<Board>(history);
                        Board restored;
                        Ensure(BoosterKit.SuperUndo(hist, out restored), tag + "super refused");
                        int back = System.Math.Min(3, history.Count);
                        Ensure(hist.Count == history.Count - back, tag + "super dropped the wrong number of snapshots");
                        Ensure(BoardQuery.Total(restored) >= BoardQuery.Total(board), tag + "super did not return cars");
                    }
                }
            }
        }

        static int[] Totals(Board board)
        {
            var n = BoardQuery.Histogram(board);
            for (int i = 0; i < board.Bar.Count; i++) n[(int)board.Bar[i]]++;
            return n;
        }

        static void Ensure(bool ok, string message)
        {
            if (!ok) throw new System.InvalidOperationException(message);
        }

        // No two levels may share the same layout and colors.
        public static void LevelsAreUnique(string json)
        {
            var seen = new Dictionary<string, int>();
            foreach (var def in LevelJson.Parse(json))
            {
                string key = BoardQuery.Key(def.Board);
                int other;
                if (seen.TryGetValue(key, out other))
                    throw new System.InvalidOperationException("level " + def.Number + " repeats level " + other);
                seen[key] = def.Number;
            }
        }

        // Every booster is free exactly once, then costs its normal price; a fresh store (existing player) starts free.
        public static void EachBoosterOnceFree()
        {
            var store = new MemoryFlags();
            int[] costs = { Economy.UndoCost, Economy.ShuffleCost, Economy.SuperUndoCost, Economy.MagnetCost };
            for (int i = 0; i < FreeBoosters.Names.Length; i++)
            {
                string name = FreeBoosters.Names[i];
                int coins = 0;
                int charged = -1;
                System.Func<int, bool> spend = delegate (int c) { if (coins < c) return false; coins -= c; charged = c; return true; };
                Expect(FreeBoosters.IsFree(store, name), name + " starts free");
                Expect(FreeBoosters.Pay(store, name, costs[i], spend) && charged < 0, name + " first use is free with 0 coins");
                Expect(!FreeBoosters.IsFree(store, name), name + " free use is spent");
                Expect(!FreeBoosters.Pay(store, name, costs[i], spend), name + " second use needs coins");
                coins = costs[i];
                Expect(FreeBoosters.Pay(store, name, costs[i], spend) && charged == costs[i] && coins == 0, name + " then charges the normal price");
                Expect(FreeBoosters.Key(name).StartsWith("lotloop."), name + " key is under lotloop.*");
            }
        }

        // Car Match keeps parked cars where they are after a car leaves; the magnet does the same.
        public static void MagnetClosesLaneGaps()
        {
            var board = Tiny("[[\"teal\",\"coral\",\"amber\",\"teal\"],[\"coral\"],[\"coral\",\"amber\"]]");
            Expect(BoosterKit.Magnet(board), "magnet should find coral");
            var lane = board.Lanes[0].Cells;
            Expect(!lane[0].Empty && lane[0].Car.Color == CarColor.Teal, "front teal stays put");
            Expect(lane[1].Empty, "the pulled coral leaves an empty bay, like a normal send");
            Expect(!lane[2].Empty && lane[2].Car.Color == CarColor.Amber, "amber stays parked");
            Expect(!lane[3].Empty && lane[3].Car.Color == CarColor.Teal, "rear teal stays parked");
        }

        // Super clears a set: uses matching bar cars first, then lot cars, and never refills the lot.
        public static void SuperClearsASet()
        {
            var board = Tiny("[[\"coral\",\"teal\"],[\"amber\",\"teal\"],[\"teal\",\"amber\",\"amber\"]]");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 1, 0));
            int before = BoardQuery.Total(board);
            var pulled = new List<int[]>();
            CarColor color; int fromBar;
            Expect(BoosterKit.Super(board, pulled, out color, out fromBar), "super applies");
            Expect(color == CarColor.Amber || color == CarColor.Coral, "super picks a color waiting in the bar");
            Expect(BoardQuery.Total(board) == before - (MatchClear.Set - fromBar), "super only removes cars");
            Expect(MatchClear.Count(board.Bar, color) == 0, "the bar car of that color is used up");
            var lone = Tiny("[[\"coral\",\"teal\"]]");
            CarColor c2; int b2;
            Expect(!BoosterKit.Super(lone, null, out c2, out b2), "no set possible, super refuses");
        }

        public static List<Board> LevelsForGapCheck = new List<Board>();

        // A box blocks its lane until a car from a neighboring cell is cleared in a match; then its car shows.
        public static void MysteryBoxBreaksNextToAMatch()
        {
            var board = Tiny("[[\"coral\",\"box:teal\",\"teal\"],[\"coral\",\"amber\"],[\"coral\",\"teal\"],[\"amber\",\"amber\"]]");
            Expect(!ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 1)), "a box can't be tapped");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(board.Lanes[0].Cells[1].Box, "one coral in the bar is not a clear");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 1, 0));
            var m = BoardRules.Play(board, null, new Tap(TapKind.Lane, 2, 0));
            Expect(m.Matched, "three coral clear");
            Expect(!board.Lanes[0].Cells[1].Box, "the box next to the cleared coral broke");
            Expect(ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 1)), "the revealed teal can leave");
            var far = Tiny("[[\"coral\"],[\"coral\"],[\"coral\"],[\"amber\",\"amber\",\"box:lime\"]]");
            for (int i = 0; i < 3; i++) BoardRules.Play(far, null, new Tap(TapKind.Lane, i, 0));
            Expect(far.Lanes[3].Cells[2].Box, "a box away from the match stays shut");
            Expect(LotSolve.Search(Tiny("[[\"coral\",\"box:teal\",\"teal\"],[\"coral\",\"teal\"],[\"coral\"]]")).Outlook == LotSolve.Outlook.Winnable, "the solver opens boxes");
        }

        // Level 2 photo: teal sits behind a coral, and the stalls beside it are empty.
        // It may slide sideways and then forward. It may not back out the top.
        public static void SidewaysExitWhenTheNextStallIsOpen()
        {
            var board = Tiny("[[\"coral\",\"teal\"],[\"-\",\"-\"],[\"-\",\"-\"]]");
            var teal = new Tap(TapKind.Lane, 0, 1);
            Expect(ExitPath.IsLegal(board, teal), "teal can reach the bar through the open stall");
            Expect(EyeState.IsOpen(board, teal), "that teal is drawn awake");
            Expect(ExitPath.IsLegal(board, new Tap(TapKind.Lane, 0, 0)), "the coral in front can still leave");
            var route = new List<DriveStep>();
            Expect(ExitPath.TryRoute(board, 0, 1, route) && route.Count >= 2, "the drive has a route");
            int prev = 99;
            bool side = false;
            for (int i = 0; i < route.Count; i++)
            {
                if (route[i].Cell < 0) continue;
                Expect(route[i].Cell <= prev, "the route never backs up");
                prev = route[i].Cell;
                if (route[i].Lane == 1) side = true;
            }
            Expect(side, "the route uses the empty neighboring stall");
            Expect(route[route.Count - 1].Cell < 0, "the route leaves toward the bar");
            Expect(!ExitPath.ExitsBack(board, teal), "it does not leave out the back");
            var bag = Tiny("[[\"coral\",\"?teal\"],[\"-\",\"-\"]]");
            Expect(!ExitPath.IsLegal(bag, new Tap(TapKind.Lane, 0, 1)), "a bagged car does not take the sideways path");
        }

        // Open road behind the car would reach the bar only by driving up first. That stays illegal.
        public static void BackwardPathStaysBlocked()
        {
            var board = Tiny("[[\"coral\",\"teal\",\"-\"],[\"-\",\"lime\",\"-\"],[\"-\",\"-\",\"-\"]]");
            var car = new Tap(TapKind.Lane, 0, 1);
            Expect(board.Lanes[0].Cells[2].Empty, "the cell behind the teal is empty");
            Expect(!ExitPath.IsLegal(board, car), "the teal still cannot leave");
            Expect(!EyeState.IsOpen(board, car), "and it stays asleep");
            Expect(!ExitPath.TryRoute(board, 0, 1, null), "no forward route");
            Expect(!ExitPath.ExitsBack(board, car), "the back is not an exit");
            var walled = Tiny("[[\"coral\",\"teal\",\"amber\"],[\"lime\",\"lime\",\"lime\"]]");
            Expect(!ExitPath.IsLegal(walled, new Tap(TapKind.Lane, 0, 2)), "a boxed-in back car stays blocked");
        }

        public static void Level1TutorialMatchesThreeThenReleases(string json)
        {
            var level = LevelJson.Parse(json)[0];
            Expect(level.Number == 1, "level 1");
            var store = new MemoryFlags();
            var board = level.Board.Clone();
            HiddenReveal.Sweep(board);
            var world = new CoachWorld { Level = 1, Board = board };
            var cue = LotCoach.Cue(store, world);
            Expect(cue.Lesson == CoachLesson.MatchThree && cue.LockCars && cue.HasCar, "level 1 points at a car");
            Expect(cue.Car.Kind == TapKind.Lane && cue.Car.Index == 0 && cue.Car.Cell == 0, "the first point is the front coral");
            Expect(!LotCoach.Allows(cue, new Tap(TapKind.Lane, 1, 0)), "the other lane is not tappable yet");
            for (int step = 0; step < 3; step++)
            {
                cue = LotCoach.Cue(store, world);
                Expect(cue.LockCars && cue.HasCar, "step " + step + " still guides");
                Expect(LotCoach.Allows(cue, cue.Car), "the pointed car can be tapped");
                var move = BoardRules.Play(board, null, cue.Car);
                Expect(move.Accepted, "guided tap " + step + " plays");
                world.Board = board;
                world.Moves = step + 1;
                if (step < 2) Expect(!move.Matched, "the match waits for the third coral");
                else Expect(move.Matched, "the third coral clears");
            }
            LotCoach.Complete(store, CoachLesson.MatchThree);
            cue = LotCoach.Cue(store, world);
            Expect(cue.Lesson == CoachLesson.None, "the lesson is finished");
            Expect(LotCoach.Allows(cue, new Tap(TapKind.Lane, 1, 0)), "the lot is free");
            var again = LotCoach.Cue(store, new CoachWorld { Level = 1, Board = level.Board.Clone() });
            Expect(again.Lesson == CoachLesson.None, "a later visit does not replay it");
        }

        public static void CoachLessonsTriggerOnTheirLevels()
        {
            var store = new MemoryFlags();
            var covered = Tiny("[[\"coral\",\"?teal\",\"amber\"],[\"coral\",\"amber\",\"teal\"],[\"teal\",\"coral\",\"amber\"]]");
            var covWorld = new CoachWorld { Level = LotCoach.CoveredLevel, Board = covered, Moves = 0 };
            var covCue = LotCoach.Cue(store, covWorld);
            Expect(covCue.Lesson == CoachLesson.Covered && covCue.Car.Index == 0 && covCue.Car.Cell == 0, "level 4 points at the car in front of the tarp first");
            LotCoach.Complete(store, CoachLesson.Covered);
            var hint = LotCoach.Hint(store, covWorld);
            Expect(hint.Hint == CoachHint.Mystery && hint.Spot.Cell == 1, "level 4 points out the covered car with a hint");
            Expect(LotCoach.Cue(store, covWorld).Lesson == CoachLesson.None, "the covered car itself is not a forced tap");
            LotCoach.CompleteHint(store, CoachHint.Mystery);
            Expect(LotCoach.Hint(store, covWorld).Hint == CoachHint.None, "the hint shows once");

            var side = Tiny("[[\"coral\",\"teal\"],[\"teal\",\"teal\"],[\"amber\",\"amber\"]]", "[{\"lane\":0,\"at\":0,\"cars\":[\"coral\",\"coral\",\"amber\"]}]");
            var cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.SideLevel, Board = side, CanShuffle = true, CanMagnet = true });
            Expect(cue.Lesson == CoachLesson.SideBlock && cue.LockCars && cue.HasSide && cue.Side.Kind == TapKind.Side, "a closed side lot lights the car holding it shut, together with the lot");
            Expect(cue.Car.Kind == TapKind.Lane && cue.Car.Index == 0 && cue.Car.Cell == 0 && LotCoach.Allows(cue, cue.Car) && !LotCoach.Allows(cue, new Tap(TapKind.Lane, 1, 0)), "only the blocking car takes the tap");
            Expect(LotCoach.Caption(CoachLesson.SideBlock).Length > 0 && LotCoach.Caption(CoachLesson.SideBlock) != LotCoach.Caption(CoachLesson.SideLot), "both side-lot lessons have their own line");
            Expect(LotCoach.Hint(store, new CoachWorld { Level = LotCoach.SideLevel, Board = side }).Hint == CoachHint.SideLot, "a closed side lot gets a look-here hint");
            Expect(LotCoach.Caption(CoachLesson.Shuffle) != LotCoach.HintLabel(CoachHint.SideLot), "shuffle's line is not the side-lot hint");
            var stillClosed = side.Clone();
            LotCoach.Complete(store, CoachLesson.SideBlock);
            LotCoach.CompleteHint(store, CoachHint.SideLot);
            Expect(LotCoach.Cue(store, new CoachWorld { Level = LotCoach.SideLevel, Board = stillClosed, CanShuffle = true }).Lesson == CoachLesson.Shuffle, "shuffle follows once the side-lot hint has been seen");
            BoardRules.Play(side, null, new Tap(TapKind.Lane, 0, 0));
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.SideLevel, Board = side, CanShuffle = true, CanMagnet = true });
            Expect(cue.Lesson == CoachLesson.SideLot && cue.Car.Kind == TapKind.Side && cue.LockCars, "an open side lot is a forced lesson before shuffle");
            Expect(!LotCoach.Allows(cue, new Tap(TapKind.Lane, 1, 0)), "other cars are blocked during the lesson");
            Expect(!LotCoach.AllowsBooster(cue, "Shuffle"), "boosters are blocked during a car lesson");
            LotCoach.Complete(store, CoachLesson.SideLot);
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.ShuffleLevel, Board = side, CanShuffle = true });
            Expect(cue.Lesson == CoachLesson.Shuffle && cue.Booster == "Shuffle", "shuffle follows the side-lot intro");

            var tube = Tiny("[[\"tunnel:coral,coral,coral\",\"teal\",\"teal\"],[\"teal\"]]");
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.GarageLevel, Board = tube, CanShuffle = true });
            Expect(cue.Lesson == CoachLesson.Garage && cue.Car.Cell == 0, "level 6 spotlights the garage");

            var plain = Tiny("[[\"coral\",\"teal\"],[\"teal\",\"coral\"]]");
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.UndoLevel, Board = plain, Moves = 1 });
            Expect(cue.Lesson == CoachLesson.Undo && cue.Booster == "Undo", "undo appears once a move exists on level 3");
            Expect(cue.LockCars && !LotCoach.Allows(cue, new Tap(TapKind.Lane, 0, 0)) && LotCoach.AllowsBooster(cue, "Undo"), "the undo lesson is forced");
            var paid = new MemoryFlags();
            paid.Set(FreeBoosters.Key("Undo"));
            Expect(LotCoach.Cue(paid, new CoachWorld { Level = LotCoach.UndoLevel, Board = plain, Moves = 1 }).Lesson == CoachLesson.None, "no forced booster lesson once its free use is gone");
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.UndoLevel, Board = plain, Moves = 0 });
            Expect(cue.Lesson == CoachLesson.None, "undo waits until it is useful");

            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.MagnetLevel, Board = plain, CanMagnet = true, CanShuffle = false });
            Expect(cue.Lesson == CoachLesson.Magnet && cue.Booster == "Magnet", "magnet appears on level 7");
            LotCoach.Complete(store, CoachLesson.Shuffle);
            LotCoach.Complete(store, CoachLesson.Magnet);
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.SuperLevel, Board = plain, CanSuper = true, CanShuffle = true, CanMagnet = true });
            Expect(cue.Lesson == CoachLesson.Super && cue.Booster == "Super", "super appears on level 9 after earlier lessons");
            cue = LotCoach.Cue(store, new CoachWorld { Level = LotCoach.SuperLevel, Board = plain, CanSuper = true });
            Expect(cue.Lesson == CoachLesson.Super, "super stays the lesson");
            Expect(LotCoach.Key(CoachLesson.ParkStrip) == "lotloop.coach.parkstrip", "park 3 cars has its own one-time flag");
            var failed = Tiny("[[\"coral\"],[\"teal\"],[\"amber\"],[\"lime\"],[\"violet\"],[\"coral\"],[\"teal\",\"amber\"]]");
            for (int i = 0; i < 7; i++)
                BoardRules.Play(failed, null, new Tap(TapKind.Lane, i, 0));
            cue = LotCoach.Cue(store, new CoachWorld { Level = 12, Board = failed, Moves = 7 });
            Expect(cue.Lesson != CoachLesson.ParkStrip, "the park glove is on the fail button, not the lot");
        }

        public static void EarlyLevelsStayOnTheFrontRow(string json)
        {
            var levels = LevelJson.Parse(json);
            Expect(levels.Count >= 9, "early ramp");
            var taps = new List<Tap>();
            for (int i = 0; i < 9; i++)
            {
                var board = levels[i].Board.Clone();
                HiddenReveal.Sweep(board);
                ExitPath.Collect(board, taps);
                Expect(taps.Count > 0, levels[i].Id + " has an opening");
                for (int t = 0; t < taps.Count; t++)
                {
                    if (taps[t].Kind != TapKind.Lane) continue;
                    Expect(taps[t].Cell == 0, levels[i].Id + " opening tap is not on the front row");
                }
            }
            var tunnel = levels[5].Board.Clone();
            BoardRules.Play(tunnel, null, new Tap(TapKind.Lane, 1, 0));
            Expect(!ExitPath.IsLegal(tunnel, new Tap(TapKind.Lane, 0, 1)), "clearing the short lane does not free the car behind the tunnel");
        }

        public static void GloveStaysInsidePortraitScreens()
        {
            // Canvas sizes from the 1080x1920 scaler (match 0.5 on tall phones, match height on iPad).
            CheckGlove("iPhone 18 Pro", 976.6f, 2123.3f);
            CheckGlove("iPad A16", 1334.2f, 1920f);
            CheckGlove("Samsung", 978.3f, 2119.6f);
        }

        static void CheckGlove(string name, float width, float height)
        {
            float glove = LotCoach.GloveUnits;
            var min = new UnityFreeVec(-width * 0.5f, -height * 0.5f);
            var max = new UnityFreeVec(width * 0.5f, height * 0.5f);
            UnityFreeVec[] targets =
            {
                new UnityFreeVec(min.X + 70f, max.Y - 80f),
                new UnityFreeVec(max.X - 70f, min.Y + 120f),
                new UnityFreeVec(0f, 0f),
                new UnityFreeVec(min.X + 40f, min.Y + 40f)
            };
            for (int i = 0; i < targets.Length; i++)
            {
                UnityFreeVec center;
                float deg;
                LotCoach.PlaceGlove(targets[i], glove, min, max, 12f, out center, out deg);
                float half = glove * 0.5f;
                Expect(center.X - half >= min.X - 0.5f && center.X + half <= max.X + 0.5f, name + " glove x " + i);
                Expect(center.Y - half >= min.Y - 0.5f && center.Y + half <= max.Y + 0.5f, name + " glove y " + i);
                float dx = center.X - targets[i].X;
                float dy = center.Y - targets[i].Y;
                Expect(dx * dx + dy * dy <= glove * glove, name + " glove still reaches the car " + i);
            }
        }

        public static void TapTargetsClearThe44PtBar()
        {
            // Points per canvas unit on the tightest of the three portrait canvases (Samsung).
            const float SamsungPt = 0.3680f;
            const float IphonePt = 0.4116f;
            const float IpadPt = 0.6146f;
            Expect(LotCoach.MinTapUnits * SamsungPt >= 44f, "44pt on Samsung");
            Expect(LotCoach.MinTapUnits * IphonePt >= 44f, "44pt on iPhone 18 Pro");
            Expect(LotCoach.MinTapUnits * IpadPt >= 44f, "44pt on iPad");
        }

        public static void UsaPlaneFliesOncePerLocalDay()
        {
            var morning = new System.DateTime(2026, 10, 29, 8, 0, 0);
            var night = new System.DateTime(2026, 10, 29, 23, 30, 0);
            var next = new System.DateTime(2026, 10, 30, 0, 5, 0);
            string today = UsaPlaneDay.Stamp(morning);
            Expect(today == "2026-10-29" && UsaPlaneDay.Stamp(night) == today, "stamp is the local calendar day");
            Expect(UsaPlaneDay.Stamp(next) == "2026-10-30", "the next local day");
            string stored = "";
            Expect(UsaPlaneDay.TryBegin(stored, today, false, out stored) && stored == today, "the first win of the day flies");
            string again;
            Expect(!UsaPlaneDay.TryBegin(stored, UsaPlaneDay.Stamp(night), false, out again) && again == stored, "a later win the same day does not fly");
            Expect(UsaPlaneDay.TryBegin(stored, UsaPlaneDay.Stamp(next), false, out again) && again == "2026-10-30", "the next day flies again");
            Expect(!UsaPlaneDay.MayStart("2026-10-29", "", false), "an empty day does not fly");
        }

        // L11's right lane is one stall shorter, so its closed-end gate sits a row lower.
        // That mark is the hard wall at the back of the short lane. Cars do not leave through it.
        public static void Level11ShorterLaneGateIsNotAnExit(string json)
        {
            var level = LevelJson.Parse(json)[10];
            Expect(level.Number == 11, "level 11");
            var board = level.Board;
            Expect(board.Lanes.Count >= 2, "two lanes");
            int left = board.Lanes[0].Cells.Count;
            int right = board.Lanes[1].Cells.Count;
            Expect(left == right + 1, "the right lane ends one stall sooner (" + left + " vs " + right + ")");
            var back = new Tap(TapKind.Lane, 1, right - 1);
            Expect(!ExitPath.IsLegal(board, back), "the car against the lower gate cannot leave through it");
            Expect(!ExitPath.ExitsBack(board, back), "the lower gate is not an exit");
            Expect(ExitPath.IsLegal(board, new Tap(TapKind.Lane, 1, 0)), "the right lane still exits at its mouth");
        }

        public static void DrivewayLiftDropsThenRises()
        {
            Expect(DrivewayLift.Seconds >= 0.6f && DrivewayLift.Seconds <= 0.9f, "the lift takes 0.6-0.9s");
            // start + Seconds is not a full Seconds of elapsed float time, so the
            // settled sample steps past the nominal end the way the next frame does.
            float start = 10f;
            float sinking = start + DrivewayLift.Seconds * 0.2f;
            float rising = start + DrivewayLift.Seconds * 0.7f;
            float settled = start + DrivewayLift.Seconds + 0.05f;
            float sinkU = DrivewayLift.Along(start, sinking);
            float riseU = DrivewayLift.Along(start, rising);
            float doneU = DrivewayLift.Along(start, settled);
            Expect(DrivewayLift.Locked(start, sinking) && DrivewayLift.Dropping(sinkU), "the lane stays locked while the empty deck sinks");
            Expect(DrivewayLift.Locked(start, rising) && !DrivewayLift.Dropping(riseU), "the lane stays locked while the new deck rises");
            Expect(!DrivewayLift.Locked(start, settled) && doneU >= 1f, "the lane unlocks once the deck has settled");
            Expect(DrivewayLift.DeckOffset(sinkU, 100f) < -20f
                && DrivewayLift.DeckOffset(riseU, 100f) > DrivewayLift.DeckOffset(sinkU, 100f)
                && DrivewayLift.DeckOffset(doneU, 100f) > -1f, "the deck sinks, rises, and is home when it unlocks");
            Expect(DrivewayLift.Badge(3, 1, sinkU) == 3 && DrivewayLift.Badge(3, 1, riseU) == 3 && DrivewayLift.Badge(3, 1, doneU) == 1, "the badge ticks down on arrival");
            Expect(DrivewayLift.FinalWave(0) && !DrivewayLift.FinalWave(1), "the last wave is the one that empties the queue");
            // Two spots, three queued cars: the first opening brings two up and leaves one below.
            var board = Tiny("[[\"coral\",\"teal\"],[\"amber\",\"amber\"],[\"coral\",\"teal\"]]",
                null);
            board.Garages.Add(new Garage { Lane = 1 });
            board.Garages[0].Cells.Add(0);
            board.Garages[0].Cells.Add(1);
            board.Garages[0].Queue.Add(new Car { Color = CarColor.Lime });
            board.Garages[0].Queue.Add(new Car { Color = CarColor.Lime });
            board.Garages[0].Queue.Add(new Car { Color = CarColor.Lime });
            Expect(board.Garages[0].Queue.Count == 3, "three cars wait below");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 1, 0));
            Expect(board.Garages[0].Queue.Count == 3, "one empty spot does not open the lift");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 1, 1));
            Expect(board.Garages[0].Opens == 1 && board.Garages[0].Queue.Count == 1, "two cars rise and one stays below");
            Expect(!board.Lanes[1].Cells[0].Car.Hidden && board.Lanes[1].Cells[0].Car.Color == CarColor.Lime, "the front arrival is uncovered");
            Expect(board.Lanes[1].Cells[1].Car.Hidden, "the car behind it stays in the crate");
        }

        public static void SideLotsSitOutsideTheLot(string json)
        {
            var levels = LevelJson.Parse(json);
            for (int i = 0; i < levels.Count; i++)
            {
                var board = levels[i].Board;
                int lanes = board.Lanes.Count;
                int left = 0, right = 0;
                for (int s = 0; s < board.Sides.Count; s++)
                {
                    int lane = board.Sides[s].Lane;
                    Expect(lane >= 0 && lane < lanes, levels[i].Id + " side lane");
                    int depth = board.Lanes[lane].Cells.Count;
                    Expect(board.Sides[s].Cell >= 0 && board.Sides[s].Cell < depth, levels[i].Id + " side cell");
                    bool onLeft = lane * 2 < lanes;
                    int ordinal = onLeft ? left++ : right++;
                    float index = SideLotLayout.CenterIndex(lanes, lane, ordinal);
                    Expect(index < -0.1f || index > lanes - 0.1f, levels[i].Id + " side overlaps a lane");
                    float pitch = 100f;
                    float sideX = SideLotLayout.CenterX(0f, pitch, index);
                    for (int l = 0; l < lanes; l++)
                    {
                        var stall = new SideLotLayout.Rect { X = l * pitch, Y = board.Sides[s].Cell * pitch, W = 90f, H = 90f };
                        var bay = new SideLotLayout.Rect { X = sideX, Y = board.Sides[s].Cell * pitch, W = 90f, H = 90f };
                        Expect(!SideLotLayout.Hits(stall, bay), levels[i].Id + " bay hits stall " + l);
                        int n = board.Lanes[l].Cells.Count;
                        var gate = new SideLotLayout.Rect { X = l * pitch, Y = (n - 0.5f) * pitch + 40f, W = 90f, H = 56f };
                        Expect(!SideLotLayout.Hits(gate, bay), levels[i].Id + " bay hits gate " + l);
                    }
                }
            }
            // L20's old draw put a lane-2 bay on top of lane 3. The edge rule does not.
            float l20 = SideLotLayout.CenterIndex(4, 2, 0);
            Expect(l20 >= 4f, "a right-hand bay clears the last lane");
        }

        public static void UndergroundLiftIsTaughtOnItsLevel(string json)
        {
            int n = LotCoach.UndergroundLevel;
            var levels = LevelJson.Parse(json);
            var level = levels[n - 1];
            Expect(level.Board.Garages.Count > 0, "level " + n + " has the lift");
            for (int i = 0; i < n - 1; i++)
                Expect(levels[i].Board.Garages.Count == 0, levels[i].Id + " (L" + (i + 1) + ") shows a lift before it is taught on L" + n);
            var store = new MemoryFlags();
            var board = level.Board.Clone();
            var cue = LotCoach.Cue(store, new CoachWorld { Level = n, Board = board, CanShuffle = true });
            Expect(cue.Lesson == CoachLesson.Underground && cue.HasCar && cue.LockCars, "the glove introduces the lift as a forced tap");
            Expect(ExitPath.IsLegal(board, cue.Car), "the forced lift tap can be played");
            Expect(cue.Car.Index == board.Garages[0].Lane, "the glove is on the lift's lane");
            Expect(board.Garages[0].Queue.Count == 3, "the badge starts at the cars still below");
            // Inspector b20: step 2 pointed at the empty front stall. It must sit on the car above it.
            BoardRules.Play(board, null, cue.Car);
            var step2 = LotCoach.Cue(store, new CoachWorld { Level = n, Board = board, CanShuffle = true });
            Expect(step2.Lesson == CoachLesson.Underground && step2.HasCar, "step 2 still guides the lift");
            var slot = board.Lanes[step2.Car.Index].Cells[step2.Car.Cell];
            Expect(!slot.Empty, "step 2 points at a car, not an empty stall");
            Expect(ExitPath.IsLegal(board, step2.Car), "step 2's car can leave");
        }

        // A4: every forced lesson has a short caption; L1 says exactly "Match 3 of the same color".
        public static void EveryLessonHasACaption()
        {
            Expect(LotCoach.Caption(CoachLesson.MatchThree) == "Match 3 of the same color", "L1 caption");
            foreach (CoachLesson lesson in System.Enum.GetValues(typeof(CoachLesson)))
            {
                if (lesson == CoachLesson.None) continue;
                string c = LotCoach.Caption(lesson);
                Expect(!string.IsNullOrEmpty(c), lesson + " has no caption");
                Expect(c.Length <= 64, lesson + " caption is too long for one line: " + c);
            }
        }

        // A3: L4 points at the front car first, then the tarp hint follows.
        public static void Level4PointsAtTheFrontCarFirst(string json)
        {
            var level = LevelJson.Parse(json)[LotCoach.CoveredLevel - 1];
            var store = new MemoryFlags();
            LotCoach.Complete(store, CoachLesson.MatchThree);
            var board = level.Board.Clone();
            var world = new CoachWorld { Level = LotCoach.CoveredLevel, Board = board };
            var cue = LotCoach.Cue(store, world);
            Expect(cue.Lesson == CoachLesson.Covered && cue.HasCar && cue.LockCars, "L4 opens with a forced tap");
            var behind = board.Lanes[cue.Car.Index].Cells[cue.Car.Cell + 1];
            Expect(!behind.Empty && behind.Car.Hidden, "the glove is on the car in front of the tarp");
            Expect(LotCoach.Hint(store, world).Hint == CoachHint.Mystery, "the tarp hint is ready behind it");
            BoardRules.Play(board, null, cue.Car);
            Expect(!board.Lanes[cue.Car.Index].Cells[cue.Car.Cell + 1].Car.Hidden, "moving it lifts the tarp");
            LotCoach.Complete(store, CoachLesson.Covered);
            Expect(LotCoach.Cue(store, world).Lesson != CoachLesson.Covered, "the lesson runs once");
        }

        // C3 + A5: boosters appear only from their own lesson level, each with a one-line lesson.
        public static void BoostersArriveWithTheirLessons()
        {
            var store = new MemoryFlags();
            foreach (var name in FreeBoosters.Names)
            {
                Expect(!LotCoach.BoosterShown(store, name, 1) && !LotCoach.BoosterShown(store, name, 2), name + " is hidden during the first lessons");
                int at = LotCoach.BoosterLevel(name);
                Expect(at >= 3, name + " arrives after the match-three lesson");
                Expect(LotCoach.BoosterShown(store, name, at), name + " shows on its lesson level");
                Expect(LotCoach.Caption(LotCoach.BoosterLesson(name)).Length > 0, name + " has a first-time line");
            }
            LotCoach.Complete(store, CoachLesson.Magnet);
            Expect(LotCoach.BoosterShown(store, "Magnet", 1), "a learned booster stays visible on replays");
        }

        // B2: the dotted way out stops at the first car in the way.
        public static void BlockedPathStopsAtTheBlocker()
        {
            var board = Tiny("[[\"coral\",\"teal\",\"amber\"],[\"teal\"]]");
            var open = new List<int>();
            int lane, blocker;
            Expect(BlockedPath.Find(board, new Tap(TapKind.Lane, 0, 2), open, out lane, out blocker), "a back car is blocked");
            Expect(lane == 0 && blocker == 1 && open.Count == 0, "teal blocks amber right away");
            BoardRules.Play(board, null, new Tap(TapKind.Lane, 0, 0));
            Expect(BlockedPath.Find(board, new Tap(TapKind.Lane, 0, 2), open, out lane, out blocker), "still blocked by teal");
            Expect(blocker == 1 && open.Count == 0, "blocker is the teal");
            var side = Tiny("[[\"coral\",\"teal\"],[\"teal\",\"teal\"],[\"amber\",\"amber\"]]", "[{\"lane\":0,\"at\":0,\"cars\":[\"coral\",\"coral\",\"amber\"]}]");
            Expect(BlockedPath.Find(side, new Tap(TapKind.Side, 0, 0), open, out lane, out blocker) && blocker == 0, "a side lot is blocked by its own lane mouth");
        }

        // C2: one fixed, visible paint reward around Level 10. No randomness anywhere.
        public static void PaintSkinIsAFixedVisibleGoal()
        {
            PaintSkins.Reward next;
            Expect(PaintSkins.TryNext(0, out next) && next.Level >= 8 && next.Level <= 12, "first paint unlocks around level 10");
            Expect(PaintSkins.Progress(4, next) == "4/" + next.Level + " levels", "progress reads X/10 levels");
            Expect(!PaintSkins.Unlocked(next.Level - 1, next.Id) && PaintSkins.Unlocked(next.Level, next.Id), "unlocks exactly on its level");
            var store = new MemoryFlags();
            Expect(PaintSkins.Worn(store, next.Level, next.Id), "worn once unlocked");
            store.Set(PaintSkins.OffKey(next.Id));
            Expect(!PaintSkins.Worn(store, next.Level, next.Id), "Settings can switch it off");
            Expect(BuildStamp.FromFile("23|1a2b3c4d5e") == "Build 23 \u00b7 1a2b3c4", "build stamp format");
            Expect(BuildStamp.FromFile(null) == "Build dev \u00b7 local", "editor stamp");
        }

        // B1: one friendly bait level after the lessons. Grabbing the obvious pair loses; the lot is
        // still winnable; a kid gets caught sometimes but nearly always wins within three tries.
        public static void BaitLevelIsFriendly(string json)
        {
            var levels = LevelJson.Parse(json);
            int count = 0;
            foreach (var d in levels)
            {
                if (!d.Bait) continue;
                count++;
                Expect(d.Number > LotCoach.SuperLevel && d.Number < 20, d.Id + " bait sits after the lessons, before L20");
                var taps = new List<Tap>();
                var b = d.Board.Clone();
                ExitPath.Collect(b, taps);
                Expect(taps.Count <= 3, d.Id + " bait opens with at most 3 choices");
                Expect(LotSolve.Search(d.Board, 100000).Outlook == LotSolve.Outlook.Winnable, d.Id + " bait is winnable");
                Expect(!GreedyWins(d.Board), d.Id + " grabbing the obvious car every time should not win");
                var r = KidSim.Play(d);
                Expect(r.StuckRate >= 0.15f && r.StuckRate <= 0.75f, d.Id + " bait first-try stuck " + r.StuckRate.ToString("0.00"));
                Expect(r.WinRate >= 0.9f, d.Id + " bait is won within 3 tries " + r.WinRate.ToString("0.00"));
            }
            Expect(count == 1, "exactly one bait level, found " + count);
        }

        // Grab-the-obvious: the car whose color already waits most in the bar, else the first open car.
        public static bool GreedyWins(Board start)
        {
            var b = start.Clone();
            HiddenReveal.Sweep(b);
            var taps = new List<Tap>();
            int guard = 0;
            while (!b.Won && !b.Failed && guard++ < 400)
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
            return b.Won || BoardQuery.IsClear(b);
        }

        // D2: two-fork levels have a tidy line, and a kid usually wins messier (so the star means something).
        public static void TwoForkLevelsHaveATidyRoute(string json)
        {
            int forks = 0;
            foreach (var d in LevelJson.Parse(json))
            {
                if (d.TidyPeak <= 0) continue;
                forks++;
                Expect(d.Number <= 30, d.Id + " forks are an early-level idea");
                Expect(TidyRoute.CanWinWithin(d.Board, d.TidyPeak), d.Id + " has no win with at most " + d.TidyPeak + " cars waiting");
                var r = KidSim.Play(d);
                Expect(r.AvgPeak >= d.TidyPeak + 0.4f, d.Id + " kid-sim already wins tidy (peak " + r.AvgPeak.ToString("0.0") + "), not a fork");
                Expect(r.WinRate >= 0.95f, d.Id + " the easy route still wins");
            }
            Expect(forks >= 3, "need at least 3 two-fork levels, found " + forks);
            Expect(TidyStar.Earned(3, 3, false) && !TidyStar.Earned(3, 4, false) && !TidyStar.Earned(3, 2, true) && !TidyStar.Earned(0, 1, false), "star rule");
        }

        // D3 + B3: one idea per level; new tiles arrive one at a time on their lesson level;
        // early levels cap the opening choices; dense early levels need an idea of their own.
        public static void OneIdeaPerLevel(string json)
        {
            var levels = LevelJson.Parse(json);
            var flags = LevelIdeas.Flags(levels);
            Expect(flags.Count == 0, "untagged or idea-less dense levels: " + string.Join("; ", flags.ToArray()));
            var firstSeen = new Dictionary<string, int>();
            var taps = new List<Tap>();
            foreach (var d in levels)
            {
                int fresh = 0;
                foreach (var tile in LevelIdeas.TilesIn(d.Board))
                {
                    if (firstSeen.ContainsKey(tile)) continue;
                    firstSeen[tile] = d.Number;
                    fresh++;
                    Expect(d.Idea == tile, d.Id + " (L" + d.Number + ") introduces " + tile + " but is tagged " + d.Idea);
                }
                Expect(fresh <= 1, d.Id + " (L" + d.Number + ") introduces " + fresh + " new tiles at once");
                if (d.Number <= LevelIdeas.EarlyLevels)
                {
                    var b = d.Board.Clone();
                    ExitPath.Collect(b, taps);
                    Expect(taps.Count <= LevelIdeas.EarlyChoiceCap, d.Id + " opens with " + taps.Count + " choices (cap " + LevelIdeas.EarlyChoiceCap + ")");
                }
            }
            Expect(firstSeen.ContainsKey("covered") && firstSeen["covered"] == LotCoach.CoveredLevel, "covered cars first appear on their lesson level");
            Expect(firstSeen.ContainsKey("side-lot") && firstSeen["side-lot"] == LotCoach.SideLevel, "side lots first appear on their lesson level");
            Expect(firstSeen.ContainsKey("tunnel") && firstSeen["tunnel"] == LotCoach.GarageLevel, "tunnels first appear on their lesson level");
            Expect(firstSeen.ContainsKey("lift") && firstSeen["lift"] == LotCoach.UndergroundLevel, "the lift first appears on its lesson level");
        }

        // C1, validated with the kid-sim (D1): through L50, the level before each new tile and the
        // new-tile level itself are easy, and every kid-sim spike is followed by a breather (half its score or less).
        public const float EasyScore = 10f;
        public const float SpikeScore = 25f;

        public static void SawtoothCurve(string json)
        {
            var levels = LevelJson.Parse(json);
            int upto = levels.Count < 50 ? levels.Count : 50;
            var score = new float[upto];
            for (int i = 0; i < upto; i++) score[i] = KidSim.Play(levels[i]).Score;
            var firstSeen = new HashSet<string>();
            for (int i = 0; i < upto; i++)
            {
                foreach (var tile in LevelIdeas.TilesIn(levels[i].Board))
                {
                    if (!firstSeen.Add(tile)) continue;
                    Expect(score[i] <= EasyScore, levels[i].Id + " (L" + (i + 1) + ") teaches " + tile + " but kid-sim score is " + score[i].ToString("0"));
                    if (i > 0)
                        Expect(score[i - 1] <= EasyScore, levels[i - 1].Id + " (L" + i + ") should be easy before the " + tile + " intro, kid-sim score " + score[i - 1].ToString("0"));
                }
                if (score[i] < SpikeScore || i + 1 >= upto) continue;
                Expect(score[i + 1] <= score[i] * 0.5f, "L" + (i + 1) + " kid-sim spike (" + score[i].ToString("0") + ") needs a breather after it, L" + (i + 2) + " scores " + score[i + 1].ToString("0"));
            }
        }


        public static void DifficultyCurveRises(string json)
        {
            var levels = LevelJson.Parse(json);
            var scores = new List<float>(levels.Count);
            for (int i = 0; i < levels.Count; i++)
                scores.Add(Difficulty.Measure(levels[i].Board).Value);
            Difficulty.AssertRising(scores, delegate (bool ok, string message) { Expect(ok, message); });
            for (int i = 0; i < levels.Count; i++)
            {
                if (!levels[i].SuperHard) continue;
                if (i > 0)
                    Expect(scores[i] > scores[i - 1], levels[i].Id + " should outscore the level before it");
                if (i + 1 < levels.Count)
                    Expect(scores[i] > scores[i + 1], levels[i].Id + " should outscore the level after it");
            }
        }

        public static void InterstitialPlanChecks()
        {
            Expect(!InterstitialPlan.Due(9, 3, false, true, false, -1f), "before level 10");
            Expect(!InterstitialPlan.Due(12, 2, false, true, false, -1f), "not every win");
            Expect(InterstitialPlan.Due(12, 3, false, true, false, -1f), "every third win from level 10");
            Expect(InterstitialPlan.Due(30, 6, false, true, false, 90f), "the cooldown has elapsed");
            Expect(!InterstitialPlan.Due(12, 3, true, true, false, -1f), "VIP skips interstitials");
            Expect(!InterstitialPlan.Due(12, 3, false, false, false, -1f), "no unit id is a no-op");
            Expect(!InterstitialPlan.Due(12, 3, false, true, true, -1f), "not during the tutorial");
            Expect(!InterstitialPlan.Due(12, 3, false, true, false, 10f), "not within 90s of a rewarded ad");
            Expect(!RewardedPlan.CoinOffer(LotCoach.SuperLevel, -1f), "no video offer during the lessons");
            Expect(RewardedPlan.CoinOffer(LotCoach.SuperLevel + 1, -1f), "an optional offer after the lessons");
            Expect(!RewardedPlan.CoinOffer(30, 60f), "offers stay infrequent");
        }

        public static void SuperHardLevelsEarnTheLabel(string json)
        {
            foreach (var level in LevelJson.Parse(json))
            {
                if (!level.SuperHard) continue;
                var board = level.Board;
                var hist = BoardQuery.Histogram(board);
                int colors = 0;
                for (int c = 0; c < hist.Length; c++) if (hist[c] > 0) colors++;
                bool covered = BoardQuery.HasHidden(board);
                bool garage = board.Garages.Count > 0;
                bool side = board.Sides.Count > 0;
                bool tunnel = BoardQuery.HasTunnel(board);
                int mechanics = (covered ? 1 : 0) + (garage ? 1 : 0) + (side ? 1 : 0) + (tunnel ? 1 : 0);
                Expect(colors >= 4, level.Id + " super hard needs at least 4 colors, has " + colors);
                Expect(mechanics >= 2, level.Id + " super hard needs two of covered/garage/side/tunnel");
                Expect(BoardQuery.Total(board) >= 18, level.Id + " super hard is too small");
            }
        }

        public static void SuperHardEveryTenth(string json)
        {
            foreach (var d in LevelJson.Parse(json))
                Expect(d.SuperHard == (d.Number % 10 == 0), "level " + d.Number + " super hard flag");
            Expect(Economy.WinPayFor(true) == 100 && Economy.WinPayFor(false) == 20, "super hard pays 100, others 20");
        }
    }
}
