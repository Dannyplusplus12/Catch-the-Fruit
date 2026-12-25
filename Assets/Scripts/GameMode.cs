using UnityEngine;

namespace CatchTheFruit
{
    public enum GameMode
    {
        DoubleTapSell = 0, // Default
        Timed30s = 1,
        Hardcore = 2,
        DailyOrder = 3,
        Craving = 4
    }

    public struct DopamineTierStyle
    {
        public int TierIndex; // 0 = Small, 1 = Nice, 2 = Big, 3 = Mega/Jackpot
        public Color PrimaryColor;
        public Color ShimmerColor;
        public bool UseShimmer;
        public float PopupScale;
        public float HudPunchScale;
        public string Callout;
    }

    public static class GameModeInfo
    {
        public static string GetDisplayName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Timed30s: return "30s HARVEST";
                case GameMode.Hardcore: return "HARDCORE";
                case GameMode.DailyOrder: return "DAILY ORDER";
                case GameMode.Craving: return "CRAVING";
                default: return "DOUBLE-TAP SELL";
            }
        }

        public static string GetShortCardTitle(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Timed30s: return "30S HARVEST";
                case GameMode.Hardcore: return "HARDCORE";
                case GameMode.DailyOrder: return "DAILY ORDER";
                case GameMode.Craving: return "CRAVING";
                default: return "DOUBLE-TAP";
            }
        }

        public static string GetSubtitle(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Timed30s: return "30s timer! Only fruits inside at 0.0s score";
                case GameMode.Hardcore: return "1 HP • Fast pace from 0s • 2x Meta Coins!";
                case GameMode.DailyOrder: return "Complete today's market order for a big coin bonus!";
                case GameMode.Craving: return "Catch ONLY the target fruit • Wrong fruit explodes!";
                default: return "Stack fruits & double-tap anywhere for combo cash-out!";
            }
        }

        public static string GetBestScoreKey(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Timed30s: return "BestScore_Timed30s";
                case GameMode.Hardcore: return "BestScore_Hardcore";
                case GameMode.DailyOrder: return "BestScore_DailyOrder";
                case GameMode.Craving: return "BestScore_Craving";
                default: return "BestScore_DoubleTapSell";
            }
        }

        public static bool UsesLives(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Timed30s:
                    return false;
                case GameMode.DoubleTapSell:
                case GameMode.Hardcore:
                case GameMode.DailyOrder:
                case GameMode.Craving:
                default:
                    return true;
            }
        }

        public static bool UsesDoubleTapSell(GameMode mode)
        {
            return mode != GameMode.Timed30s;
        }

        public static DopamineTierStyle GetDopamineStyle(int points, float multiplier = 1f)
        {
            if (points >= 250 || multiplier >= 3.0f)
            {
                return new DopamineTierStyle
                {
                    TierIndex = 3,
                    PrimaryColor = new Color(1.00f, 0.92f, 0.16f, 1f), // High-contrast Radiant Golden-Yellow
                    ShimmerColor = new Color(1.00f, 0.34f, 0.78f, 1f), // Arcade Magenta-Gold Flash
                    UseShimmer = true,
                    PopupScale = 1.62f,
                    HudPunchScale = 1.48f,
                    Callout = "JACKPOT!"
                };
            }

            if (points >= 120 || multiplier >= 2.0f)
            {
                return new DopamineTierStyle
                {
                    TierIndex = 2,
                    PrimaryColor = new Color(1.00f, 0.56f, 0.10f, 1f), // Electric Tangerine
                    ShimmerColor = new Color(1.00f, 0.92f, 0.36f, 1f),
                    UseShimmer = true,
                    PopupScale = 1.42f,
                    HudPunchScale = 1.38f,
                    Callout = "JUICY!"
                };
            }

            if (points >= 50 || multiplier >= 1.2f)
            {
                return new DopamineTierStyle
                {
                    TierIndex = 1,
                    PrimaryColor = new Color(1.00f, 0.90f, 0.18f, 1f), // Sunshine Gold
                    ShimmerColor = Color.white,
                    UseShimmer = false,
                    PopupScale = 1.22f,
                    HudPunchScale = 1.24f,
                    Callout = "NICE!"
                };
            }

            return new DopamineTierStyle
            {
                TierIndex = 0,
                PrimaryColor = new Color(1.00f, 0.99f, 0.88f, 1f), // Crisp Cream White
                ShimmerColor = Color.white,
                UseShimmer = false,
                PopupScale = 1.02f,
                HudPunchScale = 1.14f,
                Callout = string.Empty
            };
        }

        public static Color GetStackHeatColor(int count)
        {
            if (count <= 0) return new Color(0.24f, 0.34f, 0.52f, 0.95f); // Calm Slate Blue
            if (count == 1) return new Color(0.20f, 0.68f, 0.92f, 0.98f); // Sky Blue (1.0x)
            if (count == 2) return new Color(0.22f, 0.78f, 0.34f, 0.98f); // Vibrant Lime (1.2x)
            if (count == 3) return new Color(0.96f, 0.72f, 0.10f, 0.98f); // Golden Amber (1.5x)
            if (count == 4) return new Color(1.00f, 0.44f, 0.10f, 0.98f); // Fiery Orange (2.0x)
            return new Color(0.94f, 0.18f, 0.56f, 1.00f);                 // Electric Magenta (2.5x+)
        }
    }
}
