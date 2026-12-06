using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace CarMatch.Tests
{
    // The bait hint must land on the Undo button wherever that button lives (Level 13 bug:
    // the gold marker sat on the lot's bottom-left car). CarMatch.LookAnchor lives in the app
    // assembly, which the tests cannot reference, so it is reached by name.
    public class LookAnchorTests
    {
        static Type Anchor()
        {
            var type = Type.GetType("CarMatch.LookAnchor, Assembly-CSharp");
            Assert.IsNotNull(type, "CarMatch.LookAnchor is in the app assembly");
            return type;
        }

        static RectTransform Rt(string name, Transform parent, Vector2 pos, Vector2 size, Vector2 anchor, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        static object[] Measure(RectTransform space, RectTransform target)
        {
            var args = new object[] { space, target, null, null };
            Anchor().GetMethod("Measure").Invoke(null, args);
            return args;
        }

        [Test]
        public void Measure_ReadsTheButtonInTheMarkersSpace()
        {
            var screen = Rt("Screen", null, Vector2.zero, new Vector2(1080f, 2000f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var root = Rt("LookHint", screen, Vector2.zero, new Vector2(8f, 8f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var undo = Rt("BoosterUndo", screen, new Vector2(-345f, -820f), new Vector2(150f, 200f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            try
            {
                var a = Measure(root, undo);
                Assert.AreEqual(-345f, ((Vector2)a[2]).x, 0.01f);
                Assert.AreEqual(-820f, ((Vector2)a[2]).y, 0.01f);
                Assert.AreEqual(150f, ((Vector2)a[3]).x, 0.01f);
                Assert.AreEqual(200f, ((Vector2)a[3]).y, 0.01f);

                // Same button, but its parent is shifted, scaled and anchored to the bottom: the raw
                // anchoredPosition would be nowhere near the marker's space; the world read still is.
                var dock = Rt("Dock", screen, new Vector2(30f, -900f), new Vector2(900f, 300f), new Vector2(0.5f, 0f), new Vector2(0f, 0f));
                dock.localScale = new Vector3(0.5f, 0.5f, 1f);
                var inDock = Rt("BoosterUndo", dock, new Vector2(100f, 120f), new Vector2(300f, 400f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f));
                var b = Measure(root, inDock);
                Vector3 world = inDock.TransformPoint(inDock.rect.center);
                Vector3 expect = root.InverseTransformPoint(world);
                Assert.AreEqual(expect.x, ((Vector2)b[2]).x, 0.01f);
                Assert.AreEqual(expect.y, ((Vector2)b[2]).y, 0.01f);
                Assert.Greater(Mathf.Abs(inDock.anchoredPosition.y - ((Vector2)b[2]).y), 1f, "raw anchoredPosition is the wrong space here");
                Assert.AreEqual(150f, ((Vector2)b[3]).x, 0.01f, "size follows the parent's scale");
                Assert.AreEqual(200f, ((Vector2)b[3]).y, 0.01f);
            }
            finally { UnityEngine.Object.DestroyImmediate(screen.gameObject); }
        }

        [Test]
        public void FindLive_PrefersTheNewestAndSkipsADyingCopy()
        {
            var screen = Rt("Screen", null, Vector2.zero, new Vector2(1080f, 2000f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var old = Rt("BoosterUndo", screen, new Vector2(-1f, -1f), new Vector2(10f, 10f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var fresh = Rt("BoosterUndo", screen, new Vector2(-345f, -820f), new Vector2(150f, 200f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            try
            {
                var find = Anchor().GetMethod("FindLive");
                Assert.AreSame(fresh, find.Invoke(null, new object[] { screen, "BoosterUndo" }), "newest copy wins");
                fresh.gameObject.SetActive(false);
                Assert.AreSame(old, find.Invoke(null, new object[] { screen, "BoosterUndo" }), "inactive copies are skipped");
                old.gameObject.SetActive(false);
                Assert.IsNull(find.Invoke(null, new object[] { screen, "BoosterUndo" }));
                Assert.IsNull(find.Invoke(null, new object[] { screen, "BoosterMagnet" }));
            }
            finally { UnityEngine.Object.DestroyImmediate(screen.gameObject); }
        }
    }
}
