using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.Procedural;

namespace CapybaraZenForce.Tools
{
    /// <summary>Bakes generated content to files so that it can be inspected without the Unity Editor.</summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "models") return ModelBaker.Run(args[1]);
            Console.Error.WriteLine("usage: czf-bake models <outDir>");
            return 2;
        }
    }

    internal sealed class Entry
    {
        public string Group, Id, Label, File, View;
        public MeshData Mesh;
        public float Frame;      // half-size of the view needed to frame the model (0 = automatic)
    }

    internal static partial class ModelBaker
    {
        private static readonly List<Entry> Entries = new List<Entry>();

        private static void Add(string group, string id, string label, string view, MeshData mesh, float frame = 0f)
        {
            Entries.Add(new Entry { Group = group, Id = id, Label = label, View = view, Mesh = mesh, Frame = frame });
        }

        public static int Run(string outDir)
        {
            Directory.CreateDirectory(outDir);
            Content.EnsureLoaded();
            Collect();

            StringBuilder json = new StringBuilder();
            json.Append("{\n  \"note\": \"Baked by Tools/Bake (czf-bake models). Engine-free procedural meshes; not Unity output.\",\n  \"models\": [\n");
            for (int i = 0; i < Entries.Count; i++)
            {
                Entry e = Entries[i];
                e.File = Sanitise(e.Group + "__" + e.Id) + ".czfm";
                WriteMesh(Path.Combine(outDir, e.File), e.Mesh);
                MeshData m = e.Mesh;
                json.Append("    {");
                json.Append("\"group\": ").Append(Quote(e.Group)).Append(", ");
                json.Append("\"id\": ").Append(Quote(e.Id)).Append(", ");
                json.Append("\"label\": ").Append(Quote(e.Label)).Append(", ");
                json.Append("\"view\": ").Append(Quote(e.View)).Append(", ");
                json.Append("\"file\": ").Append(Quote(e.File)).Append(", ");
                json.Append("\"vertices\": ").Append(m.VertexCount).Append(", ");
                json.Append("\"triangles\": ").Append(m.TriangleCount).Append(", ");
                json.Append("\"radius\": ").Append(F(m.Radius)).Append(", ");
                json.Append("\"frame\": ").Append(F(e.Frame)).Append(", ");
                json.Append("\"min\": [").Append(F(m.MinX)).Append(", ").Append(F(m.MinY)).Append(", ").Append(F(m.MinZ)).Append("], ");
                json.Append("\"max\": [").Append(F(m.MaxX)).Append(", ").Append(F(m.MaxY)).Append(", ").Append(F(m.MaxZ)).Append("], ");
                json.Append("\"hash\": ").Append(Quote(m.ContentHash().ToString("x16")));
                json.Append(i + 1 < Entries.Count ? "},\n" : "}\n");
            }
            json.Append("  ]\n}\n");
            File.WriteAllText(Path.Combine(outDir, "index.json"), json.ToString());

            // A plain-text budget report (also handy for the progress notes).
            StringBuilder report = new StringBuilder();
            string group = null;
            foreach (Entry e in Entries)
            {
                if (e.Group != group) { group = e.Group; report.Append("\n[").Append(group).Append("]\n"); }
                report.Append(string.Format(CultureInfo.InvariantCulture, "  {0,-44} tris {1,5}  verts {2,5}  radius {3:0.000}  z {4:0.00}..{5:0.00}\n",
                    e.Id, e.Mesh.TriangleCount, e.Mesh.VertexCount, e.Mesh.Radius, e.Mesh.MinZ, e.Mesh.MaxZ));
            }
            File.WriteAllText(Path.Combine(outDir, "report.txt"), report.ToString());
            Console.WriteLine(report.ToString());
            Console.WriteLine("Baked " + Entries.Count + " models to " + Path.GetFullPath(outDir));
            return 0;
        }

        private static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

        private static string Quote(string s)
        {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32) sb.Append(' ');
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        private static string Sanitise(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '-');
            return sb.ToString();
        }

        /// <summary>
        /// File layout (little endian): "CZFM", uint vertexCount, uint indexCount, float32 positions[3v],
        /// float32 normals[3v], uint32 colours[v] (0xAARRGGBB, A = emission), uint32 indices[i].
        /// </summary>
        private static void WriteMesh(string path, MeshData m)
        {
            using (BinaryWriter w = new BinaryWriter(File.Create(path)))
            {
                w.Write((byte)'C'); w.Write((byte)'Z'); w.Write((byte)'F'); w.Write((byte)'M');
                w.Write((uint)m.VertexCount);
                w.Write((uint)m.Indices.Count);
                for (int i = 0; i < m.Positions.Count; i++) w.Write(m.Positions[i]);
                for (int i = 0; i < m.Normals.Count; i++) w.Write(m.Normals[i]);
                for (int i = 0; i < m.Colours.Count; i++) w.Write(m.Colours[i]);
                for (int i = 0; i < m.Indices.Count; i++) w.Write((uint)m.Indices[i]);
            }
        }
    }
}
