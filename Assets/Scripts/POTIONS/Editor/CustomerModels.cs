using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Simple starting models for the customers, built from primitives. To swap in a real model, replace the children
/// of the prefab and keep the names Body, Head, ArmL, ArmR, LegL and LegR on the parts that should move.
/// Existing prefabs are never overwritten.
/// </summary>
internal static class CustomerModels
{
    private static string folder;

    internal static void BuildAll(string target)
    {
        folder = target;
        Make("Aldrice", "aldrice", 1f, 9f, Aldrice);
        Make("Wynne", "wynne", .92f, 0f, Wynne);
        Make("Pip", "pip", .95f, 0f, Pip);
        Make("Regular", "", .97f, 0f, Regular);
    }

    private sealed class Figure
    {
        public Transform Root, Body, Head, ArmL, ArmR, LegL, LegR;
        public readonly List<Renderer> Tinted = new List<Renderer>();
    }

    private static void Make(string name, string storyId, float height, float tremble, System.Action<Figure> dress)
    {
        string path = $"{folder}/{name}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

        var root = new GameObject(name);
        try
        {
            var figure = new Figure { Root = root.transform };
            figure.LegL = Pivot(figure.Root, "LegL", new Vector3(-.09f, .62f, 0f));
            figure.LegR = Pivot(figure.Root, "LegR", new Vector3(.09f, .62f, 0f));
            figure.Body = Pivot(figure.Root, "Body", new Vector3(0f, .62f, 0f));
            figure.ArmL = Pivot(figure.Body, "ArmL", new Vector3(-.235f, .5f, 0f));
            figure.ArmR = Pivot(figure.Body, "ArmR", new Vector3(.235f, .5f, 0f));
            figure.Head = Pivot(figure.Body, "Head", new Vector3(0f, .6f, 0f));
            dress(figure);
            root.transform.localScale = Vector3.one * height;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, .8f, 0f);
            capsule.height = 1.6f;
            capsule.radius = .27f;

            var data = new SerializedObject(root.AddComponent<Customer>());
            data.FindProperty("storyId").stringValue = storyId;
            data.FindProperty("tremble").floatValue = tremble;
            SerializedProperty tinted = data.FindProperty("tintedParts");
            tinted.arraySize = figure.Tinted.Count;
            for (int i = 0; i < figure.Tinted.Count; i++) tinted.GetArrayElementAtIndex(i).objectReferenceValue = figure.Tinted[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void Aldrice(Figure f)
    {
        Material steel = Surface("Steel", new Color(.68f, .72f, .78f), .85f, .68f), trim = Surface("Brass", new Color(.83f, .6f, .22f), .8f, .6f);
        Material cloth = Surface("AldriceTabard", new Color(.16f, .28f, .55f)), plume = Surface("AldricePlume", new Color(.78f, .12f, .16f));
        Material leather = Surface("Leather", new Color(.24f, .14f, .08f));
        Basics(f, steel, steel, steel, leather, Skin(new Color(.86f, .66f, .52f)));
        Part(f.Body, PrimitiveType.Cube, "Tabard", new Vector3(0f, .16f, .145f), new Vector3(.24f, .62f, .03f), Vector3.zero, cloth);
        Part(f.Body, PrimitiveType.Cube, "Tabard back", new Vector3(0f, .16f, -.145f), new Vector3(.24f, .62f, .03f), Vector3.zero, cloth);
        Part(f.Body, PrimitiveType.Sphere, "Crest", new Vector3(0f, .32f, .165f), new Vector3(.1f, .1f, .03f), Vector3.zero, trim);
        Part(f.Body, PrimitiveType.Cylinder, "Belt", new Vector3(0f, .05f, 0f), new Vector3(.39f, .025f, .31f), Vector3.zero, leather);
        Part(f.ArmL, PrimitiveType.Sphere, "Pauldron", new Vector3(-.015f, .02f, 0f), new Vector3(.2f, .16f, .2f), Vector3.zero, steel);
        Part(f.ArmR, PrimitiveType.Sphere, "Pauldron", new Vector3(.015f, .02f, 0f), new Vector3(.2f, .16f, .2f), Vector3.zero, steel);
        Part(f.Head, PrimitiveType.Sphere, "Helmet", new Vector3(0f, .19f, -.02f), new Vector3(.31f, .31f, .31f), Vector3.zero, steel);
        Part(f.Head, PrimitiveType.Cube, "Visor", new Vector3(0f, .275f, .12f), new Vector3(.22f, .05f, .08f), new Vector3(-18f, 0f, 0f), trim);
        for (int i = 0; i < 5; i++)
            Part(f.Head, PrimitiveType.Sphere, "Plume", new Vector3(0f, .36f - i * i * .011f, .03f - i * .055f), new Vector3(.045f, .1f, .08f), Vector3.zero, plume);
        Part(f.Body, PrimitiveType.Cube, "Scabbard", new Vector3(-.23f, -.1f, -.05f), new Vector3(.035f, .5f, .06f), new Vector3(18f, 0f, 0f), leather);
        Part(f.Body, PrimitiveType.Cube, "Hilt", new Vector3(-.23f, .18f, .04f), new Vector3(.03f, .04f, .17f), new Vector3(18f, 0f, 0f), trim);
    }

    private static void Wynne(Figure f)
    {
        Material dress = Surface("WynneDress", new Color(.36f, .48f, .24f)), cloak = Surface("WynneCloak", new Color(.2f, .3f, .2f));
        Material hair = Surface("WynneHair", new Color(.55f, .24f, .1f)), basket = Surface("Basket", new Color(.55f, .38f, .2f));
        Material petal = Surface("WynneFlowers", new Color(.95f, .75f, .85f), 0f, .2f, .15f);
        Basics(f, dress, dress, Surface("Boots", new Color(.2f, .13f, .09f)), Surface("Boots", Color.black), Skin(new Color(.95f, .78f, .66f)));
        Part(f.Body, PrimitiveType.Cylinder, "Skirt", new Vector3(0f, -.15f, 0f), new Vector3(.43f, .23f, .38f), Vector3.zero, dress);
        Part(f.Body, PrimitiveType.Sphere, "Cloak", new Vector3(0f, .22f, -.09f), new Vector3(.52f, .82f, .3f), Vector3.zero, cloak);
        Part(f.Head, PrimitiveType.Sphere, "Hood", new Vector3(0f, .18f, -.045f), new Vector3(.34f, .37f, .32f), Vector3.zero, cloak);
        Part(f.Head, PrimitiveType.Sphere, "Fringe", new Vector3(0f, .265f, .07f), new Vector3(.24f, .1f, .16f), Vector3.zero, hair);
        Part(f.Head, PrimitiveType.Capsule, "Braid", new Vector3(.13f, .03f, .07f), new Vector3(.05f, .13f, .05f), new Vector3(0f, 0f, 8f), hair);
        Part(f.ArmL, PrimitiveType.Cylinder, "Basket", new Vector3(-.03f, -.48f, .08f), new Vector3(.2f, .06f, .16f), Vector3.zero, basket);
        for (int i = 0; i < 4; i++)
            Part(f.ArmL, PrimitiveType.Sphere, "Flower", new Vector3(-.08f + i * .033f, -.4f, .06f + (i % 2) * .045f), Vector3.one * .05f, Vector3.zero, petal);
    }

    private static void Pip(Figure f)
    {
        Material coat = Surface("PipCoat", new Color(.2f, .17f, .26f)), scarf = Surface("PipScarf", new Color(.86f, .5f, .16f));
        Material hat = Surface("PipHat", new Color(.12f, .1f, .13f)), hair = Surface("PipHair", new Color(.85f, .85f, .82f));
        Material brass = Surface("Brass", new Color(.83f, .6f, .22f), .8f, .6f), flame = Surface("LampFlame", new Color(1f, .72f, .28f), 0f, .2f, 2.5f);
        Basics(f, coat, coat, Surface("PipTrousers", new Color(.3f, .25f, .2f)), hat, Skin(new Color(.62f, .43f, .32f)));
        Part(f.Body, PrimitiveType.Cylinder, "Coat tails", new Vector3(0f, -.1f, 0f), new Vector3(.39f, .16f, .33f), Vector3.zero, coat);
        Part(f.Body, PrimitiveType.Cylinder, "Scarf", new Vector3(0f, .58f, .01f), new Vector3(.25f, .035f, .23f), Vector3.zero, scarf);
        Part(f.Body, PrimitiveType.Cube, "Scarf end", new Vector3(.08f, .42f, .155f), new Vector3(.07f, .28f, .025f), new Vector3(0f, 0f, 6f), scarf);
        Part(f.Head, PrimitiveType.Cylinder, "Brim", new Vector3(0f, .28f, 0f), new Vector3(.4f, .012f, .4f), Vector3.zero, hat);
        Part(f.Head, PrimitiveType.Cylinder, "Crown", new Vector3(0f, .38f, 0f), new Vector3(.24f, .1f, .24f), new Vector3(0f, 0f, 4f), hat);
        Part(f.Head, PrimitiveType.Sphere, "Hair L", new Vector3(-.125f, .17f, -.02f), new Vector3(.08f, .14f, .16f), Vector3.zero, hair);
        Part(f.Head, PrimitiveType.Sphere, "Hair R", new Vector3(.125f, .17f, -.02f), new Vector3(.08f, .14f, .16f), Vector3.zero, hair);
        Part(f.ArmR, PrimitiveType.Cylinder, "Lamp pole", new Vector3(.02f, -.1f, .09f), new Vector3(.022f, .72f, .022f), Vector3.zero, brass);
        Part(f.ArmR, PrimitiveType.Sphere, "Lamp", new Vector3(.02f, .66f, .09f), Vector3.one * .1f, Vector3.zero, flame);
        Part(f.ArmR, PrimitiveType.Cylinder, "Lamp cap", new Vector3(.02f, .72f, .09f), new Vector3(.11f, .012f, .11f), Vector3.zero, brass);
        var light = new GameObject("Lamp light").AddComponent<Light>();
        light.transform.SetParent(f.ArmR, false);
        light.transform.localPosition = new Vector3(.02f, .66f, .16f);
        light.type = LightType.Point;
        light.color = new Color(1f, .74f, .4f);
        light.intensity = 1.1f;
        light.range = 3f;
    }

    private static void Regular(Figure f)
    {
        Material tunic = Surface("RegularTunic", Color.white), cap = Surface("RegularCap", new Color(.36f, .28f, .2f));
        Basics(f, tunic, tunic, Surface("PipTrousers", new Color(.3f, .25f, .2f)), Surface("Boots", Color.black), Skin(new Color(.8f, .6f, .46f)));
        foreach (Renderer part in f.Root.GetComponentsInChildren<Renderer>())
            if (part.sharedMaterial == tunic) f.Tinted.Add(part);
        Part(f.Body, PrimitiveType.Cylinder, "Belt", new Vector3(0f, .05f, 0f), new Vector3(.38f, .025f, .3f), Vector3.zero, cap);
        Part(f.Head, PrimitiveType.Sphere, "Cap", new Vector3(0f, .27f, -.01f), new Vector3(.3f, .16f, .31f), Vector3.zero, cap);
    }

    private static void Basics(Figure f, Material torso, Material sleeve, Material leg, Material boot, Material skin)
    {
        Material eye = Surface("Eye", new Color(.06f, .05f, .05f), 0f, .8f);
        Part(f.Body, PrimitiveType.Capsule, "Torso", new Vector3(0f, .28f, 0f), new Vector3(.38f, .32f, .29f), Vector3.zero, torso);
        foreach (Transform arm in new[] { f.ArmL, f.ArmR })
        {
            Part(arm, PrimitiveType.Capsule, "Sleeve", new Vector3(0f, -.19f, 0f), new Vector3(.12f, .22f, .12f), Vector3.zero, sleeve);
            Part(arm, PrimitiveType.Sphere, "Hand", new Vector3(0f, -.43f, .01f), Vector3.one * .1f, Vector3.zero, skin);
        }
        foreach (Transform limb in new[] { f.LegL, f.LegR })
        {
            Part(limb, PrimitiveType.Capsule, "Leg", new Vector3(0f, -.28f, 0f), new Vector3(.15f, .3f, .15f), Vector3.zero, leg);
            Part(limb, PrimitiveType.Sphere, "Boot", new Vector3(0f, -.56f, .035f), new Vector3(.14f, .12f, .24f), Vector3.zero, boot);
        }
        Part(f.Head, PrimitiveType.Sphere, "Face", new Vector3(0f, .16f, .015f), new Vector3(.27f, .3f, .27f), Vector3.zero, skin);
        Part(f.Head, PrimitiveType.Sphere, "Eye L", new Vector3(-.055f, .18f, .138f), new Vector3(.032f, .042f, .02f), Vector3.zero, eye);
        Part(f.Head, PrimitiveType.Sphere, "Eye R", new Vector3(.055f, .18f, .138f), new Vector3(.032f, .042f, .02f), Vector3.zero, eye);
        Part(f.Head, PrimitiveType.Sphere, "Nose", new Vector3(0f, .135f, .15f), new Vector3(.045f, .05f, .05f), Vector3.zero, skin);
    }

    private static Transform Pivot(Transform parent, string name, Vector3 position)
    {
        Transform pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = position;
        return pivot;
    }

    private static void Part(Transform parent, PrimitiveType type, string name, Vector3 at, Vector3 scale, Vector3 euler, Material material) =>
        PotionContentBuilder.Part(parent, type, name, at, scale, euler, material);

    private static Material Skin(Color colour) => Surface("Skin" + ColorUtility.ToHtmlStringRGB(colour), colour);

    private static Material Surface(string name, Color colour, float metallic = 0f, float smoothness = .25f, float glow = 0f) =>
        PotionContentBuilder.Surface(folder + "/Materials", name, colour, metallic, smoothness, glow);
}
