using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch
{
    // Nov 10 batch (Inspector b20 follow-ups + Sharpening Rounds 4-6). Kept in its own file so the
    // main screen code stays readable. Nothing here shakes the screen or pulses a scale.
    public sealed partial class CarMatchApp
    {
        // ---- A6: no glove while cars are still driving in or a lift is moving. ----
        bool _introRunning;

        bool CoachWaits()
        {
            return _introRunning || _liftMoving;
        }

        // ---- A1: lot width from the real screen, minus the side safe-area inset. ----
        // The canvas rect can still be the 1080 reference on the first layout. The scaler formula
        // from Screen size is the visible width; a smaller laid-out rect (letterbox) wins.
        float UsableHalfWidth()
        {
            float fromScreen = 0f;
            if (Screen.width > 8 && Screen.height > 8)
            {
                float cw, ch;
                PortraitFit.CanvasSize(Screen.width, Screen.height, out cw, out ch);
                fromScreen = cw * 0.5f;
            }
            float fromRect = 0f;
            var srt = _screen as RectTransform;
            if (srt != null && srt.rect.width > 10f) fromRect = srt.rect.width * 0.5f;
            float half = 540f;
            if (fromScreen > 10f) half = fromScreen;
            if (fromRect > 10f && fromRect < half) half = fromRect;
            float inset = 0f;
            if (Screen.width > 0)
            {
                var sa = Screen.safeArea;
                float px = Mathf.Max(sa.xMin, Screen.width - sa.xMax);
                inset = px / Screen.width * half * 2f;
            }
            return Mathf.Max(160f, half - inset);
        }

        Rect VisibleRect(Rect fallback)
        {
            float halfW = UsableHalfWidth();
            float halfH = fallback.height > 10f ? fallback.height * 0.5f : 960f;
            if (Screen.width > 8 && Screen.height > 8)
            {
                float cw, ch;
                PortraitFit.CanvasSize(Screen.width, Screen.height, out cw, out ch);
                if (halfH < ch * 0.5f) halfH = ch * 0.5f;
            }
            return new Rect(-halfW, -halfH, halfW * 2f, halfH * 2f);
        }

        // Side-lot cars get a hit box at least as big as the 44pt rule, a bit larger than the art.
        void SideHitArea(RectTransform car, Vector2 size)
        {
            float w = Mathf.Max(size.x * 1.25f, LotCoach.MinTapUnits);
            float h = Mathf.Max(size.y * 1.25f, LotCoach.MinTapUnits);
            var hit = Place(car, "Hit", Vector2.zero, new Vector2(w, h));
            var img = hit.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            hit.SetAsFirstSibling();
        }

        // ---- A4: one short caption under the level title while a forced lesson runs. ----
        void DrawCaption(string caption)
        {
            if (string.IsNullOrEmpty(caption)) return;
            float y = _level != null && _level.SuperHard ? 560f : 650f;
            float w = Mathf.Min(UsableHalfWidth() * 2f - 48f, 30f * caption.Length + 120f);
            var pill = Place(_screen, "CoachCaption", new Vector2(0f, y), new Vector2(w, 92f));
            var img = pill.gameObject.AddComponent<Image>();
            img.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.12f, 0.16f, 0.30f, 0.94f);
            img.raycastTarget = false;
            var text = AddText(pill, caption, 42, Cream, TextAnchor.MiddleCenter);
            text.font = ChunkyFont();
            text.raycastTarget = false;
            UiKit.FitFont(text, w - 40f, 42, 28);
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
            pill.gameObject.AddComponent<FadeInGroup>();
        }

        sealed class FadeInGroup : MonoBehaviour
        {
            float _t;
            CanvasGroup _g;
            void Awake() { _g = GetComponent<CanvasGroup>(); }
            void Update()
            {
                if (_g == null || _g.alpha >= 1f) return;
                _t += Time.unscaledDeltaTime;
                _g.alpha = Mathf.Clamp01(_t / 0.25f);
            }
        }

        // ---- B1: the friendly bait level. Undo is free there; a soft hint after a stumble. ----
        // 0 = nothing, 1 = stuck (point at Undo), 2 = just undid (try another car), until the next tap.
        int _baitPhase;

        bool BaitLevel { get { return _level != null && _level.Bait; } }

        void NoteBaitMove(MoveResult move)
        {
            if (!BaitLevel || _board == null) return;
            if (_baitPhase == 2) _baitPhase = 0;
            if (move.Won || _board.Won) { _baitPhase = 0; return; }
            if (move.Failed) return;
            if (LotSolve.Search(_board, 20000).Outlook == LotSolve.Outlook.Stuck)
            {
                _baitPhase = 1;
                PrefsFlags.Shared.Set(LotCoach.BaitHintKey);
            }
        }

        void NoteBaitUndo()
        {
            if (!BaitLevel) return;
            _baitPhase = _baitPhase == 1 ? 2 : 0;
        }

        void DrawBaitHint(Rect screen)
        {
            if (!BaitLevel || _baitPhase == 0) return;
            if (_baitPhase == 2)
            {
                DrawCaption("Try a different car first");
                return;
            }
            // Newest "BoosterUndo" that is still alive. ShowPlay can run twice in one frame (the dev shot does),
            // and a destroyed row stays in the hierarchy until the frame ends.
            var undo = LookAnchor.FindLive(_screen, "BoosterUndo");
            if (undo == null) { DrawCaption(LotCoach.BaitHint); return; }
            var root = Place(_screen, "LookHint", Vector2.zero, new Vector2(8f, 8f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            // Read the Undo button in the marker root's own space (world position -> InverseTransformPoint),
            // not its raw anchoredPosition, and keep following it so a late layout cannot strand the marker.
            Vector2 at, size;
            LookAnchor.Measure(root, undo, out at, out size);
            var glow = Place(root, "Glow", at, size * 1.35f);
            var gi = glow.gameObject.AddComponent<Image>();
            gi.sprite = UiArt.Get("glow") ?? SpriteKit.Round;
            gi.color = new Color(1f, 0.93f, 0.55f, 0.45f);
            gi.raycastTarget = false;
            float undoTop = at.y + size.y * 0.5f;
            float ceiling = _dockBarY - BarCarH * 0.5f * BarCarScale - 8f;
            float tipY;
            float baitShape = PortraitFit.BaitMarkerHeight(undoTop, ceiling, out tipY);
            float shape;
            var arrow = MountLookArrow(root, new Vector2(at.x, tipY), baitShape, out shape);
            var look = root.gameObject.AddComponent<LookHint>();
            look.Glow = gi;
            look.GlowRect = glow;
            look.Arrow = arrow;
            look.ArrowHome = arrow.anchoredPosition;
            look.ShapePx = shape;
            look.Group = group;
            look.Follow = undo;
            look.FollowSpace = root;
            look.TipGap = tipY - undoTop;
            look.GlowScale = 1.35f;
            look.ClampX = BaitClampX(shape);
#if UNITY_WEBGL || DEVELOPMENT_BUILD
            // Dev/WebGL review builds only: where the marker thinks Undo is, in both readings.
            Debug.Log("[LL-bait] frame=" + Time.frameCount + " undoAnchored=" + undo.anchoredPosition + " undoInRootSpace=" + at
                + " size=" + size + " tip=" + arrow.anchoredPosition + " shape=" + shape + " ceiling=" + ceiling
                + " parent=" + undo.parent.name
                + " screenRect=" + ((RectTransform)_screen).rect + " window=" + Screen.width + "x" + Screen.height
                + " dock=" + _dockBoosterY + "/" + _dockBoosterH + " barY=" + _dockBarY);
#endif
            DrawCaption(LotCoach.BaitHint);
        }

        // Same sideways limit MountLookArrow applies, so a followed tip stays on the glass too.
        Vector2 BaitClampX(float shape)
        {
            var vis = VisibleRect(new Rect(-540f, -960f, 1080f, 1920f));
            float hw = shape * (LookMarker.Width / LookMarker.Height) * 0.5f + 10f;
            float half = vis.width * 0.5f;
            return new Vector2(-half + hw, half - hw);
        }

        // Point of the marker sits on `tip`. X is pulled inside the visible screen.
        RectTransform MountLookArrow(RectTransform root, Vector2 tip, out float shape)
        {
            var vis = VisibleRect(new Rect(-540f, -960f, 1080f, 1920f));
            return MountLookArrow(root, tip, LookHint.MarkerHeight(vis.height, CoachGlove.Wide()), out shape);
        }

        RectTransform MountLookArrow(RectTransform root, Vector2 tip, float shapePx, out float shape)
        {
            var vis = VisibleRect(new Rect(-540f, -960f, 1080f, 1920f));
            shape = shapePx;
            float hw = shape * (LookMarker.Width / LookMarker.Height) * 0.5f + 10f;
            float half = vis.width * 0.5f;
            tip.x = Mathf.Clamp(tip.x, -half + hw, half - hw);
            var arrow = Place(root, "Arrow", tip, new Vector2(8f, 8f));
            var ai = arrow.gameObject.AddComponent<RawImage>();
            LookHint.Mount(arrow, ai, tip, shape);
            return arrow;
        }

        // ---- B2: blocked tap shows its way out, stopping red at the car in the way. ----
        // hold/instant: the review still (?shot=blocked) keeps the path up. A live tap uses the short hold.
        void BlockedTrail(Tap tap, float hold = 0.7f, bool instant = false)
        {
            if (_board == null || _flyLayer == null || _fly == null) return;
            var open = new List<int>();
            int lane, blocker;
            if (!BlockedPath.Find(_board, tap, open, out lane, out blocker)) return;
            var points = new List<Vector2>();
            if (tap.Kind == TapKind.Side) points.Add(SideCarAnchor(_board.Sides[tap.Index]));
            else points.Add(LaneAnchor(tap.Index, tap.Cell));
            for (int i = 0; i < open.Count; i++) points.Add(LaneAnchor(lane, open[i]));
            points.Add(LaneAnchor(lane, blocker));
            _fly.StartCoroutine(TrailFx(points, hold, instant));
        }

        IEnumerator TrailFx(List<Vector2> points, float hold, bool instant)
        {
            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += Vector2.Distance(points[i - 1], points[i]);
            var dots = new List<Image>();
            int n = Mathf.Clamp(Mathf.RoundToInt(total / 42f), 3, 9);
            for (int i = 1; i <= n; i++)
            {
                float u = 0.14f + 0.62f * (i / (float)(n + 1));
                dots.Add(TrailDotAt(AlongPath(points, u), 24f, new Color(1f, 1f, 1f, 0f)));
            }
            var stopAt = points[points.Count - 1];
            var halo = TrailDotAt(stopAt, 56f, new Color(1f, 0.97f, 0.90f, 0f));
            var stop = TrailDotAt(stopAt, 36f, new Color(0.92f, 0.16f, 0.18f, 0f));
            float t = 0f;
            float reveal = instant ? 0.01f : 0.16f;
            const float fade = 0.35f;
            if (hold < 0.2f) hold = 0.2f;
            while (t < reveal + hold + fade)
            {
                t += Time.unscaledDeltaTime;
                float fadeOut = 1f - Mathf.Clamp01((t - reveal - hold) / fade);
                for (int i = 0; i < dots.Count; i++)
                {
                    if (dots[i] == null) continue;
                    float born = reveal * i / Mathf.Max(1, dots.Count);
                    float a = Mathf.Clamp01((t - born) / 0.05f) * fadeOut;
                    var c = dots[i].color; c.a = a * 0.95f; dots[i].color = c;
                }
                float sa = Mathf.Clamp01((t - reveal * 0.4f) / 0.05f) * fadeOut;
                if (halo != null) { var c = halo.color; c.a = sa * 0.9f; halo.color = c; }
                if (stop != null) { var c = stop.color; c.a = sa; stop.color = c; }
                yield return null;
            }
            for (int i = 0; i < dots.Count; i++) if (dots[i] != null) Destroy(dots[i].gameObject);
            if (halo != null) Destroy(halo.gameObject);
            if (stop != null) Destroy(stop.gameObject);
        }

        static Vector2 AlongPath(List<Vector2> pts, float k)
        {
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Vector2.Distance(pts[i - 1], pts[i]);
            float want = Mathf.Clamp01(k) * total;
            for (int i = 1; i < pts.Count; i++)
            {
                float seg = Vector2.Distance(pts[i - 1], pts[i]);
                if (want <= seg || i == pts.Count - 1)
                    return Vector2.Lerp(pts[i - 1], pts[i], seg <= 0f ? 1f : Mathf.Clamp01(want / seg));
                want -= seg;
            }
            return pts[pts.Count - 1];
        }

        Image TrailDotAt(Vector2 pos, float size, Color color)
        {
            var rt = Place(_flyLayer, "BlockedTrail", pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteKit.Round;
            img.color = color;
            img.raycastTarget = false;
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.05f, 0.06f, 0.12f, 0.55f);
            ol.effectDistance = new Vector2(2f, -2f);
            return img;
        }

        // ---- D2: tidy bonus star on two-fork levels. ----
        int _peak;
        bool _usedBooster;

        void ResetTidy()
        {
            _peak = 0;
            _usedBooster = false;
            _baitPhase = 0;
        }

        void NotePeak()
        {
            if (_board != null && _board.Bar.Count > _peak) _peak = _board.Bar.Count;
        }

        void DrawTidyStar()
        {
            if (_level == null || _level.TidyPeak <= 0) return;
            bool earned = TidyStar.Earned(_level.TidyPeak, _peak, _usedBooster);
            if (earned) PrefsFlags.Shared.Set(TidyStar.Key(_level.Id));
            var safe = SafeLayer();
            var chip = Place(safe, "TidyStar", new Vector2(0f, -190f), new Vector2(760f, 88f));
            chip.anchorMin = chip.anchorMax = new Vector2(0.5f, 1f);
            chip.anchoredPosition = new Vector2(0f, -190f);
            var img = chip.gameObject.AddComponent<Image>();
            img.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            img.type = Image.Type.Sliced;
            img.color = earned ? new Color(0.20f, 0.16f, 0.06f, 0.92f) : new Color(0.10f, 0.12f, 0.22f, 0.88f);
            img.raycastTarget = false;
            var star = Place(chip, "Star", new Vector2(-330f, 0f), new Vector2(70f, 70f));
            var si = star.gameObject.AddComponent<RawImage>();
            si.texture = StarTex();
            si.color = earned ? new Color(1f, 0.82f, 0.25f, 1f) : new Color(0.55f, 0.58f, 0.66f, 1f);
            si.raycastTarget = false;
            string line = earned ? "Tidy parking! Bonus star" : TidyStar.Goal(_level.TidyPeak);
            var text = AddText(chip, line, 36, Cream, TextAnchor.MiddleCenter);
            text.font = ChunkyFont();
            text.rectTransform.offsetMin = new Vector2(70f, 0f);
            UiKit.FitFont(text, 640f, 36, 24);
        }

        static Texture2D _starTex;

        static Texture2D StarTex()
        {
            if (_starTex != null) return _starTex;
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[n * n];
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 0.47f : 0.20f;
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                poly[i] = new Vector2(0.5f + r * Mathf.Cos(a), 0.5f + r * Mathf.Sin(a));
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            if (Inside(poly, new Vector2((x + 0.25f + sx * 0.5f) / n, (y + 0.25f + sy * 0.5f) / n))) hits++;
                    byte a8 = (byte)(hits * 255 / 4);
                    px[y * n + x] = new Color32(255, 255, 255, a8);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _starTex = tex;
            return tex;
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    c = !c;
            return c;
        }

        // ---- C2: first paint reward. Placeholder stripes until Artist paints the real skin. ----
        int LevelsBeaten { get { return Purse.LevelIndex; } }

        bool StripesOn()
        {
            return PaintSkins.Worn(PrefsFlags.Shared, LevelsBeaten, "stripes");
        }

        void AddStripes(RectTransform car, Vector2 size)
        {
            if (!StripesOn()) return;
            var rt = Place(car, "Stripes", new Vector2(0f, size.y * 0.02f), new Vector2(size.x * 0.26f, size.y * 0.52f));
            var img = rt.gameObject.AddComponent<RawImage>();
            img.texture = PaintStripeTex();
            img.color = new Color(1f, 1f, 1f, 0.85f);
            img.raycastTarget = false;
        }

        static Texture2D _paintStripeTex;

        static Texture2D PaintStripeTex()
        {
            if (_paintStripeTex != null) return _paintStripeTex;
            const int w = 32, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool stripe = (x >= 4 && x < 12) || (x >= 20 && x < 28);
                    float edge = Mathf.Min(y, h - 1 - y) / 6f;
                    byte a = stripe ? (byte)(255 * Mathf.Clamp01(edge)) : (byte)0;
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _paintStripeTex = tex;
            return tex;
        }

        // Home: the next fixed reward and how close it is (Dec 9 rework): a card with a big preview of the
        // paint on its car, a padlock badge until it is earned, then "Racing Stripes" with "4/10 levels" and a
        // progress bar. The old tiny icon read as a pause symbol. Locked state comes from PaintSkins.Locked.
        void DrawSkinGoal()
        {
            PaintSkins.Reward next;
            int beaten = LevelsBeaten;
            bool earned = !PaintSkins.TryNext(beaten, out next);
            if (earned)
            {
                if (PaintSkins.Unlocked(beaten, "stripes") && !PrefsFlags.Shared.Get(PaintSkins.SeenKey("stripes")))
                {
                    PrefsFlags.Shared.Set(PaintSkins.SeenKey("stripes"));
                    Toast("New paint: Racing Stripes!");
                }
                next = PaintSkins.Track[PaintSkins.Track.Length - 1];
            }
            bool locked = PaintSkins.Locked(beaten, next.Id);
            // Below the Level button (bottom edge -598) and clear of the Settings button at the bottom left.
            var card = Place(_screen, "SkinGoal", new Vector2(20f, -728f), new Vector2(760f, 176f));
            var img = card.gameObject.AddComponent<Image>();
            img.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.10f, 0.13f, 0.26f, 0.92f);
            img.raycastTarget = false;
            // Preview tile: the car in a lit bay, big enough to read as a car at iPhone size.
            var tile = Place(card, "PreviewTile", new Vector2(-290f, 0f), new Vector2(150f, 150f));
            var tileImg = tile.gameObject.AddComponent<Image>();
            tileImg.sprite = SpriteKit.Round;
            tileImg.type = Image.Type.Sliced;
            tileImg.color = new Color(1f, 1f, 1f, 0.12f);
            tileImg.raycastTarget = false;
            var icon = Place(tile, "Car", new Vector2(0f, 2f), new Vector2(176f, 176f));
            var ci = icon.gameObject.AddComponent<Image>();
            ci.sprite = CarArt.For(CarColor.Coral, true);
            ci.preserveAspect = true;
            ci.color = locked ? new Color(0.88f, 0.88f, 0.92f, 1f) : Color.white;
            ci.raycastTarget = false;
            var stripes = Place(icon, "Stripes", new Vector2(0f, 2f * 176f / 86f), new Vector2(22f * 176f / 86f, 44f * 176f / 86f));
            var sr = stripes.gameObject.AddComponent<RawImage>();
            sr.texture = PaintStripeTex();
            sr.raycastTarget = false;
            if (locked) AddLockBadge(tile, new Vector2(52f, -52f), 66f);
            // Text: name on the left, progress on the right, bar underneath.
            var title = AddText(card, next.Name, 40, Cream, TextAnchor.MiddleLeft);
            title.font = ChunkyFont();
            title.rectTransform.offsetMin = new Vector2(205f, 78f);
            title.rectTransform.offsetMax = new Vector2(-30f, -22f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            string progress = earned ? "Unlocked" : PaintSkins.Progress(beaten, next);
            var count = AddText(card, progress, 36, new Color(0.98f, 0.82f, 0.38f, 1f), TextAnchor.MiddleRight);
            count.font = ChunkyFont();
            count.rectTransform.offsetMin = new Vector2(205f, 78f);
            count.rectTransform.offsetMax = new Vector2(-30f, -22f);
            count.horizontalOverflow = HorizontalWrapMode.Overflow;
            float k = Mathf.Clamp01(beaten / (float)next.Level);
            const float barW = 470f, barH = 20f, barX = 90f;
            var track = Place(card, "Track", new Vector2(barX, -34f), new Vector2(barW, barH));
            var ti = track.gameObject.AddComponent<Image>();
            ti.sprite = SpriteKit.Round;
            ti.type = Image.Type.Sliced;
            ti.color = new Color(1f, 1f, 1f, 0.22f);
            ti.raycastTarget = false;
            if (k > 0.01f)
            {
                float fw = Mathf.Max(barH, barW * k);
                var fill = Place(track, "Fill", new Vector2(-barW * 0.5f + fw * 0.5f, 0f), new Vector2(fw, barH));
                var fi = fill.gameObject.AddComponent<Image>();
                fi.sprite = SpriteKit.Round;
                fi.type = Image.Type.Sliced;
                fi.color = new Color(0.98f, 0.78f, 0.25f, 1f);
                fi.raycastTarget = false;
            }
        }

        // Round navy badge with a cream padlock; drawn from a generated texture so it needs no art file.
        static Texture2D _lockTex;

        static Texture2D LockTex()
        {
            if (_lockTex != null) return _lockTex;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float fx = (x + 0.5f) / n * 2f - 1f, fy = (y + 0.5f) / n * 2f - 1f;   // -1..1, y up
                    float disc = Mathf.Sqrt(fx * fx + fy * fy);
                    float aDisc = Mathf.Clamp01((0.96f - disc) * n * 0.5f);
                    float rim = Mathf.Clamp01((disc - 0.80f) * n * 0.5f);
                    // body: rounded rect centred a little low
                    float bx = Mathf.Abs(fx) - 0.30f, by = Mathf.Abs(fy + 0.12f) - 0.14f;
                    float body = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f)) + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.10f;
                    float aBody = Mathf.Clamp01(0.5f - body * n * 0.5f);
                    // shackle: upper half ring
                    float rx = fx, ry = fy - 0.16f;
                    float ring = Mathf.Abs(Mathf.Sqrt(rx * rx + ry * ry) - 0.26f) - 0.07f;
                    float aRing = ry > 0f ? Mathf.Clamp01(0.5f - ring * n * 0.5f) : 0f;
                    float legL = Mathf.Abs(fx + 0.26f) - 0.07f, legR = Mathf.Abs(fx - 0.26f) - 0.07f;
                    float legY = (fy > 0.02f && fy < 0.17f) ? 1f : 0f;
                    float aLegs = legY * Mathf.Clamp01(0.5f - Mathf.Min(legL, legR) * n * 0.5f);
                    float aLock = Mathf.Max(aBody, Mathf.Max(aRing, aLegs));
                    // keyhole
                    float kh = Mathf.Sqrt(fx * fx + (fy + 0.10f) * (fy + 0.10f)) - 0.07f;
                    float slot = Mathf.Abs(fx) - 0.035f;
                    float aKey = Mathf.Max(Mathf.Clamp01(0.5f - kh * n * 0.5f), (fy < -0.08f && fy > -0.26f) ? Mathf.Clamp01(0.5f - slot * n * 0.5f) : 0f);
                    Color navy = new Color(0.10f, 0.13f, 0.26f, 1f);
                    Color gold = new Color(0.98f, 0.78f, 0.25f, 1f);
                    Color cream = new Color(1f, 0.96f, 0.86f, 1f);
                    Color c = Color.Lerp(navy, gold, rim);
                    c = Color.Lerp(c, cream, aLock);
                    c = Color.Lerp(c, navy, aKey * aBody);
                    px[y * n + x] = (Color32)new Color(c.r, c.g, c.b, aDisc);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _lockTex = tex;
            return tex;
        }

        void AddLockBadge(RectTransform parent, Vector2 pos, float size)
        {
            var badge = Place(parent, "Lock", pos, new Vector2(size, size));
            var raw = badge.gameObject.AddComponent<RawImage>();
            raw.texture = LockTex();
            raw.raycastTarget = false;
        }

        // ---- A7: Settings (sound, paint, build stamp). No links out, nothing to buy. ----
        RectTransform _settings;

        void DrawSettingsButton()
        {
            var layer = Stretch(_screen, "SettingsLayer");
            layer.gameObject.AddComponent<SafeArea>();
            var gear = MakeButton(Vector2.zero, new Vector2(LotCoach.MinTapUnits, LotCoach.MinTapUnits), new Color(0.20f, 0.24f, 0.34f, 1f), "Settings", 26, OpenSettings, "pill", layer);
            gear.gameObject.name = "SettingsButton";
            var grt = (RectTransform)gear.transform;
            grt.anchorMin = grt.anchorMax = new Vector2(0f, 0f);
            grt.anchoredPosition = new Vector2(LotCoach.MinTapUnits * 0.5f + 24f, LotCoach.MinTapUnits * 0.5f + 24f);
        }

        static string _stamp;

        static string BuildStampText()
        {
            if (_stamp != null) return _stamp;
            var asset = Resources.Load<TextAsset>("build_stamp");
            _stamp = BuildStamp.FromFile(asset != null ? asset.text : null);
            return _stamp;
        }

        void OpenSettings()
        {
            if (_settings != null) return;
            var dim = Stretch(_screen, "Settings");
            var dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = new Color(0f, 0f, 0f, 0.55f);
            dimImage.raycastTarget = true;
            _settings = dim;
            bool skin = PaintSkins.Unlocked(LevelsBeaten, "stripes");
            float canvasW = 1080f;
            var screenRt = _screen as RectTransform;
            if (screenRt != null && screenRt.rect.width > 10f)
                canvasW = screenRt.rect.width;
            float panelH = SettingsLayout.PanelHeight(skin);
            float panelW = SettingsLayout.PanelWidth(canvasW);
            var panel = Place(dim, "Panel", new Vector2(0f, SettingsLayout.PanelCenterY), new Vector2(panelW, panelH));
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiArt.Get("pill") ?? SpriteKit.Round;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(0.16f, 0.22f, 0.42f, 0.98f);
            float top = panelH * 0.5f;
            var title = Place(panel, "Title", new Vector2(0f, top - 80f), new Vector2(panelW - 60f, 100f));
            var titleText = AddText(title, "Settings", 64, Cream, TextAnchor.MiddleCenter);
            titleText.font = ChunkyFont();
            var sound = SettingsLayout.SoundLocal(canvasW, skin);
            MakeButton(new Vector2(sound.X, sound.Y), new Vector2(sound.W, sound.H), new Color(0.2f, 0.4f, 0.8f, 1f),
                AudioManager.Muted ? "Sound: Off" : "Sound: On", 46, ToggleSound, "btn_blue", panel).gameObject.name = "SettingsSound";
            if (skin)
            {
                var stripes = SettingsLayout.StripesLocal(canvasW);
                MakeButton(new Vector2(stripes.X, stripes.Y), new Vector2(stripes.W, stripes.H), new Color(0.2f, 0.4f, 0.8f, 1f),
                    StripesOn() ? "Racing Stripes: On" : "Racing Stripes: Off", 42, ToggleStripes, "btn_blue", panel).gameObject.name = "SettingsStripes";
            }
            var privacy = SettingsLayout.PrivacyLocal(canvasW, skin);
            MakeButton(new Vector2(privacy.X, privacy.Y), new Vector2(privacy.W, privacy.H), new Color(0.2f, 0.4f, 0.8f, 1f),
                ParentalGate.PrivacyButton, 40, OpenPrivacyPolicy, "btn_blue", panel).gameObject.name = "SettingsPrivacy";
            var restore = SettingsLayout.RestoreLocal(canvasW, skin);
            MakeButton(new Vector2(restore.X, restore.Y), new Vector2(restore.W, restore.H), new Color(0.2f, 0.4f, 0.8f, 1f),
                ParentalGate.RestoreButton, 40, OpenRestorePurchases, "btn_blue", panel).gameObject.name = "SettingsRestore";
            var close = SettingsLayout.CloseLocal(canvasW, skin);
            MakeButton(new Vector2(close.X, close.Y), new Vector2(close.W, close.H), new Color(0.2f, 0.7f, 0.3f, 1f), "Close", 42, CloseSettings, "btn_green", panel).gameObject.name = "SettingsClose";
            var stampRect = SettingsLayout.StampLocal(canvasW, skin);
            var stamp = Place(panel, "BuildStamp", new Vector2(stampRect.X, stampRect.Y), new Vector2(stampRect.W, stampRect.H));
            var stampText = AddText(stamp, BuildStampText(), 30, new Color(0.85f, 0.88f, 0.95f, 0.85f), TextAnchor.MiddleCenter);
            stampText.raycastTarget = false;
            dim.SetAsLastSibling();
        }

        void CloseSettings()
        {
            CloseParentalGate();
            ClosePrivacyPanel();
            if (_settings != null) Destroy(_settings.gameObject);
            _settings = null;
        }

        void ToggleSound()
        {
            AudioManager.Muted = !AudioManager.Muted;
            CloseSettings();
            OpenSettings();
        }

        void ToggleStripes()
        {
            string key = PaintSkins.OffKey("stripes");
            PlayerPrefs.SetInt(key, StripesOn() ? 1 : 0);
            PlayerPrefs.Save();
            CloseSettings();
            OpenSettings();
        }
    }
}
