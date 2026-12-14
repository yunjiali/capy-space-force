using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using CapybaraZenForce.Game;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.AudioSynth;
using CapybaraZenForce.Sim.Procedural;

namespace CapybaraZenForce.Tests.EditMode
{
    /// <summary>
    /// Checks that the content database is wired to the Unity presentation layer: every definition gets a model, a
    /// sound, a backdrop and a track, and the assets the runtime loads by name exist. These need the Unity Editor.
    /// </summary>
    public sealed class UnityLayerTests
    {
        [OneTimeSetUp]
        public void SetUp() => Content.EnsureLoaded();

        private static void CheckMesh(MeshData data, string what)
        {
            Assert.IsNotNull(data, what + ": no model");
            Assert.Greater(data.VertexCount, 20, what + ": the model is degenerate");
            Mesh mesh = MeshCache.Convert(data, what);
            try
            {
                Assert.AreEqual(data.VertexCount, mesh.vertexCount, what);
                Assert.Greater(mesh.triangles.Length, 0, what);
                Vector3 size = mesh.bounds.size;
                Assert.IsFalse(float.IsNaN(size.x) || float.IsNaN(size.y) || float.IsNaN(size.z), what + ": bounds are not a number");
                Assert.Greater(size.x + size.y, 0.05f, what + ": the model has no extent");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void EveryAircraftAndPilot_HasAModel()
        {
            foreach (AircraftDef a in Content.Aircrafts) CheckMesh(ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow), "aircraft " + a.Id);
            foreach (PilotDef p in Content.Pilots) { CheckMesh(ModelLibrary.Pilot(p), "pilot " + p.Id); CheckMesh(ModelLibrary.PilotBust(p), "pilot bust " + p.Id); }
        }

        [Test]
        public void EveryEnemyAndBoss_HasAModel()
        {
            foreach (EnemyDef e in Content.Enemies) CheckMesh(ModelLibrary.Enemy(e), "enemy " + e.Id);
            foreach (BossDef b in Content.Bosses)
            {
                for (int phase = 0; phase < b.Phases.Length; phase++) CheckMesh(ModelLibrary.BossBody(b, phase), "boss " + b.Id + " phase " + phase);
                for (int m = 0; m < b.Modules.Length; m++) CheckMesh(ModelLibrary.BossModule(b, m), "boss " + b.Id + " module " + m);
            }
        }

        [Test]
        public void EveryWorld_HasABackdrop_Scenery_AndMusic()
        {
            HashSet<int> styles = new HashSet<int>();
            foreach (WorldDef w in Content.Worlds)
            {
                int style = BackdropRenderer.StyleFor(w.Id);
                Assert.AreNotEqual(BackdropRenderer.StyleMenu, style, w.Id + " has no backdrop style");
                Assert.IsTrue(styles.Add(style), w.Id + " shares its backdrop with another world");
                Assert.AreNotEqual("menu", MusicEngine.ResolveTrackId(w.MusicId), w.Id + " has no music track of its own");
                CheckMesh(ModelLibrary.Prop(w.EnvironmentId, 0), "scenery of " + w.Id);
            }
        }

        [Test]
        public void EverySoundTheGameAsksFor_Exists()
        {
            HashSet<string> ids = new HashSet<string>(SfxLibrary.Ids);
            for (int beam = 0; beam < 8; beam++)
                foreach (string part in new[] { "charge", "loop", "end" })
                    Assert.IsTrue(ids.Contains(AudioManager.BeamSound((BeamType)beam, part)), "beam sound " + AudioManager.BeamSound((BeamType)beam, part));
            foreach (AircraftDef a in Content.Aircrafts) Assert.IsTrue(ids.Contains(AudioManager.SpecialSound(a)), "special sound of " + a.Id);
            foreach (PickupKind kind in System.Enum.GetValues(typeof(PickupKind))) Assert.IsTrue(ids.Contains(AudioManager.PickupSound(kind)), "pickup sound of " + kind);
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot == WeaponSlot.Secondary) Assert.IsTrue(ids.Contains("sec_" + w.Id), "secondary weapon sound sec_" + w.Id);
                else if (!w.IsBeam) Assert.IsTrue(ids.Contains("shot_" + w.Id), "primary weapon sound shot_" + w.Id);
            }
        }

        [Test]
        public void RuntimeResources_ArePresent()
        {
            foreach (string shader in new[] { "CZF/Shapes", "CZF/Beam", "CZF/Toon", "CZF/Backdrop" })
            {
                Shader s = Shader.Find(shader);
                Assert.IsNotNull(s, shader + " is missing");
                Assert.IsFalse(ShaderUtil.ShaderHasError(s), shader + " has compile errors");
            }
            Assert.IsNotNull(Resources.Load<ThemeStyleSheet>("UI/CzfTheme"), "UI theme");
            Assert.IsNotNull(Resources.Load<StyleSheet>("UI/Czf"), "UI style sheet");
            Assert.IsNotNull(Resources.Load<Font>("UI/Fonts/Fredoka-Regular"), "regular font");
            Assert.IsNotNull(Resources.Load<Font>("UI/Fonts/Fredoka-SemiBold"), "semi-bold font");
        }

        [Test]
        public void EveryWorld_HasItsDirectPlayScene()
        {
            for (int i = 0; i < Content.Worlds.Count; i++)
            {
                string path = CapybaraZenForce.Editor.ProjectBuilder.Root + "/Scenes/Worlds/" + CapybaraZenForce.Editor.ProjectBuilder.WorldSceneName(i, Content.Worlds[i].Name) + ".unity";
                Assert.IsFalse(string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)), path + " is missing (run Tools > CAPYBARA Space Force > Build Game Content)");
            }
        }

        [Test]
        public void Controls_CoverEveryAction_ForBothPlayers()
        {
            InputHub hub = new InputHub();
            try
            {
                for (int i = 0; i < InputHub.MaxPlayers; i++)
                {
                    InputHub.Slot s = hub.Slots[i];
                    foreach (UnityEngine.InputSystem.InputAction action in new[] { s.Move, s.Fire, s.Special, s.Zen, s.Focus, s.Pause })
                    {
                        Assert.IsNotNull(action);
                        Assert.Greater(action.bindings.Count, 1, "player " + (i + 1) + " " + action.name + " needs keyboard and gamepad bindings");
                    }
                }
                string saved = hub.SaveBindings();
                hub.LoadBindings(saved);
                Assert.AreEqual(saved, hub.SaveBindings(), "bindings must survive a save and load");
            }
            finally
            {
                hub.Dispose();
            }
        }

        [Test]
        public void TutorialHints_AreRememberedInTheProfile_AndCanBeBroughtBack()
        {
            Profile profile = new Profile();
            Assert.AreEqual(MissionHints.Count, MissionHints.Remaining(profile), "a new profile has seen no tips");
            profile.Seen.Add(MissionHints.Prefix + "move");
            profile.Seen.Add(MissionHints.Prefix + "zen");
            profile.Seen.Add("story_intro");
            Assert.AreEqual(MissionHints.Count - 2, MissionHints.Remaining(profile));

            Profile loaded = Profile.FromJson((Dictionary<string, object>)MiniJson.Parse(MiniJson.Serialize(profile.ToJson())));
            Assert.AreEqual(MissionHints.Count - 2, MissionHints.Remaining(loaded), "shown tips survive a save and load");

            MissionHints.Reset(loaded);
            Assert.AreEqual(MissionHints.Count, MissionHints.Remaining(loaded));
            Assert.IsTrue(loaded.Seen.Contains("story_intro"), "only the tip flags are forgotten");
        }

        [Test]
        public void PresentationConfig_ProfilesAreOrdered()
        {
            PresentationConfig c = PresentationConfig.Active;
            Assert.LessOrEqual(c.low.particleCapacity, c.medium.particleCapacity);
            Assert.LessOrEqual(c.medium.particleCapacity, c.high.particleCapacity);
            Assert.LessOrEqual(c.low.bloomIntensity, c.high.bloomIntensity);
            Assert.Greater(c.low.particleCapacity, 0, "even the low profile draws hit sparks and pickups");
        }
    }
}
