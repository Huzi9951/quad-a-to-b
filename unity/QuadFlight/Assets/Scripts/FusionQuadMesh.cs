using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Reads the OBJ that Fusion exported from BuildableQuad.f3d.
/// Fusion is centimetres, X forward, Z up. Unity is metres, Z forward, Y up.
/// </summary>
public static class FusionQuadMesh
{
    public static Mesh Load(string path, float yawDegrees, Vector3 pivotMetres)
    {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var vertices = new List<Vector3>();
        var meshNormals = new List<Vector3>();
        var triangles = new List<int>();
        float yaw = yawDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(yaw);
        float sin = Mathf.Sin(yaw);

        foreach (string raw in File.ReadLines(path))
        {
            if (raw.StartsWith("v "))
            {
                Vector3 fusion = ReadVector(raw);
                positions.Add(ToUnity(Rotate(fusion, cos, sin)) - pivotMetres);
            }
            else if (raw.StartsWith("vn "))
            {
                Vector3 fusion = ReadVector(raw);
                normals.Add(ToUnity(Rotate(fusion, cos, sin)).normalized);
            }
            else if (raw.StartsWith("f "))
            {
                string[] corners = raw.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                int first = Emit(corners[1], positions, normals, vertices, meshNormals);
                int previous = Emit(corners[2], positions, normals, vertices, meshNormals);
                for (int i = 3; i < corners.Length; i++)
                {
                    int next = Emit(corners[i], positions, normals, vertices, meshNormals);
                    // The axis change mirrors the mesh, so the winding is reversed
                    // to keep the outside faces pointing out.
                    triangles.Add(first);
                    triangles.Add(next);
                    triangles.Add(previous);
                    previous = next;
                }
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = Path.GetFileNameWithoutExtension(path);
        mesh.indexFormat = vertices.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetNormals(meshNormals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static int Emit(
        string corner,
        List<Vector3> positions,
        List<Vector3> normals,
        List<Vector3> vertices,
        List<Vector3> meshNormals)
    {
        string[] parts = corner.Split('/');
        int vertex = int.Parse(parts[0], CultureInfo.InvariantCulture) - 1;
        vertices.Add(positions[vertex]);
        if (parts.Length >= 3 && parts[2].Length > 0 && normals.Count > 0)
        {
            int normal = int.Parse(parts[2], CultureInfo.InvariantCulture) - 1;
            meshNormals.Add(normals[normal]);
        }
        else
            meshNormals.Add(Vector3.up);
        return vertices.Count - 1;
    }

    static Vector3 ReadVector(string line)
    {
        string[] parts = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        return new Vector3(
            float.Parse(parts[1], CultureInfo.InvariantCulture),
            float.Parse(parts[2], CultureInfo.InvariantCulture),
            float.Parse(parts[3], CultureInfo.InvariantCulture));
    }

    static Vector3 Rotate(Vector3 fusion, float cos, float sin)
    {
        return new Vector3(
            fusion.x * cos - fusion.y * sin,
            fusion.x * sin + fusion.y * cos,
            fusion.z);
    }

    static Vector3 ToUnity(Vector3 fusionCentimetres)
    {
        return new Vector3(-fusionCentimetres.y, fusionCentimetres.z, fusionCentimetres.x) * 0.01f;
    }
}
