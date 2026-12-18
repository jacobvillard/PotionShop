using System;
using System.Collections.Generic;
using UnityEngine;

public enum PotionEffect
{
    None, Cleanse, Strength, Poison, Speed, Levitation, Jump, FeatherFall, Dash, Teleport, PhaseWalk,
    Shrink, Grow, Invisibility, NightVision, Clarity, Luck, Confusion, Glow, Sleep
}

public enum PotionMotionStyle { Still, Hop, Run, Hover }

public enum PotionFx { Bubbles, Sparkles, Mist, Embers, Motes, Streaks, Orbit, Hearts }

public sealed class PotionLook
{
    public string Recipe, Shader, Taste;
    public Color A, B, C;
    public PotionFx Fx;
    public PotionMotionStyle Motion;
    public PotionEffect Effect;
    /// <summary>Zero for effects that happen at once.</summary>
    public float Seconds;

    public bool IsDrinkable => Effect != PotionEffect.None;
    public string AssetName => Recipe.Replace(" ", string.Empty);
}

/// <summary>
/// One row per recipe: its colours, particles, movement and what drinking it does.
/// After changing a look, run Tools > Potion Shop > Rebuild Potion Prefabs.
/// </summary>
public static class PotionCatalog
{
    private static readonly Dictionary<string, PotionLook> Looks =
        new Dictionary<string, PotionLook>(StringComparer.OrdinalIgnoreCase);

    public static IEnumerable<PotionLook> All => Looks.Values;

    public static PotionLook Find(string recipe) =>
        recipe != null && Looks.TryGetValue(recipe, out PotionLook look) ? look : null;

    static PotionCatalog()
    {
        // Restoration
        Add("Health", "HealthPulse", "8F0012", "E0142B", "FFD0C8", PotionFx.Sparkles).Drink(PotionEffect.Cleanse, 0, "Warm, like soup. Whatever ailed you is gone.");
        Add("Regeneration", "RegenerationVines", "0B3D1E", "2FA84F", "C8FF8A", PotionFx.Motes);
        Add("Rejuvenation", "RejuvenationBloom", "B33A6B", "FF9EC2", "FFF3C4", PotionFx.Sparkles);
        Add("Antidote", "AntidoteFilter", "4C5A1E", "7FD6A4", "F2FFE8", PotionFx.Bubbles).Drink(PotionEffect.Cleanse, 0, "Bitter, then very clean.");
        Add("Strength", "StrengthEmber", "5A1408", "C4401A", "FFC247", PotionFx.Embers).Drink(PotionEffect.Strength, 60, "Your arms feel like somebody else's. Somebody large.");
        Add("Poison", "PoisonBubbles", "1E3B0A", "7DB51E", "D8FF4A", PotionFx.Bubbles).Drink(PotionEffect.Poison, 15, "You knew what it was, and you drank it.");
        Add("Resurrection", "ResurrectionFeather", "7A1E05", "FF7A1A", "FFF0A0", PotionFx.Embers);

        // Movement
        Add("Speed", "SpeedStreaks", "0B6FA8", "35D0F2", "FFFFFF", PotionFx.Streaks, PotionMotionStyle.Run).Drink(PotionEffect.Speed, 30, "Your feet leave without you.");
        Add("Levitation", "LevitationMist", "6C7FC9", "C9D6FF", "FFFFFF", PotionFx.Mist, PotionMotionStyle.Hover).Drink(PotionEffect.Levitation, 20, "The floor loses interest in you. Hold Space to rise.");
        Add("Jump", "JumpSpring", "2C8C2A", "A6E34A", "FFFBC2", PotionFx.Bubbles, PotionMotionStyle.Hop).Drink(PotionEffect.Jump, 45, "Your knees are full of ideas. Press Space to jump.");
        Add("Feather Fall", "FeatherDrift", "B9C7D6", "F4F7FB", "FFE9B8", PotionFx.Mist).Drink(PotionEffect.FeatherFall, 45, "You weigh about as much as a thought. Press Space to drift.");
        Add("Dash", "DashBolt", "A83A00", "FF8A1F", "FFF2B0", PotionFx.Streaks).Drink(PotionEffect.Dash, 30, "Everything is suddenly nearer. Press Left Shift to dash.");
        Add("Teleport", "TeleportRift", "2A0B57", "8C3BE0", "5CF5E6", PotionFx.Orbit).Drink(PotionEffect.Teleport, 0, "You were there. Now you are here.");
        Add("Phase Walk", "PhaseGhost", "2F5E6B", "8FD6D2", "E4FFFB", PotionFx.Mist).Drink(PotionEffect.PhaseWalk, 10, "Walls become a suggestion.");

        // Transformation. Gender Change keeps its authored material, so it has no generated shader.
        Add("Gender Change", null, "5BCEFA", "F5A9B8", "FFFFFF", PotionFx.Sparkles);
        Add("Elixir of Therianthropy", "TherianFur", "C9812F", "3A1D0A", "F6D08A", PotionFx.Motes);
        Add("Miniaturisation", "MiniatureZoom", "1B6E66", "58D6B8", "F3FFC9", PotionFx.Motes).Drink(PotionEffect.Shrink, 40, "The shop has become a great deal larger.");
        Add("Shapeshift", "ShapeshiftMorph", "7A1F6E", "2E8FA8", "F2B632", PotionFx.Bubbles);
        Add("Gigantism", "GiantStone", "6B5B4A", "E08A2E", "FFE19A", PotionFx.Embers).Drink(PotionEffect.Grow, 40, "Mind the beams.");
        Add("Invisibility", "InvisibleShimmer", "A9BCC4", "D5E3E8", "FFFFFF", PotionFx.Mist).Drink(PotionEffect.Invisibility, 40, "You look down and find nobody there.");
        Add("Disguise", "DisguiseCheck", "8C1B2F", "1F2A44", "E9C46A", PotionFx.Orbit);

        // Perception
        Add("Night Vision", "NightIris", "0A2414", "3BD16F", "E8FF6B", PotionFx.Motes).Drink(PotionEffect.NightVision, 60, "The dark opens its curtains.");
        Add("Clarity", "ClarityCaustics", "3E93B5", "A8E6F0", "FFFFFF", PotionFx.Bubbles).Drink(PotionEffect.Clarity, 60, "Every edge is sharp. Your hands are steady.");
        Add("Truth Sight", "TruthSightRays", "8A6A14", "F2C53D", "FFFDE0", PotionFx.Sparkles);
        Add("Dream Sight", "DreamClouds", "5B4B9A", "E3A5D8", "FFF6D6", PotionFx.Mist);
        Add("Foresight", "ForesightClock", "14294F", "3C6FC2", "FFD77A", PotionFx.Orbit);
        Add("Spirit Sight", "SpiritWisps", "0E2F3A", "4FC4C0", "DFFFF6", PotionFx.Mist);
        Add("Echo Sense", "EchoRings", "101C3A", "2F7FD1", "A6F0FF", PotionFx.Orbit);

        // Elemental & Arcane
        Add("Mana Restoration", "ManaFlow", "101A6B", "3D6BFF", "B6E8FF", PotionFx.Motes);
        Add("Summoning", "SummoningRunes", "2B0A33", "7A1FA0", "FF8A5C", PotionFx.Orbit);
        Add("Frost", "FrostCrystals", "4A9CCB", "BFE8F7", "FFFFFF", PotionFx.Mist);
        Add("Magic Ward", "WardHex", "123A6B", "3FA0E8", "D6F4FF", PotionFx.Orbit);
        Add("Fire Breath", "FireRoar", "6B0F00", "F04A0A", "FFD84A", PotionFx.Embers);
        Add("Lightning", "LightningArcs", "1B1650", "5B4BD1", "F5F2FF", PotionFx.Streaks);
        Add("Duplication", "DuplicationMirror", "0F5A5A", "E85D9E", "FFFFFF", PotionFx.Orbit);

        // Mischief & Utility
        Add("Luck", "LuckClover", "14692F", "E8B923", "FFF7C2", PotionFx.Sparkles).Drink(PotionEffect.Luck, 0, "Somewhere, a coin lands on its edge. Your next customer will be generous.");
        Add("Love", "LoveHearts", "B0123F", "FF7FA3", "FFE3EA", PotionFx.Hearts);
        Add("Confusion", "ConfusionSpiral", "D13B8A", "2FBF9F", "FFF06B", PotionFx.Orbit).Drink(PotionEffect.Confusion, 20, "Left is the new right.");
        Add("Content", "ContentWaves", "C7653A", "F4B26B", "FFE8C4", PotionFx.Motes);
        Add("Glow", "GlowLantern", "B86A00", "FFC63A", "FFFCE0", PotionFx.Motes).Drink(PotionEffect.Glow, 90, "You are the lamp now.");
        Add("Sleep", "SleepTide", "1A1440", "4A3F8C", "E6DEFF", PotionFx.Mist).Drink(PotionEffect.Sleep, 0, "You wake some time later. Something has grown on the rack.");
        Add("Death", "DeathVeins", "120A14", "7A1230", "C9FF5A", PotionFx.Mist);
    }

    private static PotionLook Add(string recipe, string shader, string a, string b, string c, PotionFx fx,
        PotionMotionStyle motion = PotionMotionStyle.Still)
    {
        var look = new PotionLook { Recipe = recipe, Shader = shader, A = Hex(a), B = Hex(b), C = Hex(c), Fx = fx, Motion = motion };
        Looks.Add(recipe, look);
        return look;
    }

    private static void Drink(this PotionLook look, PotionEffect effect, float seconds, string taste)
    {
        look.Effect = effect;
        look.Seconds = seconds;
        look.Taste = taste;
    }

    private static Color Hex(string value) =>
        ColorUtility.TryParseHtmlString("#" + value, out Color colour) ? colour : Color.magenta;
}
