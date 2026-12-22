using UnityEngine;

namespace CatchTheFruit
{
    /// <summary>
    /// Data-driven configuration asset for the Dynamic Difficulty Adjustment (DDA) Director
    /// and Smart Interstitial Ad Pacing system. Tweak all weights, curves, and safety clamps
    /// directly in the Unity Inspector without modifying code.
    /// </summary>
    [CreateAssetMenu(fileName = "DDAConfig", menuName = "Catch The Fruit/DDA Config", order = 1)]
    public class DDAConfig : ScriptableObject
    {
        [Header("Master Controls & Smoothing")]
        [Tooltip("Master toggle for Dynamic Difficulty Adjustment. When false, all multipliers return 1.0.")]
        public bool enableDDA = true;

        [Tooltip("How quickly live multipliers blend toward target values (per second). Keeps transitions subtle and fair.")]
        [Range(0.5f, 10f)]
        public float multiplierSmoothSpeed = 2.4f;

        [Header("Player Skill & Frustration Telemetry")]
        [Tooltip("Number of recent runs averaged for rolling score, duration, and combo metrics.")]
        [Range(5, 10)]
        public int rollingWindowSize = 8;

        [Tooltip("First N completed runs receive gentle onboarding mercy so new players learn the Sell & Event loop.")]
        [Range(0, 6)]
        public int rookieRunCount = 3;

        [Tooltip("A Double-Tap Sell run shorter than this (seconds) counts as a short/failed run.")]
        public float shortRunDurationThreshold = 18f;

        [Tooltip("A run scoring below this fraction of the player's rolling average counts as a low-scoring run.")]
        [Range(0.15f, 0.75f)]
        public float lowScoreRatioThreshold = 0.45f;

        [Tooltip("Absolute score floor below which a run is considered low-scoring when history is sparse.")]
        public int beginnerMinScoreThreshold = 120;

        [Tooltip("Consecutive short/low-scoring runs required to trigger Mercy / Anti-Churn protection.")]
        [Range(1, 5)]
        public int frustrationTriggerCount = 2;

        [Tooltip("Maximum tracked frustration streak count.")]
        [Range(3, 10)]
        public int maxFrustrationCount = 5;

        [Tooltip("Rolling average score that corresponds to 1.0 normalized score skill.")]
        public int skillScoreCap = 1800;

        [Tooltip("Rolling average run duration (seconds) that corresponds to 1.0 normalized endurance skill.")]
        public float skillDurationCap = 95f;

        [Tooltip("Rolling average sell combo size (fruits per sell) that corresponds to 1.0 normalized combo skill.")]
        public float skillComboCap = 4.5f;

        [Tooltip("Maps Skill Tier (0 = Novice, 1 = Master) to FruitSpawner ramp speed multiplier. Skilled players reach exciting pace faster.")]
        public AnimationCurve skillRampSpeedCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.82f),
            new Keyframe(0.45f, 1.00f),
            new Keyframe(1.00f, 1.32f)
        );

        [Header("1. Mercy / Anti-Churn State (Rage-Quit Protection)")]
        [Tooltip("Spawn rate multiplier in Mercy (< 1 = slightly longer intervals between drops).")]
        public float mercySpawnRateMult = 0.86f;

        [Tooltip("Gravity multiplier in Mercy (< 1 = slightly gentler, easier-to-catch drops).")]
        public float mercyGravityMult = 0.92f;

        [Tooltip("Bomb frequency multiplier in Mercy.")]
        public float mercyBombMult = 0.50f;

        [Tooltip("Heart spawn chance multiplier in Mercy (especially impactful when missing lives).")]
        public float mercyHeartMult = 1.42f;

        [Tooltip("Golden Starfruit spawn multiplier in Mercy.")]
        public float mercyStarfruitMult = 1.18f;

        [Tooltip("Event trigger luck multiplier in Mercy so players experience Fever Events sooner.")]
        public float mercyEventLuckMult = 1.35f;

        [Tooltip("Extra Heart boost multiplier applied when the player is down to their last life (1 HP) in Mercy/Flow.")]
        public float lastLifeHeartExtraMult = 1.15f;

        [Header("2. Flow-State & Run-Length Pacing")]
        [Tooltip("Spawn rate multiplier range across Skill Tier 0 -> 1 in Flow state.")]
        public float flowNoviceSpawnMult = 0.94f;
        public float flowMasterSpawnMult = 1.15f;

        [Tooltip("Gravity multiplier range across Skill Tier 0 -> 1 in Flow state.")]
        public float flowNoviceGravityMult = 0.96f;
        public float flowMasterGravityMult = 1.08f;

        [Tooltip("Bomb frequency multiplier range across Skill Tier 0 -> 1 in Flow state.")]
        public float flowNoviceBombMult = 0.86f;
        public float flowMasterBombMult = 1.14f;

        [Tooltip("Run duration (seconds) after which gentle run-length pacing adds subtle extra tension to avoid endless runs.")]
        public float longRunFatigueStartSeconds = 85f;

        [Tooltip("Seconds over which run-length pacing ramps to its maximum extra tension.")]
        public float longRunFatigueRampSeconds = 60f;

        [Tooltip("Maximum extra tension (0..1) added by long runs.")]
        [Range(0f, 0.40f)]
        public float longRunMaxExtraTension = 0.24f;

        [Header("3. High-Stakes Near-Miss Tension (CLIMAX_PB)")]
        [Tooltip("Minimum existing Personal Best required before PB-approach climax can activate.")]
        public int minBestScoreForPBClimax = 250;

        [Tooltip("Lower bound of PB ratio (e.g. 0.80 = 80% of Personal Best) that activates climax tension.")]
        [Range(0.50f, 0.98f)]
        public float pbApproachMinRatio = 0.80f;

        [Tooltip("Upper bound of PB ratio (e.g. 1.05 = just beat PB by 5%) before returning to Flow.")]
        [Range(1.00f, 1.30f)]
        public float pbApproachMaxRatio = 1.05f;

        [Tooltip("Basket fruit stack count at or above which high-stakes stack climax activates.")]
        [Range(3, 10)]
        public int highBasketStackThreshold = 5;

        [Tooltip("Climax spawn rate multiplier (slightly tighter, exciting drops).")]
        public float climaxSpawnRateMult = 1.16f;

        [Tooltip("Climax gravity multiplier.")]
        public float climaxGravityMult = 1.07f;

        [Tooltip("Climax bomb frequency multiplier (thrilling near-miss chaos without feeling unfair).")]
        public float climaxBombMult = 1.22f;

        [Tooltip("Climax heart spawn multiplier.")]
        public float climaxHeartMult = 0.88f;

        [Tooltip("Climax event luck multiplier (big cash-outs during climax feel epic).")]
        public float climaxEventLuckMult = 1.12f;

        [Header("4. Post-Revive Hero Moment (POST_REVIVE)")]
        [Tooltip("Duration (seconds of active Playing time) of the feel-good Hero Moment after reviving.")]
        public float postReviveHeroDuration = 9.0f;

        [Tooltip("If true, keeps the boosted Event trigger luck active until the player's first Double-Tap Sell after revive (up to +5s grace).")]
        public bool keepEventBoostUntilNextSell = true;

        [Tooltip("Spawn rate multiplier during Post-Revive Hero Moment (clean, controllable rhythm).")]
        public float postReviveSpawnRateMult = 0.92f;

        [Tooltip("Gravity multiplier during Post-Revive Hero Moment.")]
        public float postReviveGravityMult = 0.93f;

        [Tooltip("Bomb frequency multiplier during Post-Revive Hero Moment (super clean drops).")]
        public float postReviveBombMult = 0.35f;

        [Tooltip("Heart spawn multiplier during Post-Revive Hero Moment.")]
        public float postReviveHeartMult = 1.25f;

        [Tooltip("Golden Starfruit spawn multiplier during Post-Revive Hero Moment.")]
        public float postReviveStarfruitMult = 1.40f;

        [Tooltip("Event trigger luck multiplier on the next sell after reviving so watching a rewarded ad feels awesome.")]
        public float postReviveEventLuckMult = 1.70f;

        [Header("Fairness Safety Clamps (Hard Guardrails)")]
        public Vector2 spawnRateMultClamp = new Vector2(0.75f, 1.26f);
        public Vector2 gravityMultClamp = new Vector2(0.88f, 1.13f);
        public Vector2 bombMultClamp = new Vector2(0.25f, 1.30f);
        public Vector2 heartMultClamp = new Vector2(0.75f, 1.65f);
        public Vector2 starfruitMultClamp = new Vector2(0.85f, 1.55f);
        public Vector2 eventLuckMultClamp = new Vector2(0.85f, 1.85f);

        [Tooltip("Absolute hard ceiling on bomb spawn probability regardless of DDA state.")]
        [Range(0.10f, 0.35f)]
        public float absoluteMaxBombChance = 0.25f;

        [Tooltip("Absolute hard ceiling on heart spawn probability regardless of DDA state.")]
        [Range(0.10f, 0.35f)]
        public float absoluteMaxHeartChance = 0.22f;

        [Header("Smart Interstitial Ad Pacing")]
        [Tooltip("Master toggle for Game Over smart interstitial pacing.")]
        public bool enableSmartInterstitials = true;

        [Tooltip("Never show an interstitial on the first N completed runs (e.g., 2 = first eligible on Run 3).")]
        [Range(0, 10)]
        public int minCompletedRunsBeforeInterstitial = 2;

        [Tooltip("Minimum seconds elapsed since any previous ad (rewarded or interstitial) before showing an interstitial.")]
        public float interstitialCooldownSeconds = 90f;

        [Tooltip("Skip interstitial at Game Over if the player already watched a Rewarded Revive ad during that same run.")]
        public bool skipInterstitialAfterReviveInSameRun = true;

        [Tooltip("Skip interstitial when the player is in a high-frustration streak to protect retention.")]
        public bool skipInterstitialOnHighFrustration = true;

        public float ClampSpawnRate(float v) => Mathf.Clamp(v, spawnRateMultClamp.x, spawnRateMultClamp.y);
        public float ClampGravity(float v) => Mathf.Clamp(v, gravityMultClamp.x, gravityMultClamp.y);
        public float ClampBomb(float v) => Mathf.Clamp(v, bombMultClamp.x, bombMultClamp.y);
        public float ClampHeart(float v) => Mathf.Clamp(v, heartMultClamp.x, heartMultClamp.y);
        public float ClampStarfruit(float v) => Mathf.Clamp(v, starfruitMultClamp.x, starfruitMultClamp.y);
        public float ClampEventLuck(float v) => Mathf.Clamp(v, eventLuckMultClamp.x, eventLuckMultClamp.y);

        public float EvaluateSkillRampMultiplier(float skillNormalized)
        {
            if (skillRampSpeedCurve == null || skillRampSpeedCurve.length == 0)
            {
                return Mathf.Lerp(0.82f, 1.32f, Mathf.Clamp01(skillNormalized));
            }
            return Mathf.Clamp(skillRampSpeedCurve.Evaluate(Mathf.Clamp01(skillNormalized)), 0.70f, 1.50f);
        }
    }
}
