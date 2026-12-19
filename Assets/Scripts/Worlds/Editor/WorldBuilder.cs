using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Builds the four world prefabs and the portal arch. Assets are updated in place so references survive a rebuild.
/// A rebuild replaces hand edits inside a world prefab, so copy a world before dressing it by hand.
/// </summary>
internal static partial class WorldBuilder
{
    private const string Folder = "Assets/Prefab/Worlds";
    private const float Radius = 16f;
    private static readonly Vector2 ArrivalSpot = new Vector2(0f, -10.5f), CliffSpot = new Vector2(0f, 14.6f);

    private sealed class Plan
    {
        public string Id, Portal;
        public Color Ground, GroundAlt, Cliff;
        public Color Top, Horizon, Below, Orb;
        public float Stars, Clouds, OrbSize = .995f;
        public Color Sun;
        public float SunPower;
        public Vector3 SunAngle;
        public Color Ambient, Fog;
        public float FogDensity, Hills = .45f;
        /// <summary>Round hollows: x, z, radius, depth.</summary>
        public Vector4[] Hollows = Array.Empty<Vector4>();
        public Action<World> Dress;
    }

    private sealed class Growth
    {
        public string Species;
        public int PerTrip, Digs;
        public WildHabit Habit;
        public Vector3[] Places;
        public GameObject Cover;
    }

    private sealed class World
    {
        public Plan Plan;
        public Transform Root;
        public LowPolyMesh Props, Plants;
        public readonly List<Growth> Growths = new List<Growth>();
        public Transform WanderingLight;
        public float LightRadius = 2.6f;

        public float Range(float from, float to) => Props.Range(from, to);
        public Vector3 On(float x, float z, float lift = 0f) => new Vector3(x, Height(Plan, x, z) + lift, z);
        public Vector3[] Spots(params float[] pairs) =>
            Enumerable.Range(0, pairs.Length / 2).Select(i => On(pairs[i * 2], pairs[i * 2 + 1])).ToArray();

        public void Grow(string species, int perTrip, WildHabit habit, Vector3[] places, GameObject cover = null, int digs = 1) =>
            Growths.Add(new Growth { Species = species, PerTrip = perTrip, Habit = habit, Places = places, Cover = cover, Digs = digs });

        /// <summary>Random points on the island that keep clear of the portal, the hollows and everything that grows.</summary>
        public IEnumerable<Vector3> Scatter(int count, float clear, float inner = 0f, float outer = Radius - 1.6f)
        {
            for (int placed = 0, tries = 0; placed < count && tries < count * 20; tries++)
            {
                float angle = Range(0f, Mathf.PI * 2f), distance = Mathf.Sqrt(Range(inner * inner / (outer * outer), 1f)) * outer;
                var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                if ((point - ArrivalSpot).magnitude < 2.6f + clear || (point - CliffSpot).magnitude < 1.5f + clear ||
                    Plan.Hollows.Any(hollow => (point - new Vector2(hollow.x, hollow.y)).magnitude < hollow.z + clear * .5f) ||
                    Growths.SelectMany(growth => growth.Places).Any(place => (point - new Vector2(place.x, place.z)).magnitude < clear))
                    continue;
                placed++;
                yield return On(point.x, point.y);
            }
        }
    }

    [MenuItem("Tools/Potion Shop/Rebuild Worlds And Portal")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder + "/Parts");
        AssetDatabase.Refresh();
        BuildSoftParticle();
        Asset("WorldSurface.mat", () => new Material(Shader.Find("Worlds/Surface")));
        SaveMesh("Arch", Arch());
        SaveMesh("ArchOpening", ArchOpening());

        SmallWorld[] worlds = Plans().Select(BuildWorld).ToArray();
        BuildGate(worlds);
        AssetDatabase.SaveAssets();
        Debug.Log("Worlds and portal rebuilt.");
    }

    private static float Height(Plan plan, float x, float z)
    {
        float hills = (Mathf.PerlinNoise(x * .13f + 31.7f, z * .13f + 12.3f) - .5f) * 2f + (Mathf.PerlinNoise(x * .35f + 7f, z * .35f + 3f) - .5f) * .5f;
        // Level ground where the player arrives and where the stepping stones begin.
        var point = new Vector2(x, z);
        float calm = Mathf.Min(Mathf.Clamp01(((point - ArrivalSpot).magnitude - 2f) / 3f), Mathf.Clamp01(((point - CliffSpot).magnitude - 1.5f) / 3f));
        float height = hills * plan.Hills * calm;
        foreach (Vector4 hollow in plan.Hollows)
        {
            float distance = (point - new Vector2(hollow.x, hollow.y)).magnitude / hollow.z;
            height -= hollow.w * Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((distance - .45f) / .6f));
        }
        return height;
    }

    /// <summary>Pools are flat, a little below the bank.</summary>
    private static float WaterLevel(Plan plan, Vector4 hollow) => Height(plan, hollow.x + hollow.z * 1.05f, hollow.y) - .1f;

    private static float Edge(float angle) => Radius * (.93f + .07f * Mathf.Sin(angle * 5f + 1f) * Mathf.Sin(angle * 3f));

    private static SmallWorld BuildWorld(Plan plan)
    {
        var root = new GameObject(WorldCatalog.Find(plan.Id).Name.Replace(" ", string.Empty));
        try
        {
            var world = new World { Plan = plan, Root = root.transform, Props = new LowPolyMesh(plan.Id[0] * 101), Plants = new LowPolyMesh(plan.Id[1] * 7) };
            plan.Dress(world);

            Piece(root.transform, "Ground", SaveMesh(plan.Id + "-ground", Ground(plan)), Vector3.zero, true);
            Piece(root.transform, "Props", SaveMesh(plan.Id + "-props", world.Props.ToMesh("Props")), Vector3.zero, true);
            Piece(root.transform, "Plants", SaveMesh(plan.Id + "-plants", world.Plants.ToMesh("Plants")), Vector3.zero, false);
            Sky(root.transform, plan);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root.transform, false);
            sun.transform.localRotation = Quaternion.Euler(plan.SunAngle);
            sun.type = LightType.Directional;
            sun.color = plan.Sun;
            sun.intensity = plan.SunPower;
            sun.shadows = LightShadows.Soft;

            ReturnPortal(root.transform, world.On(ArrivalSpot.x, ArrivalSpot.y - 1.9f), plan.Portal);
            Transform arrival = Spot(root.transform, "Arrival", world.On(ArrivalSpot.x, ArrivalSpot.y));
            Save(root.AddComponent<SmallWorld>(), world, arrival);
            return PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{root.name}.prefab").GetComponent<SmallWorld>();
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void Save(SmallWorld target, World world, Transform arrival)
    {
        Plan plan = world.Plan;
        var data = new SerializedObject(target);
        data.FindProperty("worldId").stringValue = plan.Id;
        data.FindProperty("arrival").objectReferenceValue = arrival;
        data.FindProperty("wanderingLight").objectReferenceValue = world.WanderingLight;
        data.FindProperty("lightRadius").floatValue = world.LightRadius;
        data.FindProperty("ambient").colorValue = plan.Ambient;
        data.FindProperty("fogColour").colorValue = plan.Fog;
        data.FindProperty("fogDensity").floatValue = plan.FogDensity;
        SerializedProperty growths = data.FindProperty("growths");
        growths.arraySize = world.Growths.Count;
        for (int i = 0; i < world.Growths.Count; i++)
        {
            Growth growth = world.Growths[i];
            SerializedProperty entry = growths.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("ingredient").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefab/RareIngredients/{growth.Species}.prefab").GetComponent<Petal>();
            entry.FindPropertyRelative("perTrip").intValue = growth.PerTrip;
            entry.FindPropertyRelative("habit").enumValueIndex = (int)growth.Habit;
            entry.FindPropertyRelative("cover").objectReferenceValue = growth.Cover;
            entry.FindPropertyRelative("digs").intValue = growth.Digs;
            SerializedProperty places = entry.FindPropertyRelative("places");
            places.arraySize = growth.Places.Length;
            for (int place = 0; place < growth.Places.Length; place++)
                places.GetArrayElementAtIndex(place).objectReferenceValue = Spot(world.Root, $"{growth.Species} {place + 1}", growth.Places[place]);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Mesh Ground(Plan plan)
    {
        const int rings = 26, sides = 56;
        var mesh = new LowPolyMesh(plan.Id[0]);

        Vector3 Point(int ring, int side)
        {
            float angle = side % sides * Mathf.PI * 2f / sides, distance = Edge(angle) * ring / rings;
            float x = Mathf.Cos(angle) * distance, z = Mathf.Sin(angle) * distance;
            return new Vector3(x, Height(plan, x, z), z);
        }

        Vector3 Under(int side, float share, float y)
        {
            float angle = side % sides * Mathf.PI * 2f / sides;
            float wobble = 1f + .2f * Mathf.Sin(angle * 7f + y);
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (Edge(angle) * share * wobble) + Vector3.up * y;
        }

        for (int side = 0; side < sides; side++)
        {
            for (int ring = 0; ring < rings; ring++)
            {
                Vector3 a = Point(ring, side), b = Point(ring + 1, side), c = Point(ring + 1, side + 1), d = Point(ring, side + 1);
                Color colour = Color.Lerp(plan.Ground, plan.GroundAlt, Mathf.PerlinNoise(a.x * .4f + 50f, a.z * .4f + 50f));
                if (ring > 0) mesh.Triangle(a, d, c, mesh.Vary(colour, .05f));
                mesh.Triangle(a, c, b, mesh.Vary(colour, .05f));
            }

            // The rock under the island.
            Vector3 top = Point(rings, side), next = Point(rings, side + 1);
            Vector3 low = Under(side, .72f, -3.5f), lowNext = Under(side + 1, .72f, -3.5f);
            Vector3 deep = Under(side, .3f, -8f), deepNext = Under(side + 1, .3f, -8f);
            mesh.Quad(top, next, lowNext, low, mesh.Vary(plan.Cliff, .08f));
            mesh.Quad(low, lowNext, deepNext, deep, mesh.Vary(plan.Cliff * .85f, .08f));
            mesh.Triangle(deep, deepNext, Vector3.down * 11f, plan.Cliff * .7f);
        }
        return mesh.ToMesh("Ground");
    }

    private static void Sky(Transform root, Plan plan)
    {
        Material material = Asset($"{plan.Id}-sky.mat", () => new Material(Shader.Find("Worlds/Sky")));
        material.SetColor("_Top", plan.Top);
        material.SetColor("_Horizon", plan.Horizon);
        material.SetColor("_Below", plan.Below);
        material.SetColor("_Orb", plan.Orb * 1.2f);
        material.SetVector("_OrbDirection", Quaternion.Euler(plan.SunAngle) * Vector3.back);
        material.SetFloat("_OrbSize", plan.OrbSize);
        material.SetFloat("_Stars", plan.Stars);
        material.SetFloat("_Clouds", plan.Clouds);
        EditorUtility.SetDirty(material);
        var dome = PotionContentBuilder.Part(root, PrimitiveType.Sphere, "Sky", Vector3.zero, Vector3.one * 180f, Vector3.zero, material).GetComponent<Renderer>();
        dome.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dome.receiveShadows = false;
    }

    private static void Water(World world, Vector4 hollow, Color colour, float alpha)
    {
        Material water = Asset($"{world.Plan.Id}-water.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
        water.SetFloat("_Surface", 1f);
        water.SetFloat("_Blend", 0f);
        water.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        water.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        water.SetInt("_ZWrite", 0);
        water.SetOverrideTag("RenderType", "Transparent");
        water.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        water.SetColor("_BaseColor", new Color(colour.r, colour.g, colour.b, alpha));
        water.SetFloat("_Smoothness", .95f);
        EditorUtility.SetDirty(water);
        PotionContentBuilder.Part(world.Root, PrimitiveType.Cylinder, "Pool", new Vector3(hollow.x, WaterLevel(world.Plan, hollow), hollow.y),
            new Vector3(hollow.z * 2f, .005f, hollow.z * 2f), Vector3.zero, water);
    }

    private static Transform Wanderer(World world, Vector3[] places, float bob, float speed, float rest)
    {
        var light = new GameObject("Wandering light").AddComponent<WanderingLight>();
        light.transform.SetParent(world.Root, false);
        light.transform.localPosition = places[0];
        var data = new SerializedObject(light);
        SerializedProperty stops = data.FindProperty("stops");
        stops.arraySize = places.Length;
        for (int i = 0; i < places.Length; i++)
            stops.GetArrayElementAtIndex(i).objectReferenceValue = Spot(world.Root, $"Light stop {i + 1}", places[i]);
        data.FindProperty("speed").floatValue = speed;
        data.FindProperty("rest").floatValue = rest;
        data.FindProperty("bob").floatValue = bob;
        data.ApplyModifiedPropertiesWithoutUndo();
        return light.transform;
    }

    private static void SunBeam(Transform parent, float radius, Color colour)
    {
        const int sides = 24;
        var vertices = new List<Vector3>();
        var colours = new List<Color>();
        var triangles = new List<int>();
        for (int i = 0; i <= sides; i++)
        {
            vertices.Add(LowPolyMesh.Spoke(i, sides) * radius);
            vertices.Add(LowPolyMesh.Spoke(i, sides) * (radius * .55f) + new Vector3(3f, 14f, -3f));
            colours.Add(new Color(colour.r, colour.g, colour.b, .16f));
            colours.Add(new Color(colour.r, colour.g, colour.b, 0f));
            if (i == sides) break;
            int at = i * 2;
            triangles.AddRange(new[] { at, at + 1, at + 2, at + 2, at + 1, at + 3, at, at + 2, at + 1, at + 2, at + 3, at + 1 });
        }
        var mesh = new Mesh { name = "Sunbeam" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colours);
        // The middle of the soft dot, so the beam is evenly bright.
        mesh.SetUVs(0, vertices.Select(_ => new Vector2(.5f, .5f)).ToList());
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Renderer beam = Piece(parent, "Beam", SaveMesh("Sunbeam", mesh), Vector3.zero, false).GetComponent<Renderer>();
        beam.sharedMaterial = SoftParticle;
        beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Light lamp = Lamp(parent, new Vector3(1f, 5f, -1f), colour, 14f, 9f);
        lamp.type = LightType.Spot;
        lamp.spotAngle = 56f;
        lamp.transform.localRotation = Quaternion.LookRotation(new Vector3(-1f, -5f, 1f));
    }

    private static void Wisp(Transform parent, Color colour)
    {
        Material glow = PotionContentBuilder.Surface(Folder + "/Parts", "wisp", colour, 0f, .2f, 3f);
        PotionContentBuilder.Part(parent, PrimitiveType.Sphere, "Wisp", Vector3.up * 1.3f, Vector3.one * .16f, Vector3.zero, glow);
        Lamp(parent, Vector3.up * 1.4f, colour, 5f, 6f);
        ParticleSystem system = WorldFx.Make("Sparks", parent, colour, .09f, 1.6f, SoftParticle);
        system.transform.localPosition = Vector3.up * 1.3f;
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = .15f;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 14f;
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
        lamp.shadows = LightShadows.None;
        return lamp;
    }

    private static Transform Piece(Transform parent, string name, Mesh mesh, Vector3 at, bool solid)
    {
        var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = at;
        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
        piece.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Parts/WorldSurface.mat");
        if (solid) piece.AddComponent<MeshCollider>().sharedMesh = mesh;
        return piece.transform;
    }

    private static Transform Spot(Transform parent, string name, Vector3 at)
    {
        var spot = new GameObject(name).transform;
        spot.SetParent(parent, false);
        spot.localPosition = at;
        return spot;
    }

    private static Mesh MeshOf(string name, Action<LowPolyMesh> build)
    {
        var mesh = new LowPolyMesh(name.Length * 13);
        build(mesh);
        return SaveMesh(name, mesh.ToMesh(name));
    }

    private static GameObject Cover(string name, Action<LowPolyMesh> build)
    {
        var root = new GameObject(name);
        Piece(root.transform, "Shape", MeshOf(name, build), Vector3.zero, false);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/Parts/{name}.prefab");
        Object.DestroyImmediate(root);
        return saved;
    }

    // Assets

    private static Material SoftParticle => Resources.Load<Material>("SoftParticle");

    /// <summary>The additive particle material from the potions, where run-time effects can load it.</summary>
    private static void BuildSoftParticle()
    {
        const string path = "Assets/Resources/SoftParticle.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) == null)
            AssetDatabase.CopyAsset("Assets/Prefab/Potions/Materials/PotionParticle.mat", path);
    }

    private static Material Asset(string file, Func<Material> create)
    {
        string path = $"{Folder}/Parts/{file}";
        var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (asset != null) return asset;
        asset = create();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static Mesh SaveMesh(string name, Mesh mesh)
    {
        string path = $"{Folder}/Parts/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        existing.name = name;
        Object.DestroyImmediate(mesh);
        return existing;
    }

    private static Color Hex(string value) => ColorUtility.TryParseHtmlString("#" + value, out Color colour) ? colour : Color.magenta;
}
