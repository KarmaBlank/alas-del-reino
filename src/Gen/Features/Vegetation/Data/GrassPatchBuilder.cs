// Traducido de features/vegetation/data/grass_patch_builder.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// La hierba de un parche como arreglos planos (`grass.md`), sin nada del
/// motor gráfico: se arma en un isolate y se prueba con tests normales.
/// </summary>
public partial class GrassMesh
{
    /// <summary>
    /// Caja que la envuelve (min xyz, max xyz). La calcula el hilo que la
    /// arma: así el motor no recorre los vértices en el hilo principal.
    /// </summary>
    public readonly float[] Bounds;
    /// <summary>3 floats por vértice.</summary>
    public readonly float[] Positions;
    /// <summary>
    /// 3 floats por vértice: el "arriba" del suelo (la hierba se ilumina
    /// como el prado, no como cada brizna).
    /// </summary>
    public readonly float[] Normals;
    /// <summary>
    /// 2 floats por vértice: x = 0 en la base, 1 en la punta; y = rango de la
    /// mata (0..1), para que lejos desaparezcan de a poco y no en un corte.
    /// </summary>
    public readonly float[] Uvs;
    /// <summary>
    /// 4 floats por vértice: rgb color lineal, a = alto de la brizna (lo
    /// usa el shader para aplastarla).
    /// </summary>
    public readonly float[] Colors;
    public readonly uint[] Indices;

    public GrassMesh(float[] positions, float[] normals, float[] uvs, float[] colors, uint[] indices, float[] bounds = null)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Uvs = uvs;
        this.Colors = colors;
        this.Indices = indices;
        this.Bounds = bounds;
    }

    /// <summary>Calcula [bounds].</summary>
    public static float[] Measure(float[] positions)
    {
        float[] b = new float[6L];
        b.FillRange(0L, 3L, DartDouble.Infinity);
        b.FillRange(3L, 6L, DartDouble.NegativeInfinity);
        for (long i = 0; i < positions.Length; i += 3L)
        {
            for (long k = 0; k < 3; k++)
            {
                double v = (double)positions[i + k];
                if (v < (double)b[k])
                {
                    b[k] = (float)(v);
                }
                if (v > (double)b[3 + k])
                {
                    b[3 + k] = (float)(v);
                }
            }
        }
        return b;
    }

    public long VertexCount
    {
        get => D.DivInt(Positions.Length, 3);
    }

    public bool IsEmpty
    {
        get => Indices.IsEmpty;
    }
}

/// <summary>Los arreglos de un pedazo de parche.</summary>
public partial class Part
{
    public readonly Floats Pos = new Floats();
    public readonly Floats Nor = new Floats();
    public readonly Floats Uv = new Floats();
    public readonly Floats Col = new Floats();
    public readonly Ints Idx = new Ints();
    public long Vertices = 0;

    public void Vertex(Vector3 p, Vector3 up, double tip, double rank, Vector3 c, double h)
    {
        Pos.Add3(p.X, p.Y, p.Z);
        Nor.Add3(up.X, up.Y, up.Z);
        Uv.Add2(tip, rank);
        Col.Add4(c.X, c.Y, c.Z, h);
        Vertices++;
    }

    public GrassMesh Done()
    {
        return new GrassMesh(positions: Pos.Done(), normals: Nor.Done(), uvs: Uv.Done(), colors: Col.Done(), indices: Idx.Done());
    }
}

/// <summary>`Float32List` que crece al doble cuando se llena.</summary>
public partial class Floats
{
    public float[] _data = new float[D.Shl(1L, 14)];
    public long _n = 0;

    public void _room(long k)
    {
        if (_n + k <= _data.Length)
        {
            return;
        }
        var o1_ = new float[_data.Length * 2];
        o1_.SetRange(0L, _n, _data);
        _data = o1_;
    }

    public void Add2(double a, double b)
    {
        _room(2L);
        _data[_n++] = (float)(a);
        _data[_n++] = (float)(b);
    }

    public void Add3(double a, double b, double c)
    {
        _room(3L);
        _data[_n++] = (float)(a);
        _data[_n++] = (float)(b);
        _data[_n++] = (float)(c);
    }

    public void Add4(double a, double b, double c, double d)
    {
        _room(4L);
        _data[_n++] = (float)(a);
        _data[_n++] = (float)(b);
        _data[_n++] = (float)(c);
        _data[_n++] = (float)(d);
    }

    public float[] Done()
    {
        return DartTyped.Float32ListSublistView(_data, 0L, _n);
    }
}

/// <summary>`Uint32List` que crece al doble cuando se llena.</summary>
public partial class Ints
{
    public uint[] _data = new uint[D.Shl(1L, 14)];
    public long _n = 0;

    public void Add3(long a, long b, long c)
    {
        if (_n + 3 > _data.Length)
        {
            var o2_ = new uint[_data.Length * 2];
            o2_.SetRange(0L, _n, _data);
            _data = o2_;
        }
        _data[_n++] = (uint)(a);
        _data[_n++] = (uint)(b);
        _data[_n++] = (uint)(c);
    }

    public uint[] Done()
    {
        return DartTyped.Uint32ListSublistView(_data, 0L, _n);
    }
}
public static partial class GrassPatchBuilderLib
{
    /// <summary>
    /// Matas por unidad² en un prado (en los húmedos, todas; en los secos,
    /// la mitad).
    /// </summary>
    public const double GrassDensity = 92.0;
    /// <summary>
    /// Las matas con rango menor a esto llegan lejos (la versión lejana solo
    /// trae esas).
    /// </summary>
    public const double GrassFarRank = 0.2;
    /// <summary>
    /// Esas matas son más anchas, IGUAL en la versión cercana y en la lejana:
    /// si al cambiar de versión cambiaran de ancho, se vería el salto
    /// ("popping").
    /// </summary>
    public const double GrassFarWidth = 1.5;
    /// <summary>
    /// Densidad (0..1) y alto relativo de la hierba por bioma (también la usa
    /// la hierba v2, `grass_tile_data.dart`).
    /// </summary>
    public static readonly DartMap<Biome, (double Density, double Height)> Grassiness = new DartMap<Biome, (double Density, double Height)>
    {
        { Biome.Meadow, (Density: 1.0, Height: 1.0) },
        { Biome.DryGrass, (Density: 0.8, Height: 0.9) },
        { Biome.Swamp, (Density: 0.7, Height: 1.1) },
        { Biome.Tundra, (Density: 0.85, Height: 0.75) },
        { Biome.Hills, (Density: 0.5, Height: 0.7) },
        { Biome.Forest, (Density: 0.3, Height: 0.8) },
        { Biome.ColdForest, (Density: 0.25, Height: 0.7) },
    };
    /// <summary>Blanco, amarillo, rosa y lila (colores lineales).</summary>
    public static readonly DartList<Vector3> _flowerColors = DartList<Vector3>.Of(new Vector3[]
    {
        Vector3.Create(0.85, 0.85, 0.8),
        Vector3.Create(0.9, 0.7, 0.1),
        Vector3.Create(0.85, 0.3, 0.45),
        Vector3.Create(0.5, 0.35, 0.85),
    });

    /// <summary>
    /// Arma la hierba de [key] sobre la MISMA rejilla de `res × res` que usa
    /// el terreno ([buildTerrainPatch]): cada mata se apoya exactamente en el
    /// triángulo que se dibuja, sin flotar ni hundirse.
    ///
    /// Versión lejana: [maxRank] &lt; 1 deja solo las matas de rango bajo (las
    /// mismas que la versión cercana deja ver de lejos, así no saltan).
    /// </summary>
    public static GrassMesh BuildGrassPatch(TerrainSampler sampler, PatchKey key, long res, double maxRank = 1.0)
    {
        return ((GrassMesh)(object)GrassPatchBuilderLib.BuildGrassPatchParts(sampler, key, res, maxRank: maxRank, split: 1L).First);
    }

    /// <summary>
    /// Igual que [buildGrassPatch], pero partida en `split × split` pedazos
    /// (por cuadrante de la rejilla): así se sube a la GPU de a un pedazo por
    /// cuadro y ningún cuadro carga con un parche entero (`grass.md`).
    /// </summary>
    public static DartList<GrassMesh> BuildGrassPatchParts(TerrainSampler sampler, PatchKey key, long res, double maxRank = 1.0, long split = 2)
    {
        double radius = sampler.Config.Radius;
        double maxElevation = sampler.Config.MaxElevation;
        double step = key.Size / res;
        long side = res + 1;
        // La rejilla del terreno: posición y muestra (bioma, color, humedad).
        var grid = DartList<Vector3>.Filled(side * side, new Vector3(default(Vector3.CtorZero)));
        var samples = DartList<TerrainSample>.Filled(side * side, null);
        for (long j = 0; j <= res; j++)
        {
            for (long i = 0; i <= res; i++)
            {
                var d = key.Direction(key.U0 + i * step, key.V0 + j * step);
                var s = sampler.Sample(d.X, d.Y, d.Z);
                samples[j * side + i] = s;
                grid[j * side + i] = d * (radius + s.Elevation * maxElevation);
            }
        }
        double width = grid[res].DistanceTo(grid[0]);
        double height = grid[res * side].DistanceTo(grid[0]);
        long count = D.Round((width * height * GrassPatchBuilderLib.GrassDensity));
        var rng = new DartRandom(GrassPatchBuilderLib._patchSeed(sampler.Config.Seed, key));
        // Arreglos tipados que crecen solos: con listas de `double` armar un
        // parche tardaba ~0,8 s y la hierba no alcanzaba a salir al volar.
        var parts = D.Build(new DartList<Part>(), l3_ =>
        {
            for (long k = 0; k < split * split; k++)
            {
                l3_.Add(new Part());
            }
        });
        for (long n = 0; n < count; n++)
        {
            // Siempre se sacan los mismos números aunque la mata no se ponga: así
            // cambiar el bioma de un punto no mueve todas las demás.
            double a = rng.NextDouble() * res;
            double b = rng.NextDouble() * res;
            double yaw = rng.NextDouble() * 2L * System.Math.PI;
            double rank = rng.NextDouble();
            double tall = rng.NextDouble();
            double keep = rng.NextDouble();
            double flowerRoll = rng.NextDouble();
            long flowerKind = rng.NextInt(4L);
            if (rank > maxRank)
            {
                continue;
            }
            long i = System.Math.Min(D.Floor(a), res - 1);
            long j = System.Math.Min(D.Floor(b), res - 1);
            double fa = a - i;
            double fb = b - j;
            var part = parts[(D.DivInt((j * split), res)) * split + (D.DivInt((i * split), res))];
            var s = samples[(j + ((fb > 0.5) ? 1L : 0L)) * side + i + ((fa > 0.5) ? 1L : 0L)];
            // Cuánta hierba y qué tan alta en cada bioma (nada en playa, roca,
            // nieve, mesetas ni bajo el agua).
            (double Density, double Height)? grassy = GrassPatchBuilderLib.Grassiness.Get(s.Biome);
            if (grassy is null)
            {
                continue;
            }
            // Más tupida donde hay humedad.
            if (keep > grassy.Value.Density * (0.7 + 0.3 * s.Moisture))
            {
                continue;
            }
            // El punto sobre el triángulo de la rejilla (misma diagonal que el
            // terreno: de (i+1, j) a (i, j+1)).
            var p00 = grid[j * side + i];
            var p10 = grid[j * side + i + 1];
            var p01 = grid[(j + 1) * side + i];
            var p11 = grid[(j + 1) * side + i + 1];
            Vector3 p = default;
            Vector3 faceNormal = default;
            if (fa + fb <= 1L)
            {
                p = p00 + ((p10 - p00) * fa) + ((p01 - p00) * fb);
                faceNormal = (p10 - p00).Cross(p01 - p00);
            }
            else
            {
                p = p11 + ((p01 - p11) * (1L - fa)) + ((p10 - p11) * (1L - fb));
                faceNormal = (p01 - p11).Cross(p10 - p11);
            }
            var up = p.Normalized();
            // Nada en lo empinado (ahí ya se ve roca).
            if (System.Math.Abs(faceNormal.Normalized().Dot(up)) < 0.82)
            {
                continue;
            }
            // Manchas de unos metros: zonas más altas y algo más secas (claras y
            // amarillentas), otras bajas y más verdes. Así el prado no es parejo.
            double clump = GrassPatchBuilderLib._clumps(p);
            var c = Vector3.Create(s.Color.R, s.Color.G, s.Color.B);
            c.Multiply(Vector3.Create(1L + 0.12 * clump, 1L + 0.06 * clump, 1L - 0.1 * clump));
            // La base del mismo tono que el suelo (si no, se ven manchas oscuras);
            // la punta más clara y amarillenta (luz que la atraviesa).
            // Base algo más oscura (profundidad del manto) y punta clara
            // verde-amarilla, como un prado pintado.
            // Base más oscura y verde azulada; punta clara y cálida (amarillo
            // lima al sol, como el pasto pintado de la referencia).
            // Base oscura del tono del suelo (se pierde en él: no se nota de dónde
            // salen) y punta clara y dorada, como el prado al sol de la referencia.
            var baseColor = Vector3.Create(c.X * 0.62, c.Y * 0.72, c.Z * 0.8);
            var tipColor = (c * 1.0) + (Vector3.Create(0.46, 0.34, 0.02) * (0.65 + 0.35 * clump));
            // Dos tangentes del suelo.
            var t1 = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (t1.Length2 < 1e-6)
            {
                t1 = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            t1.Normalize();
            var t2 = up.Cross(t1);
            // "Peinada" por el viento (el mismo de las nubes): todas las briznas se
            // inclinan más o menos hacia el mismo lado, como una alfombra de pasto
            // largo; no matas en estrella.
            var wind = CloudField.Wind - (up * CloudField.Wind.Dot(up));
            var combed = wind.Normalized();
            // Larga y con mucha variación: hasta ~0,5 u las más altas.
            double bladeHeight = (0.14 + 0.2 * tall * tall) * grassy.Value.Height * (1L + 0.3 * clump);
            // 4 briznas delgadas como pinceladas (pedido del dueño): un solo
            // triángulo cada una, en punta. Cada una nace en su propio punto
            // (desparramadas ~5 cm, no las 4 del mismo sitio: la base se veía
            // gorda) y todas inclinadas hacia el lado del viento, unas más que
            // otras (antes iban casi derechas).
            for (long k = 0; k < 4; k++)
            {
                double angle = yaw + ((k * 2 * System.Math.PI) / 4L) + (GrassPatchBuilderLib._bladeRandom(n, k, 3L) - 0.5);
                var radial = (t1 * System.Math.Cos(angle)) + (t2 * System.Math.Sin(angle));
                var @out = ((radial * 0.45) + (combed * 0.75));
                @out.Normalize();
                var across = up.Cross(@out);
                across.Normalize();
                double h = bladeHeight * (0.55 + 0.9 * GrassPatchBuilderLib._bladeRandom(n, k, 1L));
                double halfWidth = (0.0045 + 0.003 * GrassPatchBuilderLib._bladeRandom(n, k, 2L)) * ((rank < GrassPatchBuilderLib.GrassFarRank) ? (double)(GrassPatchBuilderLib.GrassFarWidth) : (double)(1L));
                double lean = h * (0.28 + 0.32 * GrassPatchBuilderLib._bladeRandom(n, k, 4L));
                var @base = p + (radial * (0.012 + 0.04 * GrassPatchBuilderLib._bladeRandom(n, k, 5L)));
                var tip = @base + (up * (h * 0.94)) + (@out * lean);
                long v0 = part.Vertices;
                // Normal inclinada hacia donde se inclina la brizna: mechones de luz
                // y sombra (no un color parejo).
                var bendLow = (up + (@out * 0.4));
                bendLow.Normalize();
                var bendHigh = (up + (@out * 0.7));
                bendHigh.Normalize();
                part.Vertex(@base - (across * halfWidth), bendLow, 0.0, rank, baseColor, 0.0);
                part.Vertex(@base + (across * halfWidth), bendLow, 0.0, rank, baseColor, 0.0);
                part.Vertex(tip, bendHigh, 1.0, rank, tipColor, h);
                // Los dos lados como triángulos de frente (el material descarta las
                // caras traseras).
                var o4_ = part.Idx;
                o4_.Add3(v0, v0 + 1, v0 + 2);
                o4_.Add3(v0 + 1, v0, v0 + 2);
            }
            // Flores mezcladas, pocas (decisión del dueño). Chiquitas (radio 1 cm)
            // y en copa (pétalos levantados): planas y de 1,4 cm, con la cámara
            // baja se veían como rombos de color flotando en el pasto.
            if (flowerRoll < 0.05)
            {
                var petal = GrassPatchBuilderLib._flowerColors[flowerKind];
                double h = bladeHeight * 1.05;
                var center = p + (up * h);
                Vector3 heart = (flowerKind == 0) ? Vector3.Create(0.95, 0.78, 0.2) : petal * 0.7;
                long v0 = part.Vertices;
                part.Vertex(center, up, 1.0, rank, heart, h);
                for (long k = 0; k < 5; k++)
                {
                    double angle = yaw + ((k * 2 * System.Math.PI) / 5L);
                    var dir = (t1 * System.Math.Cos(angle)) + (t2 * System.Math.Sin(angle));
                    part.Vertex(center + (dir * 0.01) + (up * 0.005), up, 1.0, rank, petal, h);
                }
                for (long k = 0; k < 5; k++)
                {
                    long a2 = v0 + 1 + k;
                    long b2 = v0 + 1 + (D.Mod((k + 1), 5));
                    var o5_ = part.Idx;
                    o5_.Add3(v0, a2, b2);
                    o5_.Add3(v0, b2, a2);
                }
            }
        }
        return D.Build(new DartList<GrassMesh>(), l6_ =>
        {
            foreach (var p in parts)
            {
                l6_.Add(p.Done());
            }
        });
    }

    /// <summary>
    /// Semilla estable de un parche (no se usa `Object.hash`: no garantiza el
    /// mismo valor entre ejecuciones, y aquí todos deben ver la misma hierba).
    /// </summary>
    public static long _patchSeed(long seed, PatchKey k)
    {
        return (((((seed * 73856093) ^ (k.Face * 19349663)) ^ (k.Level * 83492791)) ^ (k.X * 2654435761L)) ^ (k.Y * 40503)) & 0x7fffffff;
    }

    /// <summary>
    /// −1..1, suave, con manchas de 2–6 u (determinista: solo depende del
    /// lugar).
    /// </summary>
    public static double _clumps(Vector3 p)
    {
        double a = System.Math.Sin(p.X * 0.9 + p.Z * 0.4) * System.Math.Sin(p.Y * 0.7 - p.Z * 1.1);
        double b = System.Math.Sin(p.X * 0.31 - p.Y * 0.47 + 1.7) * System.Math.Sin(p.Z * 0.37 + p.Y * 0.23);
        return D.Clamp((double)(0.6 * a + 0.6 * b), -1.0, 1.0);
    }

    /// <summary>
    /// 0..1 fijo para la brizna [k] de la mata [n] ([salt] separa alto,
    /// grosor, etc.). Un hash y no el `Random` del parche, para no mover los
    /// números de las demás matas.
    /// </summary>
    public static double _bladeRandom(long n, long k, long salt)
    {
        long h = ((n * 73856093) ^ (k * 19349663)) ^ (salt * 83492791);
        h = ((h ^ (D.Shr(h, 13))) * 0x5bd1e995) & 0x7fffffff;
        h ^= D.Shr(h, 15);
        return (double)(h & 0xffff) / 0xffff;
    }
}
