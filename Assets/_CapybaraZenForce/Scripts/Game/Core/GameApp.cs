using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The persistent application root. Created on demand by the first <see cref="SceneEntry"/> and kept across
    /// scene loads; owns every service. The partial class is extended by the files in Core/.
    /// </summary>
    public sealed partial class GameApp : MonoBehaviour
    {
        public static GameApp Instance { get; private set; }

        public static GameApp Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("CAPYBARA Space Force");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GameApp>();
            Instance.Initialise();
            return Instance;
        }

        partial void Initialise();
        partial void OnEnterScene(EntryMode mode, SceneEntry entry);

        public void EnterScene(EntryMode mode, SceneEntry entry) => OnEnterScene(mode, entry);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; }
    }
}
