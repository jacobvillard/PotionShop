using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds Alderwick's hidden study from the alchemist house kit, and wires the honey cupboard secret into the scene.
/// The study is a 5 by 5 metre room centred on its root, with the way back in its south wall.
/// </summary>
public static class StudyBuilder
{
    private const string Kit = "Assets/BK_AlchemistHouse/Prefabs";
    private const string Folder = "Assets/Prefab/Study";
    private const string StudyPath = Folder + "/UnclesStudy.prefab";
    private const string FatePotionPath = "Assets/Prefab/Potions/LiquidFatePotion.prefab";

    [MenuItem("Tools/Potion Shop/Rebuild Hidden Study")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        Material paper = PaperMaterial();

        var root = new GameObject("Uncle's Study");
        try
        {
            Transform shell = Group(root.transform, "Room");
            for (int x = 0; x < 2; x++)
            for (int z = 0; z < 2; z++)
            {
                Vector3 tile = new Vector3(x * 2.5f - 1.25f, 0f, z * 2.5f - 1.25f);
                Kit_(shell, "Architecture/Floor", tile, new Vector3(270f, 180f, 0f));
                Kit_(shell, "Architecture/IntCeiling01", tile + Vector3.up * 2.5f, new Vector3(0f, 90f, 0f));
            }
            for (int i = 0; i < 2; i++)
            {
                float along = i * 2.5f - 1.25f;
                Kit_(shell, i == 1 ? "Architecture/IntWall02door" : "Architecture/IntWall02a", new Vector3(along, 0f, -2.5f), new Vector3(270f, 0f, 0f));
                Kit_(shell, "Architecture/IntWall02a", new Vector3(along, 0f, 2.5f), new Vector3(270f, 180f, 0f));
                Kit_(shell, "Architecture/IntWall02a", new Vector3(-2.5f, 0f, along), new Vector3(270f, 90f, 0f));
                Kit_(shell, "Architecture/IntWall02a", new Vector3(2.5f, 0f, along), new Vector3(270f, 270f, 0f));
            }
            Solid(shell, "Floor collider", new Vector3(0f, -.1f, 0f), new Vector3(5f, .2f, 5f));
            Solid(shell, "North collider", new Vector3(0f, 1.25f, 2.55f), new Vector3(5f, 2.5f, .2f));
            Solid(shell, "West collider", new Vector3(-2.55f, 1.25f, 0f), new Vector3(.2f, 2.5f, 5f));
            Solid(shell, "East collider", new Vector3(2.55f, 1.25f, 0f), new Vector3(.2f, 2.5f, 5f));
            Solid(shell, "South collider", new Vector3(0f, 1.25f, -2.55f), new Vector3(5f, 2.5f, .2f));

            // The way back: the same plain door as on the other side.
            GameObject door = Kit_(root.transform, "Architecture/Door", new Vector3(.69f, 1f, -2.5f), new Vector3(270f, 180f, 0f));
            door.name = "Door back to the shop";
            Part(door, StudyPart.Kind.Exit, 0, new Vector3(1.25f, 1f, -2.42f), new Vector3(1.1f, 2f, .3f));

            // Furniture stands on its footprint centre. Heights are surfaces: 0 is the floor.
            Transform furniture = Group(root.transform, "Furniture");
            Prop(furniture, "Furniture/Carpet02", 0f, .004f, .1f, 0f);
            GameObject desk = Prop(furniture, "Furniture/Workbench", -.7f, 0f, 2.08f, 0f);
            Prop(furniture, "Furniture/Chair01", -.6f, 0f, 1.42f, 170f);
            Prop(furniture, "Furniture/WoodCupboard01", -2.18f, 0f, .9f, 90f);
            Prop(furniture, "Furniture/Drawer01", -2.25f, 0f, -.55f, 90f);
            Prop(furniture, "Furniture/Board", 2.44f, .8f, .35f, -90f);
            Prop(furniture, "Furniture/WoodShelf01", 2.38f, 1.95f, 1.75f, -90f);
            Prop(furniture, "Items/Misc/Trunk01", -1.85f, 0f, -1.85f, 20f);
            Prop(furniture, "Items/Misc/Globe", 2.05f, 0f, 2.05f, 200f);
            Prop(furniture, "Items/Misc/Basket01", 2.1f, 0f, -.9f, 0f);
            Prop(furniture, "Items/Misc/painting02", -2.45f, 1.3f, -1.15f, -90f);
            GameObject stool = Prop(furniture, "Furniture/WoodStool", 1.05f, 0f, -.05f, 0f);
            stool.name = "Stool";

            Transform clutter = Group(root.transform, "On the desk");
            float top = Top(desk);
            Prop(clutter, "Items/Lights/Candle01b_on", -1.3f, top, 2.25f, 0f);
            Prop(clutter, "Items/Organic/Skull01", -.05f, top, 2.3f, 200f);
            Prop(clutter, "Items/Lab/LabSetup01", .2f, top, 2.15f, 180f);
            Prop(clutter, "Items/Organic/JarBrain", -1.05f, top, 2.3f, 0f);
            Prop(clutter, "Items/Bottles/Flask05", -.3f, top, 2.32f, 0f);
            Prop(clutter, "Items/Dishes/ClutterBowl03", -.55f, top, 2.3f, 0f);
            for (int i = 0; i < 5; i++)
                Prop(clutter, i % 2 == 0 ? "Items/Books/Book01" : "Items/Books/Book05", 2.38f, 1.95f + .02f, 1.35f + i * .07f, -90f);
            Prop(clutter, "Items/Lights/Candle01", 2.36f, 1.97f, 2.05f, 0f);

            // Three papers to read, in UncleEnding.Notes order: the desk, the board, and the letter by the cauldron.
            Paper(clutter, paper, 0, new Vector3(-.85f, top + .004f, 1.92f), new Vector3(0f, 12f, 0f), new Vector3(.26f, .004f, .34f));
            Paper(clutter, paper, 1, new Vector3(2.41f, 1.45f, .35f), new Vector3(0f, 270f, 90f), new Vector3(.3f, .004f, .4f));
            Paper(clutter, paper, 2, new Vector3(-.4f, top + .004f, 1.9f), new Vector3(0f, -20f, 0f), new Vector3(.2f, .004f, .26f));

            // Alderwick's cauldron, with a place around it for each keepsake.
            Transform cauldron = Group(root.transform, "Alderwick's cauldron");
            cauldron.localPosition = new Vector3(.15f, 0f, -.15f);
            GameObject pot = Prop(cauldron, "Items/Lab/Caldron01", .15f, 0f, -.15f, 0f, 2.6f);
            float rim = Top(pot);
            Part(cauldron.gameObject, StudyPart.Kind.Cauldron, 0, new Vector3(.15f, rim * .5f + .1f, -.15f), new Vector3(1.1f, rim + .4f, 1.1f));
            var keepsakes = new GameObject[3];
            keepsakes[0] = Prop(cauldron, "Items/Bottles/Flask03", -.55f, 0f, .1f, 0f, 1.6f);
            keepsakes[1] = Prop(cauldron, "Items/Books/Book09", .2f, 0f, .55f, 30f);
            keepsakes[1].transform.rotation = Quaternion.Euler(90f, 30f, 0f);
            Sit(keepsakes[1], 0f);
            keepsakes[2] = Prop(cauldron, "Items/Lights/Oillamp01_on", .05f, 0f, -.85f, 0f);
            string[] names = { "Keepsake bottle", "Keepsake notebook", "Keepsake lamp" };
            for (int i = 0; i < keepsakes.Length; i++) keepsakes[i].name = names[i];

            // The bottle appears on the stool beside the cauldron. The root is at the origin while building.
            var potionSpot = new GameObject("Potion spot").transform;
            potionSpot.SetParent(cauldron, false);
            potionSpot.position = new Vector3(1.05f, Top(stool) + .12f, -.05f);

            Light fate = Lamp(cauldron, new Vector3(0f, rim + .5f, 0f) + new Vector3(.0f, 0f, 0f), new Color(1f, .78f, .38f), 2.2f, 3.5f);
            fate.name = "Fate light";
            ParticleSystem swirl = Swirl(cauldron, rim + .05f);

            Transform lights = Group(root.transform, "Lights");
            Lamp(lights, new Vector3(0f, 2.2f, .4f), new Color(1f, .72f, .45f), 3.5f, 7f).name = "Ceiling glow";
            Lamp(lights, new Vector3(-.95f, 1.3f, 2f), new Color(1f, .6f, .3f), 1.6f, 3f).name = "Desk candle";
            Lamp(lights, new Vector3(1.6f, 1.6f, -1.6f), new Color(.6f, .55f, .9f), .8f, 4f).name = "Door side";

            var arrival = new GameObject("Arrival").transform;
            arrival.SetParent(root.transform, false);
            arrival.localPosition = new Vector3(1.2f, 0f, -1.75f);
            arrival.localRotation = Quaternion.Euler(0f, -20f, 0f);

            // Nothing in here should tumble about. The kit props carry rigidbodies for the shop's clutter.
            foreach (Rigidbody body in root.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            // The kit's volumetric light script only works in the built-in pipeline and logs an error every start.
            foreach (MonoBehaviour script in root.GetComponentsInChildren<MonoBehaviour>(true))
                if (script != null && script.GetType().Name == "VolumetricLight") Object.DestroyImmediate(script);

            var study = root.AddComponent<UncleStudy>();
            var so = new SerializedObject(study);
            so.FindProperty("arrival").objectReferenceValue = arrival;
            SerializedProperty slots = so.FindProperty("keepsakes");
            slots.arraySize = keepsakes.Length;
            for (int i = 0; i < keepsakes.Length; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = keepsakes[i];
            so.FindProperty("potionSpot").objectReferenceValue = potionSpot;
            so.FindProperty("fatePotion").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(FatePotionPath);
            so.FindProperty("fateLight").objectReferenceValue = fate;
            so.FindProperty("fateSwirl").objectReferenceValue = swirl;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, StudyPath);
            Debug.Log("Hidden study rebuilt.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    /// <summary>Adds the HiddenStudy object to the open shop scene, or rewires the one already there.</summary>
    [MenuItem("Tools/Potion Shop/Wire Hidden Study In Scene")]
    public static void Wire()
    {
        Scene scene = SceneManager.GetActiveScene();
        HiddenStudy hidden = Object.FindAnyObjectByType<HiddenStudy>(FindObjectsInactive.Include);
        if (hidden == null)
        {
            GameObject systems = GameObject.Find("Shop Systems");
            hidden = new GameObject("Hidden Study").AddComponent<HiddenStudy>();
            if (systems != null) hidden.transform.SetParent(systems.transform, false);
        }

        Transform exit = hidden.transform.Find("Study exit");
        if (exit == null)
        {
            exit = new GameObject("Study exit").transform;
            exit.SetParent(hidden.transform, false);
        }
        exit.position = new Vector3(-4.75f, 0f, 2.15f);
        exit.rotation = Quaternion.identity;

        Transform cupboard = GameObject.Find("HoneyCupboard").transform;
        Transform chair = null;
        foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (candidate.name == "Chair01" && Vector3.Distance(candidate.position, new Vector3(-5.3f, 0f, 1.75f)) < .3f) chair = candidate;
        Collider door = null;
        foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            if (candidate.name == "Door (3)" && Vector3.Distance(candidate.position, new Vector3(-5.56f, 1f, 1.25f)) < .3f) door = candidate.GetComponent<Collider>();

        var portal = Object.FindAnyObjectByType<PortalGate>();
        var cupboardDoor = cupboard.GetComponentInChildren<DoorInteraction>();
        var so = new SerializedObject(hidden);
        so.FindProperty("cupboard").objectReferenceValue = cupboard;
        so.FindProperty("chair").objectReferenceValue = chair;
        so.FindProperty("door").objectReferenceValue = door;
        so.FindProperty("exit").objectReferenceValue = exit;
        so.FindProperty("studyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UncleStudy>(StudyPath);
        so.FindProperty("swingSfx").objectReferenceValue = cupboardDoor != null ? new SerializedObject(cupboardDoor).FindProperty("openSound").objectReferenceValue : null;
        so.FindProperty("travelSfx").objectReferenceValue = portal != null ? new SerializedObject(portal).FindProperty("travelSfx").objectReferenceValue : null;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Hidden study wired: chair {(chair != null)}, door {(door != null)}.");
    }

    private static Transform Group(Transform parent, string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    private static GameObject Kit_(Transform parent, string path, Vector3 at, Vector3 euler)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}/{path}.prefab");
        if (prefab == null) throw new FileNotFoundException(path);
        var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        piece.transform.localPosition = at;
        piece.transform.localRotation = Quaternion.Euler(euler);
        GameObjectUtility.SetStaticEditorFlags(piece, 0);
        return piece;
    }

    /// <summary>A kit prop turned by yaw on top of its own rotation, standing on its footprint centre at height y.</summary>
    private static GameObject Prop(Transform parent, string path, float x, float y, float z, float yaw, float scale = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Kit}/{path}.prefab");
        if (prefab == null) throw new FileNotFoundException(path);
        var piece = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        GameObjectUtility.SetStaticEditorFlags(piece, 0);
        piece.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation;
        piece.transform.localScale = prefab.transform.localScale * scale;
        piece.transform.position = Vector3.zero;
        Bounds bounds = BoundsOf(piece);
        piece.transform.position = new Vector3(x - bounds.center.x, y - bounds.min.y, z - bounds.center.z);
        return piece;
    }

    private static void Sit(GameObject piece, float y)
    {
        Bounds bounds = BoundsOf(piece);
        piece.transform.position += Vector3.up * (y - bounds.min.y);
    }

    private static Bounds BoundsOf(GameObject piece)
    {
        Renderer[] renderers = piece.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void Solid(Transform parent, string name, Vector3 at, Vector3 size)
    {
        var box = new GameObject(name).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        box.transform.localPosition = at;
        box.size = size;
    }

    private static void Part(GameObject owner, StudyPart.Kind kind, int note, Vector3 worldishCentre, Vector3 size)
    {
        var part = owner.AddComponent<StudyPart>();
        var so = new SerializedObject(part);
        so.FindProperty("kind").enumValueIndex = (int)kind;
        so.FindProperty("note").intValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
        // A plain box to aim at, in the owner's own space.
        var box = owner.AddComponent<BoxCollider>();
        box.center = owner.transform.InverseTransformPoint(worldishCentre);
        box.size = Abs(owner.transform.InverseTransformVector(size));
    }

    private static void Paper(Transform parent, Material paper, int note, Vector3 at, Vector3 euler, Vector3 size)
    {
        GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sheet.name = $"Note {note + 1}";
        sheet.transform.SetParent(parent, false);
        sheet.transform.localPosition = at;
        sheet.transform.localRotation = Quaternion.Euler(euler);
        sheet.transform.localScale = size;
        sheet.GetComponent<Renderer>().sharedMaterial = paper;
        // Easier to aim at than the sheet itself.
        sheet.GetComponent<BoxCollider>().size = new Vector3(1f, 20f, 1f);
        var part = sheet.AddComponent<StudyPart>();
        var so = new SerializedObject(part);
        so.FindProperty("kind").enumValueIndex = (int)StudyPart.Kind.Note;
        so.FindProperty("note").intValue = note;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Light Lamp(Transform parent, Vector3 at, Color colour, float power, float range)
    {
        var lamp = new GameObject("Light").AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.localPosition = at;
        lamp.type = LightType.Point;
        lamp.color = colour;
        lamp.intensity = power;
        lamp.range = range;
        lamp.shadows = LightShadows.Soft;
        return lamp;
    }

    private static ParticleSystem Swirl(Transform parent, float height)
    {
        var system = new GameObject("Fate swirl").AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        system.transform.SetParent(parent, false);
        system.transform.localPosition = Vector3.up * height;
        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .84f, .45f), new Color(.65f, .55f, 1f));
        main.startSize = new ParticleSystem.MinMaxCurve(.02f, .05f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = 120;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 28f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .3f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(1.4f);
        velocity.y = new ParticleSystem.MinMaxCurve(.12f, .3f);
        velocity.x = velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.orbitalX = velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Prefab/Potions/Materials/PotionParticle.mat");
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return system;
    }

    private static Material PaperMaterial()
    {
        string path = Folder + "/Paper.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", new Color(.86f, .78f, .6f));
        material.SetFloat("_Smoothness", .1f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    /// <summary>The height of a piece's top surface above its parent's floor.</summary>
    private static float Top(GameObject piece) => BoundsOf(piece).max.y;

    private static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
}
