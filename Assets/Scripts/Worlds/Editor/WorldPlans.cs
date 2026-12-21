using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>What each world looks like and where its ingredients grow. Places are x and z in metres from the middle.</summary>
internal static partial class WorldBuilder
{
    private static IEnumerable<Plan> Plans()
    {
        yield return new Plan
        {
            Id = "meadow", Portal = "blue", Dress = DressMeadow,
            Ground = Hex("6FA84A"), GroundAlt = Hex("8FC25A"), Cliff = Hex("8A6B4A"),
            Top = Hex("4C9BE0"), Horizon = Hex("DDF2FA"), Below = Hex("BFE3F2"), Orb = Hex("FFF1C9"), Clouds = .85f,
            Sun = Hex("FFF0CF"), SunPower = 1.25f, SunAngle = new Vector3(48f, -35f, 0f),
            Ambient = Hex("8FA6B8"), Fog = Hex("CFEAF5"), FogDensity = .008f, Hills = .7f
        };
        yield return new Plan
        {
            Id = "cairn", Portal = "red", Dress = DressCairn,
            Ground = Hex("4A3B3A"), GroundAlt = Hex("5C4843"), Cliff = Hex("33292C"),
            Top = Hex("2B1B2E"), Horizon = Hex("E0763A"), Below = Hex("8A2E14"), Orb = Hex("FFB060"), Clouds = .25f, Stars = .25f, OrbSize = .992f,
            Sun = Hex("FFB37A"), SunPower = 1f, SunAngle = new Vector3(24f, 150f, 0f),
            Ambient = Hex("6E5560"), Fog = Hex("9A4A2C"), FogDensity = .014f, Hills = .55f
        };
        yield return new Plan
        {
            Id = "marsh", Portal = "green", Dress = DressMarsh,
            Ground = Hex("2F4A3C"), GroundAlt = Hex("3F5C40"), Cliff = Hex("2A3330"),
            Top = Hex("0B1830"), Horizon = Hex("2E5C63"), Below = Hex("12262B"), Orb = Hex("DDE8FF"), Clouds = .3f, Stars = .9f, OrbSize = .9965f,
            Sun = Hex("9FBDF0"), SunPower = .75f, SunAngle = new Vector3(42f, 40f, 0f),
            Ambient = Hex("3C5560"), Fog = Hex("27484C"), FogDensity = .03f, Hills = .3f,
            Hollows = new[] { new Vector4(6f, 3f, 3f, .7f), new Vector4(-7f, 6f, 2.6f, .7f), new Vector4(-4f, -5f, 2f, .6f) }
        };
        yield return new Plan
        {
            Id = "glade", Portal = "yellow", Dress = DressGlade,
            Ground = Hex("4A4480"), GroundAlt = Hex("5F559C"), Cliff = Hex("352E5C"),
            Top = Hex("0A0824"), Horizon = Hex("6A3F9E"), Below = Hex("1B1240"), Orb = Hex("F2E6FF"), Clouds = .25f, Stars = 1f, OrbSize = .994f,
            Sun = Hex("C7B4FF"), SunPower = .9f, SunAngle = new Vector3(50f, -20f, 0f),
            Ambient = Hex("5C538C"), Fog = Hex("3C2C70"), FogDensity = .015f, Hills = .35f,
            Hollows = new[]
            {
                new Vector4(-6f, -1f, 2.2f, .5f), new Vector4(6.5f, 0f, 2.4f, .5f), new Vector4(0f, 6.5f, 2.6f, .5f),
                new Vector4(-8f, 7f, 1.9f, .5f), new Vector4(8f, 8.5f, 1.9f, .5f)
            }
        };
    }

    private static void DressMeadow(World world)
    {
        float[] sunny = { -8, 1, 7, 4, 0, 9, -5, -5, 9, -4 };
        world.Grow("silverleaf", 2, WildHabit.Lit, world.Spots(sunny));
        world.Grow("swiftmint", 3, WildHabit.Runs, world.Spots(-4, 4, 5, -1, 3, 8, -9, 6, 1, 1));
        world.Grow("cloudmoss", 3, WildHabit.Drifts, world.Spots(-6, 9, 8, 8, -10, -3, 5, -6, 0, 5));
        world.WanderingLight = Wanderer(world, world.Spots(sunny), 0f, 2.6f, 4f);
        SunBeam(world.WanderingLight, world.LightRadius, Hex("FFF2B8"));

        Color bark = Hex("7A5A3C"), leaf = Hex("5DA046"), blossom = Hex("F0B8CC");
        foreach (Vector3 at in world.Scatter(9, 2.4f, 9f))
        {
            float size = world.Range(.8f, 1.3f);
            world.Props.Tube(at + Vector3.down * .3f, at + Vector3.up * (2f * size), .2f * size, .12f * size, 6, bark);
            Color crown = world.Range(0f, 1f) > .7f ? blossom : leaf;
            for (int i = 0; i < 4; i++)
                world.Plants.Blob(at + new Vector3(world.Range(-.6f, .6f), 2.3f + world.Range(0f, .9f), world.Range(-.6f, .6f)) * size,
                    Vector3.one * (.85f * size), crown, .16f, 0f, .25f);
        }
        foreach (Vector3 at in world.Scatter(12, 1.2f))
            world.Props.Blob(at, new Vector3(.4f, .28f, .35f) * world.Range(.6f, 1.5f), Hex("A9A79E"));
        foreach (Vector3 at in world.Scatter(420, .35f))
            world.Plants.Grass(at, world.Range(.18f, .42f), Hex("7DB850"));
        Color[] petals = { Hex("FFFFFF"), Hex("FFD45C"), Hex("F59CC0"), Hex("A8B8FF") };
        foreach (Vector3 at in world.Scatter(110, .4f))
        {
            world.Plants.Tube(at, at + Vector3.up * .2f, .008f, .008f, 3, Hex("5C9440"));
            world.Plants.Blob(at + Vector3.up * .23f, new Vector3(.055f, .03f, .055f), petals[(int)world.Range(0f, 3.99f)], .1f, .1f);
        }
        // Clouds float beside the island, so it reads as a place in the sky.
        for (int i = 0; i < 14; i++)
        {
            float angle = i * 1.9f, distance = world.Range(24f, 42f);
            var at = new Vector3(Mathf.Cos(angle) * distance, world.Range(-7f, 5f), Mathf.Sin(angle) * distance);
            for (int puff = 0; puff < 4; puff++)
                world.Plants.Blob(at + new Vector3(puff * 1.8f - 2.7f, world.Range(-.4f, .6f), world.Range(-1f, 1f)), new Vector3(2f, 1.2f, 1.6f), Color.white, .12f, .25f);
        }
    }

    private static void DressCairn(World world)
    {
        GameObject mound = Cover("EmberMound", mesh =>
        {
            mesh.Blob(Vector3.up * .05f, new Vector3(.42f, .3f, .42f), Hex("5A4038"), .2f);
            mesh.Blob(Vector3.up * .22f, new Vector3(.12f, .1f, .12f), Hex("FF6A1E"), .2f, 1.6f);
        });
        GameObject ice = Cover("IceBlock", mesh =>
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 side = LowPolyMesh.Spoke(i, 5) * .14f;
                mesh.Tube(side, side * 1.6f + Vector3.up * mesh.Range(.35f, .65f), .16f, 0f, 5, Hex("B8E6FA"), .25f);
            }
        });
        world.Grow("emberroot", 3, WildHabit.Steaming, world.Spots(-7, -2, -9, 4, -3, 2, -5, 8, 1, -3), mound, 2);
        world.Grow("frostroot", 2, WildHabit.Buried, world.Spots(8, 1, 10, 5, 5, 8, 10, -4), ice, 3);

        // Five stones lead out to the sunpetal ledge. The player cannot jump, so when they are up the shore, the stones
        // and the ledge have to meet with no gap and no step. Every other stone dips together, half a beat apart from
        // the rest, so two neighbours are never under at once and there is always a stone to wait on.
        float level = world.On(CliffSpot.x, CliffSpot.y).y;
        Mesh stone = MeshOf("SteppingStone", mesh =>
        {
            mesh.Tube(Vector3.down * 1.2f, Vector3.zero, .6f, 1.16f, 8, Hex("8A7068"));
        });
        const float firstStone = 15.2f, stride = 2.05f;
        for (int i = 0; i < 5; i++)
        {
            Transform step = Piece(world.Root, "Sinking stone", stone, new Vector3(Mathf.Sin(i * 1.4f) * .45f, level, firstStone + i * stride), true);
            var data = new SerializedObject(step.gameObject.AddComponent<SinkingStone>());
            data.FindProperty("offset").floatValue = i % 2 * 3.5f;
            data.FindProperty("upShare").floatValue = .83f;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        float ledge = firstStone + 4f * stride + 3.3f;
        world.Props.Tube(new Vector3(0f, level - 6f, ledge), new Vector3(0f, level, ledge), .6f, 2.4f, 10, Hex("4A3B3A"));
        world.Grow("sunpetal", 2, WildHabit.Still, new[]
        {
            new Vector3(-.9f, level, ledge + .4f), new Vector3(1f, level, ledge + .7f), new Vector3(.1f, level, ledge + 1.4f)
        });

        // Basalt on the warm side, ice on the cold side.
        foreach (Vector3 at in world.Scatter(26, 1.5f, 5f))
        {
            bool cold = at.x > 4f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 foot = at + new Vector3(world.Range(-.5f, .5f), -.3f, world.Range(-.5f, .5f));
                if (cold) world.Props.Tube(foot, foot + new Vector3(world.Range(-.3f, .3f), world.Range(.8f, 2.4f), world.Range(-.3f, .3f)), .25f, 0f, 5, Hex("A6DDF5"), .2f);
                else world.Props.Tube(foot, foot + Vector3.up * world.Range(.6f, 2.2f), .32f, .3f, 6, Hex("3A3034"));
            }
        }
        foreach (Vector3 at in world.Scatter(50, .5f).Where(at => at.x < 3f))
        {
            Vector3 along = Quaternion.Euler(0f, world.Range(0f, 360f), 0f) * Vector3.forward * world.Range(.3f, .9f);
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized * .05f, lift = Vector3.up * .03f;
            Vector3 far = world.On(at.x + along.x, at.z + along.z);
            world.Plants.Triangle(at - side + lift, far + lift, at + side + lift, Hex("FF5A14"), 2.2f);
        }
        Lamp(world.Root, world.On(-6f, 2f, 1.2f), Hex("FF7A2E"), 3f, 9f);
        Lamp(world.Root, world.On(8f, 3f, 1.4f), Hex("8FD8FF"), 2.2f, 9f);
        // A glowing sea far below.
        world.Plants.Tube(Vector3.down * 14.2f, Vector3.down * 14f, 60f, 60f, 24, Hex("E04A12"), 1.1f);
    }

    private static void DressMarsh(World world)
    {
        GameObject log = Cover("RottenLog", mesh =>
        {
            mesh.Tube(new Vector3(-.7f, .16f, 0f), new Vector3(.7f, .19f, .05f), .19f, .16f, 8, Hex("5A4634"));
            for (int i = 0; i < 4; i++) mesh.Blob(new Vector3(-.45f + i * .3f, .33f, .02f), new Vector3(.17f, .05f, .12f), Hex("5E8A4A"));
        });
        float[] moonlit = { -2, 2, 3, 8, -10, 1, 9, -3, -1, 11, 2, -4 };
        world.Grow("moonflower", 4, WildHabit.Lit, world.Spots(moonlit));
        world.Grow("nightshade", 3, WildHabit.Buried, world.Spots(-9, -4, 10, 6, -3, 9, 6, -6, 1, 5), log);
        world.Grow("glowcap-mushroom", 3, WildHabit.Still, world.Spots(-11, 5, 7, 9, 11, 1, -7, -8, 2, 1, -3, 5));
        world.LightRadius = 2.8f;
        world.WanderingLight = Wanderer(world, world.Spots(moonlit), .18f, 2f, 4.5f);
        Wisp(world.WanderingLight, Hex("BFE0FF"));

        foreach (Vector4 hollow in world.Plan.Hollows) Water(world, hollow, Hex("1E4A4A"), .72f);
        Color wood = Hex("3A332E");
        foreach (Vector3 at in world.Scatter(13, 1.8f, 5f))
        {
            // Bare, leaning trees with hanging moss.
            Vector3 lean = new Vector3(world.Range(-.6f, .6f), 0f, world.Range(-.6f, .6f));
            Vector3 fork = at + lean * .6f + Vector3.up * world.Range(1.5f, 2.4f);
            world.Props.Tube(at + Vector3.down * .3f, fork, .24f, .13f, 6, wood);
            for (int i = 0; i < 4; i++)
            {
                Vector3 tip = fork + Quaternion.Euler(0f, i * 90f + world.Range(-30f, 30f), 0f) * new Vector3(0f, world.Range(.3f, 1.1f), world.Range(.7f, 1.3f));
                world.Props.Tube(fork, tip, .1f, .02f, 5, wood);
                world.Plants.Triangle(tip + Vector3.left * .12f, tip + Vector3.down * world.Range(.5f, 1.1f), tip + Vector3.right * .12f, Hex("4F7050"), 0f, 0f, .6f, 0f);
            }
        }
        foreach (Vector3 at in world.Scatter(9, 1.6f, 4f))
        {
            float size = world.Range(.5f, 1.4f);
            world.Props.Tube(at + Vector3.down * .1f, at + Vector3.up * size, .09f * size, .06f * size, 6, Hex("B8C4A8"), .15f);
            world.Props.Blob(at + Vector3.up * size, new Vector3(.42f, .2f, .42f) * size, Hex("3FBFA8"), .08f, .55f);
        }
        foreach (Vector3 at in world.Scatter(260, .35f)) world.Plants.Grass(at, world.Range(.25f, .6f), Hex("4A7050"));
        Lamp(world.Root, world.On(5f, 6f, 1.5f), Hex("5FE0C0"), 1.6f, 8f);
        Lamp(world.Root, world.On(-7f, 3f, 1.5f), Hex("5FE0C0"), 1.6f, 8f);
    }

    private static void DressGlade(World world)
    {
        world.Grow("mirror-orchid", 4, WildHabit.Mirrored,
            world.Plan.Hollows.Select(hollow => new Vector3(hollow.x, WaterLevel(world.Plan, hollow), hollow.y)).ToArray());
        world.Grow("starbloom", 4, WildHabit.Falls, world.Spots(-2, 1, 3, 3, -4, 4, 3.5f, -5, -11, 3, 11, 4));
        foreach (Vector4 hollow in world.Plan.Hollows) Water(world, hollow, Hex("8FA8F0"), .42f);

        foreach (Vector3 at in world.Scatter(20, 1.6f, 5f))
        {
            Color crystal = world.Range(0f, 1f) > .5f ? Hex("B58CFF") : Hex("7FC8FF");
            for (int i = 0; i < 4; i++)
            {
                Vector3 foot = at + new Vector3(world.Range(-.3f, .3f), -.2f, world.Range(-.3f, .3f));
                Vector3 tip = foot + new Vector3(world.Range(-.7f, .7f), world.Range(.7f, 2.6f), world.Range(-.7f, .7f));
                Vector3 shoulder = Vector3.Lerp(foot, tip, .8f);
                world.Props.Tube(foot, shoulder, .14f, .17f, 6, crystal, .35f);
                world.Props.Tube(shoulder, tip, .17f, 0f, 6, crystal, .5f);
            }
        }
        foreach (Vector3 at in world.Scatter(280, .35f)) world.Plants.Grass(at, world.Range(.15f, .35f), Hex("8A7CD0"));
        foreach (Vector3 at in world.Scatter(60, .4f)) world.Plants.Blob(at + Vector3.up * .12f, Vector3.one * .035f, Hex("FFE7A8"), .1f, 1.6f);
        // Small broken islands hang around the glade.
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 2.2f, distance = world.Range(22f, 36f), size = world.Range(1f, 2.6f);
            var at = new Vector3(Mathf.Cos(angle) * distance, world.Range(-4f, 8f), Mathf.Sin(angle) * distance);
            world.Plants.Tube(at + Vector3.down * (2.2f * size), at, 0f, size, 7, world.Plan.Cliff);
            world.Plants.Tube(at, at + Vector3.up * .15f, size, size * .9f, 7, world.Plan.GroundAlt);
        }
        Lamp(world.Root, world.On(-5f, 4f, 1.8f), Hex("B090FF"), 2f, 9f);
        Lamp(world.Root, world.On(6f, 5f, 1.8f), Hex("7FC8FF"), 2f, 9f);
    }
}
