using UnityEngine;
using UnityEngine.Rendering;

namespace MasaChanStudio
{
    /// <summary>Meshes that carry only numbers. The vertex shaders turn them into lines and letters.</summary>
    internal static class OpeningMesh
    {
        /// <summary>count quads. positionOS = (corner x, corner y, quad index), corners at ±1.</summary>
        public static Mesh Quads(int count)
        {
            var vertices = new Vector3[count * 4];
            var indices = new int[count * 6];
            for (int i = 0, v = 0, t = 0; i < count; i++, v += 4, t += 6)
            {
                vertices[v] = new Vector3(-1, -1, i);
                vertices[v + 1] = new Vector3(1, -1, i);
                vertices[v + 2] = new Vector3(1, 1, i);
                vertices[v + 3] = new Vector3(-1, 1, i);
                indices[t] = v; indices[t + 1] = v + 2; indices[t + 2] = v + 1;
                indices[t + 3] = v; indices[t + 4] = v + 3; indices[t + 5] = v + 2;
            }
            return Build(vertices, indices, $"Quads{count}");
        }

        /// <summary>
        /// lines ribbons of segments pieces each. positionOS = (t along 0..1, side ±1, line index).
        /// </summary>
        public static Mesh Ribbons(int lines, int segments)
        {
            var vertices = new Vector3[lines * (segments + 1) * 2];
            var indices = new int[lines * segments * 6];
            int v = 0, t = 0;
            for (int l = 0; l < lines; l++)
            {
                for (int s = 0; s <= segments; s++)
                {
                    float x = (float)s / segments;
                    if (s < segments)
                    {
                        indices[t++] = v; indices[t++] = v + 1; indices[t++] = v + 2;
                        indices[t++] = v + 1; indices[t++] = v + 3; indices[t++] = v + 2;
                    }
                    vertices[v++] = new Vector3(x, -1, l);
                    vertices[v++] = new Vector3(x, 1, l);
                }
            }
            return Build(vertices, indices, $"Ribbons{lines}x{segments}");
        }

        static Mesh Build(Vector3[] vertices, int[] indices, string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 500f); // the shaders decide where it is
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Creates a child that draws a mesh.</summary>
        public static MeshRenderer CreateRenderer(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave, layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return renderer;
        }

        /// <summary>Works in play mode and in the Editor.</summary>
        public static void Release(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
