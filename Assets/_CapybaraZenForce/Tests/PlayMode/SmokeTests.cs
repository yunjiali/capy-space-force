using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using CapybaraZenForce.Game;

namespace CapybaraZenForce.Tests.PlayMode
{
    /// <summary>Boots the application object the way a scene does and checks that it survives a few frames.</summary>
    public sealed class SmokeTests
    {
        [UnityTest]
        public IEnumerator GameApp_Boots_AndPersists()
        {
            GameApp app = GameApp.Ensure();
            Assert.IsNotNull(app);
            yield return null;
            yield return null;
            Assert.AreSame(app, GameApp.Instance);
        }
    }
}
