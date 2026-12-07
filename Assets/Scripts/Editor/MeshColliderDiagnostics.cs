using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public static class MeshColliderDiagnostics
{
    [MenuItem("Tools/Diagnostics/Find Problematic Mesh Colliders")]
    public static void FindProblematicColliders()
    {
        int total = 0;
        int suspicious = 0;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);

            if (!scene.isLoaded)
                continue;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                MeshCollider[] colliders =
                    root.GetComponentsInChildren<MeshCollider>(true);

                foreach (MeshCollider collider in colliders)
                {
                    total++;

                    Mesh mesh = collider.sharedMesh;

                    if (mesh == null)
                        continue;

                    long triangleCount = 0;

                    for (int j = 0; j < mesh.subMeshCount; j++)
                    {
                        if (mesh.GetTopology(j) == MeshTopology.Triangles)
                            triangleCount += mesh.GetIndexCount(j) / 3;
                    }

                    Vector3 scale = collider.transform.lossyScale;

                    bool negativeScale =
                        scale.x < 0 ||
                        scale.y < 0 ||
                        scale.z < 0;

                    bool isSphere =
                        mesh.name.IndexOf(
                            "Sphere",
                            System.StringComparison.OrdinalIgnoreCase
                        ) >= 0;

                    bool complexConvex =
                        collider.convex && triangleCount > 255;

                    if (isSphere || complexConvex || negativeScale)
                    {
                        suspicious++;

                        Debug.LogWarning(
                            $"[MESH DIAGNOSTICS]\n" +
                            $"Object: {GetPath(collider.transform)}\n" +
                            $"Mesh: {mesh.name}\n" +
                            $"Vertices: {mesh.vertexCount}\n" +
                            $"Triangles: {triangleCount}\n" +
                            $"Convex: {collider.convex}\n" +
                            $"Is Trigger: {collider.isTrigger}\n" +
                            $"Scale: {scale}\n" +
                            $"Cooking Options: {collider.cookingOptions}\n" +
                            $"Asset: {AssetDatabase.GetAssetPath(mesh)}",
                            collider.gameObject
                        );
                    }
                }
            }
        }

        Debug.Log(
            $"[MESH DIAGNOSTICS] Scan completed.\n" +
            $"Total Mesh Colliders: {total}\n" +
            $"Suspicious Mesh Colliders: {suspicious}"
        );
    }

    private static string GetPath(Transform target)
    {
        string path = target.name;

        while (target.parent != null)
        {
            target = target.parent;
            path = target.name + "/" + path;
        }

        return path;
    }
}