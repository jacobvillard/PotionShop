using UnityEngine;

/// <summary>Small procedural effects shared by the worlds, the portal and the potion bottles.</summary>
internal static class WorldFx
{
    private static Material particle;

    /// <summary>Additive particle material, made once per session.</summary>
    internal static Material Particle
    {
        get
        {
            if (particle != null) return particle;
            particle = Object.Instantiate(Resources.Load<Material>("SoftParticle"));
            return particle;
        }
    }

    internal static bool FindGround(Vector3 from, float distance, out Vector3 point)
    {
        point = default;
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= nearest || hit.rigidbody != null || hit.collider is CharacterController) continue;
            nearest = hit.distance;
            point = hit.point;
        }
        return nearest < float.MaxValue;
    }

    internal static void Burst(Vector3 position, Color colour, int count = 24, float speed = 1.6f, float size = .05f)
    {
        ParticleSystem system = Make("Burst", null, colour, size, .6f);
        system.transform.position = position;
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
        main.gravityModifier = .25f;
        main.loop = false;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;
        system.Emit(count);
        Object.Destroy(system.gameObject, 1.5f);
    }

    internal static ParticleSystem Steam(Transform parent)
    {
        ParticleSystem system = Make("Steam", parent, new Color(1f, .85f, .75f, .25f), .45f, 1.3f);
        system.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = 2.2f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 10f;
        shape.radius = .08f;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 22f;
        system.Play();
        return system;
    }

    internal static ParticleSystem Make(string name, Transform parent, Color colour, float size, float life, Material material = null)
    {
        var system = new GameObject(name).AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (parent != null) system.transform.SetParent(parent, false);
        ParticleSystem.MainModule main = system.main;
        main.startColor = colour;
        main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .05f;
        ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material != null ? material : Particle;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return system;
    }

    /// <summary>A flat glowing circle on the ground.</summary>
    internal static GameObject Ring(Transform parent, Color colour, float radius = .55f, float width = .05f)
    {
        var line = new GameObject("Ring").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.transform.localPosition = Vector3.up * .05f;
        line.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        line.useWorldSpace = false;
        line.loop = true;
        line.alignment = LineAlignment.TransformZ;
        line.sharedMaterial = Particle;
        line.startColor = line.endColor = colour;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        const int points = 40;
        line.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float angle = i * Mathf.PI * 2f / points;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }
        return line.gameObject;
    }
}
