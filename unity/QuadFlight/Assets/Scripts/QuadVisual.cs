using UnityEngine;

/// <summary>
/// Instantiates the GameObject Unity imported from the Fusion OBJ.
/// Axis and unit conversion are a transform on that instance.
/// </summary>
[DefaultExecutionOrder(-100)]
public class QuadVisual : MonoBehaviour
{
    static readonly string[] PropName = { "Prop_FL", "Prop_FR", "Prop_RR", "Prop_RL" };
    static readonly float[] PropYaw = { 45f, 315f, 225f, 135f };
    // Unity's OBJ importer flips X, and the file is still in centimetres.
    // The imported prop hub sits at this point.
    static readonly Vector3 ImportedHub = new Vector3(-14f, 0f, 2.815f);

    void Awake()
    {
        HideStandIn();

        GameObject airframe = Load("BuildableQuad-no-props");
        if (airframe == null)
            return;
        airframe.name = "Airframe";
        airframe.transform.SetParent(transform, false);
        airframe.transform.localScale = Vector3.one * 0.01f;
        airframe.transform.localRotation = ImportedToUnity();
        airframe.transform.localPosition = Vector3.zero;

        for (int i = 0; i < 4; i++)
        {
            Transform old = transform.Find("Fan" + i);
            if (old != null)
                DestroyImmediate(old.gameObject);

            GameObject fan = new GameObject("Fan" + i);
            fan.transform.SetParent(transform, false);
            fan.transform.localPosition = Motor(i);
            fan.transform.localRotation = Quaternion.identity;

            GameObject blades = Load(PropName[i]);
            if (blades == null)
                continue;
            blades.name = "Blades";
            blades.transform.SetParent(fan.transform, false);
            blades.transform.localScale = Vector3.one * 0.01f;
            // The importer already flipped X, so the Fusion yaw changes sign.
            Quaternion turn = ImportedToUnity() * Quaternion.Euler(0f, 0f, -PropYaw[i]);
            blades.transform.localRotation = turn;
            Vector3 hub = turn * (ImportedHub * 0.01f);
            blades.transform.localPosition = new Vector3(0f, 0.02815f, 0f) - hub;
        }
    }

    static Quaternion ImportedToUnity()
    {
        // Imported (x, y, z) -> Unity (-y, z, -x).
        // Fusion nose +X was flipped to imported -X, and lands on Unity +Z.
        Matrix4x4 matrix = Matrix4x4.identity;
        matrix.SetColumn(0, new Vector4(0f, 0f, -1f, 0f));
        matrix.SetColumn(1, new Vector4(-1f, 0f, 0f, 0f));
        matrix.SetColumn(2, new Vector4(0f, 1f, 0f, 0f));
        return matrix.rotation;
    }

    static Vector3 Motor(int index)
    {
        float arm = 0.14f * Mathf.Sqrt(0.5f);
        if (index == 0) return new Vector3(-arm, 0f, arm);
        if (index == 1) return new Vector3(arm, 0f, arm);
        if (index == 2) return new Vector3(arm, 0f, -arm);
        return new Vector3(-arm, 0f, -arm);
    }

    static GameObject Load(string name)
    {
        GameObject prefab = Resources.Load<GameObject>("BuildableQuad/" + name);
        if (prefab == null)
        {
            Debug.LogError("Imported Fusion model missing: " + name);
            return null;
        }
        return Instantiate(prefab);
    }

    void HideStandIn()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            MeshRenderer renderer = transform.GetChild(i).GetComponent<MeshRenderer>();
            if (renderer != null)
                renderer.enabled = false;
        }
    }
}
