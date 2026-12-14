using System;
using System.Collections.Generic;
using System.IO;
using CapybaraZenForce.Game;
using CapybaraZenForce.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CapybaraZenForce.Editor
{
    /// <summary>
    /// The steps of "Build Game Content". Every step is idempotent: it creates what is missing, repairs what is
    /// wrong, and leaves authored values alone (an existing config asset is never overwritten; generated assets
    /// are updated in place so their GUIDs, and every reference to them, stay stable).
    /// </summary>
    public static partial class ProjectBuilder
    {
        private const string Generated = Root + "/Art/Generated";
        private static readonly List<string> Problems = new List<string>();
        /// <summary>
        /// In batch mode a content problem normally ends the Editor with exit code 1. A build that should carry
        /// on regardless (the browser test build) switches this off for its own run and reads the count itself.
        /// </summary>
        internal static bool ExitOnProblems = true;
        internal static int ProblemCount => Problems.Count;
        private static int _created, _updated;

        private static readonly (string name, string folder, EntryMode mode)[] CoreScenes =
        {
            ("Boot", "Bootstrap", EntryMode.Boot),
            ("MainMenu", "Menu", EntryMode.Menu),
            ("Hangar", "Hangar", EntryMode.Hangar),
            ("Gameplay", "Gameplay", EntryMode.Gameplay),
            ("BeamLab", "Laboratories", EntryMode.BeamLab),
            ("CombatStressTest", "Laboratories", EntryMode.StressTest),
        };

        static partial void RunAll()
        {
            Problems.Clear(); _created = 0; _updated = 0;
            Step("Validate content", ValidateContent);
            Step("Project settings", CheckProjectSettings);
            Step("User interface assets", EnsureUiAssets);
            Step("Presentation config", EnsurePresentationConfig);
            Step("Input actions", ExportInputActions);
            Step("Materials", EnsureMaterials);
            Step("Scenes", EnsureScenes);
            Step("World scenes", EnsureWorldScenes);
            Step("Build settings", EnsureBuildSettings);
            Step("Models", GenerateModels);
            Debug.Log("[CAPYBARA Space Force] Build Game Content: " + _created + " asset(s) created, " + _updated + " updated, " + Problems.Count + " problem(s).");
            if (Problems.Count > 0)
            {
                Debug.LogError("[CAPYBARA Space Force] Build Game Content problems:\n  " + string.Join("\n  ", Problems));
                if (Application.isBatchMode && ExitOnProblems) EditorApplication.Exit(1);
            }
        }

        private static void Step(string name, Action action)
        {
            try
            {
                EditorUtility.DisplayProgressBar("CAPYBARA Space Force", name, 0.5f);
                action();
            }
            catch (Exception e)
            {
                Problems.Add(name + ": " + e.Message);
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ---- individual menu entries -----------------------------------------------------------------------------------
        [MenuItem("Tools/CAPYBARA Space Force/Validate Content", priority = 20)]
        public static void ValidateContentMenu()
        {
            Problems.Clear();
            ValidateContent();
            if (Problems.Count == 0) Debug.Log("[CAPYBARA Space Force] Content valid: " + Summary());
            else Debug.LogError("[CAPYBARA Space Force] Content problems:\n  " + string.Join("\n  ", Problems));
        }

        [MenuItem("Tools/CAPYBARA Space Force/Open Scene/Boot", priority = 40)]
        private static void OpenBoot() => Open("Bootstrap/Boot");
        [MenuItem("Tools/CAPYBARA Space Force/Open Scene/Beam Laboratory", priority = 41)]
        private static void OpenBeamLab() => Open("Laboratories/BeamLab");
        [MenuItem("Tools/CAPYBARA Space Force/Open Scene/Combat Stress Test", priority = 42)]
        private static void OpenStress() => Open("Laboratories/CombatStressTest");

        private static void Open(string scene)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Root + "/Scenes/" + scene + ".unity");
        }

        private static string Summary() =>
            Content.Aircrafts.Count + " aircraft, " + Content.Worlds.Count + " worlds, " + Content.Bosses.Count + " bosses, " + Content.Upgrades.Count + " upgrades, " +
            Content.Weapons.Count + " weapon families, " + Content.Enemies.Count + " enemies";

        // ---- steps -----------------------------------------------------------------------------------------------------
        private static void ValidateContent()
        {
            Content.EnsureLoaded();
            foreach (string e in Content.Validate()) Problems.Add("content: " + e);
            if (Content.Aircrafts.Count != 12) Problems.Add("content: expected 12 aircraft, found " + Content.Aircrafts.Count);
            if (Content.Worlds.Count != 12) Problems.Add("content: expected 12 worlds, found " + Content.Worlds.Count);
            if (Content.Bosses.Count != 24) Problems.Add("content: expected 24 bosses, found " + Content.Bosses.Count);
            if (Content.Upgrades.Count < 120) Problems.Add("content: expected at least 120 upgrades, found " + Content.Upgrades.Count);
        }

        /// <summary>Checks the settings the game depends on and fixes the ones that are safe to fix.</summary>
        private static void CheckProjectSettings()
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear)
            {
                PlayerSettings.colorSpace = ColorSpace.Linear;      // the shaders and HDR glow assume linear lighting
                _updated++;
            }
            if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName == "New Unity Project") { PlayerSettings.productName = "CAPYBARA Space Force"; _updated++; }
            string[] names = QualitySettings.names;
            if (names.Length < 3) Problems.Add("settings: three quality levels (Low, Medium, High) are required; found " + names.Length);
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null) Problems.Add("settings: no default render pipeline asset (URP) is assigned in Graphics settings");
            foreach (string shader in new[] { "CZF/Shapes", "CZF/Beam", "CZF/Toon", "CZF/Backdrop" })
                if (Shader.Find(shader) == null) Problems.Add("shaders: " + shader + " did not import (see the Console for its compile errors)");
        }

        private static void EnsureUiAssets()
        {
            const string folder = Root + "/Resources/UI";
            ThemeStyleSheet theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(folder + "/CzfTheme.tss");
            if (theme == null) { Problems.Add("ui: " + folder + "/CzfTheme.tss is missing or did not import"); return; }
            const string path = folder + "/CzfPanel.asset";
            PanelSettings panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            bool isNew = panel == null;
            if (isNew) panel = ScriptableObject.CreateInstance<PanelSettings>();
            bool changed = isNew || panel.themeStyleSheet != theme || panel.scaleMode != PanelScaleMode.ScaleWithScreenSize;
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            if (isNew) { panel.referenceResolution = new Vector2Int(1080, 1920); panel.match = 0f; panel.sortingOrder = 10; AssetDatabase.CreateAsset(panel, path); _created++; }
            else if (changed) { EditorUtility.SetDirty(panel); _updated++; }
            foreach (string font in new[] { "Fredoka-Regular", "Fredoka-SemiBold" })
                if (AssetDatabase.LoadAssetAtPath<Font>(folder + "/Fonts/" + font + ".ttf") == null) Problems.Add("ui: font " + font + ".ttf is missing or did not import");
        }

        private static void EnsurePresentationConfig()
        {
            const string folder = Root + "/Resources/Config";
            EnsureFolder(folder);
            const string path = folder + "/PresentationConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<PresentationConfig>(path) != null) return;       // authored values are never overwritten
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<PresentationConfig>(), path);
            _created++;
        }

        /// <summary>Writes the code-defined controls as an .inputactions asset (for inspection and for binding tools).</summary>
        private static void ExportInputActions()
        {
            const string folder = Root + "/Data/Input";
            EnsureFolder(folder);
            InputHub hub = new InputHub();
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                for (int i = 0; i < hub.Slots.Length; i++) asset.AddActionMap(hub.Slots[i].Map.Clone());
                string json = asset.ToJson();
                string file = folder + "/CzfControls.inputactions";
                if (!File.Exists(file) || File.ReadAllText(file) != json)
                {
                    bool existed = File.Exists(file);
                    File.WriteAllText(file, json);
                    AssetDatabase.ImportAsset(file);
                    if (existed) _updated++; else _created++;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
                hub.Dispose();
            }
        }

        private static void EnsureMaterials()
        {
            EnsureFolder(Generated + "/Materials");
            foreach ((string shader, string file) in new[] { ("CZF/Toon", "CzfToon"), ("CZF/Shapes", "CzfShapes"), ("CZF/Beam", "CzfBeam"), ("CZF/Backdrop", "CzfBackdrop") })
            {
                Shader s = Shader.Find(shader);
                if (s == null) continue;                                   // already reported by the settings step
                string path = Generated + "/Materials/" + file + ".mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(s) { enableInstancing = shader == "CZF/Toon" }; AssetDatabase.CreateAsset(m, path); _created++; }
                else if (m.shader != s) { m.shader = s; EditorUtility.SetDirty(m); _updated++; }
            }
        }

        // ---- scenes ----------------------------------------------------------------------------------------------------
        private static string ScenePath((string name, string folder, EntryMode mode) s) => Root + "/Scenes/" + s.folder + "/" + s.name + ".unity";

        private static void EnsureScenes()
        {
            string restore = SceneManager.GetActiveScene().path;
            foreach (var s in CoreScenes)
            {
                string path = ScenePath(s);
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                Scene scene = File.Exists(path) ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                bool changed = !File.Exists(path);
                changed |= EnsureEntry(scene, s.mode, null);
                if (changed) { EditorSceneManager.SaveScene(scene, path); if (File.Exists(path)) _updated++; }
            }
            if (!string.IsNullOrEmpty(restore) && File.Exists(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
        }

        /// <summary>One thin scene per world (the Gameplay scene with its world preset), for direct play in the Editor.</summary>
        private static void EnsureWorldScenes()
        {
            string folder = Root + "/Scenes/Worlds";
            EnsureFolder(folder);
            string template = ScenePath(CoreScenes[3]);
            string restore = SceneManager.GetActiveScene().path;
            for (int i = 0; i < Content.Worlds.Count; i++)
            {
                WorldDef world = Content.Worlds[i];
                string path = folder + "/" + WorldSceneName(i, world.Name) + ".unity";
                bool isNew = !File.Exists(path);
                if (isNew)
                {
                    if (!AssetDatabase.CopyAsset(template, path)) { Problems.Add("scenes: could not create " + path); continue; }
                    _created++;
                }
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (EnsureEntry(scene, EntryMode.Gameplay, world.Id)) { EditorSceneManager.SaveScene(scene, path); if (!isNew) _updated++; }
            }
            if (!string.IsNullOrEmpty(restore) && File.Exists(restore)) EditorSceneManager.OpenScene(restore, OpenSceneMode.Single);
        }

        public static string WorldSceneName(int index, string worldName)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder("World_" + (index + 1).ToString("00") + "_");
            bool upper = true;
            foreach (char c in worldName)
            {
                if (!char.IsLetterOrDigit(c)) { upper = true; continue; }
                sb.Append(upper ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c));
                upper = false;
            }
            return sb.ToString();
        }

        /// <summary>Makes sure the scene has a camera and exactly one correctly configured SceneEntry. Returns true when it changed anything.</summary>
        private static bool EnsureEntry(Scene scene, EntryMode mode, string worldId)
        {
            bool changed = false;
            SceneEntry entry = null;
            Camera camera = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (entry == null) entry = root.GetComponentInChildren<SceneEntry>(true);
                if (camera == null) camera = root.GetComponentInChildren<Camera>(true);
            }
            if (camera == null)
            {
                GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
                camera.orthographic = true;
                camera.orthographicSize = Field.HalfH;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.02f, 0.02f, 0.05f);
                go.transform.position = new Vector3(0f, 0f, -50f);
                SceneManager.MoveGameObjectToScene(go, scene);
                changed = true;
            }
            if (entry == null)
            {
                GameObject go = new GameObject("Scene Entry");
                entry = go.AddComponent<SceneEntry>();
                SceneManager.MoveGameObjectToScene(go, scene);
                changed = true;
            }
            if (entry.mode != mode) { entry.mode = mode; changed = true; }
            if (worldId != null && entry.worldId != worldId) { entry.worldId = worldId; changed = true; }
            if (changed) EditorSceneManager.MarkSceneDirty(scene);
            return changed;
        }

        private static void EnsureBuildSettings()
        {
            List<EditorBuildSettingsScene> wanted = new List<EditorBuildSettingsScene>();
            foreach (var s in CoreScenes) wanted.Add(new EditorBuildSettingsScene(ScenePath(s), true));
            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            bool same = current.Length == wanted.Count;
            for (int i = 0; same && i < current.Length; i++) same = current[i].path == wanted[i].path && current[i].enabled;
            if (same) return;
            EditorBuildSettings.scenes = wanted.ToArray();
            _updated++;
        }

        // ---- helpers ---------------------------------------------------------------------------------------------------
        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
