using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FlightBuild
{
    const string ScenePath = "Assets/Scenes/Flight.unity";

    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.4f, 0.46f, 0.36f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.24f, 0.16f);

        GameObject sun = new GameObject("Sun");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.color = new Color(1f, 0.96f, 0.9f);
        light.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0f, -0.5f, 20f);
        ground.transform.localScale = new Vector3(80f, 1f, 90f);
        ground.GetComponent<Renderer>().sharedMaterial = Lit(new Color(0.22f, 0.48f, 0.18f));
        PhysicsMaterial turf = new PhysicsMaterial("Turf")
        {
            dynamicFriction = 0.9f,
            staticFriction = 0.9f,
            bounciness = 0.02f,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };
        ground.GetComponent<Collider>().sharedMaterial = turf;

        Pad("Pad A", new Vector3(0f, 0.004f, 0f), new Color(0.9f, 0.9f, 0.92f));
        Pad("Pad B", new Vector3(0f, 0.004f, 40f), new Color(0.95f, 0.75f, 0.2f));

        Vector3 start = new Vector3(0f, 0.078f, 0f);
        GameObject quad = new GameObject("Quad");
        quad.transform.position = start;
        Rigidbody body = quad.AddComponent<Rigidbody>();
        body.mass = QuadPlant.MassKg;
        body.useGravity = true;

        Box(quad.transform, "Hull", new Vector3(0f, 0.012f, 0f), new Vector3(0.10f, 0.024f, 0.096f), new Color(0.15f, 0.16f, 0.18f));
        Box(quad.transform, "Battery", new Vector3(0f, 0.042f, 0f), new Vector3(0.078f, 0.033f, 0.040f), new Color(0.1f, 0.35f, 0.7f));
        Box(quad.transform, "SkidL", new Vector3(-0.032f, -0.07f, 0f), new Vector3(0.008f, 0.01f, 0.15f), new Color(0.2f, 0.2f, 0.22f));
        Box(quad.transform, "SkidR", new Vector3(0.032f, -0.07f, 0f), new Vector3(0.008f, 0.01f, 0.15f), new Color(0.2f, 0.2f, 0.22f));

        float arm = 0.14f * Mathf.Sqrt(0.5f);
        Vector3[] motors =
        {
            new Vector3(-arm, 0.02f, arm),
            new Vector3(arm, 0.02f, arm),
            new Vector3(arm, 0.02f, -arm),
            new Vector3(-arm, 0.02f, -arm),
        };
        for (int i = 0; i < 4; i++)
        {
            Vector3 outboard = new Vector3(motors[i].x, 0f, motors[i].z);
            GameObject spar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spar.name = "Arm" + i;
            spar.transform.SetParent(quad.transform, false);
            spar.transform.localPosition = outboard * 0.5f + Vector3.up * 0.004f;
            spar.transform.localRotation = Quaternion.LookRotation(outboard.normalized, Vector3.up);
            spar.transform.localScale = new Vector3(0.012f, 0.003f, outboard.magnitude);
            spar.GetComponent<Renderer>().sharedMaterial = Lit(new Color(0.05f, 0.05f, 0.05f));
            Object.DestroyImmediate(spar.GetComponent<Collider>());

            GameObject motor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            motor.name = "Motor" + i;
            motor.transform.SetParent(quad.transform, false);
            motor.transform.localPosition = motors[i];
            motor.transform.localScale = new Vector3(0.029f, 0.01f, 0.029f);
            motor.GetComponent<Renderer>().sharedMaterial = Lit(new Color(0.25f, 0.25f, 0.28f));
            Object.DestroyImmediate(motor.GetComponent<Collider>());

            GameObject fan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fan.name = "Fan" + i;
            fan.transform.SetParent(quad.transform, false);
            fan.transform.localPosition = motors[i] + Vector3.up * 0.012f;
            fan.transform.localScale = new Vector3(0.132f, 0.0015f, 0.132f);
            fan.GetComponent<Renderer>().sharedMaterial = Lit(new Color(0.75f, 0.2f, 0.12f));
            Object.DestroyImmediate(fan.GetComponent<Collider>());
        }

        QuadPlant plant = quad.AddComponent<QuadPlant>();
        FlightGuide guide = quad.AddComponent<FlightGuide>();
        guide.Plant = plant;
        StickPilot pilot = quad.AddComponent<StickPilot>();
        pilot.Plant = plant;
        pilot.Guide = guide;
        pilot.Home = start;
        FlightHud hud = quad.AddComponent<FlightHud>();
        hud.Plant = plant;
        hud.Guide = guide;
        hud.Pilot = pilot;
        FlightSelfTest test = quad.AddComponent<FlightSelfTest>();
        test.Plant = plant;
        test.Guide = guide;
        test.StartPosition = start;
        StickFlightTest hand = quad.AddComponent<StickFlightTest>();
        hand.Pilot = pilot;
        hand.Plant = plant;

        GameObject view = new GameObject("Main Camera");
        view.tag = "MainCamera";
        Camera camera = view.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.fieldOfView = 50f;
        camera.nearClipPlane = 0.05f;
        view.transform.position = new Vector3(0f, 3f, -6f);
        view.transform.LookAt(start + Vector3.up);
        view.AddComponent<AudioListener>();
        ChaseCam chase = view.AddComponent<ChaseCam>();
        chase.Target = quad.transform;

        Shader sky = Shader.Find("Skybox/Procedural");
        if (sky != null)
            RenderSettings.skybox = new Material(sky);

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    public static void BuildAndPlay()
    {
        StickFlightTest.Driving = false;
        Build();
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    public static void BuildAndHandFly()
    {
        StickFlightTest.Driving = true;
        Build();
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void AddTheHandControllerIfTheScenePredatesIt()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += AddTheHandControllerIfTheScenePredatesIt;
                return;
            }
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            GameObject quad = GameObject.Find("Quad");
            if (quad == null || quad.GetComponent<StickPilot>() != null)
                return;
            QuadPlant plant = quad.GetComponent<QuadPlant>();
            FlightGuide guide = quad.GetComponent<FlightGuide>();
            if (plant == null || guide == null)
                return;
            StickPilot pilot = quad.AddComponent<StickPilot>();
            pilot.Plant = plant;
            pilot.Guide = guide;
            pilot.Home = quad.transform.position;
            FlightHud hud = quad.GetComponent<FlightHud>();
            if (hud != null)
                hud.Pilot = pilot;
            StickFlightTest hand = quad.GetComponent<StickFlightTest>();
            if (hand == null)
                hand = quad.AddComponent<StickFlightTest>();
            hand.Pilot = pilot;
            hand.Plant = plant;
            EditorSceneManager.MarkSceneDirty(quad.scene);
            EditorSceneManager.SaveScene(quad.scene);
        };
    }

    [InitializeOnLoadMethod]
    static void BuildTheFlightTheFirstTimeTheProjectOpens()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += BuildTheFlightTheFirstTimeTheProjectOpens;
                return;
            }
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
                return;
            if (System.IO.File.Exists(ScenePath))
                return;
            if (SessionState.GetBool("QuadFlightBuilt", false))
                return;
            Build();
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetBool("QuadFlightBuilt", true);
        };
    }

    [InitializeOnLoadMethod]
    static void ExitWhenTheBatchTestFinishes()
    {
        EditorApplication.update += () =>
        {
            if (!Application.isBatchMode)
                return;
            if (StickFlightTest.Finished)
            {
                StickFlightTest.Finished = false;
                EditorApplication.Exit(StickFlightTest.Passed ? 0 : 2);
                return;
            }
            if (!FlightSelfTest.Finished)
                return;
            FlightSelfTest.Finished = false;
            EditorApplication.Exit(FlightSelfTest.Passed ? 0 : 2);
        };
    }

    static void Pad(string name, Vector3 position, Color color)
    {
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = name;
        pad.transform.position = position;
        pad.transform.localScale = new Vector3(1.4f, 0.008f, 1.4f);
        pad.GetComponent<Renderer>().sharedMaterial = Lit(color);
        Object.DestroyImmediate(pad.GetComponent<Collider>());
    }

    static void Box(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = Lit(color);
    }

    static Material Lit(Color color)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        var material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.15f);
        return material;
    }
}
