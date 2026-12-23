using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarMatch
{
    // Match-3, booster, and win payoff choreography. Position, rotation, and alpha
    // only: no screen shake and no scale pulse on cars, the board, or the camera.
    public static class PayoffEffects
    {
        public static Color Paint(CarColor color)
        {
            switch (color)
            {
                case CarColor.Coral: return new Color(0.96f, 0.42f, 0.38f, 1f);
                case CarColor.Amber: return new Color(0.98f, 0.72f, 0.22f, 1f);
                case CarColor.Lime: return new Color(0.55f, 0.86f, 0.28f, 1f);
                case CarColor.Teal: return new Color(0.22f, 0.78f, 0.74f, 1f);
                case CarColor.Violet: return new Color(0.68f, 0.46f, 0.92f, 1f);
                case CarColor.Rose: return new Color(0.94f, 0.48f, 0.62f, 1f);
                case CarColor.Sky: return new Color(0.38f, 0.68f, 0.98f, 1f);
                default: return new Color(0.98f, 0.84f, 0.28f, 1f);
            }
        }

        static bool Live(PayoffGuard guard, int stamp)
        {
            return guard == null || guard.Alive(stamp);
        }

        public static RectTransform Place(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            if (parent == null) return null;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        static Image Graphic(RectTransform rt, Sprite sprite, Color color)
        {
            if (rt == null) return null;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : SpriteKit.Round;
            img.color = color;
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        static Sprite Glow()
        {
            return UiArt.Get("glow") ?? UiArt.Get("sparkle") ?? SpriteKit.Round;
        }

        static Sprite Smoke()
        {
            return UiArt.Get("glow") ?? SpriteKit.Round;
        }

        public static void ExhaustPuff(Transform parent, Vector2 pos, Color tint, float life)
        {
            if (parent == null) return;
            var rt = Place(parent, "Exhaust", pos, new Vector2(28f, 28f));
            if (rt == null) return;
            var c = tint;
            c.a = 0.55f;
            Graphic(rt, Smoke(), c);
            var puff = rt.gameObject.AddComponent<Puff>();
            puff.Life = life;
            puff.Grow = 1.6f;
            puff.Velocity = new Vector2(Random.Range(-18f, 18f), Random.Range(-40f, -8f));
        }

        public static void PaintDust(Transform parent, Vector2 pos, Color paint)
        {
            if (parent == null) return;
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                var rt = Place(parent, "PaintDust", pos, new Vector2(40f, 40f));
                if (rt == null) return;
                var c = paint;
                c.a = 0.95f;
                Graphic(rt, Glow(), c);
                var puff = rt.gameObject.AddComponent<Puff>();
                float a = i / (float)n * Mathf.PI * 2f + 0.2f;
                float swirl = 160f + (i % 3) * 40f;
                puff.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a) + 0.25f) * swirl;
                puff.Life = 0.5f;
                puff.Grow = 1.35f;
            }
            var core = Place(parent, "PaintSwirl", pos, new Vector2(72f, 72f));
            if (core == null) return;
            var coreC = paint;
            coreC.a = 0.85f;
            Graphic(core, Glow(), coreC);
            var corePuff = core.gameObject.AddComponent<Puff>();
            corePuff.Life = 0.38f;
            corePuff.Grow = 1.2f;
        }

        public static void ConfettiBurst(Transform parent, Vector2 origin, Color paint, int count)
        {
            if (parent == null) return;
            if (count < 6) count = 6;
            var confetti = UiArt.Get("confetti");
            for (int i = 0; i < count; i++)
            {
                var rt = Place(parent, "PayoffConfetti", origin, new Vector2(14f, 24f));
                if (rt == null) return;
                Color c = (i % 3 == 0) ? paint : LotBit(i);
                c.a = 0.95f;
                var img = Graphic(rt, confetti != null ? confetti : SpriteKit.Round, c);
                if (img == null) return;
                img.preserveAspect = false;
                var puff = rt.gameObject.AddComponent<Puff>();
                float a = i / (float)count * Mathf.PI * 2f + 0.2f;
                puff.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a) + 0.35f) * (180f + (i % 5) * 40f);
                puff.Life = 0.48f;
                puff.Grow = 0.35f;
            }
        }

        static Color LotBit(int i)
        {
            Color[] cols =
            {
                new Color(1f, 0.36f, 0.42f), new Color(1f, 0.82f, 0.25f), new Color(0.35f, 0.82f, 0.45f),
                new Color(0.30f, 0.62f, 1f), new Color(0.75f, 0.45f, 1f), new Color(0.20f, 0.85f, 0.82f)
            };
            return cols[i % cols.Length];
        }

        public static void HeadlightFlash(Transform parent, Vector2 pos, Vector2 size)
        {
            if (parent == null) return;
            float w = size.x * 0.18f;
            float y = pos.y + size.y * 0.28f;
            for (int s = -1; s <= 1; s += 2)
            {
                var rt = Place(parent, "Headlight", new Vector2(pos.x + s * size.x * 0.22f, y), new Vector2(w, w));
                if (rt == null) return;
                Graphic(rt, Glow(), new Color(1f, 0.98f, 0.82f, 0.95f));
                var puff = rt.gameObject.AddComponent<Puff>();
                puff.Life = 0.14f;
                puff.Grow = 0.8f;
            }
        }

        public static IEnumerator TrioPayoff(Transform parent, List<Vector2> spots, CarColor color,
            Vector2 carSize, int streak, PayoffMachine machine)
        {
            return TrioPayoff(parent, spots, color, carSize, streak, machine, null, 0);
        }

        public static IEnumerator TrioPayoff(Transform parent, List<Vector2> spots, CarColor color,
            Vector2 carSize, int streak, PayoffMachine machine, PayoffGuard guard, int stamp)
        {
            if (parent == null || !Live(guard, stamp)) yield break;
            if (machine != null) machine.BeginTrio();
            var paint = Paint(color);
            var cars = new List<RectTransform>();
            var images = new List<Image>();
            var homes = new List<Vector2>();
            int n = spots != null ? spots.Count : 0;
            for (int i = 0; i < n; i++)
            {
                var rt = Place(parent, "TrioCar", spots[i], carSize);
                if (rt == null) continue;
                var img = Graphic(rt, CarArt.For(color, true), Color.white);
                cars.Add(rt);
                images.Add(img);
                homes.Add(spots[i]);
            }

            float t = 0f;
            while (t < PayoffMachine.HeadlightSec)
            {
                if (parent == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                if (machine != null) machine.Tick(Time.unscaledDeltaTime);
                if (t <= Time.unscaledDeltaTime + 0.0001f)
                {
                    for (int i = 0; i < cars.Count; i++)
                        HeadlightFlash(parent, homes[i], carSize);
                }
                yield return null;
                if (parent == null || !Live(guard, stamp)) yield break;
            }

            if (parent == null || !Live(guard, stamp)) yield break;
            int bits = ComboTracker.ConfettiCount(streak);
            for (int i = 0; i < homes.Count; i++)
            {
                ConfettiBurst(parent, homes[i], paint, bits);
                ExhaustPuff(parent, homes[i] + new Vector2(0f, -carSize.y * 0.42f), new Color(0.82f, 0.84f, 0.88f, 1f), 0.4f);
            }

            t = 0f;
            while (t < PayoffMachine.BurstSec)
            {
                if (parent == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                if (machine != null) machine.Tick(Time.unscaledDeltaTime);
                yield return null;
                if (parent == null || !Live(guard, stamp)) yield break;
            }

            t = 0f;
            float trail = 0f;
            while (t < PayoffMachine.ZipSec)
            {
                if (parent == null || !Live(guard, stamp)) yield break;
                float dt = Time.unscaledDeltaTime;
                t += dt;
                trail += dt;
                if (machine != null) machine.Tick(dt);
                float u = Mathf.Clamp01(t / PayoffMachine.ZipSec);
                float k = u * u;
                for (int i = 0; i < cars.Count; i++)
                {
                    if (cars[i] == null) continue;
                    float side = (i - (cars.Count - 1) * 0.5f) * 36f;
                    var dest = homes[i] + new Vector2(side, 220f + 40f * i);
                    cars[i].anchoredPosition = Vector2.Lerp(homes[i], dest, k);
                    var img = images[i];
                    if (img != null)
                    {
                        var c = img.color;
                        c.a = 1f - u;
                        img.color = c;
                    }
                    if (trail >= 0.03f && parent != null)
                        ExhaustPuff(parent, cars[i].anchoredPosition + new Vector2(0f, -carSize.y * 0.4f),
                            new Color(0.78f, 0.80f, 0.84f, 1f), 0.34f);
                }
                if (trail >= 0.03f) trail = 0f;
                yield return null;
                if (parent == null || !Live(guard, stamp)) yield break;
            }

            for (int i = 0; i < cars.Count; i++)
            {
                if (cars[i] == null) continue;
                Object.Destroy(cars[i].gameObject);
            }
            if (machine != null) machine.Finish();
        }

        public static IEnumerator ComboSlide(RectTransform pill, Vector2 rest, Vector2 from, float dur)
        {
            return ComboSlide(pill, rest, from, dur, null, 0);
        }

        public static IEnumerator ComboSlide(RectTransform pill, Vector2 rest, Vector2 from, float dur,
            PayoffGuard guard, int stamp)
        {
            if (pill == null || !Live(guard, stamp)) yield break;
            pill.anchoredPosition = from;
            float t = 0f;
            if (dur < 0.08f) dur = 0.08f;
            while (t < dur)
            {
                if (pill == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float k = 1f - (1f - u) * (1f - u) * (1f - u);
                pill.anchoredPosition = Vector2.Lerp(from, rest, k);
                yield return null;
                if (pill == null || !Live(guard, stamp)) yield break;
            }
            if (pill == null || !Live(guard, stamp)) yield break;
            pill.anchoredPosition = rest;
            t = 0f;
            const float hold = 1.15f;
            var group = pill.GetComponent<CanvasGroup>();
            if (group == null) group = pill.gameObject.AddComponent<CanvasGroup>();
            while (t < hold)
            {
                if (pill == null || group == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                yield return null;
                if (pill == null || group == null || !Live(guard, stamp)) yield break;
            }
            t = 0f;
            const float fade = 0.22f;
            while (t < fade)
            {
                if (pill == null || group == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / fade);
                yield return null;
                if (pill == null || group == null || !Live(guard, stamp)) yield break;
            }
            if (pill != null) Object.Destroy(pill.gameObject);
        }

        public static IEnumerator SuperSpotlight(Transform parent, Vector2 from, Vector2 to, float dur)
        {
            return SuperSpotlight(parent, from, to, dur, null, 0);
        }

        public static IEnumerator SuperSpotlight(Transform parent, Vector2 from, Vector2 to, float dur,
            PayoffGuard guard, int stamp)
        {
            if (parent == null || !Live(guard, stamp)) yield break;
            var band = Place(parent, "SuperSpot", from, new Vector2(280f, 1600f));
            if (band == null) yield break;
            Graphic(band, Glow(), new Color(1f, 0.92f, 0.55f, 0.55f));
            band.localRotation = Quaternion.Euler(0f, 0f, -12f);
            float t = 0f;
            if (dur < 0.2f) dur = 0.2f;
            while (t < dur)
            {
                if (parent == null || band == null || !Live(guard, stamp)) yield break;
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float k = u * u * (3f - 2f * u);
                band.anchoredPosition = Vector2.Lerp(from, to, k);
                yield return null;
                if (parent == null || band == null || !Live(guard, stamp))
                {
                    if (band != null) Object.Destroy(band.gameObject);
                    yield break;
                }
            }
            if (band != null) Object.Destroy(band.gameObject);
        }

        public static IEnumerator SuperPullOut(Transform parent, List<RectTransform> cars, Vector2 gather)
        {
            return SuperPullOut(parent, cars, gather, null, 0);
        }

        public static IEnumerator SuperPullOut(Transform parent, List<RectTransform> cars, Vector2 gather,
            PayoffGuard guard, int stamp)
        {
            if (cars == null || !Live(guard, stamp)) yield break;
            var starts = new List<Vector2>();
            for (int i = 0; i < cars.Count; i++)
                starts.Add(cars[i] != null ? cars[i].anchoredPosition : gather);
            float t = 0f;
            float trail = 0f;
            const float dur = 0.42f;
            while (t < dur)
            {
                if (!Live(guard, stamp)) yield break;
                float dt = Time.unscaledDeltaTime;
                t += dt;
                trail += dt;
                float u = Mathf.Clamp01(t / dur);
                float k = u * u * (3f - 2f * u);
                for (int i = 0; i < cars.Count; i++)
                {
                    if (cars[i] == null) continue;
                    cars[i].anchoredPosition = Vector2.Lerp(starts[i], gather, k);
                    var img = cars[i].GetComponent<Image>();
                    if (img != null)
                    {
                        var c = Color.white;
                        c.a = 1f - 0.15f * u;
                        img.color = c;
                    }
                    if (trail >= 0.03f && parent != null)
                        ExhaustPuff(parent, cars[i].anchoredPosition, new Color(0.9f, 0.82f, 0.45f, 1f), 0.36f);
                }
                if (trail >= 0.03f) trail = 0f;
                yield return null;
                if (!Live(guard, stamp)) yield break;
            }
        }

        public static IEnumerator WinRibbon(Transform parent, Vector2 origin)
        {
            return WinRibbon(parent, origin, null, 0);
        }

        public static IEnumerator WinRibbon(Transform parent, Vector2 origin, PayoffGuard guard, int stamp)
        {
            if (parent == null || !Live(guard, stamp)) yield break;
            const int n = 22;
            var bits = new RectTransform[n];
            var imgs = new Image[n];
            var vel = new Vector2[n];
            var confetti = UiArt.Get("confetti");
            for (int i = 0; i < n; i++)
            {
                bits[i] = Place(parent, "WinRibbon", origin, new Vector2(16f, 36f));
                if (bits[i] == null) continue;
                var c = LotBit(i);
                c.a = 0.95f;
                imgs[i] = Graphic(bits[i], confetti != null ? confetti : SpriteKit.Round, c);
                if (imgs[i] != null) imgs[i].preserveAspect = false;
                float a = -0.4f + i / (float)(n - 1) * 0.8f;
                vel[i] = new Vector2(Mathf.Sin(a) * 520f, 380f + (i % 4) * 40f);
            }
            float t = 0f;
            const float dur = 0.7f;
            while (t < dur)
            {
                if (parent == null || !Live(guard, stamp)) yield break;
                float dt = Time.unscaledDeltaTime;
                if (dt > 0.05f) dt = 0.05f;
                t += dt;
                for (int i = 0; i < n; i++)
                {
                    if (bits[i] == null) continue;
                    vel[i] = new Vector2(vel[i].x, vel[i].y - 640f * dt);
                    bits[i].anchoredPosition += vel[i] * dt;
                    bits[i].localRotation = Quaternion.Euler(0f, 0f, t * (i % 2 == 0 ? 220f : -180f));
                    if (imgs[i] == null) continue;
                    var c = imgs[i].color;
                    c.a = 0.95f * (1f - Mathf.Clamp01(t / dur));
                    imgs[i].color = c;
                }
                yield return null;
                if (parent == null || !Live(guard, stamp))
                {
                    for (int i = 0; i < n; i++)
                        if (bits[i] != null) Object.Destroy(bits[i].gameObject);
                    yield break;
                }
            }
            for (int i = 0; i < n; i++)
                if (bits[i] != null) Object.Destroy(bits[i].gameObject);
        }
    }
}
