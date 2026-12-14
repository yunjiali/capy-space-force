using UnityEditor;
using UnityEngine;

namespace CapybaraZenForce.Editor
{
    /// <summary>
    /// Editor automation. <c>Tools &gt; CAPYBARA Space Force &gt; Build Game Content</c> and the batch entry point
    /// <c>CapybaraZenForce.Editor.ProjectBuilder.BuildAll</c>. Extended by the partial files in this folder.
    /// </summary>
    public static partial class ProjectBuilder
    {
        public const string Root = "Assets/_CapybaraZenForce";

        [MenuItem("Tools/CAPYBARA Space Force/Build Game Content", priority = 0)]
        public static void BuildAll()
        {
            RunAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CAPYBARA Space Force] Build Game Content finished.");
        }

        static partial void RunAll();
    }
}
