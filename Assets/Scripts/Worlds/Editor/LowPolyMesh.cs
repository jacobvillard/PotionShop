using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

/// <summary>Collects flat shaded, vertex coloured triangles. Colour alpha is wind, uv.x is glow.</summary>
internal sealed class LowPolyMesh
{
    private static readonly (Vector3[] Points, int[] Faces) Sphere = BuildSphere();

    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colours = new List<Color>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly Random random;

    internal LowPolyMesh(int seed) => random = new Random(seed);

    internal float Range(float from, float to) => from + (float)random.NextDouble() * (to - from);

    internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colour, float glow = 0f, float windA = 0f, float windB = 0f, float windC = 0f)
    {
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        colours.Add(new Color(colour.r, colour.g, colour.b, windA));
        colours.Add(new Color(colour.r, colour.g, colour.b, windB));
        colours.Add(new Color(colour.r, colour.g, colour.b, windC));
        for (int i = 0; i < 3; i++) uvs.Add(new Vector2(glow, 0f));
    }

    internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float glow = 0f)
    {
        Triangle(a, b, c, colour, glow);
        Triangle(a, c, d, colour, glow);
    }

    /// <summary>A lumpy ball for rocks, leaves, clouds and mounds.</summary>
    internal void Blob(Vector3 centre, Vector3 radii, Color colour, float lumps = .18f, float glow = 0f, float wind = 0f)
    {
        var points = new Vector3[Sphere.Points.Length];
        for (int i = 0; i < points.Length; i++)
            points[i] = centre + Vector3.Scale(Sphere.Points[i] * (1f + Range(-lumps, lumps)), radii);
        for (int i = 0; i < Sphere.Faces.Length; i += 3)
            Triangle(points[Sphere.Faces[i]], points[Sphere.Faces[i + 1]], points[Sphere.Faces[i + 2]], Vary(colour, .06f), glow, wind, wind, wind);
    }

    internal void Tube(Vector3 from, Vector3 to, float startRadius, float endRadius, int sides, Color colour, float glow = 0f)
    {
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, to - from);
        for (int i = 0; i < sides; i++)
        {
            Vector3 left = turn * Spoke(i, sides), right = turn * Spoke(i + 1, sides);
            Color side = Vary(colour, .05f);
            Quad(from + left * startRadius, from + right * startRadius, to + right * endRadius, to + left * endRadius, side, glow);
            if (endRadius > 0f) Triangle(to, to + left * endRadius, to + right * endRadius, side, glow);
        }
    }

    internal void Grass(Vector3 at, float height, Color colour)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector3 lean = Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, lean) * .035f;
            Vector3 foot = at + lean * Range(0f, .08f);
            Triangle(foot - side, foot + lean * (height * .35f) + Vector3.up * (height * Range(.7f, 1.1f)), foot + side, Vary(colour, .08f), 0f, 0f, 1f, 0f);
        }
    }

    internal Color Vary(Color colour, float amount)
    {
        float shift = 1f + Range(-amount, amount);
        return new Color(colour.r * shift, colour.g * shift, colour.b * shift, colour.a);
    }

    internal Mesh ToMesh(string name)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colours);
        mesh.SetUVs(0, uvs);
        var indices = new int[vertices.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A point on the unit circle. Higher indices turn clockwise seen from above.</summary>
    internal static Vector3 Spoke(int index, int sides)
    {
        float angle = index * Mathf.PI * 2f / sides;
        return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
    }

    private static (Vector3[], int[]) BuildSphere()
    {
        const int rings = 5, sides = 8;
        var points = new List<Vector3> { Vector3.up };
        for (int ring = 1; ring < rings; ring++)
        {
            float fall = ring * Mathf.PI / rings;
            for (int side = 0; side < sides; side++)
                points.Add(Spoke(side, sides) * Mathf.Sin(fall) + Vector3.up * Mathf.Cos(fall));
        }
        points.Add(Vector3.down);
        var faces = new List<int>();
        int Index(int ring, int side) => 1 + (ring - 1) * sides + side % sides;
        for (int side = 0; side < sides; side++)
        {
            faces.AddRange(new[] { 0, Index(1, side), Index(1, side + 1) });
            faces.AddRange(new[] { points.Count - 1, Index(rings - 1, side + 1), Index(rings - 1, side) });
            for (int ring = 1; ring < rings - 1; ring++)
            {
                faces.AddRange(new[] { Index(ring, side), Index(ring + 1, side), Index(ring + 1, side + 1) });
                faces.AddRange(new[] { Index(ring, side), Index(ring + 1, side + 1), Index(ring, side + 1) });
            }
        }
        return (points.ToArray(), faces.ToArray());
    }
}
