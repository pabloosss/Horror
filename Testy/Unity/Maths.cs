using System;
using System.Linq;

namespace UnityEngine
{
    using MF = System.MathF;

    public static class Mathf
    {
        public const float PI = MF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1e-45f,
            Infinity = float.PositiveInfinity, NegativeInfinity = float.NegativeInfinity;
        public static float Sin(float x) => MF.Sin(x);
        public static float Cos(float x) => MF.Cos(x);
        public static float Tan(float x) => MF.Tan(x);
        public static float Asin(float x) => MF.Asin(x);
        public static float Acos(float x) => MF.Acos(x);
        public static float Atan(float x) => MF.Atan(x);
        public static float Atan2(float y, float x) => MF.Atan2(y, x);
        public static float Sqrt(float x) => MF.Sqrt(x);
        public static float Exp(float x) => MF.Exp(x);
        public static float Pow(float a, float b) => MF.Pow(a, b);
        public static float Log(float x) => MF.Log(x);
        public static float Log(float x, float p) => MF.Log(x) / MF.Log(p);
        public static float Log10(float x) => MF.Log10(x);
        public static float Abs(float x) => MF.Abs(x);
        public static int Abs(int x) => Math.Abs(x);
        public static float Sign(float x) => x >= 0 ? 1 : -1;
        public static float Floor(float x) => MF.Floor(x);
        public static float Ceil(float x) => MF.Ceiling(x);
        public static float Round(float x) => MF.Round(x);
        public static int FloorToInt(float x) => (int)MF.Floor(x);
        public static int CeilToInt(float x) => (int)MF.Ceiling(x);
        public static int RoundToInt(float x) => (int)MF.Round(x);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Min(params float[] v) => v.Min();
        public static float Max(params float[] v) => v.Max();
        public static int Min(params int[] v) => v.Min();
        public static int Max(params int[] v) => v.Max();
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float LerpUnclamped(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float SmoothStep(float a, float b, float t)
        {
            t = Clamp01(t);
            t = -2f * t * t * t + 3f * t * t;
            return b * t + a * (1f - t);
        }
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0, l);
        public static float DeltaAngle(float a, float b)
        {
            float d = Repeat(b - a, 360f);
            return d > 180f ? d - 360f : d;
        }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static float MoveTowardsAngle(float a, float b, float d)
        {
            float way = DeltaAngle(a, b);
            return -d < way && way < d ? b : MoveTowards(a, a + way, d);
        }
        public static float PingPong(float t, float l)
        {
            t = Repeat(t, l * 2);
            return l - Abs(t - l);
        }
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), Epsilon * 8);
        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
        public static float PerlinNoise(float x, float y)
        {
            int i = FloorToInt(x), j = FloorToInt(y);
            float u = x - i, v = y - j;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            float a = Lerp(Hash(i, j), Hash(i + 1, j), u), b = Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u);
            return .5f + (Lerp(a, b, v) - .5f) * .85f;
        }
        public static float SmoothDamp(float from, float to, ref float speed, float seconds) =>
            SmoothDamp(from, to, ref speed, seconds, Infinity, Time.deltaTime);
        public static float SmoothDamp(float from, float to, ref float speed, float seconds, float limit, float dt)
        {
            float omega = 2f / Max(.0001f, seconds), x = omega * dt;
            float fade = 1f / (1f + x + .48f * x * x + .235f * x * x * x);
            float change = Clamp(from - to, -limit * seconds, limit * seconds), step = (speed + omega * change) * dt;
            float next = from - change + (change + step) * fade;
            speed = (speed - omega * step) * fade;
            if (to > from != next > to) return next;
            speed = 0f;
            return to;
        }
        public static float SmoothDampAngle(float from, float to, ref float speed, float seconds) =>
            SmoothDampAngle(from, to, ref speed, seconds, Infinity, Time.deltaTime);
        public static float SmoothDampAngle(float from, float to, ref float speed, float seconds, float limit, float dt) =>
            SmoothDamp(from, from + DeltaAngle(from, to), ref speed, seconds, limit, dt);
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float a, float b)
        {
            x = a;
            y = b;
        }
        public static Vector2 zero => new Vector2(0, 0);
        public static Vector2 one => new Vector2(1, 1);
        public static Vector2 up => new Vector2(0, 1);
        public static Vector2 right => new Vector2(1, 0);
        public static Vector2 left => new Vector2(-1, 0);
        public static Vector2 down => new Vector2(0, -1);
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float t) => a + (b - a) * t;
        public static Vector2 MoveTowards(Vector2 a, Vector2 b, float d)
        {
            var v = b - a;
            float m = v.magnitude;
            return m <= d || m == 0 ? b : a + v / m * d;
        }
        public static Vector2 Scale(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static float Angle(Vector2 a, Vector2 b) => Vector3.Angle(a, b);
        public static float SignedAngle(Vector2 a, Vector2 b) => Vector3.SignedAngle(a, b, Vector3.forward);
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.sqrMagnitude > m * m ? v.normalized * m : v;
        public static Vector2 Perpendicular(Vector2 v) => new Vector2(-v.y, v.x);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() { this = normalized; }
        public void Set(float a, float b) { x = a; y = b; }
        public float this[int i] { get => i == 0 ? x : y; set { if (i == 0) x = value; else y = value; } }
        public float magnitude => Mathf.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y));
        public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator -(Vector2 a) => new Vector2(-a.x, -a.y);
        public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.x * b.x, a.y * b.y);
        public static Vector2 operator *(Vector2 a, float s) => new Vector2(a.x * s, a.y * s);
        public static Vector2 operator *(float s, Vector2 a) => a * s;
        public static Vector2 operator /(Vector2 a, float s) => new Vector2(a.x / s, a.y / s);
        public static bool operator ==(Vector2 a, Vector2 b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
        public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public override string ToString() => ToString("0.###");
        public string ToString(string format) => $"({x.ToString(format)}, {y.ToString(format)})";
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float a, float b, float c)
        {
            x = a;
            y = b;
            z = c;
        }
        public Vector3(float a, float b)
        {
            x = a;
            y = b;
            z = 0;
        }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() { this = normalized; }
        public void Set(float a, float b, float c)
        {
            x = a;
            y = b;
            z = c;
        }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => SlerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Vector3 SlerpUnclamped(Vector3 a, Vector3 b, float t)
        {
            float angle = Angle(a, b), first = a.magnitude, second = b.magnitude;
            if (angle < .01f || first < 1e-6f || second < 1e-6f) return LerpUnclamped(a, b, t);
            Vector3 axis = Cross(a, b);
            // Opposite directions: any way round is as good as another.
            if (axis.sqrMagnitude < 1e-12f) axis = Cross(a, Mathf.Abs(a.x) < .9f * first ? right : up);
            return Quaternion.AngleAxis(angle * t, axis) * (a / first) * Mathf.LerpUnclamped(first, second, t);
        }
        public static Vector3 RotateTowards(Vector3 a, Vector3 b, float turn, float stretch)
        {
            float angle = Angle(a, b), length = Mathf.MoveTowards(a.magnitude, b.magnitude, stretch);
            float share = angle < 1e-4f ? 1f : Mathf.Min(1f, turn * Mathf.Rad2Deg / angle);
            return Slerp(a.normalized, b.normalized, share).normalized * length;
        }
        public static Vector3 SmoothDamp(Vector3 from, Vector3 to, ref Vector3 speed, float seconds) =>
            SmoothDamp(from, to, ref speed, seconds, Mathf.Infinity, Time.deltaTime);
        public static Vector3 SmoothDamp(Vector3 from, Vector3 to, ref Vector3 speed, float seconds, float limit, float dt)
        {
            float omega = 2f / Mathf.Max(.0001f, seconds), x = omega * dt;
            float fade = 1f / (1f + x + .48f * x * x + .235f * x * x * x);
            Vector3 change = ClampMagnitude(from - to, limit * seconds), step = (speed + omega * change) * dt;
            Vector3 next = from - change + (change + step) * fade;
            speed = (speed - omega * step) * fade;
            if (Dot(to - from, next - to) <= 0f) return next;
            speed = zero;
            return to;
        }
        public static Vector3 Reflect(Vector3 v, Vector3 n) => v - 2f * Dot(v, n) * n;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d)
        {
            var v = b - a;
            float m = v.magnitude;
            return m <= d || m == 0 ? b : a + v / m * d;
        }
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n)
        {
            float s = Dot(n, n);
            return s < 1e-15f ? v : v - n * (Dot(v, n) / s);
        }
        public static Vector3 Project(Vector3 v, Vector3 n) => n * (Dot(v, n) / Dot(n, n));
        public static float Angle(Vector3 a, Vector3 b)
        {
            float d = Mathf.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            return d < 1e-15f ? 0 : Mathf.Acos(Mathf.Clamp(Dot(a, b) / d, -1, 1)) * Mathf.Rad2Deg;
        }
        public static float SignedAngle(Vector3 a, Vector3 b, Vector3 n) => Angle(a, b) * Mathf.Sign(Dot(n, Cross(a, b)));
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.sqrMagnitude > m * m ? v.normalized * m : v;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => new Vector3(a.x / s, a.y / s, a.z / s);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-11f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override string ToString() => ToString("0.###");
        public string ToString(string format) => $"({x.ToString(format)}, {y.ToString(format)}, {z.ToString(format)})";
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float a, float b, float c, float d)
        {
            x = a;
            y = b;
            z = c;
            w = d;
        }
        public static Vector4 zero => new Vector4(0, 0, 0, 0);
        public static Vector4 one => new Vector4(1, 1, 1, 1);
        public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0);
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static implicit operator Vector4(Color c) => new Vector4(c.r, c.g, c.b, c.a);
        public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.x + b.x, a.y + b.y, a.z + b.z, a.w + b.w);
        public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.x - b.x, a.y - b.y, a.z - b.z, a.w - b.w);
        public static Vector4 operator *(Vector4 a, float s) => new Vector4(a.x * s, a.y * s, a.z * s, a.w * s);
        public static Vector4 operator *(float s, Vector4 a) => a * s;
        public static Vector4 operator /(Vector4 a, float s) => a * (1 / s);
        public static float Dot(Vector4 a, Vector4 b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : i == 2 ? z : w;
            set
            {
                if (i == 0)
                    x = value;
                else if (i == 1)
                    y = value;
                else if (i == 2)
                    z = value;
                else
                    w = value;
            }
        }
        public static bool operator ==(Vector4 a, Vector4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        public static bool operator !=(Vector4 a, Vector4 b) => !(a == b);
        public override string ToString() => $"({x:0.###}, {y:0.###}, {z:0.###}, {w:0.###})";
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float a, float b, float c, float d)
        {
            x = a;
            y = b;
            z = c;
            w = d;
        }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }
        public static Quaternion AngleAxis(float d, Vector3 a)
        {
            a = a.normalized;
            float h = d * Mathf.Deg2Rad * .5f, s = Mathf.Sin(h);
            return new Quaternion(a.x * s, a.y * s, a.z * s, Mathf.Cos(h));
        }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static float Angle(Quaternion a, Quaternion b)
        {
            float dot = Mathf.Min(Mathf.Abs(Dot(a, b)), 1f);
            return dot > .999999f ? 0f : Mathf.Acos(dot) * 2f * Mathf.Rad2Deg;
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => SlerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Quaternion SlerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            float d = Dot(a, b);
            if (d < 0)
            { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1 - t, q = t;
            if (d < .9995f)
            { float o = Mathf.Acos(d), s = Mathf.Sin(o); p = Mathf.Sin(p * o) / s; q = Mathf.Sin(q * o) / s; }
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).normalized;
        }
        public static Quaternion Lerp(Quaternion a, Quaternion b, float t) => LerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Quaternion LerpUnclamped(Quaternion a, Quaternion b, float t)
        {
            float p = 1f - t, q = Dot(a, b) < 0f ? -t : t;
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).normalized;
        }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float d)
        {
            float n = Angle(a, b);
            return n == 0 ? b : Slerp(a, b, Mathf.Min(1, d / n));
        }
        public Quaternion normalized
        {
            get
            {
                float m = Mathf.Sqrt(x * x + y * y + z * z + w * w);
                return new Quaternion(x / m, y / m, z / m, w / m);
            }
        }
        public void Normalize() => this = normalized;
        public void SetLookRotation(Vector3 f) => this = LookRotation(f);
        // Degrees from 0 to 360, in the order of Euler: first z, then x, then y.
        public Vector3 eulerAngles
        {
            get
            {
                var q = normalized;
                float up = 2f * (q.w * q.x - q.y * q.z);
                float Round(float angle) => Mathf.Repeat(angle * Mathf.Rad2Deg, 360f);
                if (Mathf.Abs(up) > .99999f)
                    return new Vector3(Round(Mathf.Sign(up) * .5f * Mathf.PI), Round(2f * Mathf.Atan2(q.y, q.w)), 0f);
                return new Vector3(Round(Mathf.Asin(up)), Round(Mathf.Atan2(2f * (q.w * q.y + q.x * q.z), 1f - 2f * (q.x * q.x + q.y * q.y))),
                    Round(Mathf.Atan2(2f * (q.w * q.z + q.x * q.y), 1f - 2f * (q.x * q.x + q.z * q.z))));
            }
            set => this = Euler(value);
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 u)
        {
            f = f.normalized;
            var r = Vector3.Cross(u, f).normalized;
            u = Vector3.Cross(f, r);
            float t = r.x + u.y + f.z;
            if (t > 0)
            { float q = Mathf.Sqrt(t + 1) * 2; return new Quaternion((u.z - f.y) / q, (f.x - r.z) / q, (r.y - u.x) / q, q / 4); }
            if (r.x > u.y && r.x > f.z)
            { float q = Mathf.Sqrt(1 + r.x - u.y - f.z) * 2; return new Quaternion(q / 4, (r.y + u.x) / q, (f.x + r.z) / q, (u.z - f.y) / q); }
            if (u.y > f.z)
            { float q = Mathf.Sqrt(1 + u.y - r.x - f.z) * 2; return new Quaternion((r.y + u.x) / q, q / 4, (u.z + f.y) / q, (f.x - r.z) / q); }
            { float q = Mathf.Sqrt(1 + f.z - r.x - u.y) * 2; return new Quaternion((f.x + r.z) / q, (u.z + f.y) / q, q / 4, (r.y - u.x) / q); }
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            var c = Vector3.Cross(a.normalized, b.normalized);
            if (c.sqrMagnitude < 1e-12f)
            {
                if (Vector3.Dot(a, b) >= 0) return identity;
                var n = Vector3.Cross(a.normalized, Vector3.right);
                if (n.sqrMagnitude < 1e-4f) n = Vector3.Cross(a.normalized, Vector3.up);
                return AngleAxis(180, n);
            }
            return AngleAxis(Vector3.Angle(a, b), c);
        }
        public void ToAngleAxis(out float a, out Vector3 v)
        {
            var q = normalized;
            a = 2f * Mathf.Acos(Mathf.Clamp(q.w, -1f, 1f)) * Mathf.Rad2Deg;
            v = new Vector3(q.x, q.y, q.z);
            v = v.sqrMagnitude < 1e-10f ? Vector3.right : v.normalized;
        }
        public static bool operator ==(Quaternion a, Quaternion b) => Dot(a, b) > .999999f;
        public static bool operator !=(Quaternion a, Quaternion b) => !(a == b);
    }

    // Column vectors, as in Unity: m[row, column].
    public struct Matrix4x4
    {
        Vector4 x, y, z, w; // columns

        public static Matrix4x4 identity => new Matrix4x4
        {
            x = new Vector4(1f, 0f, 0f, 0f), y = new Vector4(0f, 1f, 0f, 0f), z = new Vector4(0f, 0f, 1f, 0f), w = new Vector4(0f, 0f, 0f, 1f)
        };
        public Vector4 GetColumn(int column) => column == 0 ? x : column == 1 ? y : column == 2 ? z : w;
        public void SetColumn(int column, Vector4 value)
        {
            if (column == 0) x = value;
            else if (column == 1) y = value;
            else if (column == 2) z = value;
            else w = value;
        }
        public Vector4 GetRow(int row) => new Vector4(x[row], y[row], z[row], w[row]);
        public void SetRow(int row, Vector4 value)
        {
            for (int i = 0; i < 4; ++i) this[row, i] = value[i];
        }
        public float this[int row, int column]
        {
            get => GetColumn(column)[row];
            set
            {
                var line = GetColumn(column);
                line[row] = value;
                SetColumn(column, line);
            }
        }

        public static Matrix4x4 TRS(Vector3 place, Quaternion turn, Vector3 scale) => new Matrix4x4
        {
            x = turn * Vector3.right * scale.x, y = turn * Vector3.up * scale.y, z = turn * Vector3.forward * scale.z,
            w = new Vector4(place.x, place.y, place.z, 1f)
        };
        public static Matrix4x4 Scale(Vector3 scale) => TRS(Vector3.zero, Quaternion.identity, scale);
        public static Matrix4x4 Frustum(float left, float right, float bottom, float top, float near, float far) => new Matrix4x4
        {
            x = new Vector4(2f * near / (right - left), 0f, 0f, 0f), y = new Vector4(0f, 2f * near / (top - bottom), 0f, 0f),
            z = new Vector4((right + left) / (right - left), (top + bottom) / (top - bottom), -(far + near) / (far - near), -1f),
            w = new Vector4(0f, 0f, -2f * far * near / (far - near), 0f)
        };
        public static Matrix4x4 Perspective(float fov, float aspect, float near, float far)
        {
            float top = near * Mathf.Tan(.5f * fov * Mathf.Deg2Rad), right = top * aspect;
            return Frustum(-right, right, -top, top, near, far);
        }

        public static Vector4 operator *(Matrix4x4 m, Vector4 v) => m.x * v.x + m.y * v.y + m.z * v.z + m.w * v.w;
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { x = a * b.x, y = a * b.y, z = a * b.z, w = a * b.w };
        public static bool operator ==(Matrix4x4 a, Matrix4x4 b) => a.x == b.x && a.y == b.y && a.z == b.z && a.w == b.w;
        public static bool operator !=(Matrix4x4 a, Matrix4x4 b) => !(a == b);
        public override bool Equals(object other) => other is Matrix4x4 m && this == m;
        public override int GetHashCode() => 0;

        public Vector3 MultiplyVector(Vector3 v) => x * v.x + y * v.y + z * v.z;
        public Vector3 MultiplyPoint3x4(Vector3 v) => x * v.x + y * v.y + z * v.z + w;
        public Vector3 MultiplyPoint(Vector3 v)
        {
            var p = this * new Vector4(v.x, v.y, v.z, 1f);
            return new Vector3(p.x / p.w, p.y / p.w, p.z / p.w);
        }
        public Quaternion rotation => Quaternion.LookRotation(z, y);

        // Gauss elimination. A matrix without an inverse gives zeros, as in Unity.
        public Matrix4x4 inverse
        {
            get
            {
                Matrix4x4 a = this, b = identity;
                for (int column = 0; column < 4; ++column)
                {
                    int best = column;
                    for (int row = column + 1; row < 4; ++row)
                        if (Mathf.Abs(a[row, column]) > Mathf.Abs(a[best, column])) best = row;
                    float pivot = a[best, column];
                    if (pivot == 0f) return default;
                    Vector4 left = a.GetRow(best) / pivot, right = b.GetRow(best) / pivot;
                    a.SetRow(best, a.GetRow(column));
                    b.SetRow(best, b.GetRow(column));
                    a.SetRow(column, left);
                    b.SetRow(column, right);
                    for (int row = 0; row < 4; ++row)
                    {
                        if (row == column) continue;
                        float share = a[row, column];
                        a.SetRow(row, a.GetRow(row) - left * share);
                        b.SetRow(row, b.GetRow(row) - right * share);
                    }
                }
                return b;
            }
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float x, float y, float z, float w)
        {
            r = x;
            g = y;
            b = z;
            a = w;
        }
        public Color(float x, float y, float z) : this(x, y, z, 1) { }
        public static Color white => new Color(1, 1, 1);
        public static Color black => new Color(0, 0, 0);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color red => new Color(1, 0, 0);
        public static Color green => new Color(0, 1, 0);
        public static Color blue => new Color(0, 0, 1);
        public static Color yellow => new Color(1, .92f, .016f);
        public static Color cyan => new Color(0, 1, 1);
        public static Color magenta => new Color(1, 0, 1);
        public static Color gray => new Color(.5f, .5f, .5f);
        public static Color grey => gray;
        public float grayscale => .299f * r + .587f * g + .114f * b;
        public float maxColorComponent => Mathf.Max(r, Mathf.Max(g, b));
        public Color gamma => new Color(Mathf.Pow(r, 1f / 2.2f), Mathf.Pow(g, 1f / 2.2f), Mathf.Pow(b, 1f / 2.2f), a);
        public Color linear => new Color(Mathf.Pow(r, 2.2f), Mathf.Pow(g, 2.2f), Mathf.Pow(b, 2.2f), a);
        public static Color Lerp(Color a, Color b, float t) => LerpUnclamped(a, b, Mathf.Clamp01(t));
        public static Color LerpUnclamped(Color a, Color b, float t) =>
            new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        public static Color HSVToRGB(float h, float s, float v)
        {
            float Part(float n)
            {
                float k = Mathf.Repeat(n + h * 6f, 6f);
                return v - v * s * Mathf.Clamp01(Mathf.Min(k, 4f - k));
            }
            return new Color(Part(5f), Part(3f), Part(1f));
        }
        public static void RGBToHSV(Color c, out float h, out float s, out float v)
        {
            v = c.maxColorComponent;
            float span = v - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            s = v <= 0f ? 0f : span / v;
            h = span <= 0f ? 0f : (v == c.r ? (c.g - c.b) / span : v == c.g ? 2f + (c.b - c.r) / span : 4f + (c.r - c.g) / span) / 6f;
            if (h < 0f) h += 1f;
        }
        public static Color operator *(Color c, float s) => new Color(c.r * s, c.g * s, c.b * s, c.a * s);
        public static Color operator *(Color c, Color d) => new Color(c.r * d.r, c.g * d.g, c.b * d.b, c.a * d.a);
        public static Color operator *(float s, Color c) => c * s;
        public static Color operator /(Color c, float s) => c * (1f / s);
        public static Color operator -(Color c, Color d) => new Color(c.r - d.r, c.g - d.g, c.b - d.b, c.a - d.a);
        public static Color operator +(Color c, Color d) => new Color(c.r + d.r, c.g + d.g, c.b + d.b, c.a + d.a);
        public static bool operator ==(Color c, Color d) => (Vector4)c == (Vector4)d;
        public static bool operator !=(Color c, Color d) => !(c == d);
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte x, byte y, byte z, byte w)
        {
            r = x;
            g = y;
            b = z;
            a = w;
        }
        public static implicit operator Color32(Color c) => new Color32(Byte(c.r), Byte(c.g), Byte(c.b), Byte(c.a));
        public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        static byte Byte(float share) => (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(share));
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float a, float b, float c, float d)
        {
            x = a;
            y = b;
            width = c;
            height = d;
        }
        public Rect(Vector2 place, Vector2 size) : this(place.x, place.y, size.x, size.y) { }
        public static Rect zero => new Rect(0, 0, 0, 0);
        public float xMin { get => x; set { width += x - value; x = value; } }
        public float yMin { get => y; set { height += y - value; y = value; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 center { get => new Vector2(x + width / 2, y + height / 2); set { x = value.x - width / 2; y = value.y - height / 2; } }
        public Vector2 size { get => new Vector2(width, height); set { width = value.x; height = value.y; } }
        public Vector2 position { get => new Vector2(x, y); set { x = value.x; y = value.y; } }
        public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b);
        public override string ToString() => $"({x:0.#}, {y:0.#}, {width:0.#}, {height:0.#})";
    }

    public struct Bounds
    {
        public Vector3 center, size;
        public Bounds(Vector3 center, Vector3 size)
        {
            this.center = center;
            this.size = size;
        }
        public Vector3 extents => size * .5f;
        public Vector3 min => center - extents;
        public Vector3 max => center + extents;
        public void SetMinMax(Vector3 low, Vector3 high)
        {
            center = (low + high) * .5f;
            size = high - low;
        }
        public bool Intersects(Bounds o)
        {
            Vector3 gap = center - o.center, reach = extents + o.extents;
            return Mathf.Abs(gap.x) <= reach.x && Mathf.Abs(gap.y) <= reach.y && Mathf.Abs(gap.z) <= reach.z;
        }
        public void Expand(float more) => size += Vector3.one * more;
        public void Expand(Vector3 more) => size += more;
        public void Encapsulate(Vector3 point)
        {
            Vector3 low = Vector3.Min(min, point), high = Vector3.Max(max, point);
            center = (low + high) * .5f;
            size = high - low;
        }
        public void Encapsulate(Bounds other)
        {
            Encapsulate(other.min);
            Encapsulate(other.max);
        }
        public bool Contains(Vector3 p)
        {
            Vector3 a = min, b = max;
            return p.x >= a.x && p.y >= a.y && p.z >= a.z && p.x <= b.x && p.y <= b.y && p.z <= b.z;
        }
    }

    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d)
        {
            origin = o;
            direction = d;
        }
        public Vector3 GetPoint(float t) => origin + direction * t;
    }

    public struct Plane
    {
        public Vector3 normal;
        public float distance;
        public Plane(Vector3 n, Vector3 p)
        {
            normal = n.normalized;
            distance = -Vector3.Dot(normal, p);
        }
        public float GetDistanceToPoint(Vector3 p) => Vector3.Dot(normal, p) + distance;
        public bool Raycast(Ray r, out float d)
        {
            float along = Vector3.Dot(r.direction, normal);
            d = Mathf.Approximately(along, 0f) ? 0f : -GetDistanceToPoint(r.origin) / along;
            return d > 0f;
        }
    }

    // Tests always meet the same numbers.
    public static class Random
    {
        static System.Random numbers = new System.Random(5);
        public static void InitState(int seed) => numbers = new System.Random(seed);
        public static float value => (float)numbers.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => numbers.Next(a, b);
        public static Vector3 onUnitSphere
        {
            get
            {
                float z = Range(-1f, 1f), turn = Range(0f, 2f * Mathf.PI), side = Mathf.Sqrt(1f - z * z);
                return new Vector3(side * Mathf.Cos(turn), side * Mathf.Sin(turn), z);
            }
        }
        public static Vector3 insideUnitSphere => onUnitSphere * Mathf.Pow(value, 1f / 3f);
        public static Vector2 insideUnitCircle
        {
            get
            {
                float turn = Range(0f, 2f * Mathf.PI), far = Mathf.Sqrt(value);
                return new Vector2(far * Mathf.Cos(turn), far * Mathf.Sin(turn));
            }
        }
        public static Quaternion rotation => Quaternion.AngleAxis(Range(0f, 360f), onUnitSphere);
    }
}
