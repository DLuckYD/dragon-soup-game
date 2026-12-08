using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter))]
public class SubdividedPlane : MonoBehaviour
{
    [Header("Plane Settings")]
    [SerializeField, Min(1)] private int subdivisions = 100;
    [SerializeField, Min(0.1f)] private float width = 10f;
    [SerializeField, Min(0.1f)] private float length = 10f;

    [ContextMenu("Generate Plane")]
    public void GeneratePlane()
    {
        Mesh mesh = new Mesh();
        mesh.name = "Subdivided Plane";
        mesh.indexFormat = IndexFormat.UInt32;

        int resolution = subdivisions + 1;

        Vector3[] vertices =
            new Vector3[resolution * resolution];

        Vector2[] uv = new Vector2[vertices.Length];

        int[] triangles =
            new int[subdivisions * subdivisions * 6];

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * resolution + x;

                float u = (float)x / subdivisions;
                float v = (float)z / subdivisions;

                vertices[i] = new Vector3(
                    (u - 0.5f) * width,
                    0f,
                    (v - 0.5f) * length
                );

                uv[i] = new Vector2(u, v);
            }
        }

        int t = 0;

        for (int z = 0; z < subdivisions; z++)
        {
            for (int x = 0; x < subdivisions; x++)
            {
                int i = z * resolution + x;

                triangles[t++] = i;
                triangles[t++] = i + resolution;
                triangles[t++] = i + 1;

                triangles[t++] = i + 1;
                triangles[t++] = i + resolution;
                triangles[t++] = i + resolution + 1;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;

        // Lightmap UVs for the flat surface
        mesh.uv2 = uv;

        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();

#if UNITY_EDITOR
        string path = UnityEditor.AssetDatabase
            .GenerateUniqueAssetPath(
                "Assets/SubdividedPlane.asset"
            );

        UnityEditor.AssetDatabase.CreateAsset(mesh, path);
        UnityEditor.AssetDatabase.SaveAssets();

        UnityEditor.Undo.RecordObject(
            GetComponent<MeshFilter>(), "Generate Plane"
        );
#endif

        GetComponent<MeshFilter>().sharedMesh = mesh;

        Debug.Log(
            $"Generated Plane: {vertices.Length} vertices, " +
            $"{triangles.Length / 3} triangles"
        );
    }
}