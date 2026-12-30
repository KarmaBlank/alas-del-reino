// Traducido de features/planet/data/landmark_mesh_builder.dart.
#nullable disable
namespace Worldloom.Features.Planet.Data;


/// <summary>
/// Una malla de un punto de interés, en arreglos planos (cruza isolates
/// sin copias). [obstacles]: cápsulas para los choques (`Obstacle.stride`
/// números por forma), solo en los arcos.
/// </summary>
public partial class LandmarkMesh
{
    public const long Arch = 0;
    public const long Waterfall = 1;
    public const long Lake = 2;
    /// <summary>0 arco (material del terreno), 1 cascada, 2 lago.</summary>
    public readonly long Kind;
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly float[] Uvs;
    public readonly uint[] Indices;
    public readonly float[] Obstacles;

    public LandmarkMesh(long kind, float[] positions, float[] normals, float[] colors, float[] uvs, uint[] indices, float[] obstacles)
    {
        this.Kind = kind;
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Uvs = uvs;
        this.Indices = indices;
        this.Obstacles = obstacles;
    }

    /// <summary>
    /// Junta varias mallas del mismo material en una sola (un solo draw por
    /// pase, `presupuesto_fps`: «lo fijo, fusionado»). Sin cápsulas.
    /// </summary>
    public static LandmarkMesh Merge(long kind, DartList<LandmarkMesh> parts)
    {
        long verts = 0;
        long idx = 0;
        foreach (var m in parts)
        {
            verts += D.DivInt(m.Positions.Length, 3);
            idx += m.Indices.Length;
        }
        float[] pos = new float[verts * 3];
        float[] nor = new float[verts * 3];
        float[] col = new float[verts * 4];
        float[] uv = new float[verts * 2];
        uint[] ind = new uint[idx];
        long v = 0;
        long i = 0;
        foreach (var m in parts)
        {
            long n = D.DivInt(m.Positions.Length, 3);
            pos.SetRange(v * 3, (v + n) * 3, m.Positions);
            nor.SetRange(v * 3, (v + n) * 3, m.Normals);
            col.SetRange(v * 4, (v + n) * 4, m.Colors);
            uv.SetRange(v * 2, (v + n) * 2, m.Uvs);
            for (long k = 0; k < m.Indices.Length; k++)
            {
                ind[i + k] = (uint)((long)m.Indices[k] + v);
            }
            v += n;
            i += m.Indices.Length;
        }
        return new LandmarkMesh(kind: kind, positions: pos, normals: nor, colors: col, uvs: uv, indices: ind, obstacles: new float[0L]);
    }
}

/// <summary>
/// Arma las mallas de los puntos de interés que no son terreno
/// (`worldgen.md` §13.2–§13.3): arcos, cascadas y discos de agua de los
/// lagos de montaña. Corre en un isolate.
/// </summary>
public partial class LandmarkMeshBuilder
{
    public readonly TerrainSampler Sampler;
    public readonly double Radius;

    public LandmarkMeshBuilder(TerrainSampler sampler)
    {
        this.Sampler = sampler;
        this.Radius = sampler.Config.Radius;
    }

    /// <summary>Las mallas de un punto de interés (vacío si no tiene).</summary>
    public DartList<LandmarkMesh> Build(Landmark l)
    {
        return ((DartList<LandmarkMesh>)(l.Kind switch
        {
            var c1_ when c1_ == LandmarkKind.Arch => DartList<LandmarkMesh>.Of(new LandmarkMesh[] { _arch(l) }),
            var c2_ when c2_ == LandmarkKind.Waterfall => DartList<LandmarkMesh>.Of(new LandmarkMesh[] { _waterfall(l) }),
            var c3_ when c3_ == LandmarkKind.MountainLake => DartList<LandmarkMesh>.Of(new LandmarkMesh[] { _lake(l) }),
            _ => new DartList<LandmarkMesh>(),
        }));
    }

    public double _ground(Vector3 d)
    {
        return Sampler.Elevation(d.X, d.Y, d.Z) * Sampler.Config.MaxElevation;
    }

    // ---------------------------------------------------------------------
    // Arco de roca: sección irregular barrida por una curva, facetada.
    public LandmarkMesh _arch(Landmark l)
    {
        var rng = new DartRandom(l.Id * 977 + Sampler.Config.Seed);
        double[] p = l.Path;
        var legA = Vector3.Create(p[0], p[1], p[2]);
        var legB = Vector3.Create(p[4], p[5], p[6]);
        var mid = l.Direction;
        var up = mid.Normalized();
        double ha = _ground(legA);
        double hb = _ground(legB);
        // Las patas se hunden 12 u: el terreno tapa la unión.
        var a3 = (legA * (Radius + ha)) - (up * 12.0);
        var b3 = (legB * (Radius + hb)) - (up * 12.0);
        double ground = System.Math.Max(System.Math.Max(ha, hb), 0.0);
        double thick = l.B;
        var topCenter = mid * (Radius + ground + l.A + thick * 0.5);
        const long rings = 26;
        const long sides = 7;
        var b = new LandmarkMeshBuilderMesh();
        DartList<Vector3> centers = new DartList<Vector3>();
        DartList<double> radii = new DartList<double>();
        for (long i = 0; i <= rings; i++)
        {
            double s = (double)i / rings;
            var @base = a3 + ((b3 - a3) * s);
            // Altura sobre la línea de las patas: subida empinada, techo curvo.
            double lift = (topCenter - ((a3 + b3) * 0.5)).Dot(up) * D.Pow(System.Math.Sin(System.Math.PI * s), 0.55);
            centers.Add(@base + (up * lift));
            // Más gruesas las patas que el techo.
            radii.Add(thick * 0.5 * (1L + 0.55 * (1L - System.Math.Sin(System.Math.PI * s))));
        }
        DartList<long> ringStart = new DartList<long>();
        long rock = l.ContinentId;
        // para variar el tono por continente
        for (long i = 0; i <= rings; i++)
        {
            var c = centers[i];
            var t = ((i == rings) ? c - centers[i - 1] : centers[i + 1] - c);
            t.Normalize();
            var side = t.Cross(up);
            if (side.Length2 < 1e-6)
            {
                side = t.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            side.Normalize();
            var n2 = side.Cross(t);
            n2.Normalize();
            ringStart.Add(b.Count);
            for (long k = 0; k < sides; k++)
            {
                double ang = ((double)k / sides) * 2L * System.Math.PI + i * 0.37;
                double jitter = 0.82 + 0.36 * rng.NextDouble();
                var dir = (side * System.Math.Cos(ang)) + (n2 * System.Math.Sin(ang));
                var pos = c + (dir * (radii[i] * jitter));
                double h = pos.Length - Radius;
                double grain = rng.NextDouble() * 2L - 1L;
                var col = TerrainSampler.StrataRock(h, grain);
                // Musgo arriba (caras que miran al cielo).
                double upness = dir.Dot(pos.Normalized());
                if (upness > 0.55)
                {
                    col = col.Lerp(new LinearColor(0.2, 0.32, 0.1), D.Clamp((double)((upness - 0.55) / 0.45), 0.0, 1.0) * 0.6);
                }
                double tone = 0.92 + 0.05 * (D.Mod(rock, 3));
                b.Vertex(pos, dir, col.R * tone, col.G * tone, col.B * tone, 1.0, 0.0, 0.0);
            }
        }
        for (long i = 0; i < rings; i++)
        {
            for (long k = 0; k < sides; k++)
            {
                long a0 = ringStart[i] + k;
                long a1 = ringStart[i] + (D.Mod((k + 1), sides));
                long b0 = ringStart[i + 1] + k;
                long b1 = ringStart[i + 1] + (D.Mod((k + 1), sides));
                b.Quad(a0, b0, b1, a1);
            }
        }
        // Cápsulas para chocar (cada dos anillos).
        DartList<double> solids = new DartList<double>();
        for (long i = 0; i < rings; i += 2L)
        {
            var c0 = centers[i];
            var c1 = centers[System.Math.Min(i + 2, rings)];
            var axis = c1 - c0;
            double len = axis.Length;
            axis.Normalize();
            var center = (c0 + c1) * 0.5;
            solids.AddAll(DartList<double>.Of(new double[]
            {
                center.X,
                center.Y,
                center.Z,
                axis.X,
                axis.Y,
                axis.Z,
                (radii[i] + radii[System.Math.Min(i + 2, rings)]) * 0.45,
                len / 2L,
                1.0,
            }));
        }
        return b.Finish(LandmarkMesh.Arch, DartTyped.Float32ListFromList(solids));
    }

    // ---------------------------------------------------------------------
    // Cascada: cinta que baja por la canaleta, más la niebla al pie.
    public LandmarkMesh _waterfall(Landmark l)
    {
        double[] p = l.Path;
        long n = D.DivInt(p.Length, 4);
        var b = new LandmarkMeshBuilderMesh();
        double w = l.A;
        double along = 0.0;
        double lastH = DartDouble.Infinity;
        Vector3 prev = default;
        DartList<long> rows = new DartList<long>();
        DartList<Vector3> pts = new DartList<Vector3>();
        for (long i = 0; i < n; i++)
        {
            var d = Vector3.Create(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]);
            d.Normalize();
            // Sobre el terreno real (con la canaleta), sin subir nunca.
            double h = (i == 0) ? l.TopHeight : _ground(d) + 0.45;
            h = System.Math.Min(h, lastH);
            lastH = h;
            pts.Add(d * (Radius + h));
        }
        for (long i = 0; i < n; i++)
        {
            var c = pts[i];
            var up2 = c.Normalized();
            var t = ((i == (n - 1)) ? c - pts[i - 1] : pts[i + 1] - c);
            var flat = (t - (up2 * t.Dot(up2)));
            flat.Normalize();
            var side = flat.Cross(up2);
            side.Normalize();
            if (prev is not null)
            {
                along += (c - prev).Length;
            }
            prev = c;
            // Se angosta un poco al caer y se abre al pie.
            double f = (double)i / (n - 1);
            double half = w * 0.5 * (0.85 + 0.3 * f);
            var normal = ((up2 * 0.6) - (t.Normalized() * 0.4));
            normal.Normalize();
            rows.Add(b.Count);
            for (long k = 0; k < 3; k++)
            {
                double across = (double)k / 2;
                double bulge = (k == 1) ? 0.35 : 0.0;
                var pos = c + (side * ((across - 0.5) * 2L * half)) + (up2 * bulge);
                b.Vertex(pos, normal, 1.0, 0.0, 0.0, 1.0, across, along);
            }
        }
        for (long i = 0; i < n - 1; i++)
        {
            for (long k = 0; k < 2; k++)
            {
                b.Quad(rows[i] + k, rows[i] + k + 1, rows[i + 1] + k + 1, rows[i + 1] + k);
            }
        }
        // Niebla: tres tarjetas cruzadas al pie (color.g = 1).
        var foot = ((Vector3)(object)pts.Last);
        var up = foot.Normalized();
        double size = w * 1.6 + 4L;
        var center = foot + (up * (size * 0.45));
        var tan = ((up.Cross(Vector3.Create(0.0, 1.0, 0.0)).Length2 > 1e-4) ? up.Cross(Vector3.Create(0.0, 1.0, 0.0)) : up.Cross(Vector3.Create(1.0, 0.0, 0.0)));
        tan.Normalize();
        for (long k = 0; k < 3; k++)
        {
            double ang = (k * System.Math.PI) / 3L;
            var q = Quaternion.AxisAngle(up, ang);
            var s = q.Rotated(tan);
            long first = b.Count;
            foreach (var it5_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
            {
                (0.0, 0.0),
                (1.0, 0.0),
                (1.0, 1.0),
                (0.0, 1.0),
            }))
            {
                double u = it5_.Item1;
                double v = it5_.Item2;
                var pos = center + (s * ((u - 0.5) * 2L * size)) + (up * ((v - 0.5) * size));
                b.Vertex(pos, up, 1.0, 1.0, (double)k / 3, 1.0, u, v);
            }
            b.Quad(first, first + 1, first + 2, first + 3);
        }
        return b.Finish(LandmarkMesh.Waterfall, new float[0L]);
    }

    // ---------------------------------------------------------------------
    // Lago de montaña: disco plano a su nivel (el terreno tapa el borde).
    public LandmarkMesh _lake(Landmark l)
    {
        var b = new LandmarkMeshBuilderMesh();
        var c = l.Direction.Normalized();
        var up = c;
        double level = l.A;
        Vector3 helper = (System.Math.Abs(c.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = c.Cross(helper);
        e1.Normalize();
        var e2 = c.Cross(e1);
        e2.Normalize();
        long center = b.Vertex(c * (Radius + level), up, 0.0, 0.0, 0.0, 1.0, 0.5, 0.5);
        const long segs = 40;
        // Apenas adentro del radio: ahí la cuenca ya está a nivel + labio
        // (`worldgen.md` §13.3), así que el borde nunca queda en el aire.
        double r = l.Radius * 0.995;
        for (long k = 0; k < segs; k++)
        {
            double ang = ((double)k / segs) * 2L * System.Math.PI;
            var d = (c + (((e1 * System.Math.Cos(ang)) + (e2 * System.Math.Sin(ang))) * (r / Radius)));
            d.Normalize();
            b.Vertex(d * (Radius + level), d, 0.0, 0.0, 0.0, 1.0, 0.5 + 0.5 * System.Math.Cos(ang), 0.5 + 0.5 * System.Math.Sin(ang));
        }
        for (long k = 0; k < segs; k++)
        {
            b.Triangle(center, center + 1 + k, center + 1 + (D.Mod((k + 1), segs)));
        }
        return b.Finish(LandmarkMesh.Lake, new float[0L]);
    }
}

public partial class LandmarkMeshBuilderMesh
{
    public readonly DartList<double> _pos = new DartList<double>();
    public readonly DartList<double> _nor = new DartList<double>();
    public readonly DartList<double> _col = new DartList<double>();
    public readonly DartList<double> _uv = new DartList<double>();
    public readonly DartList<long> _idx = new DartList<long>();

    public long Count
    {
        get => D.DivInt(_pos.Length, 3);
    }

    public long Vertex(Vector3 p, Vector3 n, double r, double g, double b, double a, double u, double v)
    {
        _pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
        _nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
        _col.AddAll(DartList<double>.Of(new double[] { r, g, b, a }));
        _uv.AddAll(DartList<double>.Of(new double[] { u, v }));
        return Count - 1;
    }

    /// <summary>Caras en sentido antihorario vistas desde afuera.</summary>
    public void Triangle(long a, long b, long c)
    {
        _idx.AddAll(DartList<long>.Of(new long[] { a, b, c }));
    }

    public void Quad(long a, long b, long c, long d)
    {
        _idx.AddAll(DartList<long>.Of(new long[] { a, b, c, a, c, d }));
    }

    public LandmarkMesh Finish(long kind, float[] solids)
    {
        return new LandmarkMesh(kind: kind, positions: DartTyped.Float32ListFromList(_pos), normals: DartTyped.Float32ListFromList(_nor), colors: DartTyped.Float32ListFromList(_col), uvs: DartTyped.Float32ListFromList(_uv), indices: DartTyped.Uint32ListFromList(_idx), obstacles: solids);
    }
}
