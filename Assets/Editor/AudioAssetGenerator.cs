using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatchTheFruit.EditorTools
{
    /// <summary>
    /// Generates the full "Catch the Fruit" Neo-Pop Sticker Bomb audio library:
    /// - 9 sample-locked 128 BPM 60.0s theme BGM stems (3 themes x Base / Energy / RushPerc)
    /// - 1 warm 128 BPM 45.0s Upgrade Shop loop
    /// - 22 crisp, punchy mono SFX WAVs carved to shine inside the BGM's 1.5–4 kHz pocket
    /// Automatically configures AudioImporter settings, wires all ThemeDefinition assets,
    /// and wires AudioManager in MainScene.unity.
    /// </summary>
    public static class AudioAssetGenerator
    {
        private const int SampleRate = 44100;
        private const float Bpm = 128f;
        private const string BgmFolder = "Assets/Audio/BGM";
        private const string SfxFolder = "Assets/Audio/SFX";

        // Shared 8-note signature motif (F Major / Future-Funk hook):
        // C5, D5, F5, G5, A5, F5, D5, C5
        private static readonly int[] SignatureMotif = { 72, 74, 77, 79, 81, 77, 74, 72 };

        // Chord voicings for 32-bar structure (A, A', B, C)
        private struct ChordDef
        {
            public int Root;     // Bass root MIDI (octave 2-3)
            public int Fifth;    // Bass fifth MIDI
            public int Approach; // Walk/chromatic approach to next bar
            public int[] Keys;   // 4-note chord voicing (MIDI 53-74)
        }

        private static readonly ChordDef[] Progression32 = BuildProgression32();
        // Half-bar turnaround override for C section (bars 24..31): second chord on beat 3
        private static readonly int[] TurnaroundSecondBass = { 48, 50, 45, 48, 46, 48, 45, 48 };

        private static ChordDef[] BuildProgression32()
        {
            // Core 8-bar A/A': Bbmaj7 | C9 | Am7 | Dm9 | Gm9 | C13 | Fmaj9 | F6/9
            ChordDef bbMaj7 = new ChordDef { Root = 46, Fifth = 53, Approach = 47, Keys = new[] { 58, 62, 65, 69 } };
            ChordDef c9     = new ChordDef { Root = 48, Fifth = 55, Approach = 46, Keys = new[] { 55, 58, 62, 64 } };
            ChordDef aMin7  = new ChordDef { Root = 45, Fifth = 52, Approach = 49, Keys = new[] { 55, 60, 64, 67 } };
            ChordDef dMin9  = new ChordDef { Root = 50, Fifth = 57, Approach = 44, Keys = new[] { 57, 60, 64, 65 } };
            ChordDef gMin9  = new ChordDef { Root = 43, Fifth = 50, Approach = 47, Keys = new[] { 58, 62, 65, 69 } };
            ChordDef c13    = new ChordDef { Root = 48, Fifth = 55, Approach = 42, Keys = new[] { 58, 62, 64, 69 } };
            ChordDef fMaj9  = new ChordDef { Root = 41, Fifth = 48, Approach = 43, Keys = new[] { 57, 60, 64, 67 } };
            ChordDef f69    = new ChordDef { Root = 41, Fifth = 48, Approach = 45, Keys = new[] { 57, 62, 65, 67 } };

            // B section colors
            ChordDef bDim7  = new ChordDef { Root = 47, Fifth = 53, Approach = 46, Keys = new[] { 56, 59, 62, 65 } };
            ChordDef d7s9   = new ChordDef { Root = 50, Fifth = 57, Approach = 44, Keys = new[] { 57, 60, 66, 69 } };
            ChordDef c9sus4 = new ChordDef { Root = 48, Fifth = 55, Approach = 47, Keys = new[] { 58, 62, 65, 67 } };

            return new[]
            {
                // Section A (0-7)
                bbMaj7, c9, aMin7, dMin9, gMin9, c13, fMaj9, f69,
                // Section A' (8-15)
                bbMaj7, c9, aMin7, dMin9, gMin9, c13, fMaj9, f69,
                // Section B — Chorus Lift (16-23)
                bbMaj7, bDim7, aMin7, d7s9, gMin9, aMin7, bbMaj7, c9sus4,
                // Section C — Funky Turnaround (24-31)
                bbMaj7, aMin7, gMin9, bbMaj7, c9, aMin7, gMin9, c13
            };
        }

        private enum ThemeStyle { SunburstMarket, NeonArcade, MangaZine }

        // ------------------------------------------------------------------
        // Public Menu Entry Point
        // ------------------------------------------------------------------
        [MenuItem("Catch The Fruit/Generate Audio Assets & Wire Scene")]
        public static void GenerateAllAudioAndWireScene()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            EnsureFolders();

            // 1. Generate 3 Theme stem triplets (60.0s each, exact 32 bars @ 128 BPM)
            GenerateThemeStems(ThemeStyle.SunburstMarket, "BGM_SunburstMarket", 20261);
            GenerateThemeStems(ThemeStyle.NeonArcade,     "BGM_NeonArcade",     20262);
            GenerateThemeStems(ThemeStyle.MangaZine,      "BGM_MangaZine",      20263);

            // 2. Generate Upgrade Shop loop (45.0s, exact 24 bars @ 128 BPM)
            GenerateUpgradeShopBgm("BGM_UpgradeShop", 20264);

            // 3. Generate all 22 crisp Mono SFX WAVs
            GenerateAllSfx();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 4. Apply optimized AudioImporter settings
            ConfigureAllImporters();

            // 5. Wire ThemeDefinition ScriptableObjects
            WireThemeAssets();

            // 6. Wire AudioManager in MainScene.unity (or active scene if it is MainScene)
            WireAudioManagerInMainScene();

            AssetDatabase.SaveAssets();
            sw.Stop();
            Debug.Log($"[AudioAssetGenerator] Generated 10 BGM WAVs + 22 SFX WAVs, configured importers, and wired themes + MainScene AudioManager in {sw.Elapsed.TotalSeconds:F2}s.");
        }

        // ------------------------------------------------------------------
        // Shared Wiring Helper (also called by CatchTheFruitSceneBuilder)
        // ------------------------------------------------------------------
        public static void WireThemeDefinitionStems(ThemeDefinition theme, string themePrefix)
        {
            if (theme == null) return;
            var baseClip = LoadClip($"{BgmFolder}/{themePrefix}_Base.wav");
            var energyClip = LoadClip($"{BgmFolder}/{themePrefix}_Energy.wav");
            var rushClip = LoadClip($"{BgmFolder}/{themePrefix}_RushPerc.wav");

            if (baseClip != null) theme.bgmBaseStem = baseClip;
            if (energyClip != null) theme.bgmEnergyStem = energyClip;
            if (rushClip != null) theme.bgmRushPercStem = rushClip;
            EditorUtility.SetDirty(theme);
        }

        public static void WireAudioManagerInEditor(AudioManager am)
        {
            if (am == null) return;
            var so = new SerializedObject(am);

            SetClipProp(so, "bgmUpgradeShopClip",    $"{BgmFolder}/BGM_UpgradeShop.wav");
            SetClipProp(so, "fallbackBgmBaseClip",   $"{BgmFolder}/BGM_SunburstMarket_Base.wav");
            SetClipProp(so, "fallbackBgmEnergyClip", $"{BgmFolder}/BGM_SunburstMarket_Energy.wav");
            SetClipProp(so, "fallbackBgmRushPercClip", $"{BgmFolder}/BGM_SunburstMarket_RushPerc.wav");

            SetClipProp(so, "catchPopClip",          $"{SfxFolder}/SFX_CatchPop.wav");
            SetClipProp(so, "cashOutSmallClip",      $"{SfxFolder}/SFX_CashOut_Small.wav");
            SetClipProp(so, "cashOutMediumClip",     $"{SfxFolder}/SFX_CashOut_Medium.wav");
            SetClipProp(so, "cashOutHeavyClip",      $"{SfxFolder}/SFX_CashOut_Heavy.wav");
            SetClipProp(so, "cashOutClip",           $"{SfxFolder}/SFX_CashOut_Medium.wav");
            SetClipProp(so, "bombFuseWarningClip",   $"{SfxFolder}/SFX_BombFuseBeep.wav");
            SetClipProp(so, "bombBoomClip",          $"{SfxFolder}/SFX_BombBoom.wav");
            SetClipProp(so, "rushWarningClip",       $"{SfxFolder}/SFX_RushWarning.wav");
            SetClipProp(so, "comboChimeClip",        $"{SfxFolder}/SFX_ComboChime.wav");
            SetClipProp(so, "starfruitFanfareClip",  $"{SfxFolder}/SFX_StarfruitFanfare.wav");
            SetClipProp(so, "healChimeClip",         $"{SfxFolder}/SFX_HealChime.wav");
            SetClipProp(so, "spillWhooshClip",       $"{SfxFolder}/SFX_SpillWhoosh.wav");
            SetClipProp(so, "lifeLostClip",          $"{SfxFolder}/SFX_LifeLost.wav");
            SetClipProp(so, "emptyThudClip",         $"{SfxFolder}/SFX_EmptyThud.wav");
            SetClipProp(so, "eventStartClip",        $"{SfxFolder}/SFX_EventStart.wav");
            SetClipProp(so, "eventEndClip",          $"{SfxFolder}/SFX_EventEnd.wav");
            SetClipProp(so, "reviveSuccessClip",     $"{SfxFolder}/SFX_ReviveSuccess.wav");
            SetClipProp(so, "countdownTickClip",     $"{SfxFolder}/SFX_CountdownTick.wav");
            SetClipProp(so, "countdownGoClip",       $"{SfxFolder}/SFX_CountdownGo.wav");

            SetClipProp(so, "buttonClickClip",       $"{SfxFolder}/SFX_UITap_Plastic.wav");
            SetClipProp(so, "uiStickerTapClip",      $"{SfxFolder}/SFX_UISticker.wav");
            SetClipProp(so, "upgradeStampClip",      $"{SfxFolder}/SFX_UpgradeStamp.wav");
            SetClipProp(so, "eventUnlockStampClip",  $"{SfxFolder}/SFX_EventUnlockStamp.wav");

            SerializedProperty menuScaleProp = so.FindProperty("bgmMenuVolumeScale");
            if (menuScaleProp != null) menuScaleProp.floatValue = 0.66f;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(am);
        }

        private static void SetClipProp(SerializedObject so, string propName, string assetPath)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null) return;
            AudioClip clip = LoadClip(assetPath);
            if (clip != null) prop.objectReferenceValue = clip;
        }

        private static AudioClip LoadClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        private static void EnsureFolders()
        {
            Directory.CreateDirectory(Path.GetFullPath(BgmFolder));
            Directory.CreateDirectory(Path.GetFullPath(SfxFolder));
        }

        private static void WireThemeAssets()
        {
            WireThemePath("Assets/Resources/Themes/Theme_SunburstMarket.asset", "BGM_SunburstMarket");
            WireThemePath("Assets/Resources/Themes/Theme_NeonArcade.asset", "BGM_NeonArcade");
            WireThemePath("Assets/Resources/Themes/Theme_MangaZine.asset", "BGM_MangaZine");
        }

        private static void WireThemePath(string assetPath, string bgmPrefix)
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeDefinition>(assetPath);
            if (theme == null)
            {
                Debug.LogWarning($"[AudioAssetGenerator] Missing theme asset at {assetPath}");
                return;
            }
            WireThemeDefinitionStems(theme, bgmPrefix);
        }

        private static void WireAudioManagerInMainScene()
        {
            const string mainScenePath = "Assets/Scenes/MainScene.unity";
            Scene active = SceneManager.GetActiveScene();
            bool openedTemp = false;

            if (active.path != mainScenePath)
            {
                if (!File.Exists(Path.GetFullPath(mainScenePath)))
                {
                    Debug.LogWarning("[AudioAssetGenerator] MainScene.unity not found.");
                    return;
                }
                if (active.isDirty)
                {
                    Debug.LogWarning("[AudioAssetGenerator] Active scene has unsaved changes; skipping automatic MainScene save.");
                    return;
                }
                active = EditorSceneManager.OpenScene(mainScenePath, OpenSceneMode.Single);
                openedTemp = true;
            }

            AudioManager am = UnityEngine.Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
            if (am == null)
            {
                Debug.LogWarning("[AudioAssetGenerator] AudioManager not found in MainScene.unity.");
                return;
            }

            WireAudioManagerInEditor(am);
            EditorSceneManager.MarkSceneDirty(active);
            EditorSceneManager.SaveScene(active);

            if (openedTemp)
            {
                Debug.Log("[AudioAssetGenerator] Opened and saved MainScene.unity with wired AudioManager.");
            }
        }

        // ------------------------------------------------------------------
        // AudioImporter Configuration
        // ------------------------------------------------------------------
        private static void ConfigureAllImporters()
        {
            // BGM: Stereo, CompressedInMemory (Vorbis q=0.72), PreserveSampleRate, Preload=true (zero-latency sample lock!)
            string[] bgmFiles = Directory.GetFiles(Path.GetFullPath(BgmFolder), "*.wav");
            for (int i = 0; i < bgmFiles.Length; i++)
            {
                string assetPath = $"{BgmFolder}/{Path.GetFileName(bgmFiles[i])}";
                var imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (imp == null) continue;

                imp.forceToMono = false;
                imp.loadInBackground = false;
                imp.ambisonic = false;

                var settings = imp.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.72f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = true;
                imp.defaultSampleSettings = settings;
                imp.SaveAndReimport();
            }

            // SFX: Mono, DecompressOnLoad, PCM for crisp short clicks (<0.15s) else ADPCM, PreserveSampleRate
            string[] sfxFiles = Directory.GetFiles(Path.GetFullPath(SfxFolder), "*.wav");
            for (int i = 0; i < sfxFiles.Length; i++)
            {
                string fileName = Path.GetFileName(sfxFiles[i]);
                string assetPath = $"{SfxFolder}/{fileName}";
                var imp = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (imp == null) continue;

                bool isTinyClick = fileName.Contains("CatchPop") || fileName.Contains("UITap") || fileName.Contains("UISticker") || fileName.Contains("EmptyThud");

                imp.forceToMono = true;
                imp.loadInBackground = false;
                imp.ambisonic = false;

                var settings = imp.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = isTinyClick ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                settings.preloadAudioData = true;
                imp.defaultSampleSettings = settings;
                imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        // BGM Stem Synthesis (32 bars @ 128 BPM = exact 60.000s)
        // ------------------------------------------------------------------
        private static void GenerateThemeStems(ThemeStyle style, string prefix, int seed)
        {
            const int bars = 32;
            const int beatsPerBar = 4;
            const int totalBeats = bars * beatsPerBar; // 128 beats = exact 60.0s @ 128 BPM
            int totalFrames = Mathf.RoundToInt((totalBeats * 60f / Bpm) * SampleRate); // 2,646,000 frames

            float[] baseL = new float[totalFrames];
            float[] baseR = new float[totalFrames];
            float[] engL = new float[totalFrames];
            float[] engR = new float[totalFrames];
            float[] rushL = new float[totalFrames];
            float[] rushR = new float[totalFrames];

            float stepDur = (60f / Bpm) * 0.25f; // 16th note = 0.1171875s
            var rng = new System.Random(seed);

            // Slight swing feel on Manga Zine & Sunburst Market for groovy pocket
            float swingRatio = style == ThemeStyle.MangaZine ? 0.14f : (style == ThemeStyle.SunburstMarket ? 0.08f : 0.02f);

            int totalSteps = bars * 16;
            for (int step = 0; step < totalSteps; step++)
            {
                int bar = step / 16;
                int s = step % 16;
                int section = bar / 8; // 0=A, 1=A', 2=B, 3=C
                ChordDef chord = Progression32[bar];

                float swingOffset = (s % 2 == 1) ? (stepDur * swingRatio) : 0f;
                int start = Mathf.RoundToInt((step * stepDur + swingOffset) * SampleRate) % totalFrames;

                // Determine bass root (C section changes chord on beat 3)
                int bassRoot = (section == 3 && s >= 8) ? TurnaroundSecondBass[bar - 24] : chord.Root;
                int bassFifth = bassRoot + 7;

                // ---- BASS & KEYS / ARPS / PAD (Base stem — chill warm bed for Main Menu) ----
                RenderBassStep(baseL, baseR, totalFrames, start, s, bar, section, bassRoot, bassFifth, chord.Approach, style, stepDur);
                RenderHarmonyStep(baseL, baseR, totalFrames, start, s, bar, section, chord, style, stepDur);

                // ---- KICK (Energy stem — full drum kit drops cleanly when Gameplay starts!) ----
                bool kickHit = (s == 0 || s == 4 || s == 8 || s == 12);
                if (style == ThemeStyle.SunburstMarket && s == 10) kickHit = true;
                if (style == ThemeStyle.MangaZine && (s == 0 || s == 6 || s == 8 || s == 14)) kickHit = true;
                if (kickHit)
                {
                    float kickPunch = style == ThemeStyle.NeonArcade ? 1.05f : (style == ThemeStyle.MangaZine ? 0.90f : 0.98f);
                    float kickDecay = style == ThemeStyle.MangaZine ? 15.5f : (style == ThemeStyle.NeonArcade ? 10.5f : 12.5f);
                    float startHz = style == ThemeStyle.NeonArcade ? 168f : 150f;
                    AddKick(engL, engR, totalFrames, start, startHz, 44f, kickDecay, 0.46f * kickPunch);
                }

                // ---- ENERGY STEM: Claps / Snare / Hats / Tambourine ----
                RenderEnergyPercStep(engL, engR, totalFrames, start, s, bar, section, style, stepDur, rng);

                // ---- ENERGY STEM: Shared 8-Note Signature Motif + Brass/Synth/Guitar Stabs ----
                RenderMotifAndStabsStep(engL, engR, totalFrames, start, s, bar, section, chord, style, stepDur, rng);

                // ---- RUSH PERC STEM: 30S Harvest Final 10 Seconds ----
                RenderRushPercStep(rushL, rushR, totalFrames, start, s, bar, style, stepDur, rng);
            }

            // Add subtle stereo ping-pong echo to Energy stem for Neon Arcade & Sunburst sparkle
            if (style == ThemeStyle.NeonArcade)
            {
                int delaySamples = Mathf.RoundToInt(stepDur * 3f * SampleRate); // dotted 8th
                ApplyStereoPingPong(engL, engR, totalFrames, delaySamples, 0.24f, 0.28f);
            }
            else if (style == ThemeStyle.SunburstMarket)
            {
                int delaySamples = Mathf.RoundToInt(stepDur * 2f * SampleRate); // 8th
                ApplyStereoPingPong(engL, engR, totalFrames, delaySamples, 0.14f, 0.18f);
            }

            // Master Mix Conditioning: 35 Hz HPF + EQ pocket @ 2.5 kHz (Q=0.95) + RMS-targeted bus glue saturation + peak cap
            ConditionAndNormalizeBgm(baseL, baseR, totalFrames, midDipDb: -5.0f, targetPeak: 0.72f, targetRmsDb: -18.5f);
            ConditionAndNormalizeBgm(engL, engR, totalFrames, midDipDb: -5.2f, targetPeak: 0.88f, targetRmsDb: -14.8f);
            ConditionAndNormalizeBgm(rushL, rushR, totalFrames, midDipDb: -5.2f, targetPeak: 0.84f, targetRmsDb: -16.8f);

            WriteStereoWav($"{BgmFolder}/{prefix}_Base.wav", baseL, baseR);
            WriteStereoWav($"{BgmFolder}/{prefix}_Energy.wav", engL, engR);
            WriteStereoWav($"{BgmFolder}/{prefix}_RushPerc.wav", rushL, rushR);
        }

        private static void RenderBassStep(float[] L, float[] R, int total, int start, int s, int bar, int section,
            int root, int fifth, int approach, ThemeStyle style, float stepDur)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Funky tropical electric bass bounce
                int midi = -1;
                bool slapPop = false;
                if (s == 0 || s == 6 || s == 8) midi = root;
                else if (s == 3) { midi = root + 12; slapPop = true; }
                else if (s == 10 || s == 14) midi = fifth;
                else if (s == 15 && bar % 2 == 1) midi = approach;
                if (midi < 0) return;

                float freq = MidiToHz(midi);
                int len = Mathf.RoundToInt(stepDur * (slapPop ? 1.2f : 1.75f) * SampleRate);
                float phase = 0f;
                for (int n = 0; n < len; n++)
                {
                    float sec = (float)n / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.004f) * Mathf.Exp(-sec * (slapPop ? 12f : 7.5f));
                    phase += freq / SampleRate;
                    float w = phase * 2f * Mathf.PI;
                    float pluck = Mathf.Exp(-sec * 24f) * (slapPop ? 0.45f : 0.22f);
                    float sig = (Mathf.Sin(w) * 0.70f + Mathf.Sin(w * 2f) * (0.24f + pluck) + Mathf.Sin(w * 3f) * pluck * 0.5f) * env * 0.34f;
                    int idx = (start + n) % total;
                    L[idx] += sig;
                    R[idx] += sig;
                }
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Punchy 80s slap/saw bass with resonant LP sweep on every 8th note
                if (s % 2 != 0) return;
                bool octaveUp = (s == 2 || s == 6 || s == 10 || s == 14);
                int midi = octaveUp ? root + 12 : root;
                float freq = MidiToHz(midi);
                int len = Mathf.RoundToInt(stepDur * 1.55f * SampleRate);
                float phase = 0f;
                float lp1 = 0f, lp2 = 0f;

                for (int n = 0; n < len; n++)
                {
                    float sec = (float)n / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.003f) * Mathf.Exp(-sec * 9.5f);
                    phase += freq / SampleRate;
                    float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
                    float sub = Mathf.Sin(phase * 2f * Mathf.PI) * 0.45f;
                    float cutoff = Mathf.Lerp(1100f, 180f, Mathf.Clamp01(sec / 0.11f));
                    float alpha = Mathf.Clamp01(2f * Mathf.PI * cutoff / SampleRate);
                    lp1 += alpha * (saw - lp1);
                    lp2 += alpha * (lp1 - lp2);
                    float sig = (lp2 * 0.65f + sub) * env * (octaveUp ? 0.24f : 0.34f);
                    int idx = (start + n) % total;
                    L[idx] += sig;
                    R[idx] += sig;
                }
            }
            else // MangaZine: walking + slap jazz bass
            {
                int midi = -1;
                bool pop = false;
                if (s == 0) midi = root;
                else if (s == 4) midi = root + 3; // playful minor/blues color passing
                else if (s == 6) { midi = root + 12; pop = true; }
                else if (s == 8) midi = fifth;
                else if (s == 11) { midi = root + 10; pop = true; }
                else if (s == 12) midi = approach;
                else if (s == 14 && section >= 1) midi = approach + (bar % 2 == 0 ? 1 : -1);
                if (midi < 0) return;

                float freq = MidiToHz(midi);
                int len = Mathf.RoundToInt(stepDur * (pop ? 1.0f : 1.65f) * SampleRate);
                float phase = 0f;
                for (int n = 0; n < len; n++)
                {
                    float sec = (float)n / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.0025f) * Mathf.Exp(-sec * (pop ? 16f : 9.0f));
                    phase += freq / SampleRate;
                    float frac = phase - Mathf.Floor(phase);
                    float tri = 4f * Mathf.Abs(frac - 0.5f) - 1f;
                    float snap = Mathf.Exp(-sec * 32f) * (pop ? 0.55f : 0.28f) * Mathf.Sin(phase * 6f * Mathf.PI);
                    float sig = (tri * 0.72f + Mathf.Sin(phase * 2f * Mathf.PI) * 0.28f + snap) * env * 0.32f;
                    int idx = (start + n) % total;
                    L[idx] += sig;
                    R[idx] += sig;
                }
            }
        }

        private static void RenderHarmonyStep(float[] L, float[] R, int total, int start, int s, int bar, int section,
            ChordDef chord, ThemeStyle style, float stepDur)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Warm Rhodes offbeat stabs + gentle marimba arp texture
                if (s == 2 || s == 6 || s == 10 || s == 14)
                {
                    AddElectricPianoChord(L, R, total, start, chord.Keys, stepDur * 1.9f, 0.085f, pan: -0.18f);
                }
                int[] arpOrder = { 0, 2, 1, 3 };
                if (s % 2 == 0)
                {
                    int note = chord.Keys[arpOrder[(s / 2) % 4]] + 12;
                    float pan = (s % 4 == 0) ? -0.35f : 0.35f;
                    AddMarimbaNote(L, R, total, start, MidiToHz(note), stepDur * 1.8f, 0.095f, pan);
                }
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Bright stereo 16th-note synthwave arpeggio
                int arpIdx = (s + bar) % 4;
                int note = chord.Keys[arpIdx] + (s >= 8 ? 12 : 0);
                float pan = Mathf.Sin(s * 0.9f) * 0.55f;
                AddSynthArpNote(L, R, total, start, MidiToHz(note), stepDur * 1.15f, 0.085f, pan);

                // Lush Juno pad chord on downbeat
                if (s == 0 || (section == 2 && s == 8))
                {
                    AddSoftPadChord(L, R, total, start, chord.Keys, stepDur * (section == 2 ? 7.6f : 14.8f), 0.055f);
                }
            }
            else // MangaZine: percussive clavinet / vintage organ comping
            {
                if (s == 0 || s == 3 || s == 6 || s == 10 || s == 13)
                {
                    float gain = (s == 0 || s == 6) ? 0.095f : 0.068f;
                    AddClavChord(L, R, total, start, chord.Keys, stepDur * 1.15f, gain, pan: -0.22f);
                }
                if (section >= 1 && s == 8)
                {
                    AddOrganChord(L, R, total, start, chord.Keys, stepDur * 5.2f, 0.052f, pan: 0.25f);
                }
            }
        }

        private static void RenderEnergyPercStep(float[] L, float[] R, int total, int start, int s, int bar, int section,
            ThemeStyle style, float stepDur, System.Random rng)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                if (s == 4 || s == 12) AddClap(L, R, total, start, 0.24f, 0.0f, rng);
                // Sparkling tambourine offbeats
                if (s == 2 || s == 6 || s == 10 || s == 14) AddTambourine(L, R, total, start, 0.14f, 0.32f, rng);
                else if (s % 2 == 1) AddTambourine(L, R, total, start, 0.05f, -0.28f, rng);
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Tight 80s gated snare on 2 & 4
                if (s == 4 || s == 12) AddGatedSnare(L, R, total, start, 0.28f, rng);
                if (s == 2 || s == 6 || s == 10 || s == 14) AddHiHat(L, R, total, start, 0.09f, 0.055f, 0.30f, rng);
                else if (s % 4 == 0) AddHiHat(L, R, total, start, 0.045f, 0.025f, -0.25f, rng);
            }
            else // MangaZine: dry & tight crack snare + ghost notes + crisp hat barks
            {
                if (s == 4 || s == 12) AddDryCrackSnare(L, R, total, start, 0.20f, rng);
                else if (s == 7 || s == 9 || s == 15) AddDryCrackSnare(L, R, total, start, 0.065f, rng); // cheeky ghost notes
                if (s == 2 || s == 6 || s == 10 || s == 14) AddHiHat(L, R, total, start, 0.095f, s == 14 ? 0.095f : 0.042f, 0.28f, rng);
            }

            // Fill cue at end of 8-bar sections
            if (bar % 8 == 7 && (s == 12 || s == 14 || s == 15))
            {
                AddTom(L, R, total, start, s == 12 ? 190f : (s == 14 ? 155f : 125f), 0.18f, (s - 13.5f) * 0.25f);
            }
        }

        private static void RenderMotifAndStabsStep(float[] L, float[] R, int total, int start, int s, int bar, int section,
            ChordDef chord, ThemeStyle style, float stepDur, System.Random rng)
        {
            // Signature 8-note motif rhythm map + active call-and-response continuation on bar 2
            int phraseBar = bar % 2;
            int localMotifIdx = -1;
            bool isContinuation = false;
            if (phraseBar == 0)
            {
                if (s == 0) localMotifIdx = 0;
                else if (s == 3) localMotifIdx = 1;
                else if (s == 6) localMotifIdx = 2;
                else if (s == 10) localMotifIdx = 3;
                else if (s == 12) localMotifIdx = 4;
            }
            else
            {
                if (s == 0) localMotifIdx = 5;
                else if (s == 3) localMotifIdx = 6;
                else if (s == 6) localMotifIdx = 7;
                else if (s == 10) { localMotifIdx = 2; isContinuation = true; }
                else if (s == 12) { localMotifIdx = (section == 2 ? 4 : 3); isContinuation = true; }
                else if (s == 14) { localMotifIdx = (section == 2 ? 5 : 4); isContinuation = true; }
            }

            if (localMotifIdx >= 0)
            {
                int midi = SignatureMotif[localMotifIdx];
                if (section == 2 && localMotifIdx >= 3) midi += 2; // energetic lift in chorus
                else if (section == 3) midi += (bar % 4 == 3 ? 3 : 0);
                if (isContinuation && bar % 4 == 3) midi += 2;

                float freq = MidiToHz(midi);
                float noteLen = stepDur * (isContinuation ? 1.85f : (localMotifIdx == 7 ? 3.0f : 2.3f));
                float vel = isContinuation ? 0.86f : 1.0f;

                if (style == ThemeStyle.SunburstMarket)
                {
                    AddMarimbaNote(L, R, total, start, freq, noteLen, 0.34f * vel, -0.10f);
                    AddPopPluckNote(L, R, total, start, freq, noteLen * 0.95f, 0.24f * vel, 0.14f);
                }
                else if (style == ThemeStyle.NeonArcade)
                {
                    AddSquareLeadNote(L, R, total, start, freq, noteLen, 0.32f * vel, 0.08f);
                    AddSynthArpNote(L, R, total, start, freq * 2f, noteLen * 0.65f, 0.13f * vel, -0.18f);
                }
                else // MangaZine: bold crunchy funk guitar & clav/organ lead
                {
                    if (localMotifIdx % 2 == 0)
                    {
                        AddFunkGuitarNote(L, R, total, start, freq, noteLen, 0.42f * vel, -0.20f, rng);
                        AddClavChord(L, R, total, start, new[] { midi }, noteLen * 0.65f, 0.16f * vel, 0.22f);
                    }
                    else
                    {
                        AddClavChord(L, R, total, start, new[] { midi, midi - 12 }, noteLen * 0.88f, 0.28f * vel, 0.18f);
                    }
                }
            }

            // Punchy funky chord stabs (Brass for Sunburst, Retro Synth for Neon, Crunchy Guitar for Manga)
            bool stabHit = (bar % 2 == 0 && (s == 0 || s == 3 || s == 14)) || (bar % 2 == 1 && (s == 6 || s == 10));
            if (stabHit)
            {
                if (style == ThemeStyle.SunburstMarket)
                {
                    AddBrassStab(L, R, total, start, chord.Keys, stepDur * 1.55f, 0.24f);
                }
                else if (style == ThemeStyle.NeonArcade)
                {
                    AddSynthArpNote(L, R, total, start, MidiToHz(chord.Keys[1] + 12), stepDur * 1.75f, 0.20f, -0.32f);
                    AddSynthArpNote(L, R, total, start, MidiToHz(chord.Keys[3] + 12), stepDur * 1.55f, 0.16f, 0.34f);
                }
                else
                {
                    AddFunkGuitarChord(L, R, total, start, chord.Keys, stepDur * 1.05f, 0.24f, rng);
                }
            }
        }

        private static void RenderRushPercStep(float[] L, float[] R, int total, int start, int s, int bar,
            ThemeStyle style, float stepDur, System.Random rng)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Double-time 16th tambourine + syncopated tropical bongo bounce + clap hype
                AddTambourine(L, R, total, start, (s % 2 == 0) ? 0.13f : 0.075f, (s % 2 == 0) ? -0.38f : 0.38f, rng);
                if (s == 2 || s == 5 || s == 7 || s == 10 || s == 13 || s == 15)
                {
                    float hz = (s % 3 == 0) ? 420f : 310f;
                    AddTom(L, R, total, start, hz, 0.16f, (s % 2 == 0) ? 0.32f : -0.32f);
                }
                if (s == 14 || s == 15) AddClap(L, R, total, start, 0.14f, 0f, rng);
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Double-time electro hats + rapid high octave pulse + gated tom hits
                AddHiHat(L, R, total, start, (s % 2 == 0) ? 0.105f : 0.055f, 0.032f, (s % 2 == 0) ? -0.35f : 0.35f, rng);
                if (s % 2 == 0)
                {
                    AddSynthArpNote(L, R, total, start, MidiToHz(89 + (s % 4 == 0 ? 0 : 7)), stepDur * 0.65f, 0.06f, s % 4 == 0 ? -0.45f : 0.45f);
                }
                if (bar % 2 == 1 && (s == 12 || s == 13 || s == 14 || s == 15))
                {
                    AddTom(L, R, total, start, 230f - (s - 12) * 32f, 0.22f, (s - 13.5f) * 0.35f);
                }
            }
            else // MangaZine: fast Shibuya-kei dry snare ghost drive + ride bell + tight toms
            {
                AddRideBell(L, R, total, start, (s % 2 == 0) ? 0.12f : 0.055f, 0.35f);
                if (s == 1 || s == 3 || s == 6 || s == 9 || s == 11 || s == 14 || s == 15)
                {
                    AddDryCrackSnare(L, R, total, start, (s >= 14) ? 0.16f : 0.085f, rng);
                }
                if (bar % 2 == 1 && (s == 8 || s == 10))
                {
                    AddTom(L, R, total, start, s == 8 ? 210f : 165f, 0.17f, -0.30f);
                }
            }
        }

        // ------------------------------------------------------------------
        // Upgrade Shop Loop (24 bars @ 128 BPM = exact 45.000s, warm & cheeky)
        // ------------------------------------------------------------------
        private static void GenerateUpgradeShopBgm(string fileName, int seed)
        {
            const int bars = 24;
            const int totalBeats = bars * 4; // 96 beats = exact 45.0s @ 128 BPM
            int totalFrames = Mathf.RoundToInt((totalBeats * 60f / Bpm) * SampleRate);

            float[] L = new float[totalFrames];
            float[] R = new float[totalFrames];
            float stepDur = (60f / Bpm) * 0.25f;
            var rng = new System.Random(seed);

            for (int step = 0; step < bars * 16; step++)
            {
                int bar = step / 16;
                int s = step % 16;
                ChordDef chord = Progression32[bar % 24];
                float swing = (s % 2 == 1) ? stepDur * 0.11f : 0f;
                int start = Mathf.RoundToInt((step * stepDur + swing) * SampleRate) % totalFrames;

                // Warm upright-style plucked bass on 1 & 3 (plus cheeky pickup)
                if (s == 0 || s == 8 || (s == 14 && bar % 2 == 1))
                {
                    int midi = s == 0 ? chord.Root : (s == 8 ? chord.Fifth : chord.Approach);
                    float freq = MidiToHz(midi);
                    int len = Mathf.RoundToInt(stepDur * 2.8f * SampleRate);
                    float phase = 0f;
                    for (int n = 0; n < len; n++)
                    {
                        float sec = (float)n / SampleRate;
                        float env = Mathf.Clamp01(sec / 0.008f) * Mathf.Exp(-sec * 6.2f);
                        phase += freq / SampleRate;
                        float sig = (Mathf.Sin(phase * 2f * Mathf.PI) * 0.80f + Mathf.Sin(phase * 4f * Mathf.PI) * 0.20f) * env * 0.30f;
                        int idx = (start + n) % totalFrames;
                        L[idx] += sig;
                        R[idx] += sig;
                    }
                }

                // Cozy Rhodes chords
                if (s == 0 || s == 6 || s == 12)
                {
                    AddElectricPianoChord(L, R, totalFrames, start, chord.Keys, stepDur * 3.1f, s == 0 ? 0.105f : 0.072f, pan: -0.15f);
                }

                // Playful kalimba / marimba version of shared signature motif
                int phraseBar = bar % 2;
                int mIdx = -1;
                if (phraseBar == 0 && (s == 0 || s == 4 || s == 10)) mIdx = (s == 0) ? 0 : (s == 4 ? 2 : 4);
                else if (phraseBar == 1 && (s == 2 || s == 6 || s == 12)) mIdx = (s == 2) ? 5 : (s == 6 ? 6 : 7);

                if (mIdx >= 0)
                {
                    int midi = SignatureMotif[mIdx] - 12; // warmer cozy register
                    AddMarimbaNote(L, R, totalFrames, start, MidiToHz(midi), stepDur * 2.5f, 0.17f, mIdx % 2 == 0 ? -0.2f : 0.2f);
                }

                // Soft finger snap & cheeky woodblock groove
                if (s == 4 || s == 12) AddRimshot(L, R, totalFrames, start, 0.10f, 0.12f, rng);
                if (s == 2 || s == 10) AddTambourine(L, R, totalFrames, start, 0.045f, -0.22f, rng);
            }

            // Extra warm analog low-pass shelf + mid-high pocket for SFX
            ApplyLoopBiquadLP(L, R, totalFrames, 3800f, 0.707f);
            ConditionAndNormalizeBgm(L, R, totalFrames, midDipDb: -4.5f, targetPeak: 0.76f, targetRmsDb: -17.5f);
            WriteStereoWav($"{BgmFolder}/{fileName}.wav", L, R);
        }

        // ------------------------------------------------------------------
        // Instrument Primitives
        // ------------------------------------------------------------------
        private static void AddKick(float[] L, float[] R, int total, int start, float startHz, float endHz, float decay, float gain)
        {
            int len = Mathf.RoundToInt(0.24f * SampleRate);
            float phase = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float freq = endHz + (startHz - endHz) * Mathf.Exp(-sec * 34f);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * decay);
                float click = sec < 0.012f ? (1f - sec / 0.012f) * 0.22f : 0f;
                float sig = (float)Math.Tanh((Mathf.Sin(phase) + click) * 1.45f) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddRimshot(float[] L, float[] R, int total, int start, float gain, float pan, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.055f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.001f) * Mathf.Exp(-sec * 85f);
                float body = Mathf.Sin(2f * Mathf.PI * 520f * sec) * 0.65f + Mathf.Sin(2f * Mathf.PI * 1480f * sec) * 0.35f;
                float nz = ((float)rng.NextDouble() * 2f - 1f) * 0.20f * Mathf.Exp(-sec * 160f);
                float sig = (body + nz) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddClap(float[] L, float[] R, int total, int start, float gain, float pan, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.16f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float lp = 0f, prev = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                // Bandpass-ish noise centered ~1.2 kHz
                float hp = white - prev * 0.72f; prev = white;
                lp = Mathf.Lerp(lp, hp, 0.32f);
                // Multi-transient slap envelope
                float env = 0f;
                if (sec < 0.011f) env = Mathf.Exp(-sec * 220f);
                else if (sec < 0.022f) env = Mathf.Exp(-(sec - 0.011f) * 200f) * 0.85f;
                else env = Mathf.Exp(-(sec - 0.022f) * 32f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddGatedSnare(float[] L, float[] R, int total, int start, float gain, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.19f * SampleRate);
            float prev = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float body = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 165f, sec / 0.19f) * sec) * Mathf.Exp(-sec * 26f);
                float white = (float)rng.NextDouble() * 2f - 1f;
                float hp = white - prev * 0.55f; prev = white;
                float gate = sec < 0.115f ? 1f : Mathf.Clamp01(1f - (sec - 0.115f) / 0.045f);
                float sig = (body * 0.65f + hp * 0.55f * gate) * Mathf.Clamp01(sec / 0.0015f) * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddDryCrackSnare(float[] L, float[] R, int total, int start, float gain, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.11f * SampleRate);
            float prev = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float body = Mathf.Sin(2f * Mathf.PI * 245f * sec) * Mathf.Exp(-sec * 42f);
                float white = (float)rng.NextDouble() * 2f - 1f;
                float hp = white - prev * 0.68f; prev = white;
                float noise = hp * Mathf.Exp(-sec * 38f);
                float sig = (float)Math.Tanh((body * 0.60f + noise * 0.52f) * 1.6f) * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddHiHat(float[] L, float[] R, int total, int start, float gain, float dur, float pan, System.Random rng)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float prev = 0f;
            float decay = 4.6f / Mathf.Max(0.015f, dur);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                float hp = white - prev * 0.88f; prev = white;
                float env = Mathf.Clamp01(sec / 0.001f) * Mathf.Exp(-sec * decay);
                float sig = hp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddTambourine(float[] L, float[] R, int total, int start, float gain, float pan, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.085f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float prev = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                float hp = white - prev * 0.90f; prev = white;
                float jingle = Mathf.Sin(2f * Mathf.PI * 6200f * sec) * 0.18f + Mathf.Sin(2f * Mathf.PI * 8700f * sec) * 0.12f;
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * 44f);
                float sig = (hp * 0.72f + jingle) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddRideBell(float[] L, float[] R, int total, int start, float gain, float pan)
        {
            int len = Mathf.RoundToInt(0.14f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.001f) * Mathf.Exp(-sec * 24f);
                float sig = (Mathf.Sin(2f * Mathf.PI * 4400f * sec) * 0.45f +
                             Mathf.Sin(2f * Mathf.PI * 5860f * sec) * 0.35f +
                             Mathf.Sin(2f * Mathf.PI * 7350f * sec) * 0.20f) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddTom(float[] L, float[] R, int total, int start, float hz, float gain, float pan)
        {
            int len = Mathf.RoundToInt(0.18f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float phase = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float f = hz * (1f + 0.38f * Mathf.Exp(-sec * 24f));
                phase += (2f * Mathf.PI * f) / SampleRate;
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * 18f);
                float sig = Mathf.Sin(phase) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddMarimbaNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float w = 2f * Mathf.PI * freq * sec;
                float env1 = Mathf.Clamp01(sec / 0.0025f) * Mathf.Exp(-sec * 10.5f);
                float env4 = Mathf.Clamp01(sec / 0.0015f) * Mathf.Exp(-sec * 28f);
                float sig = (Mathf.Sin(w) * env1 * 0.78f + Mathf.Sin(w * 4f) * env4 * 0.22f) * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddPopPluckNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float phase = 0f, lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                phase += freq / SampleRate;
                float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
                float alpha = Mathf.Clamp01(2f * Mathf.PI * Mathf.Lerp(2600f, 520f, Mathf.Clamp01(sec / 0.14f)) / SampleRate);
                lp += alpha * (saw - lp);
                float env = Mathf.Clamp01(sec / 0.003f) * Mathf.Exp(-sec * 8.5f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddSquareLeadNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float phase = 0f, lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float vib = 1f + Mathf.Sin(2f * Mathf.PI * 5.6f * sec) * 0.004f * Mathf.Clamp01(sec / 0.08f);
                phase += (freq * vib) / SampleRate;
                float frac = phase - Mathf.Floor(phase);
                float pwm = frac < 0.38f ? 1f : -1f;
                float alpha = Mathf.Clamp01(2f * Mathf.PI * 2200f / SampleRate);
                lp += alpha * (pwm - lp);
                float env = Mathf.Clamp01(sec / 0.005f) * Mathf.Exp(-sec * 6.0f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddSynthArpNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float p1 = 0f, p2 = 0f, lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                p1 += freq / SampleRate;
                p2 += (freq * 1.004f) / SampleRate;
                float saw = ((p1 - Mathf.Floor(p1 + 0.5f)) + (p2 - Mathf.Floor(p2 + 0.5f)));
                float alpha = Mathf.Clamp01(2f * Mathf.PI * Mathf.Lerp(3200f, 900f, Mathf.Clamp01(sec / 0.12f)) / SampleRate);
                lp += alpha * (saw - lp);
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * 12f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddElectricPianoChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float inv = 1f / notes.Length;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.006f) * Mathf.Exp(-sec * 5.2f);
                float bellEnv = Mathf.Exp(-sec * 18f) * 0.25f;
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float w = 2f * Mathf.PI * MidiToHz(notes[k]) * sec;
                    sum += Mathf.Sin(w) + Mathf.Sin(w * 2f) * bellEnv;
                }
                float sig = sum * inv * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddSoftPadChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float inv = 1f / notes.Length;
            float lpL = 0f, lpR = 0f;
            float alpha = Mathf.Clamp01(2f * Mathf.PI * 1150f / SampleRate);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float t = (float)n / len;
                float env = Mathf.Clamp01(sec / 0.09f) * Mathf.Clamp01((1f - t) / 0.14f);
                float sumL = 0f, sumR = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float f = MidiToHz(notes[k]);
                    sumL += Mathf.Sin(2f * Mathf.PI * (f * 0.996f) * sec);
                    sumR += Mathf.Sin(2f * Mathf.PI * (f * 1.004f) * sec);
                }
                lpL += alpha * (sumL - lpL);
                lpR += alpha * (sumR - lpR);
                int idx = (start + n) % total;
                L[idx] += lpL * inv * env * gain;
                R[idx] += lpR * inv * env * gain;
            }
        }

        private static void AddBrassStab(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float inv = 1f / notes.Length;
            float[] p = new float[notes.Length];
            float lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.012f) * Mathf.Exp(-sec * 8.5f);
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    p[k] += MidiToHz(notes[k]) / SampleRate;
                    sum += 2f * (p[k] - Mathf.Floor(p[k] + 0.5f));
                }
                float cutoff = Mathf.Lerp(1850f, 520f, Mathf.Clamp01(sec / 0.15f));
                float alpha = Mathf.Clamp01(2f * Mathf.PI * cutoff / SampleRate);
                lp += alpha * (sum * inv - lp);
                float sig = (float)Math.Tanh(lp * 1.6f) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * 0.92f;
                R[idx] += sig * 1.0f;
            }
        }

        private static void AddClavChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float inv = 1f / notes.Length;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * 16.5f);
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float w = 2f * Mathf.PI * MidiToHz(notes[k]) * sec;
                    sum += Mathf.Sin(w) * 0.52f + Mathf.Sin(w * 2f) * 0.30f + Mathf.Sin(w * 3f) * 0.18f;
                }
                float sig = (float)Math.Tanh(sum * inv * 1.8f) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddOrganChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float inv = 1f / notes.Length;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float t = (float)n / len;
                float env = Mathf.Clamp01(sec / 0.015f) * Mathf.Clamp01((1f - t) / 0.25f);
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float w = 2f * Mathf.PI * MidiToHz(notes[k]) * sec;
                    sum += Mathf.Sin(w) * 0.65f + Mathf.Sin(w * 2f) * 0.25f + Mathf.Sin(w * 4f) * 0.10f;
                }
                float sig = sum * inv * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddFunkGuitarNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan, System.Random rng)
        {
            // Karplus-Strong plucked string + light overdrive cab filter
            int delayLen = Mathf.Max(8, Mathf.RoundToInt(SampleRate / freq));
            float[] buf = new float[delayLen];
            for (int i = 0; i < delayLen; i++) buf[i] = (float)(rng.NextDouble() * 2.0 - 1.0);

            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            int p = 0;
            float lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                int nextP = (p + 1) % delayLen;
                float val = (buf[p] + buf[nextP]) * 0.494f;
                buf[p] = val;
                p = nextP;

                float env = Mathf.Exp(-sec * 5.8f);
                float pick = sec < 0.012f ? (1f - sec / 0.012f) * 0.45f * val : 0f;
                float od = (float)Math.Tanh((val + pick) * 3.1f);
                lp += 0.34f * (od - lp);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddFunkGuitarChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, System.Random rng)
        {
            for (int i = 0; i < notes.Length; i++)
            {
                int strumOffset = i * Mathf.RoundToInt(0.008f * SampleRate);
                AddFunkGuitarNote(L, R, total, (start + strumOffset) % total, MidiToHz(notes[i]), dur, gain / notes.Length * 1.4f, (i % 2 == 0 ? -0.3f : 0.3f), rng);
            }
        }

        // ------------------------------------------------------------------
        // Stereo Effects & Master BGM Conditioning
        // ------------------------------------------------------------------
        private static void ApplyStereoPingPong(float[] L, float[] R, int total, int delaySamples, float fb, float wet)
        {
            float[] dL = new float[total];
            float[] dR = new float[total];
            for (int i = 0; i < total; i++)
            {
                int prev = (i - delaySamples + total) % total;
                dL[i] = R[prev] * wet + dR[prev] * fb;
                dR[i] = L[prev] * wet + dL[prev] * fb;
            }
            for (int i = 0; i < total; i++)
            {
                L[i] += dL[i];
                R[i] += dR[i];
            }
        }

        private static void ApplyLoopBiquadLP(float[] L, float[] R, int total, float freq, float q)
        {
            float w0 = 2f * Mathf.PI * freq / SampleRate;
            float cosW = Mathf.Cos(w0);
            float alpha = Mathf.Sin(w0) / (2f * q);
            float a0 = 1f + alpha;
            float b0 = (1f - cosW) * 0.5f / a0;
            float b1 = (1f - cosW) / a0;
            float b2 = b0;
            float a1 = (-2f * cosW) / a0;
            float a2 = (1f - alpha) / a0;
            ApplySeamlessBiquad(L, total, b0, b1, b2, a1, a2);
            ApplySeamlessBiquad(R, total, b0, b1, b2, a1, a2);
        }

        private static void ConditionAndNormalizeBgm(float[] L, float[] R, int total, float midDipDb, float targetPeak, float targetRmsDb)
        {
            // 1. 35 Hz High-Pass Filter (clean sub-rumble)
            {
                float w0 = 2f * Mathf.PI * 35f / SampleRate;
                float cosW = Mathf.Cos(w0);
                float alpha = Mathf.Sin(w0) / (2f * 0.707f);
                float a0 = 1f + alpha;
                float b0 = (1f + cosW) * 0.5f / a0;
                float b1 = -(1f + cosW) / a0;
                float b2 = b0;
                float a1 = (-2f * cosW) / a0;
                float a2 = (1f - alpha) / a0;
                ApplySeamlessBiquad(L, total, b0, b1, b2, a1, a2);
                ApplySeamlessBiquad(R, total, b0, b1, b2, a1, a2);
            }

            // 2. Peaking EQ Dip @ 2500 Hz, Q=0.95 (carves 1.5 kHz – 4 kHz space for SFX!)
            {
                float A = Mathf.Pow(10f, midDipDb / 40f);
                float w0 = 2f * Mathf.PI * 2500f / SampleRate;
                float cosW = Mathf.Cos(w0);
                float alpha = Mathf.Sin(w0) / (2f * 0.95f);
                float a0 = 1f + alpha / A;
                float b0 = (1f + alpha * A) / a0;
                float b1 = (-2f * cosW) / a0;
                float b2 = (1f - alpha * A) / a0;
                float a1 = (-2f * cosW) / a0;
                float a2 = (1f - alpha / A) / a0;
                ApplySeamlessBiquad(L, total, b0, b1, b2, a1, a2);
                ApplySeamlessBiquad(R, total, b0, b1, b2, a1, a2);
            }

            // 3. RMS-Targeted Bus Glue Saturation (up to 2 passes so sharp drum peaks don't crush perceived loudness)
            float targetRms = Mathf.Pow(10f, targetRmsDb / 20f);
            for (int pass = 0; pass < 2; pass++)
            {
                double sumSq = 0.0;
                for (int i = 0; i < total; i++)
                {
                    sumSq += (double)L[i] * L[i] + (double)R[i] * R[i];
                }
                float curRms = Mathf.Sqrt((float)(sumSq / (2.0 * total)));
                if (curRms < 1e-6f) break;

                float drive = Mathf.Clamp(targetRms / curRms, 0.5f, 3.8f);
                float tanhScale = 1f / (float)Math.Tanh(Mathf.Max(0.2f, targetPeak));
                for (int i = 0; i < total; i++)
                {
                    L[i] = (float)Math.Tanh(L[i] * drive) * targetPeak * tanhScale * 0.98f;
                    R[i] = (float)Math.Tanh(R[i] * drive) * targetPeak * tanhScale * 0.98f;
                }
            }

            // 4. Final Peak Cap (strictly <= targetPeak, zero digital clipping)
            float peak = 0.0001f;
            for (int i = 0; i < total; i++)
            {
                float a = Mathf.Max(Mathf.Abs(L[i]), Mathf.Abs(R[i]));
                if (a > peak) peak = a;
            }
            if (peak > targetPeak || peak < targetPeak * 0.85f)
            {
                float norm = targetPeak / peak;
                for (int i = 0; i < total; i++)
                {
                    L[i] *= norm;
                    R[i] *= norm;
                }
            }
        }

        private static void ApplySeamlessBiquad(float[] buf, int total, float b0, float b1, float b2, float a1, float a2)
        {
            float z1 = 0f, z2 = 0f;
            // Warm up filter with tail of loop so boundary is completely click-free
            int warmup = Mathf.Min(total, SampleRate / 4);
            int warmStart = total - warmup;
            for (int i = warmStart; i < total; i++)
            {
                float x = buf[i];
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
            }
            for (int i = 0; i < total; i++)
            {
                float x = buf[i];
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                buf[i] = y;
            }
        }

        // ------------------------------------------------------------------
        // SFX Synthesis (22 crisp Mono 44.1 kHz WAVs)
        // ------------------------------------------------------------------
        private static void GenerateAllSfx()
        {
            WriteMonoWav($"{SfxFolder}/SFX_CatchPop.wav", MakeCatchPop());
            WriteMonoWav($"{SfxFolder}/SFX_CashOut_Small.wav", MakeCashOut(0));
            WriteMonoWav($"{SfxFolder}/SFX_CashOut_Medium.wav", MakeCashOut(1));
            WriteMonoWav($"{SfxFolder}/SFX_CashOut_Heavy.wav", MakeCashOut(2));
            WriteMonoWav($"{SfxFolder}/SFX_BombFuseBeep.wav", MakeBombFuseBeep());
            WriteMonoWav($"{SfxFolder}/SFX_BombBoom.wav", MakeBombBoom());
            WriteMonoWav($"{SfxFolder}/SFX_RushWarning.wav", MakeRushWarning());

            WriteMonoWav($"{SfxFolder}/SFX_UITap_Plastic.wav", MakePlasticClick());
            WriteMonoWav($"{SfxFolder}/SFX_UISticker.wav", MakeStickerSlap());
            WriteMonoWav($"{SfxFolder}/SFX_UpgradeStamp.wav", MakeUpgradeStamp(isUnlock: false));
            WriteMonoWav($"{SfxFolder}/SFX_EventUnlockStamp.wav", MakeUpgradeStamp(isUnlock: true));

            WriteMonoWav($"{SfxFolder}/SFX_ComboChime.wav", MakeArpChime(0.32f, new[] { 698.46f, 880f, 1046.5f, 1396.91f }, 12f));
            WriteMonoWav($"{SfxFolder}/SFX_StarfruitFanfare.wav", MakeArpChime(0.50f, new[] { 698.46f, 880f, 1046.5f, 1396.91f, 1760f }, 10f));
            WriteMonoWav($"{SfxFolder}/SFX_HealChime.wav", MakeArpChime(0.52f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f, 1567.98f }, 10f));
            WriteMonoWav($"{SfxFolder}/SFX_SpillWhoosh.wav", MakeWhoosh(0.24f, 620f, 150f));
            WriteMonoWav($"{SfxFolder}/SFX_LifeLost.wav", MakeLifeLost());
            WriteMonoWav($"{SfxFolder}/SFX_EmptyThud.wav", MakeEmptyThud());
            WriteMonoWav($"{SfxFolder}/SFX_EventStart.wav", MakeArpChime(0.56f, new[] { 523.25f, 698.46f, 880f, 1046.5f, 1396.91f, 1760f, 2093f }, 11f));
            WriteMonoWav($"{SfxFolder}/SFX_EventEnd.wav", MakeArpChime(0.34f, new[] { 1046.5f, 880f, 698.46f, 523.25f }, 12f));
            WriteMonoWav($"{SfxFolder}/SFX_ReviveSuccess.wav", MakeArpChime(0.62f, new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f, 1567.98f, 2093f }, 9f));
            WriteMonoWav($"{SfxFolder}/SFX_CountdownTick.wav", MakeCountdownTick(false));
            WriteMonoWav($"{SfxFolder}/SFX_CountdownGo.wav", MakeCountdownTick(true));
        }

        private static float[] MakeCatchPop()
        {
            int len = Mathf.RoundToInt(0.11f * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(101);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / len;
                // Juicy upward resonant bubble/wood plop + crisp 2.4 kHz pop transient
                float freq = Mathf.Lerp(320f, 940f, Mathf.Pow(t, 0.42f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float body = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.28f) * Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.55f);
                float snap = sec < 0.014f ? (Mathf.Sin(2f * Mathf.PI * 2450f * sec) * 0.65f + ((float)rng.NextDouble() * 2f - 1f) * 0.35f) * Mathf.Exp(-sec * 240f) * 0.55f : 0f;
                d[i] = (body + snap);
            }
            return NormalizeMono(d, 0.90f);
        }

        private static float[] MakeCashOut(int tier) // 0=small, 1=medium(2x), 2=heavy(3x+)
        {
            float dur = tier == 2 ? 0.82f : (tier == 1 ? 0.62f : 0.48f);
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(200 + tier);

            // 1. Mechanical cash-drawer ker-chunk (+ heavier bass drop on 2x/3x)
            float subPhase = 0f;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float drawerClick = sec < 0.045f ? (((float)rng.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1900f * sec) * 0.4f) * Mathf.Exp(-sec * 95f) * (tier == 2 ? 0.65f : 0.42f) : 0f;
                float impact = 0f;
                if (tier >= 1 && sec < 0.26f)
                {
                    float f = Mathf.Lerp(tier == 2 ? 155f : 120f, tier == 2 ? 42f : 58f, sec / 0.26f);
                    subPhase += (2f * Mathf.PI * f) / SampleRate;
                    impact = (float)Math.Tanh(Mathf.Sin(subPhase) * 1.9f) * Mathf.Exp(-sec * (tier == 2 ? 8.5f : 13f)) * (tier == 2 ? 0.68f : 0.42f);
                }

                // 2. Crisp cash-register "CHA-CHING!" metallic bell(s)
                float bell = 0f;
                float bellStart = 0.045f;
                if (sec >= bellStart)
                {
                    float bt = sec - bellStart;
                    float env1 = Mathf.Clamp01(bt / 0.002f) * Mathf.Exp(-bt * 7.2f);
                    // Metallic harmonic cluster for real register ring
                    bell += (Mathf.Sin(2f * Mathf.PI * 2093f * bt) * 0.55f +
                             Mathf.Sin(2f * Mathf.PI * 4186f * bt) * 0.25f +
                             Mathf.Sin(2f * Mathf.PI * 6290f * bt) * 0.20f) * env1 * 0.55f;

                    if (tier >= 1 && bt >= 0.055f)
                    {
                        float bt2 = bt - 0.055f;
                        float env2 = Mathf.Clamp01(bt2 / 0.002f) * Mathf.Exp(-bt2 * 6.0f);
                        bell += (Mathf.Sin(2f * Mathf.PI * 2637f * bt2) * 0.55f +
                                 Mathf.Sin(2f * Mathf.PI * 5274f * bt2) * 0.25f +
                                 Mathf.Sin(2f * Mathf.PI * 7820f * bt2) * 0.20f) * env2 * 0.50f;
                    }
                    if (tier == 2 && bt >= 0.11f)
                    {
                        float bt3 = bt - 0.11f;
                        float env3 = Mathf.Clamp01(bt3 / 0.002f) * Mathf.Exp(-bt3 * 4.8f);
                        bell += (Mathf.Sin(2f * Mathf.PI * 3136f * bt3) * 0.50f +
                                 Mathf.Sin(2f * Mathf.PI * 4186f * bt3) * 0.30f +
                                 Mathf.Sin(2f * Mathf.PI * 6272f * bt3) * 0.20f) * env3 * 0.55f;
                    }
                }

                // 3. Shimmering coin/burst tail
                int sparkleCount = tier == 2 ? 7 : (tier == 1 ? 4 : 2);
                float sparkle = 0f;
                for (int k = 0; k < sparkleCount; k++)
                {
                    float st = 0.06f + k * (dur * 0.52f / sparkleCount);
                    if (sec >= st && sec < st + 0.08f)
                    {
                        float dt = sec - st;
                        float sf = 2800f + k * 420f + tier * 200f;
                        sparkle += Mathf.Sin(2f * Mathf.PI * sf * dt) * Mathf.Exp(-dt * 42f) * 0.14f;
                    }
                }

                d[i] = (float)Math.Tanh((drawerClick + impact + bell + sparkle) * 1.15f);
            }
            return NormalizeMono(d, tier == 2 ? 0.96f : (tier == 1 ? 0.92f : 0.86f));
        }

        private static float[] MakeBombFuseBeep()
        {
            int len = Mathf.RoundToInt(0.36f * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(303);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                // Crisp high-band fuse sizzle (4.5 - 8 kHz crackle)
                float hp = white - prev * 0.92f; prev = white;
                float crackle = (rng.NextDouble() > 0.975) ? 1.8f : 0.45f;
                float fuseEnv = Mathf.Clamp01(sec / 0.01f) * Mathf.Exp(-sec * 5.2f);
                float fuse = hp * crackle * fuseEnv * 0.34f;

                // Unmistakable sharp double warning beep (2850 Hz -> 3300 Hz)
                float beep = 0f;
                if (sec >= 0.02f && sec < 0.11f)
                {
                    float lt = sec - 0.02f;
                    float e = Mathf.Clamp01(lt / 0.004f) * Mathf.Clamp01((0.09f - lt) / 0.012f);
                    beep = (Mathf.Sin(2f * Mathf.PI * 2850f * lt) * 0.78f + Mathf.Sin(2f * Mathf.PI * 5700f * lt) * 0.22f) * e * 0.62f;
                }
                else if (sec >= 0.145f && sec < 0.255f)
                {
                    float lt = sec - 0.145f;
                    float e = Mathf.Clamp01(lt / 0.004f) * Mathf.Clamp01((0.11f - lt) / 0.016f);
                    beep = (Mathf.Sin(2f * Mathf.PI * 3300f * lt) * 0.78f + Mathf.Sin(2f * Mathf.PI * 6600f * lt) * 0.22f) * e * 0.68f;
                }

                d[i] = fuse + beep;
            }
            return NormalizeMono(d, 0.88f);
        }

        private static float[] MakeBombBoom()
        {
            const float duration = 1.10f;
            int len = Mathf.RoundToInt(duration * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(9001);
            float subPhase = 0f, p0 = 0f, p1 = 0f, p2 = 0f, svfLow = 0f, svfBand = 0f, brown = 0f, rumbleLp = 0f;

            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                float subBand = 0f;
                if (sec <= 0.28f)
                {
                    float u = Mathf.Clamp01(sec / 0.25f);
                    subPhase += (2f * Mathf.PI * Mathf.Lerp(130f, 28f, Mathf.Pow(u, 0.42f))) / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.003f) * Mathf.Exp(-u * 3.8f);
                    subBand = (float)Math.Tanh(Mathf.Sin(subPhase) * env * 2.4f) * 0.92f;
                }

                p0 = 0.99765f * p0 + white * 0.0990460f;
                p1 = 0.96300f * p1 + white * 0.2965164f;
                p2 = 0.57000f * p2 + white * 1.0526913f;
                float pink = (p0 + p1 + p2 + white * 0.1848f) * 0.22f;

                float midBand = 0f;
                if (sec <= 0.22f)
                {
                    float u = Mathf.Clamp01(sec / 0.18f);
                    float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Lerp(780f, 410f, u) / SampleRate);
                    float high = pink - svfLow - 0.58f * svfBand;
                    svfBand += f * high;
                    svfLow += f * svfBand;
                    float env = Mathf.Clamp01(sec / 0.0015f) * Mathf.Exp(-u * 4.4f);
                    float snap = sec < 0.022f ? white * (1f - sec / 0.022f) * 0.35f : 0f;
                    midBand = (float)Math.Tanh((svfBand * 2.2f + snap) * env * 1.55f) * 0.85f;
                }

                brown = Mathf.Clamp(brown * 0.994f + white * 0.085f, -1f, 1f);
                rumbleLp = Mathf.Lerp(rumbleLp, brown, 0.024f);
                float rumbleBand = 0f;
                if (sec >= 0.05f)
                {
                    float fadeIn = Mathf.Clamp01((sec - 0.05f) / 0.06f);
                    float endFade = 1f - Mathf.Clamp01((sec - (duration - 0.06f)) / 0.06f);
                    rumbleBand = (float)Math.Tanh(rumbleLp * 3.2f) * fadeIn * Mathf.Exp(-Mathf.Max(0f, sec - 0.10f) * 4.5f) * endFade * 0.82f;
                }

                d[i] = (float)Math.Tanh((subBand + midBand + rumbleBand) * 1.15f);
            }
            return NormalizeMono(d, 0.96f);
        }

        private static float[] MakeRushWarning()
        {
            int len = Mathf.RoundToInt(0.38f * SampleRate);
            float[] d = new float[len];
            float[] notes = { 698.46f, 880f, 1046.5f, 1396.91f };
            float noteDur = 0.07f;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(sec / noteDur));
                float lt = sec - idx * noteDur;
                float env = Mathf.Clamp01(lt / 0.003f) * Mathf.Exp(-lt * (idx == notes.Length - 1 ? 8f : 18f));
                float f = notes[idx];
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * sec) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 2f * sec) * 0.35f) * env;
            }
            return NormalizeMono(d, 0.90f);
        }

        private static float[] MakePlasticClick()
        {
            int len = Mathf.RoundToInt(0.045f * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(404);
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float snap = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-sec * 320f) * 0.45f;
                float ring = Mathf.Sin(2f * Mathf.PI * 3150f * sec) * Mathf.Exp(-sec * 165f) * 0.55f;
                float body = Mathf.Sin(2f * Mathf.PI * 460f * sec) * Mathf.Exp(-sec * 120f) * 0.38f;
                d[i] = snap + ring + body;
            }
            return NormalizeMono(d, 0.85f);
        }

        private static float[] MakeStickerSlap()
        {
            int len = Mathf.RoundToInt(0.095f * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(505);
            float phase = 0f, prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / len;
                // Quick sticky vinyl peel-zip + crisp slap pop
                float zip = (((float)rng.NextDouble() * 2f - 1f) - prev * 0.82f) * Mathf.Exp(-Mathf.Abs(t - 0.16f) * 14f) * 0.38f;
                prev = (float)rng.NextDouble() * 2f - 1f;
                float popF = Mathf.Lerp(520f, 1520f, Mathf.Pow(t, 0.45f));
                phase += (2f * Mathf.PI * popF) / SampleRate;
                float pop = Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-sec * 24f) * 0.72f;
                d[i] = zip + pop;
            }
            return NormalizeMono(d, 0.86f);
        }

        private static float[] MakeUpgradeStamp(bool isUnlock)
        {
            float dur = isUnlock ? 0.56f : 0.34f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(isUnlock ? 607 : 606);
            float[] chime = isUnlock
                ? new[] { 587.33f, 880f, 1174.66f, 1760f }
                : new[] { 698.46f, 1046.5f };

            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                // Solid mechanical rubber ink-stamp thud + paper crisp
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(220f, 88f, Mathf.Clamp01(sec / 0.08f)) * sec) * Mathf.Exp(-sec * 28f) * 0.80f;
                float paper = sec < 0.04f ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-sec * 120f) * 0.55f : 0f;
                float doubleStamp = (isUnlock && sec >= 0.08f && sec < 0.16f)
                    ? Mathf.Sin(2f * Mathf.PI * 195f * (sec - 0.08f)) * Mathf.Exp(-(sec - 0.08f) * 34f) * 0.58f
                    : 0f;

                float pop = 0f;
                float cStart = isUnlock ? 0.12f : 0.055f;
                if (sec >= cStart)
                {
                    float noteDur = isUnlock ? 0.085f : 0.095f;
                    int idx = Mathf.Min(chime.Length - 1, Mathf.FloorToInt((sec - cStart) / noteDur));
                    float lt = (sec - cStart) - idx * noteDur;
                    float env = Mathf.Clamp01(lt / 0.003f) * Mathf.Exp(-lt * 10f);
                    float f = chime[idx];
                    pop = (Mathf.Sin(2f * Mathf.PI * f * sec) * 0.72f + Mathf.Sin(2f * Mathf.PI * f * 2f * sec) * 0.28f) * env * 0.68f;
                }
                d[i] = (float)Math.Tanh((thud + paper + doubleStamp + pop) * 1.15f);
            }
            return NormalizeMono(d, isUnlock ? 0.94f : 0.90f);
        }

        private static float[] MakeArpChime(float dur, float[] notes, float decay)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] d = new float[len];
            float noteDur = dur / notes.Length;
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(sec / noteDur));
                float lt = sec - idx * noteDur;
                float env = Mathf.Clamp01(lt / 0.003f) * Mathf.Exp(-lt * decay);
                float f = notes[idx];
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * sec) * 0.68f +
                        Mathf.Sin(2f * Mathf.PI * f * 2f * sec) * 0.24f +
                        Mathf.Sin(2f * Mathf.PI * f * 3f * sec) * 0.08f) * env;
            }
            return NormalizeMono(d, 0.88f);
        }

        private static float[] MakeWhoosh(float dur, float startHz, float endHz)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] d = new float[len];
            var rng = new System.Random(1337);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
                phase += (2f * Mathf.PI * Mathf.Lerp(startHz, endHz, t)) / SampleRate;
                float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, nz, 0.14f);
                d[i] = (Mathf.Sin(phase) * 0.40f + lp * 0.60f) * env;
            }
            return NormalizeMono(d, 0.84f);
        }

        private static float[] MakeLifeLost()
        {
            int len = Mathf.RoundToInt(0.32f * SampleRate);
            float[] d = new float[len];
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float t = (float)i / len;
                float f = t < 0.45f ? 311f : 207f;
                float lt = t < 0.45f ? t / 0.45f : (t - 0.45f) / 0.55f;
                float env = Mathf.Clamp01(lt * 18f) * Mathf.Exp(-lt * 4.2f);
                d[i] = (Mathf.Sin(2f * Mathf.PI * f * sec) * 0.72f + Mathf.Sin(2f * Mathf.PI * f * 0.5f * sec) * 0.28f) * env;
            }
            return NormalizeMono(d, 0.86f);
        }

        private static float[] MakeEmptyThud()
        {
            int len = Mathf.RoundToInt(0.10f * SampleRate);
            float[] d = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                phase += (2f * Mathf.PI * Mathf.Lerp(175f, 82f, Mathf.Pow(t, 0.5f))) / SampleRate;
                d[i] = Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.7f);
            }
            return NormalizeMono(d, 0.84f);
        }

        private static float[] MakeCountdownTick(bool isGo)
        {
            float dur = isGo ? 0.34f : 0.11f;
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] d = new float[len];
            if (isGo)
            {
                float[] chord = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int i = 0; i < len; i++)
                {
                    float sec = (float)i / SampleRate;
                    float env = Mathf.Clamp01(sec / 0.004f) * Mathf.Exp(-sec * 6.5f);
                    float s = 0f;
                    for (int k = 0; k < chord.Length; k++) s += Mathf.Sin(2f * Mathf.PI * chord[k] * sec);
                    d[i] = (s / chord.Length) * env;
                }
            }
            else
            {
                float phase = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = (float)i / len;
                    phase += (2f * Mathf.PI * Mathf.Lerp(580f, 740f, t)) / SampleRate;
                    d[i] = Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t, 0.6f);
                }
            }
            return NormalizeMono(d, isGo ? 0.90f : 0.84f);
        }

        // ------------------------------------------------------------------
        // WAV Writers & Helpers
        // ------------------------------------------------------------------
        private static float[] NormalizeMono(float[] data, float targetPeak)
        {
            float peak = 0.0001f;
            for (int i = 0; i < data.Length; i++)
            {
                float a = Mathf.Abs(data[i]);
                if (a > peak) peak = a;
            }
            float norm = targetPeak / peak;
            for (int i = 0; i < data.Length; i++) data[i] *= norm;
            return data;
        }

        private static void PanGains(float pan, out float left, out float right)
        {
            float angle = (Mathf.Clamp(pan, -1f, 1f) + 1f) * 0.25f * Mathf.PI;
            left = Mathf.Cos(angle);
            right = Mathf.Sin(angle);
        }

        private static float MidiToHz(int midiNote) => 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);

        private static void WriteMonoWav(string assetPath, float[] samples)
        {
            string fullPath = Path.GetFullPath(assetPath);
            using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                WriteWavHeader(bw, 1, SampleRate, dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(pcm);
                }
            }
        }

        private static void WriteStereoWav(string assetPath, float[] L, float[] R)
        {
            string fullPath = Path.GetFullPath(assetPath);
            int frames = L.Length;
            using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            using (var bw = new BinaryWriter(fs))
            {
                int dataBytes = frames * 4;
                WriteWavHeader(bw, 2, SampleRate, dataBytes);
                byte[] buffer = new byte[Mathf.Min(dataBytes, 65536)];
                int bufPos = 0;
                for (int i = 0; i < frames; i++)
                {
                    short sl = (short)Mathf.RoundToInt(Mathf.Clamp(L[i], -1f, 1f) * 32767f);
                    short sr = (short)Mathf.RoundToInt(Mathf.Clamp(R[i], -1f, 1f) * 32767f);
                    buffer[bufPos++] = (byte)(sl & 0xFF);
                    buffer[bufPos++] = (byte)((sl >> 8) & 0xFF);
                    buffer[bufPos++] = (byte)(sr & 0xFF);
                    buffer[bufPos++] = (byte)((sr >> 8) & 0xFF);
                    if (bufPos == buffer.Length)
                    {
                        bw.Write(buffer, 0, bufPos);
                        bufPos = 0;
                    }
                }
                if (bufPos > 0) bw.Write(buffer, 0, bufPos);
            }
        }

        private static void WriteWavHeader(BinaryWriter bw, short channels, int sampleRate, int dataBytes)
        {
            int byteRate = sampleRate * channels * 2;
            short blockAlign = (short)(channels * 2);

            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write(channels);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write(blockAlign);
            bw.Write((short)16); // bits per sample
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
        }
    }
}
