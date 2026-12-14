using System;

namespace CapybaraZenForce.Sim
{
    /// <summary>Small maths helpers shared by simulation and procedural generation.</summary>
    public static class MathX
    {
        public const float Pi = 3.14159265358979f;
        public const float Tau = 6.28318530717959f;
        public const float HalfPi = 1.5707963267949f;
        public const float Deg2Rad = Pi / 180f;
        public const float Rad2Deg = 180f / Pi;

        /// <summary>Angle pointing straight up the screen (the player's firing direction).</summary>
        public const float UpAngle = HalfPi;
        /// <summary>Angle pointing straight down the screen (the enemies' default firing direction).</summary>
        public const float DownAngle = -HalfPi;

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float InverseLerp(float a, float b, float v) => Math.Abs(b - a) < 1e-9f ? 0f : (v - a) / (b - a);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Abs(float a) => a < 0f ? -a : a;
        public static float Sign(float a) => a < 0f ? -1f : 1f;
        public static float Sqr(float a) => a * a;

        public static float SmoothStep(float e0, float e1, float v)
        {
            float t = Clamp01((v - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Moves <paramref name="current"/> towards <paramref name="target"/> by at most <paramref name="maxDelta"/>.</summary>
        public static float Approach(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        /// <summary>Wraps an angle to (-π, π].</summary>
        public static float WrapAngle(float a)
        {
            while (a > Pi) a -= Tau;
            while (a <= -Pi) a += Tau;
            return a;
        }

        public static float AngleDelta(float from, float to) => WrapAngle(to - from);

        public static float RotateTowards(float from, float to, float maxDelta)
        {
            float d = AngleDelta(from, to);
            if (Math.Abs(d) <= maxDelta) return to;
            return from + Math.Sign(d) * maxDelta;
        }

        public static float EaseOutCubic(float t) { t = 1f - Clamp01(t); return 1f - t * t * t; }
        public static float EaseInCubic(float t) { t = Clamp01(t); return t * t * t; }
        public static float EaseInOutSine(float t) => -(MathF.Cos(Pi * Clamp01(t)) - 1f) * 0.5f;
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            t = Clamp01(t) - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        /// <summary>Squared distance from point p to segment ab.</summary>
        public static float DistSqPointSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float apx = px - ax, apy = py - ay;
            float len = abx * abx + aby * aby;
            float t = len > 1e-9f ? Clamp01((apx * abx + apy * aby) / len) : 0f;
            float cx = ax + abx * t - px, cy = ay + aby * t - py;
            return cx * cx + cy * cy;
        }

        /// <summary>Parameter (0..1) along segment ab of the point closest to p.</summary>
        public static float ClosestTOnSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float len = abx * abx + aby * aby;
            return len > 1e-9f ? Clamp01(((px - ax) * abx + (py - ay) * aby) / len) : 0f;
        }

        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static int FloorToInt(float v) => (int)MathF.Floor(v);
        public static int CeilToInt(float v) => (int)MathF.Ceiling(v);
    }
}
