using NUnit.Framework;
using UnityEditor;
using CapybaraZenForce.Game;

namespace CapybaraZenForce.Tests.EditMode
{
    /// <summary>Checks that only run inside the Unity Editor (they need the AssetDatabase).</summary>
    public sealed class ProjectSetupTests
    {
        [Test]
        public void EveryBuildScene_Exists_AndHasASceneEntry()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 6, "Boot, MainMenu, Hangar, Gameplay, BeamLab and CombatStressTest must be in the build.");
            foreach (EditorBuildSettingsScene s in scenes)
            {
                Assert.IsTrue(s.enabled, s.path + " is disabled");
                Assert.IsFalse(string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(s.path)), s.path + " is missing");
            }
        }

        [Test]
        public void SceneEntry_Script_IsImported()
        {
            string[] guids = AssetDatabase.FindAssets("t:MonoScript SceneEntry");
            Assert.IsNotEmpty(guids);
            Assert.IsNotNull(typeof(SceneEntry));
        }
    }
}
