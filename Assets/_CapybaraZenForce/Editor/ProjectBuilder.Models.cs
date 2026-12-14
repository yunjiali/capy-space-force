using System;
using CapybaraZenForce.Game;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.Procedural;
using UnityEditor;
using UnityEngine;

namespace CapybaraZenForce.Editor
{
    /// <summary>
    /// Bakes the procedural models to mesh assets and prefabs under Art/Generated and Prefabs/Generated so they can
    /// be inspected, lit and posed in the Editor. The running game does not load these: it builds the same meshes
    /// from the same generator on demand (see MeshCache), so the baked copies can never drift from what is played.
    /// </summary>
    public static partial class ProjectBuilder
    {
        private const string PrefabRoot = Root + "/Prefabs/Generated";

        private static void GenerateModels()
        {
            Material toon = AssetDatabase.LoadAssetAtPath<Material>(Generated + "/Materials/CzfToon.mat");
            if (toon == null) { Problems.Add("models: the toon material is missing, so no model prefabs were generated"); return; }
            int total = Content.Aircrafts.Count + Content.Pilots.Count + Content.Bosses.Count + Content.Enemies.Count;
            int done = 0;
            try
            {
                foreach (AircraftDef a in Content.Aircrafts)
                {
                    Progress("Aircraft: " + a.Name, done++, total);
                    Mesh mesh = Bake("Aircraft", a.Id, () => ModelLibrary.Aircraft(a, a.ColourPrimary, a.ColourSecondary, a.ColourGlow));
                    Mesh bust = null;
                    PilotDef pilot = Content.Pilot(a.DefaultPilotId) ?? Content.Pilots[0];
                    if (pilot != null) bust = Bake("Pilots", pilot.Id + "_bust", () => ModelLibrary.PilotBust(pilot));
                    Mount seat = ModelLibrary.Cockpit(a);
                    Prefab("Aircraft", a.Id, mesh, toon, bust, new Vector3(seat.X, seat.Y, -seat.Z), seat.Scale);
                }
                foreach (PilotDef p in Content.Pilots)
                {
                    Progress("Pilot: " + p.Name, done++, total);
                    Prefab("Pilots", p.Id, Bake("Pilots", p.Id, () => ModelLibrary.Pilot(p)), toon, null, Vector3.zero, 1f);
                }
                foreach (BossDef b in Content.Bosses)
                {
                    Progress("Boss: " + b.Name, done++, total);
                    for (int phase = 0; phase < b.Phases.Length; phase++)
                    {
                        int ph = phase;
                        Mesh mesh = Bake("Bosses", b.Id + "_phase" + (phase + 1), () => ModelLibrary.BossBody(b, ph));
                        if (phase == 0) Prefab("Bosses", b.Id, mesh, toon, null, Vector3.zero, 1f);
                    }
                    for (int m = 0; m < b.Modules.Length; m++)
                    {
                        int index = m;
                        Bake("Bosses", b.Id + "_module" + (m + 1), () => ModelLibrary.BossModule(b, index));
                    }
                }
                var bossParts = new System.Collections.Generic.HashSet<EnemyDef>();
                foreach (BossDef b in Content.Bosses)
                {
                    if (b.BodyDef != null) bossParts.Add(b.BodyDef);
                    foreach (EnemyDef part in b.ModuleDefs) if (part != null) bossParts.Add(part);
                }
                foreach (EnemyDef e in Content.Enemies)
                {
                    Progress("Enemy: " + e.Id, done++, total);
                    if (bossParts.Contains(e)) continue;       // boss bodies and modules are covered above
                    Prefab("Enemies", e.Id, Bake("Enemies", e.Id, () => ModelLibrary.Enemy(e)), toon, null, Vector3.zero, 1f);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void Progress(string what, int done, int total) =>
            EditorUtility.DisplayProgressBar("CAPYBARA Space Force: models", what, total > 0 ? done / (float)total : 0f);

        /// <summary>Builds a mesh and stores it as an asset, updating an existing asset in place so its GUID never changes.</summary>
        private static Mesh Bake(string group, string id, Func<MeshData> build)
        {
            string folder = Generated + "/Meshes/" + group;
            EnsureFolder(folder);
            string path = folder + "/" + id + ".asset";
            Mesh fresh = MeshCache.Convert(build(), id);
            fresh.hideFlags = HideFlags.None;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                _created++;
                return fresh;
            }
            if (existing.vertexCount != fresh.vertexCount || existing.triangles.Length != fresh.triangles.Length || existing.bounds != fresh.bounds)
            {
                EditorUtility.CopySerialized(fresh, existing);
                existing.name = id;
                EditorUtility.SetDirty(existing);
                _updated++;
            }
            UnityEngine.Object.DestroyImmediate(fresh);
            return existing;
        }

        private static void Prefab(string group, string id, Mesh mesh, Material material, Mesh childMesh, Vector3 childOffset, float childScale)
        {
            string folder = PrefabRoot + "/" + group;
            EnsureFolder(folder);
            string path = folder + "/" + id + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;      // an existing prefab may have been dressed by hand: keep it
            GameObject go = new GameObject(id);
            try
            {
                go.transform.rotation = ActorRenderer.Tilt;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                if (childMesh != null)
                {
                    GameObject child = new GameObject("Pilot");
                    child.transform.SetParent(go.transform, false);
                    child.transform.localPosition = childOffset;
                    child.transform.localScale = new Vector3(childScale, childScale, childScale);
                    child.AddComponent<MeshFilter>().sharedMesh = childMesh;
                    child.AddComponent<MeshRenderer>().sharedMaterial = material;
                }
                PrefabUtility.SaveAsPrefabAsset(go, path);
                _created++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
