using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity imports the OBJ files Fusion exported. This only sets the importer
/// so centimetres and Fusion's Z-up axis come in at the right size.
/// </summary>
public class FusionImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Replace('\\', '/').Contains("Resources/BuildableQuad/"))
            return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.animationType = ModelImporterAnimationType.None;
    }

    public static void ImportAndReport()
    {
        AssetDatabase.Refresh();
        string[] names =
        {
            "BuildableQuad-no-props", "Prop_FL", "Prop_FR", "Prop_RR", "Prop_RL",
        };
        string report = "";
        foreach (string name in names)
        {
            string path = "Assets/Resources/BuildableQuad/" + name + ".obj";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                report += name + " IMPORT_FAIL\n";
                continue;
            }
            GameObject instance = Object.Instantiate(prefab);
            Bounds bounds = new Bounds(instance.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                    bounds.Encapsulate(renderer.bounds);
            }
            report += name
                + " size=" + bounds.size.ToString("0.000")
                + " center=" + bounds.center.ToString("0.000")
                + "\n";
            Object.DestroyImmediate(instance);
        }
        File.WriteAllText(@"D:\Reusable-Booster\unity\fusion-import-report.txt", report);
        EditorApplication.Exit(report.Contains("IMPORT_FAIL") ? 2 : 0);
    }
}
