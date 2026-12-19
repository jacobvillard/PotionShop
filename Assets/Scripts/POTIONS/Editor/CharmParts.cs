using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the parts a PotionCharm moves. Bottle space: local Z points up the neck, the belly is .058 wide around z 0,
/// the foot is at z -.05 and the cork ends near z .145. The front is local -Y.
/// </summary>
internal static class CharmParts
{
    private const string Folder = "Assets/Prefab/Potions/Materials";
    private const float Belly = .058f;

    internal static void Build(GameObject root, PotionLook look, Material particle)
    {
        Transform old = root.transform.Find("Charm");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var charm = root.GetComponent<PotionCharm>();
        if (look.Charm == PotionCharmStyle.None)
        {
            if (charm != null) Object.DestroyImmediate(charm);
            return;
        }

        if (charm == null) charm = root.AddComponent<PotionCharm>();
        Transform holder = Empty(root.transform, "Charm", Vector3.zero);
        var parts = new List<Transform>();
        Light lamp = null;
        var glass = root.GetComponent<Renderer>();
        Renderer cork = root.transform.Find("Cork").GetComponent<Renderer>();
        Transform liquid = root.transform.Find("Liquid");
        bool ghostly = look.Charm is PotionCharmStyle.Spirit or PotionCharmStyle.Phase or PotionCharmStyle.Vanish;
        if (ghostly)
        {
            glass.sharedMaterial = Clear("GhostGlass", new Color(.75f, .95f, 1f, .3f), .95f);
            cork.sharedMaterial = Clear("GhostCork", new Color(.62f, .78f, .8f, .8f), .3f);
        }

        switch (look.Charm)
        {
            case PotionCharmStyle.Sprout when look.Recipe == "Regeneration":
                Material leaf = Solid("VineLeaf", new Color(.25f, .68f, .22f), .25f), stem = Solid("VineStem", new Color(.2f, .42f, .14f), 0f);
                for (int i = 0; i < 11; i++)
                {
                    // A vine climbs once and a half round the belly.
                    float along = i / 10f, angle = along * 540f, height = Mathf.Lerp(-.045f, .085f, along);
                    float radius = Mathf.Lerp(.05f, Belly, Mathf.Sin(Mathf.Clamp01(along * 1.5f) * Mathf.PI)) * (along > .7f ? .55f : 1f) + .004f;
                    Transform joint = Empty(holder, "Leaf", Quaternion.Euler(0f, 0f, angle) * new Vector3(radius, 0f, height), new Vector3(0f, 0f, angle));
                    Piece(joint, PrimitiveType.Capsule, new Vector3(0f, .004f, 0f), new Vector3(.005f, .016f, .005f), new Vector3(18f, 0f, 0f), stem);
                    Piece(joint, PrimitiveType.Sphere, new Vector3(.012f, 0f, .006f), new Vector3(.028f, .016f, .005f), new Vector3(0f, -35f, 20f), leaf);
                    parts.Add(joint);
                }
                break;
            case PotionCharmStyle.Sprout:
                Material petal = Solid("BloomPetal", new Color(1f, .62f, .78f), .3f), petalTip = Solid("BloomInner", new Color(1f, .88f, .7f), .4f);
                for (int i = 0; i < 12; i++)
                {
                    bool inner = i >= 7;
                    float angle = inner ? (i - 7) * 72f + 20f : i * 51.4f;
                    // The bottle stands in an open flower.
                    Transform joint = Empty(holder, "Petal", Quaternion.Euler(0f, 0f, angle) * new Vector3(inner ? .044f : .05f, 0f, -.046f), new Vector3(0f, 0f, angle));
                    Piece(joint, PrimitiveType.Sphere, new Vector3(.026f, 0f, inner ? .02f : .008f), new Vector3(.062f, .038f, .006f), new Vector3(0f, inner ? -48f : -20f, 0f), inner ? petalTip : petal);
                    parts.Add(joint);
                }
                break;
            case PotionCharmStyle.Sweep:
                parts.Add(Ring(holder, "Clean ring", .066f, .006f, look.C, particle));
                break;
            case PotionCharmStyle.Flex:
                Material skin = Solid("StrengthArm", look.B, .35f);
                foreach (float side in new[] { 1f, -1f })
                {
                    Transform shoulder = Empty(holder, side > 0 ? "Arm L" : "Arm R", new Vector3(side * .052f, 0f, .012f));
                    Piece(shoulder, PrimitiveType.Capsule, new Vector3(side * .022f, 0f, .002f), new Vector3(.017f, .024f, .017f), new Vector3(0f, 0f, 90f), skin);
                    Piece(shoulder, PrimitiveType.Sphere, new Vector3(side * .024f, 0f, .01f), new Vector3(.026f, .022f, .024f), Vector3.zero, skin);
                    Piece(shoulder, PrimitiveType.Capsule, new Vector3(side * .045f, 0f, .022f), new Vector3(.014f, .022f, .014f), new Vector3(90f, 0f, 0f), skin);
                    Piece(shoulder, PrimitiveType.Sphere, new Vector3(side * .045f, 0f, .046f), new Vector3(.023f, .023f, .023f), Vector3.zero, skin);
                    parts.Add(shoulder);
                }
                break;
            case PotionCharmStyle.Wag:
                Material fur = Solid("TherianFurSolid", look.A, .1f), dark = Solid("TherianFurDark", look.B, 0f), pale = Solid("TherianFurPale", look.C, .15f);
                foreach (float side in new[] { 1f, -1f })
                {
                    Transform ear = Empty(holder, "Ear", new Vector3(side * .032f, 0f, .046f), new Vector3(0f, side * 24f, 0f));
                    Piece(ear, PrimitiveType.Sphere, new Vector3(0f, 0f, .02f), new Vector3(.032f, .012f, .056f), Vector3.zero, fur);
                    Piece(ear, PrimitiveType.Sphere, new Vector3(0f, -.004f, .019f), new Vector3(.019f, .009f, .038f), Vector3.zero, pale);
                    parts.Add(ear);
                }
                Transform tail = Empty(holder, "Tail", new Vector3(0f, .05f, -.026f));
                for (int i = 0; i < 6; i++)
                {
                    float along = i / 5f;
                    Piece(tail, PrimitiveType.Sphere, new Vector3(0f, .014f + .07f * along, .075f * along * along), Vector3.one * Mathf.Lerp(.022f, .036f, Mathf.Sin(along * 2.6f)), Vector3.zero, i == 5 ? dark : fur);
                }
                parts.Add(tail);
                break;
            case PotionCharmStyle.Feathers:
                Material plume = Solid("Plume", new Color(.97f, .98f, 1f), .35f);
                foreach (float side in new[] { 1f, -1f })
                {
                    Transform wing = Empty(holder, "Wing", new Vector3(side * .05f, 0f, .016f));
                    for (int i = 0; i < 4; i++)
                        Piece(wing, PrimitiveType.Sphere, new Vector3(side * (.03f + .006f * i), .002f * i, .026f - .016f * i), new Vector3(.075f - .009f * i, .006f, .018f), new Vector3(0f, side * (-32f + 17f * i), 0f), plume);
                    parts.Add(wing);
                }
                break;
            case PotionCharmStyle.Eyes:
            case PotionCharmStyle.Eye:
                bool single = look.Charm == PotionCharmStyle.Eye;
                Material white = Solid(single ? "TruthEye" : "NightEye", single ? new Color(1f, .97f, .86f) : look.C, single ? .5f : 1.4f), pupil = Solid("Pupil", new Color(.02f, .02f, .03f), 0f), iris = Solid("TruthIris", new Color(.85f, .55f, .08f), .6f);
                Transform face = Empty(holder, "Face", Vector3.zero);
                parts.Add(face);
                foreach (float side in single ? new[] { 0f } : new[] { 1f, -1f })
                {
                    Transform eye = Empty(face, "Eye", new Vector3(side * .022f, single ? -.054f : -.051f, .006f));
                    float size = single ? .05f : .025f;
                    Piece(eye, PrimitiveType.Sphere, Vector3.zero, new Vector3(size * (single ? 1.35f : 1f), .014f, size), Vector3.zero, white);
                    if (single) Piece(eye, PrimitiveType.Sphere, new Vector3(0f, -.005f, 0f), new Vector3(.034f, .008f, .034f), Vector3.zero, iris);
                    Piece(eye, PrimitiveType.Sphere, new Vector3(0f, single ? -.008f : -.006f, 0f), single ? new Vector3(.016f, .005f, .016f) : new Vector3(.007f, .005f, .02f), Vector3.zero, pupil);
                    parts.Add(eye);
                }
                break;
            case PotionCharmStyle.Focus:
                parts.Add(Ring(holder, "Focus ring", .064f, .003f, look.C, particle));
                parts.Add(Ring(holder, "Focus ring", .064f, .003f, look.B, particle, new Vector3(90f, 0f, 0f)));
                parts.Add(Ring(holder, "Focus ring", .064f, .003f, look.C, particle, new Vector3(0f, 90f, 0f)));
                break;
            case PotionCharmStyle.Cloud:
                Material fluff = Solid("DreamCloud", new Color(.96f, .9f, 1f), .35f);
                Transform cloud = Empty(holder, "Cloud", new Vector3(0f, 0f, -.07f));
                parts.Add(cloud);
                var lumps = new[] { new Vector4(0f, 0f, 0f, .085f), new Vector4(.05f, .004f, .012f, .062f), new Vector4(-.048f, .002f, -.014f, .066f), new Vector4(.018f, .002f, -.046f, .056f), new Vector4(-.014f, .006f, .046f, .058f), new Vector4(.076f, -.004f, -.01f, .038f), new Vector4(-.078f, -.004f, .008f, .04f) };
                foreach (Vector4 lump in lumps)
                    parts.Add(Piece(cloud, PrimitiveType.Sphere, lump, new Vector3(lump.w, lump.w * .6f, lump.w), Vector3.zero, fluff));
                break;
            case PotionCharmStyle.Twin:
            case PotionCharmStyle.Vision:
                Material shade = Haze(look.AssetName + "Twin", look.Charm == PotionCharmStyle.Twin ? look.B : look.C, .34f);
                Transform twin = Empty(holder, "Twin", Vector3.zero);
                Copy(twin, root.GetComponent<MeshFilter>(), Vector3.zero, Vector3.one, shade);
                Copy(twin, cork.GetComponent<MeshFilter>(), cork.transform.localPosition, cork.transform.localScale, shade);
                Copy(twin, liquid.GetComponent<MeshFilter>(), Vector3.zero, liquid.localScale * .9f, shade);
                parts.Add(twin);
                break;
            case PotionCharmStyle.Rings:
                for (int i = 0; i < 3; i++) parts.Add(Ring(holder, "Echo", .075f, .005f, look.C, particle));
                break;
            case PotionCharmStyle.Circle:
                parts.Add(Star(Ring(holder, "Circle", .135f, .005f, look.C, particle), .135f, 5, look.C, particle));
                parts.Add(Star(Ring(holder, "Inner circle", .098f, .004f, look.B * 1.4f, particle), .098f, 3, look.B * 1.4f, particle));
                break;
            case PotionCharmStyle.FrostDisc:
                Material ice = Haze("FrostDisc", new Color(.75f, .93f, 1f), .3f);
                parts.Add(Piece(holder, PrimitiveType.Cylinder, Vector3.zero, new Vector3(.27f, .0012f, .27f), Vector3.zero, ice));
                for (int i = 0; i < 3; i++)
                    parts.Add(Piece(holder, PrimitiveType.Cube, Vector3.zero, new Vector3(.33f, .002f, .012f), new Vector3(0f, i * 60f, 0f), ice));
                break;
            case PotionCharmStyle.Shield:
                parts.Add(Piece(holder, PrimitiveType.Sphere, new Vector3(0f, 0f, .046f), Vector3.one * .245f, Vector3.zero, Haze("WardShield", look.B, .26f)));
                break;
            case PotionCharmStyle.Zap:
                var bolt = Empty(holder, "Bolt", Vector3.zero).gameObject.AddComponent<LineRenderer>();
                Dress(bolt, .009f, look.C, particle);
                bolt.useWorldSpace = true;
                bolt.positionCount = 9;
                bolt.enabled = false;
                parts.Add(bolt.transform);
                break;
            case PotionCharmStyle.Orbit:
                foreach ((string name, Color tint) in new[] { ("OrbitBlue", look.A), ("OrbitPink", look.B), ("OrbitWhite", look.C) })
                    parts.Add(Piece(holder, PrimitiveType.Sphere, Vector3.zero, Vector3.one * .013f, Vector3.zero, Solid(name, tint, 1.2f)));
                break;
            case PotionCharmStyle.Lantern:
                lamp = Empty(holder, "Lamp", new Vector3(0f, 0f, .02f)).gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = look.B;
                lamp.range = 3f;
                lamp.intensity = 1.6f;
                lamp.shadows = LightShadows.None;
                break;
        }

        foreach (Transform part in holder.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = root.layer;
        var data = new SerializedObject(charm);
        data.FindProperty("style").intValue = (int)look.Charm;
        data.FindProperty("liquid").objectReferenceValue = liquid.GetComponent<Renderer>();
        data.FindProperty("colour").colorValue = look.C;
        data.FindProperty("lamp").objectReferenceValue = lamp;
        Fill(data.FindProperty("shell"), ghostly ? new Object[] { glass, cork } : new Object[0]);
        Fill(data.FindProperty("parts"), parts.ToArray());
        Fill(data.FindProperty("masks"), look.Charm == PotionCharmStyle.Disguise
            ? new[] { "Health", "Speed", "Levitation", "Poison", "Frost", "Love", "Luck" }.Select(name => (Object)AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat")).ToArray()
            : new Object[0]);
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Dark smoke for Death, which the additive particle material cannot draw.</summary>
    internal static void EnsureShadowMaterial()
    {
        const string path = "Assets/Resources/SoftShadow.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var material = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SoftParticle.mat"));
        material.SetFloat("_Blend", 0f);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        AssetDatabase.CreateAsset(material, path);
    }

    private static void Fill(SerializedProperty list, Object[] items)
    {
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    private static Transform Empty(Transform parent, string name, Vector3 position, Vector3 euler = default)
    {
        Transform made = new GameObject(name).transform;
        made.SetParent(parent, false);
        made.localPosition = position;
        made.localRotation = Quaternion.Euler(euler);
        return made;
    }

    private static Transform Piece(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 euler, Material material)
    {
        GameObject made = PotionContentBuilder.Part(parent, type, type.ToString(), position, scale, euler, material);
        made.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return made.transform;
    }

    private static void Copy(Transform parent, MeshFilter source, Vector3 position, Vector3 scale, Material material)
    {
        Transform made = Empty(parent, source.name, position);
        made.localScale = scale;
        made.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        var renderer = made.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = Enumerable.Repeat(material, source.sharedMesh.subMeshCount).ToArray();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Transform Ring(Transform parent, string name, float radius, float width, Color colour, Material material, Vector3 euler = default)
    {
        var line = Empty(parent, name, Vector3.zero, euler).gameObject.AddComponent<LineRenderer>();
        Dress(line, width, colour, material);
        line.loop = true;
        line.positionCount = 40;
        for (int i = 0; i < 40; i++) line.SetPosition(i, Quaternion.Euler(0f, 0f, i * 9f) * Vector3.right * radius);
        return line.transform;
    }

    /// <summary>Adds a star that joins every second point of a circle.</summary>
    private static Transform Star(Transform ring, float radius, int points, Color colour, Material material)
    {
        var line = Empty(ring, "Star", Vector3.zero).gameObject.AddComponent<LineRenderer>();
        Dress(line, .0035f, colour, material);
        line.loop = true;
        line.positionCount = points;
        for (int i = 0; i < points; i++) line.SetPosition(i, Quaternion.Euler(0f, 0f, i * 2f * 360f / points) * Vector3.up * radius);
        return ring;
    }

    private static void Dress(LineRenderer line, float width, Color colour, Material material)
    {
        colour.a = .9f;
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        // The particle texture fades to nothing at its edges, so a line looks far thinner than it is.
        line.widthMultiplier = width * 3f;
        line.startColor = line.endColor = colour;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static Material Solid(string name, Color colour, float glow) => PotionContentBuilder.Surface(Folder, name, colour, 0f, .3f, glow);

    private static Material Haze(string name, Color colour, float alpha)
    {
        string path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(material, path);
        }
        MakeTransparent(material, UnityEngine.Rendering.BlendMode.One);
        colour.a = alpha;
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material Clear(string name, Color colour, float smoothness)
    {
        string path = $"{Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        MakeTransparent(material, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_BlendModePreserveSpecular", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void MakeTransparent(Material material, UnityEngine.Rendering.BlendMode onto)
    {
        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", onto == UnityEngine.Rendering.BlendMode.One ? 2f : 0f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)onto);
        material.SetInt("_ZWrite", 0);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
