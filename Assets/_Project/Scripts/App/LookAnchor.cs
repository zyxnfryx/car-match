using UnityEngine;

namespace CarMatch
{
    // Where a look-here marker should sit relative to a live UI element.
    // The element is read as a world position and converted into the marker root's own space,
    // so it stays right whatever parent, anchors or pivot either one has, and after layout.
    public static class LookAnchor
    {
        // Newest direct child called `name` that is still alive. Destroy() keeps a child in the
        // hierarchy until the frame ends, so when a screen is rebuilt twice in one frame the
        // first match by name can be the old, dying copy.
        public static RectTransform FindLive(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (child.name != name || !child.gameObject.activeInHierarchy) continue;
                var rt = child as RectTransform;
                if (rt != null) return rt;
            }
            return null;
        }

        // Centre and size of `target` in `space`, in the same units a center-anchored child of `space`
        // uses for anchoredPosition / sizeDelta.
        public static void Measure(RectTransform space, RectTransform target, out Vector2 center, out Vector2 size)
        {
            var world = target.TransformPoint(target.rect.center);
            Vector3 local = space.InverseTransformPoint(world);
            center = new Vector2(local.x - space.rect.center.x, local.y - space.rect.center.y);
            var ts = target.lossyScale;
            var ss = space.lossyScale;
            float sx = Mathf.Abs(ss.x) > 1e-5f ? ts.x / ss.x : 1f;
            float sy = Mathf.Abs(ss.y) > 1e-5f ? ts.y / ss.y : 1f;
            size = new Vector2(target.rect.width * Mathf.Abs(sx), target.rect.height * Mathf.Abs(sy));
        }
    }
}
