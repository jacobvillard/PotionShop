using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds one prefab and material per PotionCatalog row, and the rare ingredient and customer prefabs.
/// Existing assets are updated in place, so their GUIDs and every reference to them survive a rebuild.
/// </summary>
public static class PotionContentBuilder
{
    private const string Source = "Assets/Prefab/Potion.prefab";
    private const string PotionFolder = "Assets/Prefab/Potions";
    private const string MaterialFolder = "Assets/Prefab/Potions/Materials";
    private const string IngredientFolder = "Assets/Prefab/RareIngredients";
    private const string CustomerFolder = "Assets/Prefab/Customers";
    private const string HealthPrefab = "Assets/Prefab/HealthPotion.prefab";

    [MenuItem("Tools/Potion Shop/Rebuild Potion Prefabs")]
    public static void BuildPotions()
    {
        Directory.CreateDirectory(MaterialFolder);
        AssetDatabase.Refresh();
        Material particle = ParticleMaterial();
        CharmParts.EnsureShadowMaterial();
        foreach (PotionLook look in PotionCatalog.All) BuildPotion(look, particle);
        BuildPotion(PotionCatalog.Fate, particle);
        AssetDatabase.SaveAssets();
        Debug.Log("Potion prefabs rebuilt.");
    }

    [MenuItem("Tools/Potion Shop/Create Missing Ingredients And Customers")]
    public static void BuildIngredientsAndCustomers()
    {
        Directory.CreateDirectory(IngredientFolder + "/Materials");
        Directory.CreateDirectory(CustomerFolder + "/Materials");
        AssetDatabase.Refresh();
        foreach (string species in RareIngredients.All) BuildIngredient(species);
        CustomerModels.BuildAll(CustomerFolder);
        AssetDatabase.SaveAssets();
    }

    private static void BuildPotion(PotionLook look, Material particle)
    {
        // Health is authored by hand. It only gains its liquid shader, its identity and its own effect.
        bool authored = look.Recipe == "Health";
        string path = authored ? HealthPrefab : $"{PotionFolder}/{look.AssetName}Potion.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) AssetDatabase.CopyAsset(Source, path);

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (!authored) root.name = look.AssetName + "Potion";
            root.transform.Find("Liquid").GetComponent<Renderer>().sharedMaterial = LiquidMaterial(look);

            var bottle = root.GetComponent<PotionBottle>();
            if (bottle == null) bottle = root.AddComponent<PotionBottle>();
            Set(bottle, "recipeName", look.Recipe);

            if (!authored) BuildParticles(root.transform, look, particle);
            BuildMotion(root, look);
            CharmParts.Build(root, look, particle);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static Material LiquidMaterial(PotionLook look)
    {
        // The authored trans flag liquid stays exactly as it is.
        if (look.Shader == null) return AssetDatabase.LoadAssetAtPath<Material>("Assets/Shadergraphs/Trans.mat");

        string path = $"{MaterialFolder}/{look.AssetName}.mat";
        Shader shader = Shader.Find("Potions/" + look.Shader);
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetColor("_ColorA", look.A);
        material.SetColor("_ColorB", look.B);
        material.SetColor("_ColorC", look.C);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material ParticleMaterial()
    {
        const string path = MaterialFolder + "/PotionParticle.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        material.SetInt("_ZWrite", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        material.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void BuildParticles(Transform bottle, PotionLook look, Material material)
    {
        Transform old = bottle.Find("Potion FX");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var child = new GameObject("Potion FX", typeof(ParticleSystem));
        child.layer = bottle.gameObject.layer;
        child.transform.SetParent(bottle, false);
        child.transform.localPosition = new Vector3(0f, 0f, .02f);
        var system = child.GetComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 40;
        main.startColor = new ParticleSystem.MinMaxGradient(Fade(look.B, .7f), Fade(look.C, .8f));
        main.startSpeed = 0f;
        ParticleSystem.EmissionModule emission = system.emission;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .062f;
        shape.radiusThickness = .1f;
        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        ParticleSystem.NoiseModule noise = system.noise;
        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(.25f, 1f), new Keyframe(1f, 0f)));
        var renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        void Tune(float rate, float life, float smallest, float largest, float rise, float wander)
        {
            emission.rateOverTime = rate;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life * 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(smallest, largest);
            velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(rise * .6f, rise * 1.2f);
            noise.enabled = wander > 0f;
            noise.strength = wander;
            noise.frequency = 1.4f;
        }

        switch (look.Fx)
        {
            case PotionFx.Bubbles: Tune(7f, 1.1f, .006f, .016f, .12f, .02f); break;
            case PotionFx.Sparkles: Tune(9f, .9f, .006f, .02f, .03f, .03f); break;
            case PotionFx.Mist: Tune(5f, 2.6f, .05f, .1f, .025f, .04f); main.startColor = new ParticleSystem.MinMaxGradient(Fade(look.B, .1f), Fade(look.C, .16f)); break;
            case PotionFx.Embers: Tune(12f, 1.2f, .004f, .013f, .22f, .08f); break;
            case PotionFx.Motes: Tune(6f, 2.2f, .005f, .013f, .02f, .07f); break;
            case PotionFx.Streaks:
                Tune(10f, .45f, .005f, .011f, 0f, .25f);
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .22f;
                renderer.lengthScale = 1.5f;
                break;
            case PotionFx.Orbit:
                Tune(8f, 1.8f, .006f, .014f, 0f, 0f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                velocity.orbitalX = velocity.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
                velocity.orbitalZ = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
                break;
            case PotionFx.Hearts: Tune(5f, 1.6f, .012f, .028f, .09f, .03f); break;
        }
    }

    private static void BuildMotion(GameObject root, PotionLook look)
    {
        foreach (string part in new[] { "Leg L", "Leg R" })
        {
            Transform old = root.transform.Find(part);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        var motion = root.GetComponent<PotionMotion>();
        if (look.Motion == PotionMotionStyle.Still)
        {
            if (motion != null) Object.DestroyImmediate(motion);
            return;
        }

        if (motion == null) motion = root.AddComponent<PotionMotion>();
        var data = new SerializedObject(motion);
        data.FindProperty("style").enumValueIndex = (int)look.Motion;
        if (look.Motion == PotionMotionStyle.Run)
        {
            Material skin = LegMaterial(look);
            data.FindProperty("leftLeg").objectReferenceValue = BuildLeg(root.transform, "Leg L", -.02f, skin);
            data.FindProperty("rightLeg").objectReferenceValue = BuildLeg(root.transform, "Leg R", .02f, skin);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material LegMaterial(PotionLook look)
    {
        string path = $"{MaterialFolder}/{look.AssetName}Legs.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = look.A;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", look.A * .45f);
        EditorUtility.SetDirty(material);
        return material;
    }

    /// <summary>The bottle stands along its local Z axis and runs towards its local -Y axis.</summary>
    private static Transform BuildLeg(Transform bottle, string name, float side, Material material)
    {
        var hip = new GameObject(name).transform;
        hip.gameObject.layer = bottle.gameObject.layer;
        hip.SetParent(bottle, false);
        hip.localPosition = new Vector3(side, 0f, -.043f);
        Part(hip, PrimitiveType.Capsule, "Shin", new Vector3(0f, 0f, -.02f), new Vector3(.011f, .023f, .011f), new Vector3(90f, 0f, 0f), material);
        Part(hip, PrimitiveType.Sphere, "Foot", new Vector3(0f, -.007f, -.043f), new Vector3(.02f, .033f, .013f), Vector3.zero, material);
        return hip;
    }

    private static void BuildIngredient(string species)
    {
        string path = $"{IngredientFolder}/{species}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;
        AssetDatabase.CopyAsset("Assets/Prefab/Petals/DaisyWhitePetal.prefab", path);

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = species;
            Vector3 position = root.transform.position;
            Object.DestroyImmediate(root.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(root.GetComponent<MeshFilter>());
            // Petals are authored at scale 48. A unit root keeps the shapes below in metres.
            root.transform.SetPositionAndRotation(position, Quaternion.identity);
            root.transform.localScale = Vector3.one;
            var box = root.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(.08f, .07f, .08f);
            Set(root.GetComponent<Petal>(), "rareSpecies", species);
            IngredientModels.Build(root.transform, species, IngredientFolder + "/Materials");
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = root.layer;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    internal static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Vector3 euler, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.name = name;
        part.layer = parent.gameObject.layer;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(euler);
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    internal static Material Surface(string folder, string name, Color colour, float metallic = 0f, float smoothness = .25f, float glow = 0f)
    {
        string path = $"{folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = colour };
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        if (glow > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", colour * glow);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Set(Object target, string property, string value)
    {
        var data = new SerializedObject(target);
        data.FindProperty(property).stringValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Color Fade(Color colour, float alpha) => new Color(colour.r, colour.g, colour.b, alpha);
}
