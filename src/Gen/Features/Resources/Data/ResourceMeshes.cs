// Traducido de features/resources/data/resource_meshes.dart.
#nullable disable
namespace Worldloom.Features.Resources.Data;


/// <summary>
/// Mallas procedurales de la fase 3 (`recursos.md` §5–7), facetadas y con
/// color por vértice. Todas miden en unidades del mundo (el viajero mide
/// 0,2), con el pie en el origen y +Y hacia arriba. Sin motor gráfico.
/// </summary>
public static partial class ResourceMeshes
{
    public static readonly Vector3 _bark = Vector3.Create(0.36, 0.22, 0.12);
    public static readonly Vector3 _barkDark = Vector3.Create(0.24, 0.14, 0.08);
    public static readonly Vector3 _wood = Vector3.Create(0.78, 0.6, 0.38);
    public static readonly Vector3 _leather = Vector3.Create(0.36, 0.2, 0.1);
    public static readonly Vector3 _leatherDark = Vector3.Create(0.27, 0.15, 0.07);
    public static readonly Vector3 _stone = Vector3.Create(0.52, 0.5, 0.46);
    public static readonly Vector3 _flint = Vector3.Create(0.2, 0.22, 0.27);
    /// <summary>Alto de la brizna más alta de [tallGrass] (u, antes de su escala).</summary>
    public const double TallGrassTop = 0.34;
    /// <summary>
    /// Brote recién plantado (`recursos.md` §5.16): tallito con dos hojas y
    /// una más chica arriba, sobre un poco de tierra removida. Mide ~0,12 u
    /// (se dibuja a [sproutScale]).
    /// Tamaño al que se dibuja el brote (~0,22 u): se ve sobre el pasto.
    /// </summary>
    public const double SproutScale = 1.9;
    /// <summary>Del puño (lo alto del asa) a la boca del balde (malla de mano).</summary>
    public const double BucketRim = 0.03;
    /// <summary>
    /// Del puño a la superficie del agua del balde lleno (malla de mano):
    /// un poco bajo el borde, se ve desde casi cualquier ángulo.
    /// </summary>
    public const double BucketWaterAt = 0.034999999999999996;
    /// <summary>El radio de adentro del balde (malla de mano).</summary>
    public const double BucketInner = 0.0172;
    /// <summary>Medio arco y hondo de la curva (unidades de la malla de mano).</summary>
    public const double BowHalf = 0.09;
    /// <summary>Medio arco y hondo de la curva (unidades de la malla de mano).</summary>
    public const double BowDepth = 0.022;

    /// <summary>Guijarro: octaedro aplastado con algo de ruido.</summary>
    public static MeshArrays Pebble(bool flint = false, long seed = 0)
    {
        var m = new MeshArrays();
        var rng = new DartRandom(seed);
        Vector3 c = flint ? _flint : _stone;
        var pts = D.Build(new DartList<Vector3>(), l1_ =>
        {
            l1_.Add(Vector3.Create(0.0, 0.035, 0.0));
            for (long k = 0; k < 6; k++)
            {
                l1_.Add(Vector3.Create(System.Math.Cos((k * System.Math.PI) / 3L) * (0.03 + rng.NextDouble() * 0.01), 0.012 + rng.NextDouble() * 0.006, System.Math.Sin((k * System.Math.PI) / 3L) * (0.026 + rng.NextDouble() * 0.01)));
            }
            l1_.Add(Vector3.Create(0.0, -0.004, 0.0));
        });
        for (long k = 0; k < 6; k++)
        {
            var a = pts[1 + k];
            var b = pts[1 + (D.Mod((k + 1), 6))];
            m.Tri(pts[0], b, a, c * 1.1, c, c);
            m.Tri(pts[7], a, b, c * 0.7, c * 0.8, c * 0.8);
        }
        return m;
    }

    /// <summary>Rama suelta: un palo con una ramita.</summary>
    public static MeshArrays Branch()
    {
        var m = new MeshArrays();
        _prism(m, Vector3.Create(-0.08, 0.008, 0.0), Vector3.Create(0.08, 0.01, 0.01), 0.008, 5L, _bark, _barkDark);
        _prism(m, Vector3.Create(0.02, 0.01, 0.005), Vector3.Create(0.06, 0.02, 0.04), 0.004, 4L, _bark, _barkDark);
        return m;
    }

    /// <summary>Mata de pasto alto: hojas largas por las dos caras.</summary>
    public static MeshArrays TallGrass()
    {
        // Mata del mismo estilo que el prado (`grass_tiles.fmat`): briznas en
        // punta, base oscura del tono del suelo y punta clara y dorada, pero
        // más alta y tupida para que se lea (`recursos.md` §2.1). La punta
        // más alta queda en [tallGrassTop]; se mece en `CampView`.
        var m = new MeshArrays();
        var c = Vector3.Create(0.34, 0.47, 0.17);
        var @base = Vector3.Create(c.X * 0.62, c.Y * 0.72, c.Z * 0.8);
        var tip = c + (Vector3.Create(0.46, 0.34, 0.02) * 0.85);
        for (long k = 0; k < 16; k++)
        {
            double a = k * 2.4;
            double ring = (k < 6) ? 0.008 : 0.022;
            double lean = 0.05 + (D.Mod(k, 3)) * 0.025;
            double h = TallGrassTop * (0.62 + ((0.38 * (D.Mod((k * 7), 5))) / 4L));
            var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            var side = Vector3.Create(-d.Z, 0.0, d.X) * 0.011;
            var root = d * ring;
            var top = (d * (ring + lean)) + Vector3.Create(0.0, h, 0.0);
            m.Tri2(root - side, root + side, top, @base, @base, tip);
        }
        return m;
    }

    /// <summary>
    /// Tronco: cilindro de 7 lados, de largo 1 y radio 1 en el eje Y (se
    /// escala por instancia), con anillos claros en las puntas.
    /// </summary>
    public static MeshArrays Log()
    {
        var m = new MeshArrays();
        _prism(m, Vector3.Create(0.0, -0.5, 0.0), Vector3.Create(0.0, 0.5, 0.0), 1.0, 7L, _bark, _barkDark, caps: _wood);
        return m;
    }

    /// <summary>Muesca: cuña oscura que mira a +Z (se escala por hondura).</summary>
    public static MeshArrays Notch()
    {
        var m = new MeshArrays();
        var c = Vector3.Create(0.5, 0.34, 0.18);
        var d = Vector3.Create(0.3, 0.2, 0.1);
        var a = Vector3.Create(-0.5, 0.0, 1.0);
        var b = Vector3.Create(0.5, 0.0, 1.0);
        var top = Vector3.Create(0.0, 0.6, 1.0);
        var bot = Vector3.Create(0.0, -0.4, 1.0);
        var back = Vector3.Create(0.0, 0.1, 0.0);
        m.Tri(a, top, back, c, c, d);
        m.Tri(top, b, back, c, c, d);
        m.Tri(b, bot, back, c, c, d);
        m.Tri(bot, a, back, c, c, d);
        return m;
    }

    /// <summary>
    /// Cubito blanco de lado 1 centrado (los voxels del corte,
    /// `primera_persona.md` §5.3): el color va por instancia.
    /// </summary>
    public static MeshArrays Voxel()
    {
        var m = new MeshArrays();
        _box(m, Vector3.All(-0.5), Vector3.All(0.5), Vector3.All(1.0), dark: Vector3.All(0.78));
        return m;
    }

    /// <summary>
    /// Hacha de piedra (en la mano: el mango a lo largo de −Y).
    /// Hacha de piedra (`recursos.md` §5.10): el mango a lo largo de −Y y la
    /// cabeza hacia +X con perfil de hacha: cuña gruesa atrás que se afina
    /// hasta el filo, filo curvo que sobresale arriba y abajo (más claro,
    /// tallado) y una atadura de fibra en la unión.
    /// </summary>
    /// <summary>[id]: de qué hacha; la cabeza va del color de su metal (`recursos.md` §5.10).</summary>
    public static MeshArrays Axe(string id = null)
    {
        var m = new MeshArrays();
        _prism(m, Vector3.Create(0.0, 0.01, 0.0), Vector3.Create(0.0, -0.075, 0.0), 0.0045, 5L, _wood, _bark);
        var metal = global::Worldloom.Features.Stations.Domain.ToolTiers.MetalOf(id);
        // Silueta de la cabeza en XY, antihoraria vista desde +Z.
        var profile = DartList<Vector2>.Of(new Vector2[]
        {
            Vector2.Create(-0.005, -0.081),
            Vector2.Create(0.013, -0.077),
            Vector2.Create(0.029, -0.094),
            Vector2.Create(0.035, -0.081),
            Vector2.Create(0.036, -0.068),
            Vector2.Create(0.033, -0.053),
            Vector2.Create(0.027, -0.044),
            Vector2.Create(0.013, -0.061),
            Vector2.Create(-0.005, -0.057),
        });
        _wedge(m, profile, back: -0.005, edge: 0.036, thick: 0.0062, thin: 0.0009, backColor: metal?.Dark ?? _flint * 1.25, edgeColor: metal is { } e ? e.Face * 1.2 : _flint * 2.3);
        // Atadura de fibra alrededor del mango, sobre la cabeza.
        var fiber = Vector3.Create(0.62, 0.55, 0.36);
        _box(m, Vector3.Create(-0.0062, -0.074, -0.0062), Vector3.Create(0.0062, -0.064, 0.0062), fiber, dark: fiber * 0.7);
        return m;
    }

    /// <summary>
    /// Una pieza plana de silueta [profile] (convexa respecto de su centro,
    /// antihoraria vista desde +Z) cuyo grosor en Z va de [thick] en
    /// x = [back] a [thin] en x = [edge] (una cuña), con el color de
    /// [backColor] a [edgeColor].
    /// </summary>
    public static void _wedge(MeshArrays m, DartList<Vector2> profile, double back, double edge, double thick, double thin, Vector3 backColor, Vector3 edgeColor)
    {
        double k(double x)
        {
            return D.Clamp((double)((x - back) / (edge - back)), 0.0, 1.0);
        }
        double half(double x)
        {
            return (thick + (thin - thick) * k(x)) / 2L;
        }
        Vector3 col(double x)
        {
            return backColor + ((edgeColor - backColor) * D.Pow(k(x), 3L));
        }
        Vector3 at(Vector2 p, double side)
        {
            return Vector3.Create(p.X, p.Y, side * half(p.X));
        }
        var c = new Vector2(default(Vector2.CtorZero));
        foreach (var p in profile)
        {
            c.Add(p);
        }
        c.Scale((double)1 / profile.Length);
        for (long i = 0; i < profile.Length; i++)
        {
            var p = profile[i];
            var q = profile[D.Mod((i + 1), profile.Length)];
            var cp = col(p.X);
            var cq = col(q.X);
            var cc = col(c.X);
            // Caras +Z y −Z (abanico desde el centro).
            m.Tri(at(c, 1.0), at(p, 1.0), at(q, 1.0), cc, cp, cq);
            m.Tri(at(c, -1.0), at(q, -1.0), at(p, -1.0), cc * 0.85, cq * 0.85, cp * 0.85);
            // El borde, entre las dos caras.
            m.Tri(at(p, 1.0), at(p, -1.0), at(q, -1.0), cp * 0.75, cp * 0.75, cq * 0.75);
            m.Tri(at(p, 1.0), at(q, -1.0), at(q, 1.0), cp * 0.75, cq * 0.75, cq * 0.75);
        }
    }

    /// <summary>Antorcha (en la mano: el palo a lo largo de −Y, la llama arriba).</summary>
    public static MeshArrays Torch()
    {
        var m = new MeshArrays();
        _prism(m, Vector3.Create(0.0, 0.005, 0.0), Vector3.Create(0.0, -0.07, 0.0), 0.004, 5L, _wood, _bark);
        _prism(m, Vector3.Create(0.0, -0.068, 0.0), Vector3.Create(0.0, -0.085, 0.0), 0.007, 6L, Vector3.Create(0.55, 0.48, 0.3), Vector3.Create(0.3, 0.26, 0.16));
        return m;
    }

    /// <summary>Fogata: círculo de piedras y leños cruzados (radio ~0,07).</summary>
    public static MeshArrays Campfire()
    {
        var m = new MeshArrays();
        for (long k = 0; k < 9; k++)
        {
            double a = (k * 2 * System.Math.PI) / 9L;
            var p = Pebble(seed: k);
            m.AddAll(p, D.Also(Matrix4.Translation(Vector3.Create(System.Math.Cos(a) * 0.065, 0.0, System.Math.Sin(a) * 0.065)), o2_ =>
            {
                o2_.RotateY(a);
                o2_.ScaleByDouble(0.75, 0.9, 0.75, 1.0);
            }));
        }
        for (long k = 0; k < 3; k++)
        {
            double a = (k * 2 * System.Math.PI) / 3L;
            var @out = Vector3.Create(System.Math.Cos(a) * 0.045, 0.004, System.Math.Sin(a) * 0.045);
            _prism(m, @out, Vector3.Create(0.0, 0.035, 0.0), 0.007, 5L, _bark, _barkDark, caps: _wood);
        }
        // Brasas.
        var ember = Vector3.Create(1.0, 0.36, 0.08);
        for (long k = 0; k < 5; k++)
        {
            double a = k * 1.3;
            var c = Vector3.Create(System.Math.Cos(a) * 0.02, 0.003, System.Math.Sin(a) * 0.02);
            m.Tri(c + Vector3.Create(-0.008, 0.0, 0.0), c + Vector3.Create(0.0, 0.008, 0.0), c + Vector3.Create(0.008, 0.0, 0.0), ember, ember * 1.2, ember);
        }
        return m;
    }

    /// <summary>
    /// Lecho: marco de troncos y colchón de hojas (0,24 × 0,11).
    /// Trampa (`pesca_y_cocina.md` §3.5): un marco de palos atados, una
    /// piedra plana alzada en un palo (la que cae) y un cebo. ~0,1 u.
    /// </summary>
    public static MeshArrays Trap()
    {
        var m = new MeshArrays();
        const double h = 0.05;
        foreach (var it3_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[]
        {
            (Vector3.Create(-h, 0.004, -h), Vector3.Create(h, 0.004, -h)),
            (Vector3.Create(h, 0.004, -h), Vector3.Create(h, 0.004, h)),
            (Vector3.Create(h, 0.004, h), Vector3.Create(-h, 0.004, h)),
            (Vector3.Create(-h, 0.004, h), Vector3.Create(-h, 0.004, -h)),
        }))
        {
            var a = it3_.Item1;
            var b = it3_.Item2;
            _prism(m, a, b, 0.004, 5L, _wood, _bark);
        }
        // El palo que sostiene la piedra.
        _prism(m, Vector3.Create(0.0, 0.0, 0.01), Vector3.Create(0.0, 0.045, -0.005), 0.0025, 4L, _wood, _bark);
        // Piedra plana, inclinada sobre el marco.
        _box(m, Vector3.Create(-0.045, 0.04, -0.05), Vector3.Create(0.045, 0.05, 0.03), _stone);
        // Cebo: tres bayas.
        for (long k = 0; k < 3; k++)
        {
            _box(m, Vector3.Create((-0.012) + k * 0.009, 0.004, -0.004), Vector3.Create((-0.006) + k * 0.009, 0.01, 0.002), Vector3.Create(0.7, 0.12, 0.2));
        }
        return m;
    }

    public static MeshArrays Bed()
    {
        var m = new MeshArrays();
        const double l = 0.12;
        const double w = 0.055;
        foreach (double z in DartList<double>.Of(new double[] { -w, w }))
        {
            _prism(m, Vector3.Create(-l, 0.01, z), Vector3.Create(l, 0.01, z), 0.01, 6L, _bark, _barkDark, caps: _wood);
        }
        foreach (double x in DartList<double>.Of(new double[] { -l, l }))
        {
            _prism(m, Vector3.Create(x, 0.014, (-w) - 0.01), Vector3.Create(x, 0.014, w + 0.01), 0.009, 6L, _bark, _barkDark, caps: _wood);
        }
        var leaf = Vector3.Create(0.3, 0.46, 0.18);
        var leafDark = Vector3.Create(0.2, 0.32, 0.12);
        _box(m, Vector3.Create((-l) + 0.008, 0.008, (-w) + 0.004), Vector3.Create(l - 0.008, 0.028, w - 0.004), leaf, dark: leafDark);
        // Almohada de hojas.
        _box(m, Vector3.Create((-l) + 0.012, 0.026, (-w) + 0.01), Vector3.Create((-l) + 0.05, 0.039, w - 0.01), leaf * 1.15, dark: leaf);
        return m;
    }

    /// <summary>Llama o chispa: octaedro alargado (se dibuja sin luz).</summary>
    public static MeshArrays Flame()
    {
        var m = new MeshArrays();
        var w = Vector3.Create(1.0, 1.0, 1.0);
        var top = Vector3.Create(0.0, 1.0, 0.0);
        var bot = Vector3.Create(0.0, -0.4, 0.0);
        var ring = D.Build(new DartList<Vector3>(), l4_ =>
        {
            for (long k = 0; k < 4; k++)
            {
                l4_.Add(Vector3.Create(System.Math.Cos((k * System.Math.PI) / 2L) * 0.4, 0.0, System.Math.Sin((k * System.Math.PI) / 2L) * 0.4));
            }
        });
        for (long k = 0; k < 4; k++)
        {
            var a = ring[k];
            var b = ring[D.Mod((k + 1), 4)];
            m.Tri(top, b, a, w, w, w);
            m.Tri(bot, a, b, w, w, w);
        }
        return m;
    }

    /// <summary>
    /// Charco de luz: disco con alfa que baja hacia el borde (radio 1), en
    /// el plano XZ. El color va en la instancia.
    /// </summary>
    public static (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) LightPool(long segments)
    {
        var pos = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 });
        var col = DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 1.0 });
        for (long ring = 1; ring <= 3; ring++)
        {
            double r = (double)ring / 3;
            double a = D.Pow(1L - r, 2L);
            for (long k = 0; k < segments; k++)
            {
                double t = (k * 2 * System.Math.PI) / segments;
                pos.AddAll(DartList<double>.Of(new double[] { System.Math.Cos(t) * r, 0.0, System.Math.Sin(t) * r }));
                col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, a }));
            }
        }
        DartList<long> idx = new DartList<long>();
        for (long k = 0; k < segments; k++)
        {
            long n = D.Mod((k + 1), segments);
            idx.AddAll(DartList<long>.Of(new long[] { 0L, 1 + n, 1 + k }));
        }
        for (long ring = 0; ring < 2; ring++)
        {
            long o = 1 + ring * segments;
            long p = o + segments;
            for (long k = 0; k < segments; k++)
            {
                long n = D.Mod((k + 1), segments);
                idx.AddAll(DartList<long>.Of(new long[] { o + k, o + n, p + k, o + n, p + n, p + k }));
            }
        }
        return (Col: col, Idx: idx, Pos: pos);
    }

    /// <summary>
    /// Lo que se lleva en la mano y no trae su propio modelo de vista
    /// (`primera_persona.md` §4), como el hacha: el agarre en el origen, el
    /// resto a lo largo de −Y y lo ancho en +X. null si no es algo que se
    /// empuña.
    /// </summary>
    public static MeshArrays Held(string id)
    {
        if (Combat.Domain.ForgedBlade.Of(id) is { } forged) return Combat.Data.ForgedMesh.Blade(forged);
        var m = new MeshArrays();
        var metal = Vector3.Create(0.62, 0.64, 0.68);
        var metalDark = Vector3.Create(0.4, 0.42, 0.46);
        switch (id)
        {
            case var c5_ when c5_ == FarmItems.Azada:
                _prism(m, Vector3.Create(0.0, 0.01, 0.0), Vector3.Create(0.0, -0.085, 0.0), 0.0042, 5L, _wood, _bark);
                _box(m, Vector3.Create(-0.003, -0.092, -0.011), Vector3.Create(0.024, -0.083, 0.011), metal, dark: metalDark);
                break;
            case var c6_ when c6_ == FarmItems.Regadera:
                _prism(m, Vector3.Create(0.0, 0.012, 0.0), Vector3.Create(0.0, -0.012, 0.0), 0.004, 5L, _wood, _bark);
                var tin = Vector3.Create(0.45, 0.62, 0.55);
                var tinDark = Vector3.Create(0.3, 0.44, 0.38);
                _box(m, Vector3.Create(-0.016, -0.05, -0.014), Vector3.Create(0.016, -0.012, 0.014), tin, dark: tinDark);
                _prism(m, Vector3.Create(0.016, -0.02, 0.0), Vector3.Create(0.04, -0.045, 0.0), 0.0035, 5L, tin, tinDark);
                break;
            case var c7_ when c7_ == CombatItems.Espada:
                // De madera dura (`combate.md` §18.24): hoja de madera clara con el
                // filo más claro, guarda de madera oscura y mango de cuero.
                var hard = Vector3.Create(0.74, 0.52, 0.3);
                var hardDark = Vector3.Create(0.56, 0.38, 0.2);
                var edge = Vector3.Create(0.9, 0.76, 0.56);
                _prism(m, Vector3.Create(0.0, 0.012, 0.0), Vector3.Create(0.0, -0.012, 0.0), 0.0042, 5L, _leather, _leatherDark);
                _prism(m, Vector3.Create(0.0, 0.0125, 0.0), Vector3.Create(0.0, 0.017, 0.0), 0.0055, 5L, _bark, _barkDark);
                _box(m, Vector3.Create(-0.017, -0.018, -0.0045), Vector3.Create(0.017, -0.012, 0.0045), _bark, dark: _barkDark, face: _bark);
                // La hoja más ancha: en la vista se lee la cara (§18.26).
                _box(m, Vector3.Create(-0.0062, -0.1, -0.0018), Vector3.Create(0.0062, -0.018, 0.0018), hard, dark: hardDark, face: hard);
                foreach (double x in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    _box(m, Vector3.Create((x > 0L) ? 0.0062 : -0.0082, -0.1, -0.0012), Vector3.Create((x > 0L) ? 0.0082 : -0.0062, -0.018, 0.0012), edge, dark: edge * 0.85, face: edge);
                }
                _prism(m, Vector3.Create(0.0, -0.1, 0.0), Vector3.Create(0.0, -0.113, 0.0), 0.0082, 4L, edge, hard);
                break;
            case var c8_ when c8_ == CombatItems.EspadaEscudo:
                // La espada de la derecha (el escudo va aparte, `shield`).
                return Held(CombatItems.Espada);
            case var c9_ when c9_ == CombatItems.Mandoble:
                // Más larga y ancha, con mango para las dos manos (§17.2).
                // Acero claro con el filo brillante y mango de cuero (§18.24).
                var steel = Vector3.Create(0.62, 0.68, 0.8);
                var steelDark = Vector3.Create(0.44, 0.49, 0.6);
                var shine = Vector3.Create(0.88, 0.93, 1.0);
                _prism(m, Vector3.Create(0.0, 0.03, 0.0), Vector3.Create(0.0, -0.014, 0.0), 0.0047, 5L, _leather, _leatherDark);
                _box(m, Vector3.Create(-0.023, -0.021, -0.0055), Vector3.Create(0.023, -0.014, 0.0055), steelDark, face: steel * 0.85);
                _box(m, Vector3.Create(-0.0062, -0.15, -0.002), Vector3.Create(0.0062, -0.021, 0.002), steel, dark: steelDark, face: steel);
                foreach (double x in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    _box(m, Vector3.Create((x > 0L) ? 0.0062 : -0.0082, -0.15, -0.0013), Vector3.Create((x > 0L) ? 0.0082 : -0.0062, -0.021, 0.0013), shine, dark: shine * 0.85, face: shine);
                }
                _prism(m, Vector3.Create(0.0, -0.15, 0.0), Vector3.Create(0.0, -0.167, 0.0), 0.0082, 4L, shine, steel);
                break;
            case var c10_ when c10_ == CombatItems.Baston:
                // Bastón (§17.4): largo, nudoso, con una piedra clara en la punta.
                _prism(m, Vector3.Create(0.0, 0.05, 0.0), Vector3.Create(0.002, -0.06, 0.0), 0.0038, 5L, _bark, _barkDark);
                _prism(m, Vector3.Create(0.002, -0.06, 0.0), Vector3.Create(-0.002, -0.15, 0.0), 0.0034, 5L, _bark, _barkDark);
                _prism(m, Vector3.Create(-0.002, -0.15, 0.0), Vector3.Create(0.004, -0.17, 0.0), 0.0055, 5L, _bark, _barkDark);
                _prism(m, Vector3.Create(0.004, -0.168, 0.0), Vector3.Create(0.004, -0.186, 0.0), 0.0065, 4L, Vector3.Create(0.75, 0.85, 1.0), Vector3.Create(0.45, 0.55, 0.8));
                break;
            case var c11_ when c11_ == CombatItems.Varita:
                // Varita (§17.4): corta y fina, punta de resina.
                _prism(m, Vector3.Create(0.0, 0.012, 0.0), Vector3.Create(0.0, -0.06, 0.0), 0.0025, 5L, _wood, _bark);
                _prism(m, Vector3.Create(0.0, -0.06, 0.0), Vector3.Create(0.0, -0.07, 0.0), 0.0032, 4L, Vector3.Create(0.95, 0.7, 0.3), Vector3.Create(0.7, 0.45, 0.15));
                break;
            case var c12_ when c12_ == CombatItems.Lanza:
                _prism(m, Vector3.Create(0.0, 0.03, 0.0), Vector3.Create(0.0, -0.13, 0.0), 0.0035, 5L, _wood, _bark);
                // Punta de hueso (Lanza de hueso, §18.24): marfil claro.
                _prism(m, Vector3.Create(0.0, -0.128, 0.0), Vector3.Create(0.0, -0.157, 0.0), 0.0065, 4L, Vector3.Create(0.93, 0.89, 0.78), Vector3.Create(0.76, 0.71, 0.6));
                break;
            case var c13_ when c13_ == CombatItems.Maza:
                _prism(m, Vector3.Create(0.0, 0.01, 0.0), Vector3.Create(0.0, -0.07, 0.0), 0.0045, 5L, _wood, _bark);
                _box(m, Vector3.Create(-0.013, -0.095, -0.013), Vector3.Create(0.013, -0.068, 0.013), _stone, dark: _stone * 0.7);
                break;
            case var c14_ when c14_ == CombatItems.Arco:
            case var c15_ when c15_ == CombatItems.ArcoCobre:
            case var c16_ when c16_ == CombatItems.ArcoHierro || BowForm.IsShort(c16_):
                // La madera del arco y la cuerda clara y con grosor: se tiene que
                // ver (§17.3). Los de tier, con sus refuerzos (§5.0.2).
                BowLimbs(m, BowTiers.Of(id));
                _prism(m, BowTip(-1.0, BowForm.Size(id)), BowTip(1.0, BowForm.Size(id)), 0.0013, 3L, Vector3.Create(0.95, 0.92, 0.82), Vector3.Create(0.8, 0.77, 0.68));
                break;
            case var c17_ when c17_ == LiquidItems.Balde:
            case var c18_ when c18_ == LiquidItems.BaldeAgua:
                // Colgado del asa (`combate.md` §18.28): el puño en el origen, en
                // lo alto del asa; la boca hacia +Y y el balde debajo. La mano lo
                // gira para que la boca quede siempre arriba (`HangPose`).
                // Abierto (`water.md` §12.4, 2026-12-10): paredes por fuera y por
                // dentro, fondo hondo y oscuro; el agua del lleno es un nodo
                // aparte ([bucketWater]) que chapotea. Antes la tapa del aro era
                // opaca y el lleno era un disco pegado encima.
                _bucketTub(m);
                // El asa de metal: medio arco de un lado de la boca al otro.
                const long n = 6;
                for (long k = 0; k < n; k++)
                {
                    Vector3 at(long i)
                    {
                        double a = (System.Math.PI * i) / n;
                        return Vector3.Create(0.0205 * System.Math.Cos(a), (-BucketRim) + BucketRim * System.Math.Sin(a), 0.0);
                    }
                    _prism(m, at(k), at(k + 1), 0.0012, 4L, metal, metalDark);
                }
                break;
            case var c19_ when c19_ == Items.Cana:
                _prism(m, Vector3.Create(0.0, 0.015, 0.0), Vector3.Create(0.0, -0.16, 0.0), 0.0028, 5L, _wood, _bark);
                break;
            case var c20_ when c20_ == MapItems.Catalejo:
                // El catalejo (`mapa_y_marcas.md` §6): tubo de cuero y, más fino,
                // el de latón; aros en las juntas.
                var brass = Vector3.Create(0.85, 0.68, 0.32);
                var brassDark = Vector3.Create(0.6, 0.45, 0.2);
                _prism(m, Vector3.Create(0.0, 0.02, 0.0), Vector3.Create(0.0, -0.04, 0.0), 0.011, 8L, Vector3.Create(0.48, 0.3, 0.18), Vector3.Create(0.36, 0.22, 0.13));
                _prism(m, Vector3.Create(0.0, -0.04, 0.0), Vector3.Create(0.0, -0.085, 0.0), 0.008, 8L, brass, brassDark);
                _prism(m, Vector3.Create(0.0, 0.022, 0.0), Vector3.Create(0.0, 0.012, 0.0), 0.0125, 8L, brass, brassDark);
                _prism(m, Vector3.Create(0.0, -0.036, 0.0), Vector3.Create(0.0, -0.044, 0.0), 0.0115, 8L, brass, brassDark);
                break;
            case var c21_ when c21_ == Items.Baya:
                HeldBerries(m);
                break;
            case var c22_ when (TreeSeeds.SpeciesOf(id) is not null):
                HeldSeed(m, TreeSeeds.SpeciesOf(id).Value);
                break;
            default:
                var fish = FishCatalog.ByItem(id);
                if (fish is null)
                {
                    return null;
                }
                HeldFish(m, fish.Color);
                break;
        }
        return m;
    }

    /// <summary>
    /// Una semilla de árbol en la mano (`recursos.md` §5.16), con «arriba»
    /// en −Y como lo empuñado: bellota con su capuchón, piña con escamas,
    /// sámara o amento alargados, nuez redonda. [kind]: especie
    /// (`PlantKind`).
    /// </summary>
    public static void HeldSeed(MeshArrays m, long kind)
    {
        var brown = Vector3.Create(0.55, 0.36, 0.18);
        var brownDark = Vector3.Create(0.38, 0.24, 0.12);
        var cap = Vector3.Create(0.42, 0.33, 0.2);
        var capDark = Vector3.Create(0.3, 0.23, 0.13);
        switch (kind)
        {
            case 1:
                // bellota
                _lathe(m, Vector3.Create(0.0, -0.02, 0.0), DartList<(double, double)>.Of(new (double, double)[]
                {
                    (-1.0, 0.0),
                    (-0.6, 0.8),
                    (0.1, 1.0),
                    (0.6, 0.85),
                    (1.0, 0.0),
                }), 0.014, 0.009, 0.009, brown, brownDark);
                _lathe(m, Vector3.Create(0.0, -0.008, 0.0), DartList<(double, double)>.Of(new (double, double)[] { (-1.0, 0.0), (-0.4, 1.0), (0.6, 1.05), (1.0, 0.2) }), 0.006, 0.0105, 0.0105, cap, capDark);
                _prism(m, Vector3.Create(0.0, -0.003, 0.0), Vector3.Create(0.0, 0.004, 0.0), 0.0014, 4L, capDark, capDark);
                break;
            case 2:
                // piña
                var scale = Vector3.Create(0.5, 0.33, 0.17);
                var scaleDark = Vector3.Create(0.34, 0.21, 0.1);
                _lathe(m, Vector3.Create(0.0, -0.024, 0.0), DartList<(double, double)>.Of(new (double, double)[]
                {
                    (-1.0, 0.0),
                    (-0.7, 0.75),
                    (-0.1, 1.0),
                    (0.5, 0.8),
                    (1.0, 0.0),
                }), 0.022, 0.011, 0.011, scale, scaleDark);
                for (long k = 0; k < 8; k++)
                {
                    double a = ((k * System.Math.PI) / 4L) + (D.IsEven(k) ? (double)(0L) : (double)(0.4));
                    double y = (-0.012) - 0.003 * k;
                    var o = Vector3.Create(System.Math.Cos(a) * 0.011, y, System.Math.Sin(a) * 0.011);
                    _prism(m, o, (o * 1.35) + Vector3.Create(0.0, -0.004, 0.0), 0.0026, 3L, scale, scaleDark);
                }
                break;
            case 3:
                // sámara de abedul: semilla con dos alas
                var wing = Vector3.Create(0.82, 0.72, 0.5);
                var wingDark = Vector3.Create(0.66, 0.55, 0.36);
                _lathe(m, Vector3.Create(0.0, -0.016, 0.0), DartList<(double, double)>.Of(new (double, double)[] { (-1.0, 0.0), (0.0, 1.0), (1.0, 0.0) }), 0.008, 0.004, 0.004, brown, brownDark);
                foreach (double x in DartList<double>.Of(new double[] { -1.0, 1.0 }))
                {
                    var a = Vector3.Create(0.0, -0.009, 0.0);
                    var b = Vector3.Create(0.0, -0.023, 0.0);
                    var tip = Vector3.Create(0.017 * x, -0.018, 0.001);
                    var top = Vector3.Create(0.012 * x, -0.008, 0.001);
                    m.Tri(a, top, tip, wing, wing, wing);
                    m.Tri(a, tip, top, wingDark, wingDark, wingDark);
                    m.Tri(a, tip, b, wing, wing, wing);
                    m.Tri(a, b, tip, wingDark, wingDark, wingDark);
                }
                break;
            case 4:
                // amento de sauce: alargado y lanudo
                var fluff = Vector3.Create(0.86, 0.84, 0.66);
                var fluffDark = Vector3.Create(0.7, 0.68, 0.5);
                _lathe(m, Vector3.Create(0.0, -0.026, 0.0), DartList<(double, double)>.Of(new (double, double)[] { (-1.0, 0.0), (-0.7, 0.85), (0.5, 1.0), (1.0, 0.0) }), 0.024, 0.006, 0.006, fluff, fluffDark);
                _prism(m, Vector3.Create(0.0, -0.002, 0.0), Vector3.Create(0.0, 0.004, 0.0), 0.0013, 4L, brownDark, brownDark);
                break;
            default:
                // nuez del bosque
                _lathe(m, Vector3.Create(0.0, -0.016, 0.0), DartList<(double, double)>.Of(new (double, double)[]
                {
                    (-1.0, 0.0),
                    (-0.5, 0.9),
                    (0.3, 1.0),
                    (0.8, 0.7),
                    (1.0, 0.0),
                }), 0.013, 0.011, 0.011, brown * 1.1, brownDark);
                break;
        }
    }

    public static MeshArrays Sprout()
    {
        var m = new MeshArrays();
        var soil = Vector3.Create(0.36, 0.26, 0.16);
        var soilDark = Vector3.Create(0.26, 0.18, 0.11);
        var stem = Vector3.Create(0.42, 0.6, 0.25);
        var stemDark = Vector3.Create(0.3, 0.44, 0.18);
        var leaf = Vector3.Create(0.38, 0.68, 0.26);
        var leafDark = Vector3.Create(0.26, 0.5, 0.18);
        // Montoncito de tierra.
        _lathe(m, Vector3.Create(0.0, 0.004, 0.0), DartList<(double, double)>.Of(new (double, double)[] { (-1.0, 1.0), (0.0, 0.8), (1.0, 0.0) }), 0.006, 0.045, 0.045, soil, soilDark);
        _prism(m, Vector3.Create(0.0, 0.005, 0.0), Vector3.Create(0.004, 0.1, 0.0), 0.0035, 5L, stem, stemDark);
        void blade(Vector3 @base, Vector3 tip, Vector3 side)
        {
            var mid = (@base + tip) * 0.5;
            var a = mid + side;
            var b = mid - side;
            var lift = Vector3.Create(0.0, 0.006, 0.0);
            m.Tri(@base, a + lift, tip, leaf, leaf, leaf);
            m.Tri(@base, tip, a + lift, leafDark, leafDark, leafDark);
            m.Tri(@base, tip, b + lift, leaf, leaf, leaf);
            m.Tri(@base, b + lift, tip, leafDark, leafDark, leafDark);
        }
        var top = Vector3.Create(0.004, 0.1, 0.0);
        blade(Vector3.Create(0.002, 0.06, 0.0), Vector3.Create(0.05, 0.085, 0.01), Vector3.Create(0.0, 0.0, 0.013));
        blade(Vector3.Create(0.002, 0.06, 0.0), Vector3.Create(-0.045, 0.08, -0.012), Vector3.Create(0.0, 0.0, 0.012));
        blade(top, top + Vector3.Create(0.01, 0.03, 0.02), Vector3.Create(0.009, 0.0, -0.004));
        return m;
    }

    /// <summary>
    /// Las bayas en la mano (`primera_persona.md` §12.2): racimo de tres
    /// sobre el puño, con tallo y hoja. Como lo empuñado, «arriba» es −Y.
    /// </summary>
    public static void HeldBerries(MeshArrays m)
    {
        var red = Vector3.Create(0.72, 0.1, 0.16);
        var redDark = Vector3.Create(0.5, 0.06, 0.1);
        var leaf = Vector3.Create(0.3, 0.55, 0.22);
        var leafDark = Vector3.Create(0.2, 0.38, 0.15);
        _prism(m, Vector3.Create(0.0, 0.004, 0.0), Vector3.Create(0.0, -0.026, 0.0), 0.0012, 4L, leaf, leafDark);
        foreach (var it23_ in DartList<(Vector3, double)>.Of(new (Vector3, double)[]
        {
            (Vector3.Create(-0.007, -0.012, 0.003), 0.0075),
            (Vector3.Create(0.007, -0.014, -0.002), 0.007),
            (Vector3.Create(0.0, -0.024, 0.004), 0.0068),
        }))
        {
            var c = it23_.Item1;
            double r = it23_.Item2;
            _lathe(m, c, DartList<(double, double)>.Of(new (double, double)[]
            {
                (-1.0, 0.0),
                (-0.55, 0.85),
                (0.2, 1.0),
                (0.8, 0.6),
                (1.0, 0.0),
            }), r, r, r, red, redDark);
        }
        // La hoja: un rombo plano junto al tallo.
        var a = Vector3.Create(0.0, -0.026, 0.0);
        var tip = Vector3.Create(0.016, -0.036, 0.002);
        var s1 = Vector3.Create(0.007, -0.027, 0.0055);
        var s2 = Vector3.Create(0.009, -0.035, -0.004);
        m.Tri(a, s1, tip, leaf, leaf, leaf);
        m.Tri(a, tip, s1, leafDark, leafDark, leafDark);
        m.Tri(a, tip, s2, leaf, leaf, leaf);
        m.Tri(a, s2, tip, leafDark, leafDark, leafDark);
    }

    /// <summary>
    /// Un pez en la mano (`primera_persona.md` §12.2): cuerpo en rombo de
    /// 6 lados, de lado (la cara mira ±Z, como la hoja de la espada),
    /// agarrado de la cabeza (+Y, en el puño) con la cola al frente (−Y):
    /// la aleta de la cola es lo que lo hace leer como pez. [rgb]: el lomo
    /// de la especie (`FishDef.color`); la panza, más clara.
    /// </summary>
    public static void HeldFish(MeshArrays m, long rgb)
    {
        var back = Vector3.Create((double)((D.Shr(rgb, 16)) & 0xff) / 255, (double)((D.Shr(rgb, 8)) & 0xff) / 255, (double)(rgb & 0xff) / 255);
        var belly = back + ((Vector3.All(1.0) - back) * 0.25);
        _lathe(m, Vector3.Create(0.0, -0.028, 0.0), DartList<(double, double)>.Of(new (double, double)[]
        {
            (-1.0, 0.22),
            (-0.45, 0.7),
            (0.2, 1.0),
            (0.7, 0.62),
            (1.0, 0.0),
        }), 0.03, 0.011, 0.0042, back, belly);
        // La cola: abanico en V, de los dos lados.
        var tc = back * 0.85;
        var root = Vector3.Create(0.0, -0.056, 0.0);
        var t1 = Vector3.Create(0.013, -0.08, 0.0);
        var t2 = Vector3.Create(-0.013, -0.08, 0.0);
        var notch = Vector3.Create(0.0, -0.071, 0.0);
        foreach (var it24_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (t1, notch), (notch, t2) }))
        {
            var a = it24_.Item1;
            var b = it24_.Item2;
            m.Tri(root, a, b, tc, tc, tc);
            m.Tri(root, b, a, tc, tc, tc);
        }
        // La aleta del lomo.
        var f0 = Vector3.Create(0.0095, -0.018, 0.0);
        var f1 = Vector3.Create(0.0075, -0.04, 0.0);
        var f2 = Vector3.Create(0.017, -0.034, 0.0);
        m.Tri(f0, f1, f2, tc, tc, tc);
        m.Tri(f0, f2, f1, tc, tc, tc);
        // Los ojos, de los dos lados, cerca del hocico.
        var eye = Vector3.Create(0.05, 0.05, 0.06);
        foreach (double z in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            _box(m, Vector3.Create(0.0015, -0.007, (z > 0L) ? 0.0024 : -0.0036), Vector3.Create(0.0045, -0.004, (z > 0L) ? 0.0036 : -0.0024), eye);
        }
    }

    /// <summary>
    /// Un cuerpo de revolución facetado (6 lados) alrededor de Y, centrado
    /// en [c]: [profile] son pares (y de −1 a 1, radio de 0 a 1); mide
    /// [halfLen] de largo a cada lado, [rx] de ancho en X y [rz] en Z. Las
    /// caras de +X llevan [top] y las de −X [low].
    /// </summary>
    public static void _lathe(MeshArrays m, Vector3 c, DartList<(double, double)> profile, double halfLen, double rx, double rz, Vector3 top, Vector3 low)
    {
        const long sides = 6;
        Vector3 at(long i, long k)
        {
            var (y, r) = profile[i];
            double a = (k * 2 * System.Math.PI) / sides;
            return c + Vector3.Create(System.Math.Cos(a) * r * rx, y * halfLen, System.Math.Sin(a) * r * rz);
        }
        for (long i = 0; i + 1 < profile.Length; i++)
        {
            for (long k = 0; k < sides; k++)
            {
                long k2 = D.Mod((k + 1), sides);
                double mid = System.Math.Cos(((k + 0.5) * 2L * System.Math.PI) / sides);
                var col = ((top * (0.5 + 0.5 * mid)) + (low * (0.5 - 0.5 * mid))) * (D.IsEven(i) ? 1.0 : 0.92);
                var a = at(i, k);
                var b = at(i, k2);
                var d = at(i + 1, k);
                var e = at(i + 1, k2);
                m.Tri(a, d, b, col, col, col);
                m.Tri(b, d, e, col, col, col);
            }
        }
    }

    /// <summary>
    /// El cuerpo del balde abierto: paredes de afuera (madera en duelas),
    /// el aro oscuro de la boca, paredes de adentro y el fondo de adentro
    /// más oscuros (se lee vacío de un vistazo) y la base.
    /// </summary>
    public static void _bucketTub(MeshArrays m)
    {
        const long sides = 8;
        const double ro = 0.02;
        const double ri = 0.0172;
        const double rr = 0.0215;
        double top = -BucketRim;
        double bottom = -0.065;
        double floor = -0.06;
        Vector3 ring(double r, long k, double y)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            return Vector3.Create(r * System.Math.Cos(a), y, r * System.Math.Sin(a));
        }
        var inner = _bark * 0.55;
        var innerDark = _barkDark * 0.6;
        for (long k = 0; k < sides; k++)
        {
            long k1 = D.Mod((k + 1), sides);
            Vector3 shade = D.IsEven(k) ? _wood : _bark;
            // Afuera.
            m.Tri(ring(ro, k, top), ring(ro, k1, bottom), ring(ro, k, bottom), shade, shade, shade);
            m.Tri(ring(ro, k, top), ring(ro, k1, top), ring(ro, k1, bottom), shade, shade, shade);
            // El aro de la boca (banda de afuera y la tapa hasta adentro).
            double ry = top + 0.001;
            double rb = top - 0.004;
            m.Tri(ring(rr, k, ry), ring(rr, k1, rb), ring(rr, k, rb), _bark, _bark, _bark);
            m.Tri(ring(rr, k, ry), ring(rr, k1, ry), ring(rr, k1, rb), _bark, _bark, _bark);
            m.Tri(ring(rr, k, ry), ring(ri, k, ry), ring(ri, k1, ry), _barkDark, _barkDark, _barkDark);
            m.Tri(ring(rr, k, ry), ring(ri, k1, ry), ring(rr, k1, ry), _barkDark, _barkDark, _barkDark);
            // Adentro (mirando al centro).
            Vector3 ish = D.IsEven(k) ? inner : innerDark;
            m.Tri(ring(ri, k, ry), ring(ri, k, floor), ring(ri, k1, floor), ish, ish, ish);
            m.Tri(ring(ri, k, ry), ring(ri, k1, floor), ring(ri, k1, ry), ish, ish, ish);
            // El fondo de adentro y la base.
            m.Tri(Vector3.Create(0.0, floor, 0.0), ring(ri, k1, floor), ring(ri, k, floor), innerDark, innerDark, innerDark);
            m.Tri(Vector3.Create(0.0, bottom, 0.0), ring(ro, k, bottom), ring(ro, k1, bottom), _barkDark, _barkDark, _barkDark);
        }
    }

    /// <summary>
    /// El agua del balde lleno (`water.md` §12.4): un disco en el origen
    /// (arriba +Y) que va en [bucketWaterAt] bajo el puño y se ladea solo
    /// (chapoteo). Azul con un brillo claro al centro: se lee lleno.
    /// </summary>
    public static MeshArrays BucketWater()
    {
        var m = new MeshArrays();
        const long sides = 10;
        const double r = 0.0168;
        var edge = Vector3.Create(0.3, 0.58, 0.86);
        var mid = Vector3.Create(0.62, 0.84, 1.0);
        for (long k = 0; k < sides; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / sides;
            double a1 = ((k + 1) * 2 * System.Math.PI) / sides;
            var p0 = Vector3.Create(r * System.Math.Cos(a0), 0.0, r * System.Math.Sin(a0));
            var p1 = Vector3.Create(r * System.Math.Cos(a1), 0.0, r * System.Math.Sin(a1));
            m.Tri2(new Vector3(default(Vector3.CtorZero)), p1, p0, mid, edge, edge);
        }
        return m;
    }

    /// <summary>Las puntas del arco: [side] 1 arriba (+Y), −1 abajo.</summary>
    public static Vector3 BowTip(double side, double size = 1.0)
    {
        return Vector3.Create(-BowDepth, side * BowHalf * size, 0.0);
    }

    /// <summary>
    /// La madera del arco (`combate.md` §18.17) en el plano XY: el **agarre
    /// en el origen** (antes era la cuerda: la mano del cuerpo tomaba la
    /// cuerda), la curva hacia +X y las puntas atrás, en [bowTip]. Sin
    /// cuerda: el cuerpo en 3.ª persona la arma hasta la mano que tira.
    ///
    /// Con [tier] de metal (§5.0.2), el tier se ve: anillos del metal en el
    /// agarre y en cada brazo, y las puntas forradas; el compuesto, además,
    /// de madera oscura.
    /// </summary>
    public static MeshArrays BowLimbs(MeshArrays into = null, (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)? tier = default)
    {
        var m = into ?? new MeshArrays();
        var t = (tier is { } t25_ ? t25_.Tint : default(DartList<double>));
        Vector3 wood = ((tier is not null) && tier.Value.Tier >= 3) ? _bark : _wood;
        Vector3 bark = ((tier is not null) && tier.Value.Tier >= 3) ? _barkDark : _bark;
        const long n = 6;
        double half = BowHalf * BowForm.Size(tier?.Id);
        Vector3 at(long k)
        {
            double t2 = ((double)k / n) * 2L - 1L;
            return Vector3.Create(BowDepth * (1L - t2 * t2) - BowDepth, t2 * half, 0.0);
        }
        for (long k = 0; k < n; k++)
        {
            // Más grueso en el agarre que en las puntas.
            double mid = 1L - System.Math.Abs((((k + 0.5) / n) * 2L - 1L));
            _prism(m, at(k), at(k + 1), 0.0024 + 0.0012 * mid, 5L, wood, bark);
        }
        if (t is not null)
        {
            var metal = Vector3.Create(t[0], t[1], t[2]);
            var dark = metal * 0.7;
            // Anillos: el agarre y un punto de cada brazo.
            foreach (long k in DartList<long>.Of(new long[] { 1L, 3L, 5L }))
            {
                var c = at(k);
                var d = (at(k + 1) - at(k - 1)).Normalized();
                double w = (k == 3) ? 0.012 : 0.005;
                _prism(m, c - (d * (w / 2L)), c + (d * (w / 2L)), 0.0046, 6L, metal, dark);
            }
            // Las puntas, forradas.
            foreach (long k in DartList<long>.Of(new long[] { 0L, n }))
            {
                var c = at(k);
                var d = (at((k == 0) ? 1L : n - 1) - c).Normalized();
                _prism(m, c, c + (d * 0.01), 0.0034, 5L, metal, dark);
            }
        }
        return m;
    }

    /// <summary>
    /// El escudo de la mano izquierda (`combate.md` §17.2): redondo y
    /// facetado, de tablas con una cruzada y el umbo de metal. Plano en XY (la
    /// cara hacia +Z), el agarre en el origen.
    /// </summary>
    public static MeshArrays Shield()
    {
        var m = new MeshArrays();
        var metal = Vector3.Create(0.74, 0.76, 0.8);
        var metalDark = Vector3.Create(0.52, 0.54, 0.6);
        // El borde de metal: un octógono apenas más grande, detrás de la
        // madera (§18.24).
        _prism(m, Vector3.Create(0.0, 0.0, -0.0034), Vector3.Create(0.0, 0.0, 0.0034), 0.0545, 8L, metal, metalDark, caps: metalDark);
        // Las tablas, claras de las dos caras.
        _prism(m, Vector3.Create(0.0, 0.0, -0.004), Vector3.Create(0.0, 0.0, 0.004), 0.05, 8L, _wood, _bark, caps: _wood * 0.95);
        // Las juntas de las tablas (de las dos caras).
        foreach (double x in DartList<double>.Of(new double[] { -0.025, 0.0, 0.025 }))
        {
            double h = System.Math.Sqrt(0.05 * 0.05 - x * x) * 0.92;
            foreach (double z in DartList<double>.Of(new double[] { 0.004, -0.0047 }))
            {
                _box(m, Vector3.Create(x - 0.0009, -h, z), Vector3.Create(x + 0.0009, h, z + 0.0007), _barkDark, face: _barkDark);
            }
        }
        // Una tabla cruzada, el umbo al frente y la correa de cuero detrás.
        _box(m, Vector3.Create(-0.046, -0.006, 0.0047), Vector3.Create(0.046, 0.006, 0.006), _bark, face: _bark);
        _prism(m, Vector3.Create(0.0, 0.0, 0.004), Vector3.Create(0.0, 0.0, 0.013), 0.012, 6L, metal, metalDark, caps: metal);
        _box(m, Vector3.Create(-0.014, -0.0045, -0.0062), Vector3.Create(0.014, 0.0045, -0.004), _leather, face: _leather);
        return m;
    }

    /// <summary>
    /// Lo que se ve en la mano: su modelo empuñado o, si es comida y no tiene
    /// uno, el mismo del suelo (`primera_persona.md` §13).
    /// </summary>
    public static MeshArrays InHand(string id)
    {
        if (FoodMesh.Dish(id, -1) is { } dish) return dish;
        if (Held(id) is { } m) return m;
        return Items.Of(id)?.Kind == ItemKind.Food ? Item(id) : null;
    }

    /// <summary>El objeto [id] suelto en el suelo (o en la mano, para la barra).</summary>
    public static MeshArrays Item(string id)
    {
        if (Combat.Domain.ForgedBlade.Of(id) is { } forged) return Combat.Data.ForgedMesh.Lying(forged);
        switch (id)
        {
            case var c26_ when c26_ == Items.Madera:
                var m = new MeshArrays();
                m.AddAll(Log(), D.Also(Matrix4.Translation(Vector3.Create(0.0, 0.018, 0.0)), o27_ =>
                {
                    o27_.RotateZ(System.Math.PI / 2L);
                    o27_.ScaleByDouble(0.018, 0.07, 0.018, 1.0);
                }));
                return m;
            case var c28_ when c28_ == Items.Palo:
                return Branch();
            case var c29_ when c29_ == Items.Hoja:
                var m2 = new MeshArrays();
                var g = Vector3.Create(0.3, 0.52, 0.2);
                var d = Vector3.Create(0.2, 0.36, 0.12);
                for (long k = 0; k < 3; k++)
                {
                    double a = k * 2.1;
                    var dir = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
                    var side = Vector3.Create(-dir.Z, 0.0, dir.X) * 0.018;
                    var tip = (dir * 0.06) + Vector3.Create(0.0, 0.012, 0.0);
                    var mid = (dir * 0.03) + Vector3.Create(0.0, 0.008, 0.0);
                    m2.Tri2(Vector3.Create(0.0, 0.004, 0.0), mid + side, tip, g, g, d);
                    m2.Tri2(Vector3.Create(0.0, 0.004, 0.0), tip, mid - side, g, d, g);
                }
                return m2;
            case var c30_ when c30_ == Items.Fibra:
                var m3 = new MeshArrays();
                m3.AddAll(TallGrass(), D.Also(Matrix4.RotationZ(System.Math.PI / 2.2), o31_ => { o31_.ScaleByDouble(0.5, 0.5, 0.5, 1.0); }));
                return m3;
            case var c32_ when c32_ == Items.Piedra:
                return Pebble(seed: 3L);
            case var c33_ when c33_ == Items.Pedernal:
                return Pebble(flint: true, seed: 5L);
            case var c34_ when c34_ == Items.Carbon:
                return _tint(Pebble(seed: 7L), Vector3.Create(0.16, 0.14, 0.13));
            case var c35_ when c35_ == Items.Resina:
                var m4 = new MeshArrays();
                m4.AddAll(Flame(), D.Also(Matrix4.Translation(Vector3.Create(0.0, 0.012, 0.0)), o36_ => { o36_.ScaleByDouble(0.02, 0.02, 0.02, 1.0); }));
                return _tint(m4, Vector3.Create(0.9, 0.55, 0.12));
            case var c37_ when c37_ == Items.Cuerda:
                var m5 = new MeshArrays();
                for (long k = 0; k < 8; k++)
                {
                    double a = (k * System.Math.PI) / 4L;
                    double b = ((k + 1) * System.Math.PI) / 4L;
                    _prism(m5, Vector3.Create(System.Math.Cos(a) * 0.03, 0.006, System.Math.Sin(a) * 0.03), Vector3.Create(System.Math.Cos(b) * 0.03, 0.006, System.Math.Sin(b) * 0.03), 0.005, 4L, Vector3.Create(0.7, 0.6, 0.38), Vector3.Create(0.5, 0.42, 0.26));
                }
                return m5;
            case var c38_ when c38_ == Items.Baya:
                var m6 = new MeshArrays();
                for (long k = 0; k < 3; k++)
                {
                    var p = Pebble(seed: 10 + k);
                    m6.AddAll(_tint(p, Vector3.Create(0.75, 0.12, 0.2)), D.Also(Matrix4.Translation(Vector3.Create(k * 0.02 - 0.02, 0.0, (D.Mod(k, 2)) * 0.015)), o39_ => { o39_.ScaleByDouble(0.4, 0.6, 0.4, 1.0); }));
                }
                return m6;
            case var c40_ when c40_ == Items.Hacha:
                var o41_ = new MeshArrays();
                o41_.AddAll(Axe(), D.Also(Matrix4.RotationZ(System.Math.PI / 2L), o42_ => { o42_.TranslateByDouble(0.0, 0.04, 0.0, 1.0); }));
                return o41_;
            case var c43_ when c43_ == Items.Antorcha:
                var o44_ = new MeshArrays();
                o44_.AddAll(Torch(), D.Also(Matrix4.RotationZ(System.Math.PI / 2L), o45_ => { o45_.TranslateByDouble(0.0, 0.04, 0.0, 1.0); }));
                return o44_;
            case var c46_ when c46_ == Items.Fogata:
                var o47_ = new MeshArrays();
                o47_.AddAll(Campfire(), Matrix4.Diagonal3Values(0.5, 0.5, 0.5));
                return o47_;
            case var c48_ when c48_ == Items.Lecho:
                var o49_ = new MeshArrays();
                o49_.AddAll(Bed(), Matrix4.Diagonal3Values(0.4, 0.4, 0.4));
                return o49_;
            case var c50_ when c50_ == Items.Trampa:
                var o51_ = new MeshArrays();
                o51_.AddAll(Trap(), Matrix4.Diagonal3Values(0.6, 0.6, 0.6));
                return o51_;
            case var c52_ when c52_ == MapItems.Catalejo:
                var m7 = new MeshArrays();
                _prism(m7, Vector3.Create(-0.05, 0.011, 0.0), Vector3.Create(0.01, 0.011, 0.0), 0.011, 8L, Vector3.Create(0.48, 0.3, 0.18), Vector3.Create(0.36, 0.22, 0.13));
                _prism(m7, Vector3.Create(0.01, 0.011, 0.0), Vector3.Create(0.055, 0.011, 0.0), 0.008, 8L, Vector3.Create(0.85, 0.68, 0.32), Vector3.Create(0.6, 0.45, 0.2));
                return m7;
            case var c53_ when c53_ == ArrowKind.Of(c53_).Id:
                // Acostada en el suelo, centrada (`combate.md` §18.32): antes
                // caía el guijarro de respaldo y la flecha tirada no se veía.
                var o54_ = new MeshArrays();
                o54_.AddAll(ArrowMesh.Build(kind: ArrowKind.Of(id)), Matrix4.Translation(Vector3.Create(0.0, ArrowMesh.ShaftRadius + ArrowMesh.FeatherHeight, ArrowMesh.Length / 2L)));
                return o54_;
            case var c55_ when c55_ == Items.Cana:
                var m8 = new MeshArrays();
                _prism(m8, Vector3.Create(-0.07, 0.006, 0.0), Vector3.Create(0.07, 0.006, 0.0), 0.0035, 5L, _wood, _bark);
                return m8;
            default:
                return FoodMesh.Dish(id, 1) ?? Pebble(seed: 9L);
        }
    }

    /// <summary>Prisma de [sides] lados de [a] a [b] con radio [r].</summary>
    public static void _prism(MeshArrays m, Vector3 a, Vector3 b, double r, long sides, Vector3 c, Vector3 dark, Vector3 caps = null)
    {
        var axis = b - a;
        var dir = axis.Normalized();
        Vector3 helper = (System.Math.Abs(dir.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var u = dir.Cross(helper);
        u.Normalize();
        var v = dir.Cross(u);
        v.Normalize();
        var ring = D.Build(new DartList<Vector3>(), l56_ =>
        {
            for (long k = 0; k < sides; k++)
            {
                l56_.Add(((u * System.Math.Cos((k * 2 * System.Math.PI) / sides)) + (v * System.Math.Sin((k * 2 * System.Math.PI) / sides))) * r);
            }
        });
        for (long k = 0; k < sides; k++)
        {
            var p = ring[k];
            var q = ring[D.Mod((k + 1), sides)];
            Vector3 shade = D.IsEven(k) ? c : dark;
            m.Tri(a + p, b + q, b + p, shade, shade, shade);
            m.Tri(a + p, a + q, b + q, shade, shade, shade);
        }
        var cap = caps ?? dark;
        for (long k = 0; k < sides; k++)
        {
            var p = ring[k];
            var q = ring[D.Mod((k + 1), sides)];
            m.Tri(b, b + p, b + q, cap * 1.1, cap, cap);
            m.Tri(a, a + q, a + p, cap * 1.1, cap, cap);
        }
    }

    /// <summary>Caja alineada a los ejes de [lo] a [hi], con las caras hacia afuera.</summary>
    public static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c, Vector3 dark = null, Vector3 face = null)
    {
        var d = dark ?? (c * 0.7);
        // [face]: las caras ±Z (el plano de una hoja, que es lo que se ve).
        var fz = face ?? d;
        Vector3 p(long x, long y, long z)
        {
            return Vector3.Create((x == 0) ? lo.X : hi.X, (y == 0) ? lo.Y : hi.Y, (z == 0) ? lo.Z : hi.Z);
        }
        var mid = (lo + hi) * 0.5;
        void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col)
        {
            var n = (b - a).Cross(cc - a);
            var @out = ((a + cc) * 0.5) - mid;
            if (n.Dot(@out) < 0L)
            {
                m.Tri(a, cc, b, col, col, col);
                m.Tri(a, dd, cc, col, col, col);
            }
            else
            {
                m.Tri(a, b, cc, col, col, col);
                m.Tri(a, cc, dd, col, col, col);
            }
        }
        quad(p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 1L, 0L), p(0L, 1L, 0L), fz * 0.92);
        // −Z
        quad(p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L), fz);
        // +Z
        quad(p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(0L, 1L, 1L), c);
        // +Y
        quad(p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 0L, 1L), p(0L, 0L, 1L), d * 0.8);
        // −Y
        quad(p(0L, 0L, 0L), p(0L, 1L, 0L), p(0L, 1L, 1L), p(0L, 0L, 1L), d);
        // −X
        quad(p(1L, 0L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(1L, 0L, 1L), c * 0.9);
        // +X
    }

    public static MeshArrays _tint(MeshArrays src, Vector3 color)
    {
        // Recolorea una malla gris a [color] conservando su sombreado.
        var @out = new MeshArrays();
        float[] pos = src.Positions;
        uint[] idx = src.Indices;
        for (long k = 0; k < idx.Length; k += 3L)
        {
            Vector3 v(long i)
            {
                return Vector3.Create((double)pos[i * 3], (double)pos[i * 3 + 1], (double)pos[i * 3 + 2]);
            }
            @out.Tri(v((long)idx[k]), v((long)idx[k + 1]), v((long)idx[k + 2]), color, color * 0.9, color * 0.8);
        }
        return @out;
    }
}
