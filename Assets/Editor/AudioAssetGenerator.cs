using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatchTheFruit.EditorTools
{
    /// <summary>
    /// Generates the full "Catch the Fruit" raw, handmade 3-piece indie audio library:
    /// - 9 sample-locked 126 BPM 45.714s theme BGM stems (3 themes x Base / Energy / RushPerc)
    /// - 1 warm 120 BPM 48.0s Upgrade Shop loop
    /// - 22 crisp, punchy mono SFX WAVs carved to shine inside the BGM's 1.5–4 kHz pocket
    /// Inspired by the bounce and breathing room of the Suno references with 100% diatonic F Major harmony.
    /// Automatically configures AudioImporter settings, wires all ThemeDefinition assets,
    /// and wires AudioManager in MainScene.unity.
    /// </summary>
    public static class AudioAssetGenerator
    {
        private const int SampleRate = 44100;
        private const float Bpm = 126f;
        private const int ThemeSixteenthSamples = 5250; // exact integer at 44100 Hz, 126 BPM
        private const string BgmFolder = "Assets/Audio/BGM";
        private const string SfxFolder = "Assets/Audio/SFX";

        // Strictly F Major diatonic chord voicings (F, G, A, Bb, C, D, E — zero sour clashes!)
        private struct ChordDef
        {
            public int Root;       // Bass root MIDI (octave 2-3)
            public int Third;      // Diatonic 3rd MIDI (for walking bass)
            public int Fifth;      // Bass fifth MIDI
            public int WalkStep;   // Diatonic scalar approach note
            public int[] Keys;     // Clean 3-4 note chord voicing (MIDI 55-69)
        }

        private static readonly ChordDef[] Progression24 = BuildProgression24();

        private static ChordDef[] BuildProgression24()
        {
            ChordDef fMaj7  = new ChordDef { Root = 41, Third = 45, Fifth = 48, WalkStep = 43, Keys = new[] { 57, 60, 64, 67 } }; // Fmaj7 (A-C-E-G)
            ChordDef f6     = new ChordDef { Root = 41, Third = 45, Fifth = 48, WalkStep = 45, Keys = new[] { 57, 62, 65 } };     // F6
            ChordDef gMin7  = new ChordDef { Root = 43, Third = 46, Fifth = 50, WalkStep = 45, Keys = new[] { 58, 62, 65, 69 } }; // Gm7 (Bb-D-F-A)
            ChordDef aMin7  = new ChordDef { Root = 45, Third = 48, Fifth = 52, WalkStep = 48, Keys = new[] { 55, 60, 64 } };     // Am7
            ChordDef bbMaj7 = new ChordDef { Root = 46, Third = 50, Fifth = 53, WalkStep = 45, Keys = new[] { 58, 62, 65, 69 } }; // Bbmaj7
            ChordDef c6     = new ChordDef { Root = 48, Third = 52, Fifth = 55, WalkStep = 43, Keys = new[] { 55, 60, 64, 69 } }; // C6
            ChordDef c9     = new ChordDef { Root = 48, Third = 52, Fifth = 55, WalkStep = 43, Keys = new[] { 55, 58, 62, 64 } }; // C9
            ChordDef dMin7  = new ChordDef { Root = 50, Third = 53, Fifth = 57, WalkStep = 45, Keys = new[] { 57, 60, 65, 69 } }; // Dm7

            return new[]
            {
                // Section A (0-7): Main joyful indie groove (bar 7 beat 4 = stop-time rest)
                fMaj7, dMin7, gMin7, c9, fMaj7, dMin7, gMin7, c9,
                // Section B (8-15): Warm lift & playful bounce (bar 15 beat 4 = stop-time rest)
                bbMaj7, c6, aMin7, dMin7, gMin7, c9, fMaj7, f6,
                // Section C (16-23): 4-bar breathing breakdown (16-19) + cheerful return (20-23)
                fMaj7, dMin7, gMin7, c9, bbMaj7, c6, gMin7, c9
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

            // 1. Generate 3 Theme stem triplets (exact 24 bars @ 126 BPM = 45.714s)
            GenerateThemeStems(ThemeStyle.SunburstMarket, "BGM_SunburstMarket", 20261);
            GenerateThemeStems(ThemeStyle.NeonArcade,     "BGM_NeonArcade",     20262);
            GenerateThemeStems(ThemeStyle.MangaZine,      "BGM_MangaZine",      20263);

            // 2. Generate Upgrade Shop loop (exact 24 bars @ 120 BPM = 48.000s)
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
        // Raw 3-Piece Indie BGM Synthesis (24 bars @ 126 BPM = exact 45.714s)
        // Exact integer sample grid: 1 sixteenth = 5250 samples, 1 bar = 84000 samples
        // ------------------------------------------------------------------
        private static void GenerateThemeStems(ThemeStyle style, string prefix, int seed)
        {
            const int bars = 24;
            const int totalSteps = bars * 16; // 384 sixteenth steps
            const int totalFrames = totalSteps * ThemeSixteenthSamples; // exact 2,016,000 frames = 45.714s

            float[] baseL = new float[totalFrames];
            float[] baseR = new float[totalFrames];
            float[] engL = new float[totalFrames];
            float[] engR = new float[totalFrames];
            float[] rushL = new float[totalFrames];
            float[] rushR = new float[totalFrames];

            float stepDur = (float)ThemeSixteenthSamples / SampleRate; // ~0.1190476s
            var rng = new System.Random(seed);

            // Gentle handmade swing on Manga Zine & Sunburst Market
            float swingRatio = style == ThemeStyle.MangaZine ? 0.12f : (style == ThemeStyle.SunburstMarket ? 0.06f : 0.0f);

            for (int step = 0; step < totalSteps; step++)
            {
                int bar = step / 16;
                int s = step % 16;
                int section = bar / 8; // 0=A, 1=B, 2=C (16-19 breakdown, 20-23 return)
                ChordDef chord = Progression24[bar];

                bool isStopTimePause = (bar == 7 || bar == 15) && s >= 12;
                bool isBreakdown = (bar >= 16 && bar <= 19);

                // Subtle human micro-timing jitter (±4ms) + swing feel (exact 0 on step 0 for click-free loop seam)
                float swingSamples = (s % 2 == 1) ? (ThemeSixteenthSamples * swingRatio) : 0f;
                int jitterSamples = (step == 0) ? 0 : Mathf.RoundToInt((float)(rng.NextDouble() * 2.0 - 1.0) * 0.004f * SampleRate);
                int start = (step * ThemeSixteenthSamples + Mathf.RoundToInt(swingSamples) + jitterSamples + totalFrames) % totalFrames;
                float vel = 0.86f + (float)rng.NextDouble() * 0.18f; // 0.86 – 1.04 natural feel

                if (isStopTimePause)
                {
                    // Deliberate 1-beat breath silence before Section B and Section C!
                    continue;
                }

                // ---- BASE STEM (Main Menu — airy, warm, ZERO drums!) ----
                RenderIndieBaseStep(baseL, baseR, totalFrames, start, s, bar, chord, style, stepDur, vel, isBreakdown);

                // ---- ENERGY STEM (Gameplay — raw 3-piece melody + light handmade drums) ----
                if (isBreakdown)
                {
                    // 4-bar breathing breakdown: melody & kick/snare drop out cleanly!
                    if (s == 4 || s == 12)
                    {
                        AddRimshot(engL, engR, totalFrames, start, 0.085f * vel, 0.08f, rng);
                    }
                    if (s == 2 || s == 10)
                    {
                        AddDryShaker(engL, engR, totalFrames, start, 0.045f * vel, -0.22f, rng);
                    }
                    // Tiny playful 2-note echo on bar 17 & 19
                    if ((bar == 17 || bar == 19) && (s == 0 || s == 6))
                    {
                        int echoMidi = (s == 0) ? 77 : 72; // F5 -> C5
                        AddMarimbaNote(engL, engR, totalFrames, start, MidiToHz(echoMidi), stepDur * 1.9f, 0.16f * vel, s == 0 ? -0.18f : 0.18f);
                    }
                }
                else
                {
                    RenderIndieEnergyPercStep(engL, engR, totalFrames, start, s, bar, style, stepDur, vel, rng);
                    RenderIndieMotifStep(engL, engR, totalFrames, start, s, bar, section, chord, style, stepDur, vel, rng);
                }

                // ---- RUSH PERC STEM (30S Harvest final 10s — crisp urgency without clutter) ----
                RenderIndieRushPercStep(rushL, rushR, totalFrames, start, s, bar, style, stepDur, vel, rng);
            }

            // Very subtle single slap-echo on Neon Arcade Energy stem only (dry handmade room feel)
            if (style == ThemeStyle.NeonArcade)
            {
                int slapDelay = ThemeSixteenthSamples * 3; // dotted 8th
                ApplyStereoPingPong(engL, engR, totalFrames, slapDelay, 0.08f, 0.16f);
            }

            // Natural Airy Indie Mastering: 35 Hz HPF + -4.5 dB SFX pocket @ 2.5 kHz + gentle single-pass soft-knee limit
            ConditionAndNormalizeBgm(baseL, baseR, totalFrames, midDipDb: -4.5f, targetPeak: 0.68f, targetRmsDb: -20.5f);
            ConditionAndNormalizeBgm(engL, engR, totalFrames, midDipDb: -4.5f, targetPeak: 0.86f, targetRmsDb: -16.8f);
            ConditionAndNormalizeBgm(rushL, rushR, totalFrames, midDipDb: -4.5f, targetPeak: 0.80f, targetRmsDb: -19.0f);

            WriteStereoWav($"{BgmFolder}/{prefix}_Base.wav", baseL, baseR);
            WriteStereoWav($"{BgmFolder}/{prefix}_Energy.wav", engL, engR);
            WriteStereoWav($"{BgmFolder}/{prefix}_RushPerc.wav", rushL, rushR);
        }

        private static void RenderIndieBaseStep(float[] L, float[] R, int total, int start, int s, int bar,
            ChordDef chord, ThemeStyle style, float stepDur, float vel, bool isBreakdown)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Rubbery staccato electric bass (lots of silence between bounces!)
                int midi = -1;
                bool pop = false;
                if (s == 0) midi = chord.Root;
                else if (s == 6) midi = chord.Fifth;
                else if (s == 10 && !isBreakdown) midi = chord.Root;
                else if (s == 14 && bar % 2 == 1 && !isBreakdown) { midi = chord.Root + 12; pop = true; }
                if (midi >= 0)
                {
                    AddRubberyBassNote(L, R, total, start, MidiToHz(midi), stepDur * (pop ? 0.95f : 1.35f), (pop ? 0.24f : 0.34f) * vel, pop);
                }

                // Soft warm felt Rhodes — ONLY 2 sparse chord touches per bar!
                if (s == 2 || (s == 10 && !isBreakdown))
                {
                    AddElectricPianoChord(L, R, total, start, chord.Keys, stepDur * 1.9f, (s == 2 ? 0.12f : 0.095f) * vel, pan: -0.15f);
                }
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Staccato retro triangle-pulse bass with crisp air gaps
                int midi = -1;
                if (s == 0) midi = chord.Root;
                else if (s == 3 && !isBreakdown) midi = chord.Root + 12;
                else if (s == 8) midi = chord.Fifth;
                else if (s == 10 && !isBreakdown) midi = chord.Root;
                if (midi >= 0)
                {
                    AddTriPulseBassNote(L, R, total, start, MidiToHz(midi), stepDur * 1.15f, 0.32f * vel);
                }

                // Sparse 2-note warm toy-synth dyads (ONLY s=4 and s=12, NO nonstop arps/pads!)
                if (s == 4 || (s == 12 && !isBreakdown))
                {
                    int[] dyad = { chord.Keys[0], chord.Keys[chord.Keys.Length > 2 ? 2 : 1] };
                    AddToyDyad(L, R, total, start, dyad, stepDur * 1.45f, 0.125f * vel, s == 4 ? -0.22f : 0.22f);
                }
            }
            else // MangaZine: dry diatonic walking bass + 2 sparse Rhodes/clav chops
            {
                int midi = -1;
                if (s == 0) midi = chord.Root;
                else if (s == 4 && !isBreakdown) midi = chord.Third;
                else if (s == 8) midi = chord.Fifth;
                else if (s == 12 && !isBreakdown) midi = chord.WalkStep;
                if (midi >= 0)
                {
                    AddUprightBassNote(L, R, total, start, MidiToHz(midi), stepDur * 1.55f, 0.34f * vel);
                }

                // Sparse comedic vintage chops (ONLY s=3 and s=10)
                if (s == 3 || (s == 10 && !isBreakdown))
                {
                    AddClavChord(L, R, total, start, chord.Keys, stepDur * 0.95f, 0.125f * vel, pan: 0.18f);
                }
            }
        }

        private static void RenderIndieEnergyPercStep(float[] L, float[] R, int total, int start, int s, int bar,
            ThemeStyle style, float stepDur, float vel, System.Random rng)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Soft dry round kick (s=0, 8, occasional 10)
                if (s == 0 || s == 8 || (bar % 2 == 1 && s == 10))
                    AddKick(L, R, total, start, 138f, 46f, 15.5f, 0.34f * vel);
                // Crisp wooden rimshot / woodblock on 2 & 4
                if (s == 4 || s == 12)
                    AddWoodblockNote(L, R, total, start, s == 4 ? 760f : 640f, 0.19f * vel, 0.12f);
                // Light airy shaker on offbeats only
                if (s == 2 || s == 6 || s == 10 || s == 14)
                    AddDryShaker(L, R, total, start, 0.09f * vel, (s % 4 == 2) ? 0.26f : -0.22f, rng);
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Dry compact 80s toy drum machine
                if (s == 0 || s == 8)
                    AddKick(L, R, total, start, 152f, 48f, 14.5f, 0.36f * vel);
                if (s == 4 || s == 12)
                    AddClap(L, R, total, start, 0.18f * vel, 0f, rng);
                if (s == 2 || s == 6 || s == 10 || s == 14)
                    AddHiHat(L, R, total, start, 0.075f * vel, 0.036f, 0.24f, rng);
            }
            else // MangaZine: dry barebones indie drum kit
            {
                if (s == 0 || s == 10)
                    AddKick(L, R, total, start, 134f, 48f, 18.0f, 0.33f * vel);
                if (s == 4 || s == 12)
                    AddRimshot(L, R, total, start, 0.21f * vel, -0.06f, rng);
                if (s == 2 || s == 6 || s == 10 || s == 14)
                    AddHiHat(L, R, total, start, 0.072f * vel, s == 14 ? 0.065f : 0.032f, 0.25f, rng);
            }

            // Tiny playful fill ONLY on bar 23 (leading back to Bar 0)
            if (bar == 23 && (s == 12 || s == 14))
            {
                AddBongoTap(L, R, total, start, s == 12 ? 320f : 240f, 0.17f * vel, s == 12 ? -0.22f : 0.22f);
            }
        }

        private static void RenderIndieMotifStep(float[] L, float[] R, int total, int start, int s, int bar, int section,
            ChordDef chord, ThemeStyle style, float stepDur, float vel, System.Random rng)
        {
            // Shared F Major Pentatonic Call-and-Response Motif (~50% notes, ~50% real silence!)
            // Bar 0 (Call): s=0 C5(72), s=3 D5(74), s=6 F5(77), s=10 A5(81) -> s=11..15 REST!
            // Bar 1 (Resp): s=0 G5(79), s=3 F5(77), s=6 D5(74)/C5(72) [Sec B: A5->G5->F5] -> s=7..15 HALF-BAR REST!
            int phraseBar = bar % 2;
            int midi = -1;
            bool accented = false;

            if (phraseBar == 0)
            {
                if (s == 0) { midi = 72; accented = true; }      // C5
                else if (s == 3) midi = 74;                      // D5
                else if (s == 6) midi = 77;                      // F5
                else if (s == 10) { midi = 81; accented = true; } // A5
            }
            else
            {
                bool resolveLow = (bar == 3 || bar == 7 || bar == 23);
                if (section == 1) // Section B: bright lift (still 100% F Major Pentatonic!)
                {
                    if (s == 0) { midi = 81; accented = true; } // A5
                    else if (s == 3) midi = 79;                 // G5
                    else if (s == 6) midi = (bar == 15) ? 84 : 77; // C6 or F5
                }
                else
                {
                    if (s == 0) { midi = 79; accented = true; } // G5
                    else if (s == 3) midi = 77;                 // F5
                    else if (s == 6) midi = resolveLow ? 72 : 74; // C5 or D5
                }
            }

            if (midi > 0)
            {
                float freq = MidiToHz(midi);
                float noteLen = stepDur * (s == 6 && phraseBar == 1 ? 2.4f : 1.8f);
                float gainScale = (accented ? 1.06f : 0.92f) * vel;

                if (style == ThemeStyle.SunburstMarket)
                {
                    // Warm woody marimba + gentle dry mallet
                    AddMarimbaNote(L, R, total, start, freq, noteLen, 0.34f * gainScale, (phraseBar == 0) ? -0.10f : 0.10f);
                }
                else if (style == ThemeStyle.NeonArcade)
                {
                    // Raw warm lo-fi square/pulse lead (1.8 kHz LP + tiny 18ms pitch scoop on accents)
                    AddRawSquareLeadNote(L, R, total, start, freq, noteLen, 0.25f * gainScale, 0.04f, accented);
                }
                else // MangaZine: clean dry plucked indie guitar alternating with soft woody clav
                {
                    if (phraseBar == 0)
                        AddCleanGuitarNote(L, R, total, start, freq, noteLen * 1.1f, 0.48f * gainScale, -0.18f, rng);
                    else
                        AddClavChord(L, R, total, start, new[] { midi }, noteLen * 0.95f, 0.36f * gainScale, 0.16f);
                }
            }

            // Minimal cheeky single-hit accents (keeps total texture strictly sparse!)
            if (style == ThemeStyle.SunburstMarket && (bar == 3 || bar == 11) && s == 12)
            {
                AddMarimbaNote(L, R, total, start, MidiToHz(84), stepDur * 1.2f, 0.18f * vel, 0.28f); // tiny C6 sparkle
            }
            if (style == ThemeStyle.MangaZine && phraseBar == 0 && s == 6)
            {
                // Crisp muted dry guitar chord chop
                AddCleanGuitarChord(L, R, total, start, chord.Keys, stepDur * 0.72f, 0.18f * vel, rng);
            }
        }

        private static void RenderIndieRushPercStep(float[] L, float[] R, int total, int start, int s, int bar,
            ThemeStyle style, float stepDur, float vel, System.Random rng)
        {
            if (style == ThemeStyle.SunburstMarket)
            {
                // Double-time dry shaker + playful dry bongo taps + soft clap turnaround
                if (s % 2 == 0) AddDryShaker(L, R, total, start, (s % 4 == 0 ? 0.13f : 0.085f) * vel, s % 4 == 0 ? -0.32f : 0.32f, rng);
                if (s == 2 || s == 6 || s == 10 || s == 14) AddBongoTap(L, R, total, start, s == 6 ? 400f : 310f, 0.18f * vel, s % 4 == 2 ? 0.28f : -0.28f);
                if (bar % 2 == 1 && s == 14) AddClap(L, R, total, start, 0.16f * vel, 0f, rng);
            }
            else if (style == ThemeStyle.NeonArcade)
            {
                // Crisp 16th lo-fi hat ticks + cheeky high blip on offbeats + dry tom bounce odd bars
                AddHiHat(L, R, total, start, (s % 2 == 0 ? 0.095f : 0.052f) * vel, 0.028f, (s % 2 == 0) ? -0.30f : 0.30f, rng);
                if (s == 2 || s == 10) AddRawSquareLeadNote(L, R, total, start, MidiToHz(84), stepDur * 0.45f, 0.075f * vel, s == 2 ? -0.35f : 0.35f, false);
                if (bar % 2 == 1 && (s == 12 || s == 14)) AddTom(L, R, total, start, s == 12 ? 205f : 165f, 0.19f * vel, s == 12 ? -0.25f : 0.25f);
            }
            else // MangaZine: crisp dry brush snare ticks + light ride bell + dry rim accents
            {
                if (s % 2 == 0) AddRideBell(L, R, total, start, (s % 4 == 0 ? 0.095f : 0.055f) * vel, 0.30f);
                if (s == 3 || s == 7 || s == 11 || s == 15) AddDryCrackSnare(L, R, total, start, 0.095f * vel, rng);
                if (bar % 2 == 1 && s == 14) AddWoodblockNote(L, R, total, start, 820f, 0.16f * vel, -0.22f);
            }
        }

        // ------------------------------------------------------------------
        // Upgrade Shop Loop (24 bars @ 120 BPM = exact 48.000s, ultra-cozy indie)
        // ------------------------------------------------------------------
        private static void GenerateUpgradeShopBgm(string fileName, int seed)
        {
            const int bars = 24;
            const int totalFrames = bars * 4 * 22050; // exact 2,116,800 frames = 48.000s @ 120 BPM
            const float stepSamples = 5512.5f;        // 1 sixteenth @ 120 BPM, 44.1 kHz
            float stepDur = stepSamples / SampleRate;

            float[] L = new float[totalFrames];
            float[] R = new float[totalFrames];
            var rng = new System.Random(seed);

            for (int step = 0; step < bars * 16; step++)
            {
                int bar = step / 16;
                int s = step % 16;
                ChordDef chord = Progression24[bar];
                float swing = (s % 2 == 1) ? stepSamples * 0.08f : 0f;
                int start = Mathf.RoundToInt(step * stepSamples + swing) % totalFrames;
                float vel = 0.88f + (float)rng.NextDouble() * 0.14f;

                // Warm plucked upright bass on beat 1 & 3 only
                if (s == 0 || s == 8)
                {
                    int midi = s == 0 ? chord.Root : chord.Fifth;
                    AddUprightBassNote(L, R, totalFrames, start, MidiToHz(midi), stepDur * 2.5f, 0.30f * vel);
                }

                // Soft felt Rhodes chord ONCE per bar (beat 1)
                if (s == 0)
                {
                    AddElectricPianoChord(L, R, totalFrames, start, chord.Keys, stepDur * 5.2f, 0.115f * vel, pan: -0.14f);
                }

                // Lazy smile-version of the pentatonic motif on even phrase bars ONLY (bars 0,2,4,6 mod 8; odd bars rest!)
                int barIn8 = bar % 8;
                if (barIn8 == 0 || barIn8 == 2 || barIn8 == 4 || barIn8 == 6)
                {
                    int midi = -1;
                    if (barIn8 == 0 || barIn8 == 4)
                    {
                        if (s == 0) midi = 60;      // C4
                        else if (s == 6) midi = 65; // F4
                        else if (s == 10) midi = 69; // A4
                    }
                    else
                    {
                        if (s == 0) midi = 67;      // G4
                        else if (s == 6) midi = 65; // F4
                        else if (s == 12) midi = (barIn8 == 6) ? 60 : 62; // C4 or D4
                    }
                    if (midi > 0)
                    {
                        AddMarimbaNote(L, R, totalFrames, start, MidiToHz(midi), stepDur * 2.4f, 0.22f * vel, (barIn8 % 4 == 0) ? -0.16f : 0.16f);
                    }
                }

                // Tiny soft finger-snap / woodblock on 2 & 4
                if (s == 4 || s == 12)
                {
                    AddWoodblockNote(L, R, totalFrames, start, s == 4 ? 680f : 590f, 0.095f * vel, 0.14f);
                }
            }

            // Warm cozy analog shelf (4200 Hz) + gentle indie mastering
            ApplyLoopBiquadLP(L, R, totalFrames, 4200f, 0.707f);
            ConditionAndNormalizeBgm(L, R, totalFrames, midDipDb: -4.5f, targetPeak: 0.72f, targetRmsDb: -19.5f);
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

        // ------------------------------------------------------------------
        // Raw Indie Handmade Instrument Helpers
        // ------------------------------------------------------------------
        private static void AddRubberyBassNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, bool pop)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float phase = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.005f) * Mathf.Exp(-sec * (pop ? 14f : 9.2f));
                float scoop = 1f + (pop ? 0.04f : 0.02f) * Mathf.Exp(-sec * 42f);
                phase += (freq * scoop) / SampleRate;
                float w = phase * 2f * Mathf.PI;
                float sig = (Mathf.Sin(w) * 0.78f + Mathf.Sin(w * 2f) * 0.22f * Mathf.Exp(-sec * 16f)) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddTriPulseBassNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float phase = 0f, lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.004f) * Mathf.Exp(-sec * 11.5f);
                phase += freq / SampleRate;
                float frac = phase - Mathf.Floor(phase);
                float tri = 4f * Mathf.Abs(frac - 0.5f) - 1f;
                float pulse = frac < 0.35f ? 0.38f : -0.38f;
                float alpha = Mathf.Clamp01(2f * Mathf.PI * 760f / SampleRate);
                lp += alpha * ((tri * 0.72f + pulse * 0.28f) - lp);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddUprightBassNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float phase = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.007f) * Mathf.Exp(-sec * 7.8f);
                phase += freq / SampleRate;
                float w = phase * 2f * Mathf.PI;
                float wood = Mathf.Sin(w * 2f) * 0.22f * Mathf.Exp(-sec * 20f) + Mathf.Sin(w * 3f) * 0.08f * Mathf.Exp(-sec * 30f);
                float sig = (Mathf.Sin(w) * 0.80f + wood) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig;
                R[idx] += sig;
            }
        }

        private static void AddToyDyad(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, float pan)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float lp = 0f;
            float inv = 1f / notes.Length;
            float alpha = Mathf.Clamp01(2f * Mathf.PI * 1650f / SampleRate);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.005f) * Mathf.Exp(-sec * 10.5f);
                float sum = 0f;
                for (int k = 0; k < notes.Length; k++)
                {
                    float w = 2f * Mathf.PI * MidiToHz(notes[k]) * sec;
                    sum += Mathf.Sin(w) * 0.72f + Mathf.Sin(w * 2f) * 0.28f;
                }
                lp += alpha * (sum * inv - lp);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddRawSquareLeadNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan, bool pitchScoop)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float phase = 0f, lp = 0f;
            float alpha = Mathf.Clamp01(2f * Mathf.PI * 1800f / SampleRate);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float scoop = pitchScoop ? (1f - 0.055f * Mathf.Exp(-sec * 95f)) : 1f;
                phase += (freq * scoop) / SampleRate;
                float frac = phase - Mathf.Floor(phase);
                float sq = frac < 0.42f ? 0.9f : -0.9f;
                lp += alpha * (sq - lp);
                float env = Mathf.Clamp01(sec / 0.005f) * Mathf.Exp(-sec * 8.2f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddWoodblockNote(float[] L, float[] R, int total, int start, float hz, float gain, float pan)
        {
            int len = Mathf.RoundToInt(0.065f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float env = Mathf.Clamp01(sec / 0.001f) * Mathf.Exp(-sec * 78f);
                float sig = (Mathf.Sin(2f * Mathf.PI * hz * sec) * 0.72f + Mathf.Sin(2f * Mathf.PI * hz * 1.48f * sec) * 0.28f) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddDryShaker(float[] L, float[] R, int total, int start, float gain, float pan, System.Random rng)
        {
            int len = Mathf.RoundToInt(0.052f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float prev = 0f, lp = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                float hp = w - prev * 0.85f; prev = w;
                lp = Mathf.Lerp(lp, hp, 0.42f);
                float env = Mathf.Clamp01(sec / 0.008f) * Mathf.Exp(-sec * 58f);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddBongoTap(float[] L, float[] R, int total, int start, float hz, float gain, float pan)
        {
            int len = Mathf.RoundToInt(0.11f * SampleRate);
            PanGains(pan, out float gl, out float gr);
            float phase = 0f;
            for (int n = 0; n < len; n++)
            {
                float sec = (float)n / SampleRate;
                float f = hz * (1f + 0.28f * Mathf.Exp(-sec * 36f));
                phase += (2f * Mathf.PI * f) / SampleRate;
                float env = Mathf.Clamp01(sec / 0.002f) * Mathf.Exp(-sec * 26f);
                float sig = Mathf.Sin(phase) * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddCleanGuitarNote(float[] L, float[] R, int total, int start, float freq, float dur, float gain, float pan, System.Random rng)
        {
            // Clean warm Karplus-Strong plucked string — zero harsh overdrive!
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
                float val = (buf[p] + buf[nextP]) * 0.493f;
                buf[p] = val;
                p = nextP;

                float env = Mathf.Exp(-sec * 7.2f);
                lp += 0.28f * (val - lp);
                float sig = lp * env * gain;
                int idx = (start + n) % total;
                L[idx] += sig * gl;
                R[idx] += sig * gr;
            }
        }

        private static void AddCleanGuitarChord(float[] L, float[] R, int total, int start, int[] notes, float dur, float gain, System.Random rng)
        {
            for (int i = 0; i < notes.Length; i++)
            {
                int strumOffset = i * Mathf.RoundToInt(0.007f * SampleRate);
                AddCleanGuitarNote(L, R, total, (start + strumOffset) % total, MidiToHz(notes[i]), dur, gain / notes.Length * 1.4f, (i % 2 == 0 ? -0.25f : 0.25f), rng);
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

            // 3. Single gentle soft-knee bus limiter (preserves natural indie dynamics, rests, and transients!)
            float targetRms = Mathf.Pow(10f, targetRmsDb / 20f);
            double sumSq = 0.0;
            for (int i = 0; i < total; i++)
            {
                sumSq += (double)L[i] * L[i] + (double)R[i] * R[i];
            }
            float curRms = Mathf.Sqrt((float)(sumSq / (2.0 * total)));
            if (curRms > 1e-6f)
            {
                float drive = Mathf.Clamp(targetRms / curRms, 0.5f, 4.2f);
                float kneeNorm = 1f / (float)Math.Tanh(Mathf.Max(0.25f, targetPeak));
                for (int i = 0; i < total; i++)
                {
                    L[i] = (float)Math.Tanh(L[i] * drive) * targetPeak * kneeNorm * 0.96f;
                    R[i] = (float)Math.Tanh(R[i] * drive) * targetPeak * kneeNorm * 0.96f;
                }
            }

            // 4. Final Peak Cap / Gentle Upward Makeup (strictly <= targetPeak, zero clipping)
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
