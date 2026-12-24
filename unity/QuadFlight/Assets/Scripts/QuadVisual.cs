using System.IO;
using UnityEngine;

/// <summary>
/// Shows the Fusion quad. The rigid body, the motor positions, and the
/// landing colliders stay on the Quad. This only draws the exported solid.
/// </summary>
[DefaultExecutionOrder(-100)]
public class QuadVisual : MonoBehaviour
{
    static readonly string[] PropFile = { "Prop_FL.obj", "Prop_FR.obj", "Prop_RR.obj", "Prop_RL.obj" };
    static readonly float[] PropYaw = { 45f, 315f, 225f, 135f };

    void Awake()
    {
        HideStandIn();
        string folder = Path.Combine(Application.dataPath, "StreamingAssets", "BuildableQuad");
        string airframe = Path.Combine(folder, "BuildableQuad-no-props.obj");
        if (!File.Exists(airframe))
        {
            Debug.LogError("Fusion mesh missing: " + airframe);
            return;
        }

        Material body = Paint(new Color(0.55f, 0.56f, 0.58f));
        Material prop = Paint(new Color(0.72f, 0.73f, 0.75f));
        Attach("Airframe", FusionQuadMesh.Load(airframe, 0f, Vector3.zero), body, transform);

        float arm = 0.14f * Mathf.Sqrt(0.5f);
        Vector3[] motor =
        {
            new Vector3(-arm, 0f, arm),
            new Vector3(arm, 0f, arm),
            new Vector3(arm, 0f, -arm),
            new Vector3(-arm, 0f, -arm),
        };
        for (int i = 0; i < 4; i++)
        {
            Transform old = transform.Find("Fan" + i);
            if (old != null)
                DestroyImmediate(old.gameObject);
            GameObject fan = new GameObject("Fan" + i);
            fan.transform.SetParent(transform, false);
            fan.transform.localPosition = motor[i];
            string path = Path.Combine(folder, PropFile[i]);
            Attach("Blades", FusionQuadMesh.Load(path, PropYaw[i], motor[i]), prop, fan.transform);
        }
    }

    void HideStandIn()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.name.StartsWith("Fan"))
                continue;
            MeshRenderer renderer = child.GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.enabled = false;
        }
    }

    static void Attach(string name, Mesh mesh, Material material, Transform parent)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static Material Paint(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.25f);
        return material;
    }
}
