using UnityEngine;

namespace Winda
{
    // The operator usually sees only one edge of the mirror. Clip the physical
    // quad against all six camera planes, including when a corner is behind us.
    sealed class MirrorFraming
    {
        public enum Detail { Edge, Side, Full }

        // Each clipping plane can add at most one vertex to a convex polygon.
        Vector2[] polygon = new Vector2[10], scratch = new Vector2[10];
        int count;
        public Rect Crop { get; private set; }
        public Detail Quality { get; private set; }

        void Clip(Vector4 plane)
        {
            if (count < 3) return;
            // Glass local coordinates, as in Lustro.shader: x = .5-u, y = v-.5.
            float constant = plane.w + .5f * (plane.x - plane.y);
            float Distance(Vector2 p) => constant - p.x * plane.x + p.y * plane.y;
            int n = 0;
            Vector2 a = polygon[count - 1];
            float da = Distance(a);
            for (int i = 0; i < count; ++i)
            {
                Vector2 b = polygon[i];
                float db = Distance(b);
                if ((da >= 0f) != (db >= 0f))
                    scratch[n++] = Vector2.LerpUnclamped(a, b, da / (da - db));
                if (db >= 0f) scratch[n++] = b;
                a = b;
                da = db;
            }
            var temp = polygon;
            polygon = scratch;
            scratch = temp;
            count = n;
        }

        public bool Measure(Matrix4x4 clipFromGlass, bool portrait)
        {
            polygon[0] = Vector2.zero;
            polygon[1] = Vector2.right;
            polygon[2] = Vector2.one;
            polygon[3] = Vector2.up;
            count = 4;
            Vector4 w = clipFromGlass.GetRow(3);
            for (int axis = 0; axis < 3; ++axis)
            {
                Vector4 coordinate = clipFromGlass.GetRow(axis);
                Clip(w + coordinate);
                Clip(w - coordinate);
                if (count < 3) return false;
            }

            // Measure actual screen coverage, not the area in glass UVs.
            Vector2 min = Vector2.one, max = Vector2.zero;
            Vector2 first = default, last = default;
            float twiceArea = 0;
            for (int i = 0; i < count; ++i)
            {
                Vector2 uv = polygon[i];
                min = Vector2.Min(min, uv);
                max = Vector2.Max(max, uv);
                Vector3 p = clipFromGlass.MultiplyPoint(new Vector3(.5f - uv.x, uv.y - .5f, 0));
                if (i == 0) first = p;
                else twiceArea += last.x * p.y - last.y * p.x;
                last = p;
            }
            twiceArea += last.x * first.y - last.y * first.x;
            float coverage = Mathf.Abs(twiceArea) * .125f; // NDC spans [-1,1] in both axes.
            if (coverage < 1e-7f || max.x - min.x < .00001f || max.y - min.y < .00001f) return false;
            Vector2 pad = (max - min) * .015f;
            min = Vector2.Max(Vector2.zero, min - pad);
            max = Vector2.Min(Vector2.one, max + pad);
            Crop = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            // Hysteresis keeps a slight sway from switching targets every frame.
            if (portrait || coverage >= (Quality == Detail.Full ? .32f : .38f)) Quality = Detail.Full;
            else if (coverage < (Quality == Detail.Edge ? .10f : .07f)) Quality = Detail.Edge;
            else Quality = Detail.Side;
            return true;
        }
    }
}
