using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>The stone arch, used in the shop and as the way home inside every world.</summary>
internal static partial class WorldBuilder
{
    private const string Effects = "Assets/VFX/Hovl Studio/Magic effects pack/Prefabs/Portals";

    /// <summary>Stone blocks around an opening 1.5 m wide and just over 2 m high.</summary>
    private static Mesh Arch()
    {
        var mesh = new LowPolyMesh(77);
        Color stone = Hex("6E6788"), key = Hex("8F7FC0"), rune = Hex("C9A2FF");
        for (int side = -1; side <= 1; side += 2)
        {
            mesh.Blob(new Vector3(side * .95f, .1f, 0f), new Vector3(.34f, .16f, .3f), stone, .05f);
            for (int i = 0; i < 4; i++)
                mesh.Blob(new Vector3(side * .92f, .38f + i * .32f, 0f), new Vector3(.23f, .21f, .23f), stone, .1f);
            for (int i = 0; i < 3; i++)
                mesh.Blob(new Vector3(side * .92f, .5f + i * .36f, .2f), new Vector3(.045f, .07f, .03f), rune, .1f, 1.4f);
        }
        const int blocks = 9;
        for (int i = 0; i < blocks; i++)
        {
            float angle = Mathf.PI * (i + .5f) / blocks;
            bool middle = i == blocks / 2;
            mesh.Blob(new Vector3(Mathf.Cos(angle) * .92f, 1.45f + Mathf.Sin(angle) * .8f, 0f), Vector3.one * (middle ? .25f : .21f),
                middle ? key : stone, .1f, middle ? .5f : 0f);
        }
        return mesh.ToMesh("Arch");
    }

    private static Mesh ArchOpening()
    {
        const int points = 20;
        var outline = new List<Vector3> { new Vector3(-.78f, 0f, 0f), new Vector3(.78f, 0f, 0f) };
        for (int i = 0; i <= points; i++)
        {
            float angle = Mathf.PI * i / points;
            outline.Add(new Vector3(Mathf.Cos(angle) * .78f, 1.45f + Mathf.Sin(angle) * .68f, 0f));
        }
        var vertices = new List<Vector3> { new Vector3(0f, 1.06f, 0f) };
        vertices.AddRange(outline);
        var triangles = new List<int>();
        for (int i = 0; i < outline.Count; i++)
        {
            int next = (i + 1) % outline.Count;
            triangles.AddRange(new[] { 0, i + 1, next + 1, 0, next + 1, i + 1 });
        }
        var mesh = new Mesh { name = "Arch opening" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, vertices.Select(point => new Vector2(point.x / 2.13f + .5f, point.y / 2.13f)).ToList());
        mesh.SetNormals(vertices.Select(_ => Vector3.forward).ToList());
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static (Renderer Opening, PortalDoor Door) ArchParts(Transform root, string colour)
    {
        Piece(root, "Arch", AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Parts/Arch.asset"), Vector3.zero, true);
        Renderer opening = Piece(root, "Opening", AssetDatabase.LoadAssetAtPath<Mesh>($"{Folder}/Parts/ArchOpening.asset"), Vector3.zero, false).GetComponent<Renderer>();
        opening.sharedMaterial = PortalSurface(colour);
        opening.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var door = new GameObject("Walk-in").AddComponent<BoxCollider>();
        door.transform.SetParent(root, false);
        door.center = new Vector3(0f, 1f, 0f);
        door.size = new Vector3(1.3f, 2f, .25f);
        door.isTrigger = true;
        return (opening, door.gameObject.AddComponent<PortalDoor>());
    }

    private static Material PortalSurface(string colour)
    {
        string source = colour switch { "blue" => "Portal 1", "red" => "Portal 3", "green" => "Portal 2", _ => "Portal 4" };
        return AssetDatabase.LoadAssetAtPath<Material>($"Assets/Shadergraphs/{source}.mat");
    }

    private static GameObject PortalEffect(Transform parent, string colour)
    {
        var effect = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Effects}/Portal {colour}.prefab"), parent);
        effect.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        effect.transform.localScale = Vector3.one * .5f;
        return effect;
    }

    private static void ReturnPortal(Transform root, Vector3 at, string colour)
    {
        Transform gate = Spot(root, "Way home", at);
        ArchParts(gate, colour);
        PortalEffect(gate, colour);
        Lamp(gate, new Vector3(0f, 1.2f, .6f), Hex("C9A2FF"), 1.5f, 5f);
    }

    private static void BuildGate(SmallWorld[] worlds)
    {
        string[] colours = { "blue", "red", "green", "yellow" };
        var root = new GameObject("PortalArch");
        try
        {
            (Renderer opening, PortalDoor door) = ArchParts(root.transform, colours[0]);
            // The staff and the crosshair can hit anywhere in the arch, open or not.
            var reach = root.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 1.15f, 0f);
            reach.size = new Vector3(2.3f, 2.4f, .5f);
            Transform exit = Spot(root.transform, "Exit", new Vector3(0f, 0f, 1.1f));
            Light glow = Lamp(root.transform, new Vector3(0f, 1.2f, .7f), Color.white, 1.6f, 4.5f);

            var sign = new GameObject("Sign").AddComponent<TextMeshPro>();
            sign.transform.SetParent(root.transform, false);
            // TextMeshPro is read from its local -Z side, and the arch faces +Z.
            sign.transform.SetLocalPositionAndRotation(new Vector3(0f, 2.62f, .1f), Quaternion.Euler(0f, 180f, 0f));
            sign.rectTransform.sizeDelta = new Vector2(2.4f, .5f);
            sign.fontSize = 1.3f;
            sign.alignment = TextAlignmentOptions.Center;
            sign.color = Hex("F0E4FF");

            var data = new SerializedObject(root.AddComponent<PortalGate>());
            SerializedProperty destinations = data.FindProperty("destinations");
            destinations.arraySize = worlds.Length;
            for (int i = 0; i < worlds.Length; i++)
            {
                SerializedProperty entry = destinations.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("world").objectReferenceValue = worlds[i];
                entry.FindPropertyRelative("effect").objectReferenceValue = PortalEffect(root.transform, colours[i]);
                entry.FindPropertyRelative("surface").objectReferenceValue = PortalSurface(colours[i]);
            }
            var warp = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/SFX/735062__gammagool__fast-warp-in.wav");
            data.FindProperty("surface").objectReferenceValue = opening;
            data.FindProperty("door").objectReferenceValue = door;
            data.FindProperty("exit").objectReferenceValue = exit;
            data.FindProperty("sign").objectReferenceValue = sign;
            data.FindProperty("glow").objectReferenceValue = glow;
            data.FindProperty("openSfx").objectReferenceValue = warp;
            data.FindProperty("travelSfx").objectReferenceValue = warp;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/PortalArch.prefab");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }
}
