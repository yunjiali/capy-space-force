using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>What a scene is for. Every scene holds one <see cref="SceneEntry"/> and nothing else of ours.</summary>
    public enum EntryMode
    {
        Boot = 0,           // loading + title, then the menu
        Menu = 1,           // main menu and every front-end screen
        Hangar = 2,         // interactive 3D hangar
        Gameplay = 3,       // a mission (the pending mission request decides which)
        BeamLab = 4,        // premium beam laboratory
        StressTest = 5      // combat stress test with live metrics
    }

    /// <summary>
    /// The only scene-authored component. Scenes are thin: this hands control to <see cref="GameApp"/>, which builds
    /// everything else in code. Any scene can therefore be opened in the Editor and played directly.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class SceneEntry : MonoBehaviour
    {
        public EntryMode mode = EntryMode.Boot;
        [Tooltip("Gameplay scenes only: the world to start when the scene is played directly (ignored when a menu chose the mission).")]
        public string worldId = "";
        [Tooltip("Gameplay scenes only: difficulty for direct play (0 Easy, 1 Medium, 2 Hard, 3 Impossible).")]
        [Range(0, 3)] public int difficulty = 1;

        private void Awake()
        {
            GameApp.Ensure().EnterScene(mode, this);
        }
    }
}
