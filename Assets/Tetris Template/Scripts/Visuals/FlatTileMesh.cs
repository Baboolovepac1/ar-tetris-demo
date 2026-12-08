using UnityEngine;

// Flat square block for the 2D look: a centre face and four bevel strips shaded by vertex colour.
public static class FlatTileMesh
{
    private const float Size = 0.94f;
    private const float Bevel = 0.13f;
    private const float Z = -0.05f; // just in front of the grid cells

    private static Mesh cached;

    public static Mesh Shared
    {
        get
        {
            if (cached == null)
                cached = Build();
            return cached;
        }
    }

    private static Mesh Build()
    {
        float o = Size * 0.5f, i = o - Bevel;
        Vector3 P(float x, float y) => new Vector3(x, y, Z);
        var vertices = new[]
        {
            // centre
            P(-i, -i), P(-i, i), P(i, i), P(i, -i),
            // top, right, bottom, left strips (outer pair then inner pair)
            P(-o, o), P(o, o), P(i, i), P(-i, i),
            P(o, o), P(o, -o), P(i, -i), P(i, i),
            P(o, -o), P(-o, -o), P(-i, -i), P(i, -i),
            P(-o, -o), P(-o, o), P(-i, i), P(-i, -i),
        };
        Color Shade(float v) => new Color(v, v, v, 1f);
        Color centre = Shade(0.86f), top = Shade(1f), right = Shade(0.68f), bottom = Shade(0.56f), left = Shade(0.8f);
        var colors = new[]
        {
            centre, centre, centre, centre,
            top, top, top, top,
            right, right, right, right,
            bottom, bottom, bottom, bottom,
            left, left, left, left,
        };
        var triangles = new int[30];
        for (int q = 0; q < 5; q++)
        {
            int v = q * 4, t = q * 6;
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
        }

        var mesh = new Mesh { name = "FlatTile", vertices = vertices, colors = colors, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
