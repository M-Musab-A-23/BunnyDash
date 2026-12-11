using UnityEngine;

namespace BunnyDash
{
    /// <summary>
    /// Whisker Pull pulls in nearby carrots, Burrow Bubble absorbs one crash, Lucky Clover doubles points
    /// and Bounce Paws makes every jump a super hop (high enough to clear carts).
    /// </summary>
    public enum PowerUpType { WhiskerPull, BurrowBubble, LuckyClover, BouncePaws }

    /// <summary>Active power-up timers for one run. Durations grow with shop upgrades.</summary>
    public sealed class PowerUps
    {
        public const int Count = 4;
        static readonly float[] BaseDuration = { 9f, 12f, 10f, 8f };
        public const float SecondsPerUpgrade = 2f;

        public readonly float[] timeLeft = new float[Count];
        public readonly float[] duration = new float[Count];

        public bool Has(PowerUpType p) { return timeLeft[(int)p] > 0f; }
        public float Fraction(PowerUpType p) { int i = (int)p; return duration[i] > 0f ? Mathf.Clamp01(timeLeft[i] / duration[i]) : 0f; }

        public void Give(PowerUpType p, int upgradeLevel)
        {
            int i = (int)p;
            duration[i] = DurationFor(p, upgradeLevel);
            timeLeft[i] = duration[i];
        }

        public void Clear(PowerUpType p) { timeLeft[(int)p] = 0f; }
        public void ClearAll() { for (int i = 0; i < Count; i++) timeLeft[i] = 0f; }

        /// <summary>Counts the timers down; returns the power-up that just ran out, or -1.</summary>
        public int Tick(float dt)
        {
            int expired = -1;
            for (int i = 0; i < Count; i++)
            {
                if (timeLeft[i] <= 0f) continue;
                timeLeft[i] -= dt;
                if (timeLeft[i] <= 0f) { timeLeft[i] = 0f; expired = i; }
            }
            return expired;
        }

        public static float DurationFor(PowerUpType p, int level) { return BaseDuration[(int)p] + level * SecondsPerUpgrade; }

        public static string Name(PowerUpType p)
        {
            switch (p)
            {
                case PowerUpType.WhiskerPull: return "Whisker Pull";
                case PowerUpType.BurrowBubble: return "Burrow Bubble";
                case PowerUpType.LuckyClover: return "Lucky Clover";
                default: return "Bounce Paws";
            }
        }

        public static string Blurb(PowerUpType p)
        {
            switch (p)
            {
                case PowerUpType.WhiskerPull: return "Carrots fly to you";
                case PowerUpType.BurrowBubble: return "Shrugs off one crash";
                case PowerUpType.LuckyClover: return "Double points";
                default: return "Super hops over carts";
            }
        }

        public static Color Tint(PowerUpType p)
        {
            switch (p)
            {
                case PowerUpType.WhiskerPull: return new Color(1f, 0.42f, 0.36f);
                case PowerUpType.BurrowBubble: return new Color(0.35f, 0.7f, 1f);
                case PowerUpType.LuckyClover: return new Color(0.35f, 0.9f, 0.4f);
                default: return new Color(1f, 0.78f, 0.25f);
            }
        }
    }
}
