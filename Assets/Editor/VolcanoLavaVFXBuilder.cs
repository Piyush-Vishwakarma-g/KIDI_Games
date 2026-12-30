
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class VolcanoLavaVFXBuilder : EditorWindow
{
    private Transform volcano;
    private bool mobileMode = true;

    private int fountainCount = 160;
    private int explosionCount = 100;
    private int dropletsCount = 120;
    private int embersCount = 70;
    private int smokeCount = 35;

    private float eruptionInterval = 4f;

    private static readonly string assetFolder =
        "Assets/VolcanoLavaVFX";

    [MenuItem("Tools/Volcano/Create Lava VFX")]
    static void OpenWindow()
    {
        GetWindow<VolcanoLavaVFXBuilder>(
            "Volcano VFX Builder"
        );
    }

    void OnGUI()
    {
        GUILayout.Space(10);

        GUILayout.Label(
            "VOLCANO LAVA VFX GENERATOR",
            EditorStyles.boldLabel
        );

        GUILayout.Space(10);

        volcano = (Transform)EditorGUILayout.ObjectField(
            "Volcano Parent",
            volcano,
            typeof(Transform),
            true
        );

        mobileMode = EditorGUILayout.Toggle(
            "Mobile Optimized",
            mobileMode
        );

        GUILayout.Space(10);

        GUILayout.Label("Particle Limits", EditorStyles.boldLabel);

        fountainCount = EditorGUILayout.IntField(
            "Lava Fountain", fountainCount);

        explosionCount = EditorGUILayout.IntField(
            "Explosion", explosionCount);

        dropletsCount = EditorGUILayout.IntField(
            "Falling Droplets", dropletsCount);

        embersCount = EditorGUILayout.IntField(
            "Flying Embers", embersCount);

        smokeCount = EditorGUILayout.IntField(
            "Smoke", smokeCount);

        eruptionInterval = EditorGUILayout.Slider(
            "Eruption Interval",
            eruptionInterval,
            2f,
            15f
        );

        GUILayout.Space(15);

        GUI.backgroundColor = new Color(
            1f, 0.35f, 0.05f
        );

        if (GUILayout.Button(
            "CREATE VOLCANO LAVA VFX",
            GUILayout.Height(45)))
        {
            CreateVFX();
        }

        GUI.backgroundColor = Color.white;

        GUILayout.Space(10);

        EditorGUILayout.HelpBox(
            "Select your Volcano object before generating. " +
            "All particle systems and materials will be created automatically.",
            MessageType.Info
        );
    }

    void CreateVFX()
    {
        EnsureFolder();

        Transform parent = volcano != null
            ? volcano
            : Selection.activeTransform;

        GameObject root = new GameObject(
            "VFX_Lava_Eruption"
        );

        Undo.RegisterCreatedObjectUndo(
            root, "Create Volcano VFX"
        );

        if (parent != null)
        {
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
        }

        Material lavaMat = CreateMaterial(
            "Lava_Orange_Material",
            new Color(1f, 0.24f, 0.015f)
        );

        Material yellowMat = CreateMaterial(
            "Lava_Hot_Yellow_Material",
            new Color(1f, 0.65f, 0.04f)
        );

        Material smokeMat = CreateMaterial(
            "Volcano_Smoke_Material",
            new Color(0.25f, 0.22f, 0.22f)
        );

        float q = mobileMode ? 0.65f : 1f;

        CreateParticle(
            root.transform,
            "01_Lava_Fountain",
            Mathf.Max(5, Mathf.RoundToInt(fountainCount * q)),
            1.2f, 2.4f,
            4f, 8f,
            0.12f, 0.28f,
            0.65f,
            35f * q,
            lavaMat,
            17f,
            true
        );

        ParticleSystem burst = CreateParticle(
            root.transform,
            "02_Lava_Explosion",
            Mathf.Max(5, Mathf.RoundToInt(explosionCount * q)),
            0.5f, 1.5f,
            3f, 7f,
            0.12f, 0.32f,
            0.5f,
            0f,
            yellowMat,
            30f,
            false
        );

        var burstEmission = burst.emission;

        burstEmission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(
                0f, 35, 55, 1000000, eruptionInterval
            )
        });

        burstEmission.enabled = true;

        burst.Play();

        CreateParticle(
            root.transform,
            "03_Falling_Lava_Droplets",
            Mathf.Max(5, Mathf.RoundToInt(dropletsCount * q)),
            1.5f, 3f,
            3f, 7f,
            0.07f, 0.19f,
            1.8f,
            18f * q,
            lavaMat,
            38f,
            true
        );

        CreateParticle(
            root.transform,
            "04_Flying_Embers",
            Mathf.Max(5, Mathf.RoundToInt(embersCount * q)),
            1f, 3f,
            1f, 4f,
            0.025f, 0.08f,
            0.3f,
            12f * q,
            yellowMat,
            45f,
            true
        );

        CreateParticle(
            root.transform,
            "05_Volcano_Smoke",
            Mathf.Max(5, Mathf.RoundToInt(smokeCount * q)),
            2f, 4f,
            0.4f, 1.2f,
            0.4f, 0.8f,
            -0.08f,
            3f * q,
            smokeMat,
            20f,
            true
        );

        Selection.activeGameObject = root;

        EditorSceneManager.MarkSceneDirty(
            root.scene
        );

        EditorUtility.SetDirty(root);

        Debug.Log(
            "Volcano Lava VFX created successfully!"
        );
    }

    ParticleSystem CreateParticle(
        Transform parent,
        string name,
        int maxParticles,
        float minLife,
        float maxLife,
        float minSpeed,
        float maxSpeed,
        float minSize,
        float maxSize,
        float gravity,
        float emissionRate,
        Material material,
        float coneAngle,
        bool loop
    )
    {
        GameObject obj = new GameObject(name);

        Undo.RegisterCreatedObjectUndo(
            obj, "Create Particle System"
        );

        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps =
            obj.AddComponent<ParticleSystem>();

        var main = ps.main;

        main.playOnAwake = true;
        main.loop = loop;
        main.duration = 3f;
        main.maxParticles = maxParticles;
        main.simulationSpace =
            ParticleSystemSimulationSpace.Local;

        main.startLifetime =
            new ParticleSystem.MinMaxCurve(minLife, maxLife);

        main.startSpeed =
            new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);

        main.startSize =
            new ParticleSystem.MinMaxCurve(minSize, maxSize);

        main.gravityModifier = gravity;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.radius = 0.2f;
        shape.angle = coneAngle;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(
                    Color.yellow, 0f),
                new GradientColorKey(
                    new Color(1f, 0.2f, 0f), 0.6f),
                new GradientColorKey(
                    new Color(0.3f, 0.02f, 0f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.9f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        var size = ps.sizeOverLifetime;
        size.enabled = true;

        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(0.3f, 1f),
                new Keyframe(1f, 0.1f)
            )
        );

        var renderer =
            ps.GetComponent<ParticleSystemRenderer>();

        renderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        renderer.material = material;
        renderer.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;

        renderer.receiveShadows = false;
        renderer.enableGPUInstancing = true;
        renderer.sortMode = ParticleSystemSortMode.Distance;

        return ps;
    }

    Material CreateMaterial(string name, Color color)
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");

        if (shader == null)
            shader = Shader.Find(
                "Legacy Shaders/Particles/Alpha Blended"
            );

        if (shader == null)
        {
            Debug.LogError(
                "Compatible particle shader not found."
            );
            return null;
        }

        string path = assetFolder + "/" + name + ".mat";

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(
            path
        );

        if (mat == null)
        {
            mat = new Material(shader);
            mat.name = name;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);

            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);

            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;

            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);

            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
        }

        return mat;
    }

    void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder(assetFolder))
        {
            AssetDatabase.CreateFolder(
                "Assets", "VolcanoLavaVFX"
            );
        }
    }
}
