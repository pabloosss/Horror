using UnityEngine;

namespace Winda
{
    // Where he looks and how he stands while nothing happens. Time is cut into glances
    // of uneven length. Everything is a pure function of the ride clock, so a paused
    // frame and the reflection always agree.
    static class MarianGaze
    {
        // Degrees from straight ahead: yaw to his right, pitch down. The eyes arrive
        // first and the head follows, eyeX and eyeY hold the difference.
        public struct Look
        {
            public float yaw, pitch, eyeX, eyeY, blink;
        }

        // Ahead, mirror, doors behind his right shoulder, floor, ceiling, operator, camera.
        static readonly Vector2[] Places =
        {
            new Vector2(0f, 1f), new Vector2(-35f, 1f), new Vector2(66f, 0f), new Vector2(-6f, 21f),
            new Vector2(9f, -18f), new Vector2(45f, 1f), new Vector2(2f, 26f)
        };

        // Shares of those places and the usual length of a glance, one row per mood.
        static readonly (float seconds, int[] shares)[] Habits =
        {
            (4.6f, new[] { 2, 3, 2, 0, 2, 3, 2 }),   // Cheerful
            (6.0f, new[] { 3, 2, 1, 2, 2, 1, 3 }),   // Thoughtful
            (6.8f, new[] { 3, 1, 1, 4, 0, 1, 1 }),   // Tired
            (2.8f, new[] { 1, 2, 4, 1, 2, 2, 1 }),   // Nervous
            (4.1f, new[] { 3, 1, 3, 0, 2, 1, 0 }),   // Irritated
            (7.4f, new[] { 2, 1, 0, 5, 0, 0, 1 })    // Sad
        };

        static float Chance(int n, int salt)
        {
            uint x = unchecked((uint)(n * 374761393 + salt * 668265263));
            x = unchecked((x ^ (x >> 13)) * 1274126177u);
            return ((x ^ (x >> 16)) & 0xFFFF) / 65536f;
        }

        static float Ease(float x) => Mathf.SmoothStep(0f, 1f, x);

        // `later`: what he looks at in the end. The operator gets only a short glance.
        const int Operator = 5;
        const float Glance = 1.7f;
        static Vector2 Place(int n, int salt, int[] shares, out Vector2 later)
        {
            // He settles in before he starts to look around.
            if (n <= 0) return later = Places[0];
            int all = 0;
            foreach (int share in shares) all += share;
            float pick = Chance(n, salt) * all;
            int i = 0;
            while (i < shares.Length - 1 && pick >= shares[i]) pick -= shares[i++];
            var stray = new Vector2(9f * Chance(n, salt + 7) - 4.5f, 5f * Chance(n, salt + 13) - 2.5f);
            later = Places[i == Operator ? 0 : i] + stray;
            return Places[i] + stray;
        }

        static float Begin(int n, float seconds, int salt) => (n + .45f * Chance(n, salt + 3)) * seconds;

        public static Look At(float t, int trip, MarianMood mood, float fatigue)
        {
            var (seconds, shares) = Habits[(int)mood];
            int salt = 31 * trip + 5 * (int)mood, n = Mathf.FloorToInt(t / seconds);
            if (t < Begin(n, seconds, salt)) --n;
            // A nervous man looks away before his head gets there. Every look starts where the
            // one before really ended, and what happened four looks ago no longer matters.
            Place(n - 4, salt, shares, out var eyes);
            var head = eyes;
            float way = 0f, age = 0f;
            void Turn(Vector2 to, float spent)
            {
                age = spent;
                way = Mathf.Clamp01((to - eyes).magnitude / 45f);
                eyes = Vector2.Lerp(eyes, to, Ease(spent / (.05f + .05f * way)));
                // A longer way takes longer, a tired man takes his time.
                head = Vector2.Lerp(head, to, Ease((spent - .09f) / ((.42f + .55f * way) * (1f + .4f * fatigue))));
            }
            for (int i = n - 3; i <= n; ++i)
            {
                float left = (i < n ? Begin(i + 1, seconds, salt) : t) - Begin(i, seconds, salt);
                var place = Place(i, salt, shares, out var later);
                bool glance = later != place && left > Glance;
                Turn(place, glance ? Glance : left);
                if (glance) Turn(later, left - Glance);
            }
            // The head stops a little short, the eyes cover the rest.
            head *= .82f;
            return new Look
            {
                yaw = head.x, pitch = head.y,
                eyeX = -Mathf.Clamp((eyes.x - head.x) / 25f, -1f, 1f),
                eyeY = -Mathf.Clamp((eyes.y - head.y) / 19f, -1f, 1f),
                blink = way > .45f ? PassengerFaceRig.Blink(age - .02f, .6f * fatigue) : 0f
            };
        }

        // Metres to his right. Every few seconds his weight goes over to the other leg.
        public static float Shift(float t, int trip)
        {
            const float seconds = 8.3f;
            int salt = 17 * trip + 91, n = Mathf.FloorToInt(t / seconds);
            if (t < Begin(n, seconds, salt)) --n;
            float Side(int k) => k <= 0 ? 0f : (k % 2 == 0 ? 1f : -1f) * (.35f + .65f * Chance(k, salt));
            return .015f * Mathf.Lerp(Side(n - 1), Side(n), Ease((t - Begin(n, seconds, salt)) / 1.5f));
        }
    }
}
