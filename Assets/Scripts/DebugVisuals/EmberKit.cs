using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Burmalda.DebugVisuals
{
    // Geometry built by Tools/Blender/Ember/bake.py. All positions are in metres.
    public static class EmberKit
    {
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Material _stone;
        private static Material _glow;

        public static Material Stone => _stone != null ? _stone :
            _stone = new Material(Resources.Load<Shader>("Ember/Tomb"));

        public static Mesh Get(string name)
        {
            if (Meshes.TryGetValue(name, out var cached) && cached != null) return cached;
            bool camp = name is "Die" or "Gateway" or "Plinth" or "Idol" or "Totem" or "Brazier";
            using var file = new MemoryStream(Resources.Load<TextAsset>(camp ? "Ember/CampKit" : "Ember/Kit").bytes);
            using var data = new BinaryReader(file);
            while (file.Position < file.Length)
            {
                string key = data.ReadString();
                int count = data.ReadInt32();
                int indexCount = data.ReadInt32();
                var positions = new Vector3[count];
                var normals = new Vector3[count];
                var tags = new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    positions[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                    normals[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                    tags[i] = new Vector2(data.ReadSingle(), 0);
                }
                var indices = new int[indexCount];
                for (int i = 0; i < indices.Length; i++) indices[i] = data.ReadUInt16();
                Meshes[key] = new Mesh { name = key, vertices = positions, normals = normals, uv = tags, triangles = indices };
            }
            return Meshes[name];
        }

        // Variation is visual only. Keep the gameplay random stream untouched.
        public static string Obstacle(int row, int column)
        {
            uint key = unchecked((uint)(row * 31 + column) * 2654435761u);
            return ((key >> 16) % 3) switch { 0 => "Seal", 1 => "Drum", _ => "Rubble" };
        }

        public static Mesh Floor(float progress, bool worn) =>
            Get(progress >= .72f ? "Split" : progress >= .32f ? "Fissure" : worn ? "Worn" : "Intact");

        public static bool IsStone(TileArtKind kind) =>
            kind == TileArtKind.Fresh || kind == TileArtKind.Start || kind == TileArtKind.Blocked ||
            kind == TileArtKind.ManaSource || kind == TileArtKind.CurrentPosition || kind == TileArtKind.Lava ||
            kind == TileArtKind.Destroyed || kind == TileArtKind.BombHole;

        public static GameObject Place(Transform parent, string name, Vector3 position, float angle = 0)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = position;
            obj.transform.localRotation = Quaternion.Euler(0, angle, 0);
            obj.AddComponent<MeshFilter>().sharedMesh = Get(name);
            obj.AddComponent<MeshRenderer>().sharedMaterial = Stone;
            if (name == "Mana" || name == "Sconce")
            {
                var halo = new GameObject("Halo");
                halo.transform.SetParent(obj.transform, false);
                halo.transform.localPosition = name == "Mana" ? new Vector3(0,.44f,0) : new Vector3(0,1.14f,-.72f);
                halo.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                if (_glow == null) _glow = new Material(Resources.Load<Shader>("Ember/Halo"));
                halo.AddComponent<MeshRenderer>().sharedMaterial = _glow;
            }
            return obj;
        }
    }
}
