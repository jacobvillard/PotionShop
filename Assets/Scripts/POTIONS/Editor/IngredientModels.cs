using UnityEditor;
using UnityEngine;

/// <summary>Simple starting shapes for the rare ingredients, about eight centimetres across. Replace them freely.</summary>
internal static class IngredientModels
{
    internal static void Build(Transform root, string species, string folder)
    {
        Material Make(string part, Color colour, float glow = 0f) =>
            PotionContentBuilder.Surface(folder, $"{species}-{part}", colour, 0f, .35f, glow);
        void Add(PrimitiveType type, string name, Vector3 at, Vector3 scale, Vector3 euler, Material material) =>
            PotionContentBuilder.Part(root, type, name, at, scale, euler, material);

        Material stem = Make("stem", new Color(.22f, .36f, .14f));
        switch (species)
        {
            case "silverleaf": Leaves(Add, Make("leaf", new Color(.78f, .85f, .88f), .12f), stem, 5, 55f, .034f, .016f); break;
            case "swiftmint": Leaves(Add, Make("leaf", new Color(.24f, .8f, .5f)), stem, 7, 35f, .026f, .019f); break;
            case "moonflower": Petals(Add, Make("petal", new Color(.78f, .8f, 1f), .35f), Make("core", new Color(1f, .97f, .75f), .9f), 6, 25f); break;
            case "mirror-orchid": Petals(Add, Make("petal", new Color(.86f, .62f, .9f), .15f), Make("core", new Color(.7f, .95f, 1f), .7f), 5, 5f); break;
            case "sunpetal": Petals(Add, Make("petal", new Color(1f, .66f, .12f), .35f), Make("core", new Color(.45f, .2f, .06f)), 10, 12f); break;
            case "starbloom": Petals(Add, Make("petal", new Color(.3f, .42f, 1f), .5f), Make("core", new Color(1f, 1f, 1f), 1.4f), 5, 40f); break;
            case "emberroot": Roots(Add, Make("root", new Color(.42f, .14f, .07f)), Make("tip", new Color(1f, .38f, .06f), 1.5f)); break;
            case "frostroot": Roots(Add, Make("root", new Color(.58f, .76f, .86f)), Make("tip", new Color(.85f, .97f, 1f), .8f)); break;
            case "nightshade":
                Leaves(Add, Make("leaf", new Color(.14f, .24f, .13f)), stem, 4, 20f, .032f, .02f);
                Material berry = Make("berry", new Color(.2f, .05f, .28f), .1f);
                Add(PrimitiveType.Sphere, "Berry", new Vector3(.01f, .012f, .006f), Vector3.one * .022f, Vector3.zero, berry);
                Add(PrimitiveType.Sphere, "Berry", new Vector3(-.013f, .01f, .004f), Vector3.one * .019f, Vector3.zero, berry);
                Add(PrimitiveType.Sphere, "Berry", new Vector3(.001f, .011f, -.016f), Vector3.one * .02f, Vector3.zero, berry);
                break;
            case "cloudmoss":
                Material puff = Make("puff", new Color(.8f, .9f, .86f), .12f);
                for (int i = 0; i < 7; i++)
                {
                    float angle = i * 51.4f;
                    Vector3 at = i == 6 ? Vector3.up * .012f : Quaternion.Euler(0f, angle, 0f) * Vector3.forward * .022f;
                    Add(PrimitiveType.Sphere, "Puff", at, Vector3.one * (i == 6 ? .04f : .03f), Vector3.zero, puff);
                }
                break;
            case "glowcap-mushroom":
                Material stalk = Make("stalk", new Color(.86f, .82f, .7f)), cap = Make("cap", new Color(.2f, .9f, .75f), 1.1f);
                foreach (Vector3 cluster in new[] { new Vector3(0f, 1f, 0f), new Vector3(.022f, .7f, .01f), new Vector3(-.018f, .6f, .014f) })
                {
                    float size = cluster.y;
                    var at = new Vector3(cluster.x, 0f, cluster.z);
                    Add(PrimitiveType.Cylinder, "Stalk", at + Vector3.up * (-.028f + .018f * size), new Vector3(.011f, .018f, .011f) * size, Vector3.zero, stalk);
                    Add(PrimitiveType.Sphere, "Cap", at + Vector3.up * (-.028f + .038f * size), new Vector3(.036f, .023f, .036f) * size, Vector3.zero, cap);
                }
                break;
        }
    }

    private delegate void Adder(PrimitiveType type, string name, Vector3 at, Vector3 scale, Vector3 euler, Material material);

    private static void Leaves(Adder add, Material leaf, Material stem, int count, float lift, float length, float width)
    {
        add(PrimitiveType.Cylinder, "Stem", Vector3.zero, new Vector3(.005f, .026f, .005f), Vector3.zero, stem);
        for (int i = 0; i < count; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 137.5f, 0f);
            Vector3 at = turn * new Vector3(0f, 0f, length * .5f) + Vector3.up * (-.018f + .042f * i / count);
            add(PrimitiveType.Sphere, "Leaf", at, new Vector3(width, .003f, length), (turn * Quaternion.Euler(-lift * .6f, 0f, 0f)).eulerAngles, leaf);
        }
    }

    private static void Petals(Adder add, Material petal, Material core, int count, float lift)
    {
        add(PrimitiveType.Sphere, "Core", Vector3.up * .003f, new Vector3(.02f, .014f, .02f), Vector3.zero, core);
        for (int i = 0; i < count; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 360f / count, 0f) * Quaternion.Euler(-lift, 0f, 0f);
            add(PrimitiveType.Sphere, "Petal", turn * Vector3.forward * .024f, new Vector3(.1f / count + .006f, .004f, .034f), turn.eulerAngles, petal);
        }
    }

    private static void Roots(Adder add, Material root, Material tip)
    {
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 97f, 0f) * Quaternion.Euler(62f + i * 9f, 0f, 0f);
            Vector3 along = turn * Vector3.up;
            add(PrimitiveType.Capsule, "Root", along * .012f, new Vector3(.013f, .02f, .013f), turn.eulerAngles, root);
            add(PrimitiveType.Sphere, "Tip", along * .034f, new Vector3(.011f, .011f, .011f), Vector3.zero, tip);
        }
    }
}
