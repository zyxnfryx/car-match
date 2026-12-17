using UnityEngine;
using UnityEngine.UI;

namespace CarMatch
{
    // The Flock Five glove (docs/glove-standard.md), one helper for every Lot Loop lesson.
    // Fingertip pixel sits on the target (pivot = tip); the body trails away from it.
    // Tap cycle hover 0.56 / press 0.26 / lift 0.22 / pause 0.16 s; press widens 7% and squashes 12%
    // with the curled index pose; idle bob along the finger axis sin(t*2.35)*h*0.028*(1-dip);
    // fade in 0.18 s, fade out 0.16 s on a tap, back after 0.9 s if the step did not advance.
    public sealed class CoachGlove : MonoBehaviour
    {
        public const float TapHover = 0.56f, TapPress = 0.26f, TapLift = 0.22f, TapPause = 0.16f;
        public const float TapCycle = TapHover + TapPress + TapLift + TapPause;
        public const float FadeIn = 0.18f, FadeOut = 0.16f, ReturnSec = 0.9f;
        public const float HeightOfCanvas = 0.1311f, TabletScale = 0.80f;
        public const float Delay = 0.6f, Glide = 40f, GlideSec = 0.3f;

        RawImage _img;
        RectTransform _rt;
        Vector2 _target;
        float _h, _mirror = 1f, _born, _alpha, _fadeFrom, _tapAt = -1f;
        Vector2 _axis;
        float _glideBlend, _glideDown;
        int _step = -1;
        float _glide, _travel, _contactPixel;

        // canvasH: the screen rect height in canvas units. Wide: 0 on phones (9:16), 1 at iPad 3:4.
        public static float HeightFor(float canvasH, float wide)
        {
            return PortraitFit.GloveHeight(canvasH, wide);
        }

        public static float Wide()
        {
            return PortraitFit.Wide(Screen.width, Screen.height);
        }

        // Logical screen pixels at the reference phone and tablet widths.
        public static float UnitsPerPixel()
        {
            PortraitFit.CanvasSize(Screen.width, Screen.height, out float w, out _);
            float t = Mathf.InverseLerp(0f, PortraitFit.Wide(820f, 1180f), Wide());
            return w / Mathf.Lerp(402f, 820f, t);
        }

        // Places the glove with its fingertip on target. The body goes below the target, toward the
        // nearer screen edge. If that pose would leave the glass, the hand comes from the inside instead.
        // flip: no room below (e.g. the booster row) so the hand comes from above, finger down.
        public static CoachGlove Make(RectTransform parent, Vector2 target, float height, Rect screen, bool keepEyesClear = false, int sideFrom = 0, float contactPixel = 0f, bool fromBelow = false)
        {
            // Keep the Super glide and wrist out of the home indicator area, including
            // WebGL where the device inset may be reported as zero.
            var tex = GloveArt.Rest();
            float superDegrees = 35f, glideDown = 0f, blend = 0f;
            if (fromBelow)
            {
                var clip = new GameObject("SuperGloveClip", typeof(RectTransform));
                clip.layer = parent.gameObject.layer;
                var bounds = (RectTransform)clip.transform;
                bounds.SetParent(parent, false);
                bounds.anchorMin = Vector2.zero;
                bounds.anchorMax = Vector2.one;
                bounds.offsetMin = bounds.offsetMax = Vector2.zero;
                float bottom = Mathf.Max(34f * contactPixel, AspectFit.BottomInset(screen.height));
                PortraitFit.SuperPose(Wide(), height, contactPixel, out height, out superDegrees,
                    out float shiftX, out glideDown, out blend);
                target.x += shiftX;
                clip.AddComponent<RectMask2D>().padding = new Vector4(0f, bottom, 0f, 0f);
                parent = bounds;
            }
            var go = new GameObject("Glove", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(GloveArt.TipU, GloveArt.TipV);
            rt.sizeDelta = new Vector2(height * GloveArt.Aspect, height);
            rt.anchoredPosition = target;
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            var glove = go.AddComponent<CoachGlove>();
            glove._img = img;
            glove._rt = rt;
            glove._target = target;
            glove._h = height;
            glove._contactPixel = contactPixel;
            bool rightHalf = target.x > screen.center.x;
            bool flip = PortraitFit.GloveFlip(target.y, height, screen.yMin);
            // Dec 9: a hand coming from above would cover a car's eyes, so on cars the body always trails below the hood.
            if (keepEyesClear) flip = false;
            float deg = fromBelow ? superDegrees : sideFrom != 0 ? PortraitFit.SideDegrees(sideFrom > 0) : PortraitFit.GloveDegrees(rightHalf, flip);
            // Default: body toward the nearer side. If that crosses the glass, meet the target from inside.
            float prefer = fromBelow ? 1f : sideFrom != 0 ? -sideFrom : (rightHalf ? -1f : 1f);
            glove._mirror = PortraitFit.GloveMirror(target.x, height, GloveArt.Aspect, GloveArt.TipU, GloveArt.TipV, deg, screen.xMin + 8f, screen.xMax - 8f, prefer);
            rt.localRotation = Quaternion.Euler(0f, 0f, deg);
            float r = deg * Mathf.Deg2Rad;
            glove._axis = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)); // finger direction (toward the tip)
            // Inspector Dec 9: dim and caption first; the hand fades in at 0.6 s and glides 40 px to contact.
            glove._born = Time.unscaledTime + Delay;
            glove._glide = glove._travel = Glide * UnitsPerPixel();
            // Limit the diagonal approach to the space before Magnet.
            if (blend > 0f) glove._glide = glove._travel = Mathf.Min(glove._travel, 46f);
            glove._glideBlend = blend;
            glove._glideDown = glideDown;
            glove.Apply(0f, 0f);
            return glove;
        }

        // A valid tap on the target: fade out now; if the lesson is still on, the hand comes back.
        public void NoteTap()
        {
            _tapAt = Time.unscaledTime;
            _fadeFrom = _alpha;
        }

        public static float Dip(float t)
        {
            float c = Mathf.Repeat(t, TapCycle);
            if (c < TapHover) return 0f;
            c -= TapHover;
            if (c < TapPress) return Smooth(c / TapPress);
            c -= TapPress;
            if (c < TapLift) return 1f - Smooth(c / TapLift);
            return 0f;
        }

        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }

        void Update()
        {
            float now = Time.unscaledTime;
            float alpha;
            if (_tapAt >= 0f)
            {
                float tapAge = now - _tapAt;
                if (tapAge < FadeOut) alpha = Mathf.Lerp(_fadeFrom, 0f, tapAge / FadeOut);
                else if (tapAge < FadeOut + ReturnSec) alpha = 0f;
                else { _tapAt = -1f; _born = now; alpha = 0f; }
            }
            else alpha = Mathf.Clamp01((now - _born) / FadeIn);
            float since = now - _born;
            float dip = _tapAt >= 0f || since < GlideSec ? 0f : Dip(since - GlideSec);
            _glide = _travel * (1f - Smooth(since / GlideSec));
            Apply(dip, alpha);
        }

        void Apply(float dip, float alpha)
        {
            if (_img == null || _rt == null) return;
            _alpha = alpha;
            int step = Mathf.Clamp(Mathf.RoundToInt(dip * 3f), 0, 3);
            if (step != _step)
            {
                _step = step;
                _img.texture = GloveArt.Curl(step / 3f);
            }
            _img.color = new Color(1f, 1f, 1f, alpha);
            _rt.localScale = new Vector3(_mirror * (1f + 0.07f * dip), 1f - 0.12f * dip, 1f);
            float hover = Mathf.Clamp01((Time.unscaledTime - _born - GlideSec) / 0.15f) * (1f - dip);
            float wave = Mathf.Sin(Time.unscaledTime * 2.35f);
            // Narrow edge targets have only a few pixels of room, even on tablets.
            float retreat = _contactPixel > 0f ? (1f + wave) * _contactPixel : _h * (0.03f + 0.028f * wave);
            // Bob pokes along the finger axis; at rest the tip hovers just off the target.
            Vector2 offset = _axis * (retreat * hover + _glide);
            if (_glideBlend > 0f && _glide > 0f)
                offset.y = Mathf.Lerp(offset.y, _glideDown * (_glide / _travel), _glideBlend);
            _rt.anchoredPosition = _target - offset;
        }
    }

    // "Look here" (Oct 29): for things that cannot be tapped yet. A soft glow, a gently bobbing
    // arrow (~1.2 s eased hover) and a short label. Never takes a tap, never locks anything.
    public sealed class LookHint : MonoBehaviour
    {
        public Image Glow;
        public RectTransform Arrow;
        public Vector2 ArrowHome;
        public float ShapePx = LookMarker.Height;
        public CanvasGroup Group;
        // Optional: keep the marker on a live UI element (e.g. the Undo button). Re-read every frame in
        // Space's own coordinates, so a layout that settles after the hint is built cannot strand it.
        public RectTransform Follow, FollowSpace, GlowRect;
        public float TipGap = 12f, GlowScale = 1.35f;
        public Vector2 ClampX = new Vector2(float.NegativeInfinity, float.PositiveInfinity);
        float _born;

        void Start() { _born = Time.unscaledTime; }

        void Update()
        {
            float t = Time.unscaledTime - _born;
            if (Group != null) Group.alpha = Mathf.Clamp01(t / 0.25f);
            if (Glow != null)
            {
                var c = Glow.color;
                c.a = 0.30f + 0.25f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 1.6f));
                Glow.color = c;
            }
            if (Follow != null && FollowSpace != null && Follow.gameObject.activeInHierarchy)
            {
                Vector2 at, size;
                LookAnchor.Measure(FollowSpace, Follow, out at, out size);
                if (GlowRect != null)
                {
                    GlowRect.anchoredPosition = at;
                    GlowRect.sizeDelta = size * GlowScale;
                }
                var tip = at + new Vector2(0f, size.y * 0.5f + TipGap);
                tip.x = Mathf.Clamp(tip.x, ClampX.x, ClampX.y);
                ArrowHome = tip;
            }
            if (Arrow != null)
            {
                float k = ShapePx / LookMarker.Height;
                Arrow.anchoredPosition = ArrowHome + new Vector2(0f, LookMarker.Bob(t, k));
            }
        }

        public static float MarkerHeight(float canvasH, float wide)
        {
            float h = CoachGlove.HeightFor(canvasH, wide) * (LookMarker.Height / 94.4f);
            if (h < 72f) h = 72f;
            if (h > 110f) h = 110f;
            return h;
        }

        // Texture is supersampled. Pad (design px) around the 26x34 shape holds the outline.
        public const float TexPad = 4f;
        public const int ArrowScale = 8;

        public static float TipV
        {
            get
            {
                float th = (LookMarker.Height + TexPad * 2f) * ArrowScale;
                float tip = (TexPad - LookMarker.Outline) * ArrowScale;
                return tip / th;
            }
        }

        // Pivot sits on the outline's point. shapePx is the flat-top-to-tip height in canvas units.
        public static void Mount(RectTransform arrow, RawImage image, Vector2 tip, float shapePx)
        {
            var tex = ArrowTex();
            image.texture = tex;
            image.raycastTarget = false;
            float shapeTex = LookMarker.Height * ArrowScale;
            float displayH = shapePx * (tex.height / shapeTex);
            float displayW = displayH * (tex.width / (float)tex.height);
            arrow.pivot = new Vector2(0.5f, TipV);
            arrow.sizeDelta = new Vector2(displayW, displayH);
            arrow.anchoredPosition = tip;
        }

        static Texture2D _arrow;

        // Solid flat-top, pointed-bottom marker. Same shape, colors and rim as Flock Five's CoachArrowAt.
        public static Texture2D ArrowTex()
        {
            if (_arrow != null) return _arrow;
            int pad = (int)(TexPad * ArrowScale);
            int bh = (int)(LookMarker.Height * ArrowScale);
            int w = (int)(LookMarker.Width * ArrowScale) + pad * 2, h = bh + pad * 2;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "LookMarker"
            };
            var px = new Color32[w * h];
            var fill = new Color32(LookMarker.GoldR, LookMarker.GoldG, LookMarker.GoldB, 255);
            var ink = new Color32(LookMarker.InkR, LookMarker.InkG, LookMarker.InkB, 235);
            float originTop = h - pad;
            float cx = w * 0.5f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float down = (originTop - (y + 0.5f)) / ArrowScale;
                    float dx = Mathf.Abs(x + 0.5f - cx) / ArrowScale;
                    int region = LookMarker.Region(down, dx, 1f, LookMarker.Outline);
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (region == 2) c = fill;
                    else if (region == 1)
                    {
                        float edge = EdgeFade(down, dx);
                        c = new Color32(ink.r, ink.g, ink.b, (byte)(ink.a * edge));
                    }
                    px[y * w + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _arrow = tex;
            return tex;
        }

        // 1 inside the rim, fading across the outer design-pixel so the edge is not stair-stepped.
        static float EdgeFade(float down, float dx)
        {
            const float band = 0.45f;
            float hw = LookMarker.OuterHalf(down, 1f, LookMarker.Outline);
            float over = dx - (hw - band);
            if (over <= 0f) return 1f;
            if (over >= band) return 0f;
            return 1f - over / band;
        }
    }

    // Destroys a runtime texture with the object that uses it (the tutorial spotlight is rebuilt on every redraw).
    public sealed class OwnsTexture : MonoBehaviour
    {
        public Texture2D Tex;
        void OnDestroy() { if (Tex != null) Destroy(Tex); }
    }
}
