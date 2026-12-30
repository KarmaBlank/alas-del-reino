// Traducido de features/colossi/data/colossus_mesh.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Data;


/// <summary>
/// La malla de la tortuga colosal (`colosales.md` §7.2), con *skinning*:
/// cada vértice pegado a una de las 12 articulaciones de
/// [ColossusWalker]. Se arma en el marco del cuerpo en reposo (suelo en
/// y = 0). [reduced]: la de lejos (~10 % de los triángulos, sin pasto ni
/// garras). Sin motor: corre en un isolate y se prueba.
/// </summary>
public partial class ColossusMesh
{
    /// <summary>
    /// Lo sólido de encima del lomo para el choque (`colosales.md`
    /// §12.6.2): cápsulas de [ColossusProps.stride] números cada una, en el
    /// marco de reposo de su articulación.
    /// </summary>
    public readonly DartList<double> Props = new DartList<double>();
    /// <summary>
    /// Qué triángulos son qué ([partNames] y tramos [inicio, fin) en
    /// [partRanges]), para la prueba del lomo.
    /// </summary>
    public readonly DartList<string> PartNames = new DartList<string>();
    public readonly DartList<long> PartRanges = new DartList<long>();
    public readonly bool Reduced;
    /// <summary>La especie (`colosales.md` §9.4): caparazón, colores y lo de encima.</summary>
    public readonly ColossusKind Kind;
    public readonly double[] Rest;
    public readonly SkinnedArrays Arrays = new SkinnedArrays();
    public readonly DartRandom _rng = new DartRandom(151L);
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _plate;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _groove;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _moss;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _skin;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _belly;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _bone;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _eye;
    // Colores (Ghibli/BotW: cálidos, la sombra la tiñe el material).
    public Vector3 _rock;
    public Vector3 _grass;

    public ColossusMesh(bool reduced = false, ColossusKind kind = null)
    {
        kind ??= ColossusKind.Tortuga;
        this.Reduced = reduced;
        this.Kind = kind;
        this.Rest = ColossusWalker.RestFrames(kind.Dims);
        _paint();
        _part("caparazón", _shell);
        if (Kind.Plaza > 0L)
        {
            _part("plaza", _plaza);
        }
        _part("cuerpo", _body);
        _part("cabeza", _neckAndHead);
        _part("cola", _tail);
        for (long kLoop = 0; kLoop < 4; kLoop++)
        {
            long k = kLoop;
            // La raya y la ballena del planeta: sin patas de atrás (§7.1).
            bool front = ColossusShape.Front(k) > 0L;
            if (Kind.Dims.Legless)
            {
                continue;
            }
            if ((!front) && ((_st == TitanArchetype.SkyRay) || (_st == TitanArchetype.CloudWhale)))
            {
                continue;
            }
            if (_st == TitanArchetype.SkyRay)
            {
                _part("ala", () => { _rayWing(k); });
                continue;
            }
            _part(Kind.Fins ? "aleta" : "pata", () => { _leg(k); });
        }
        switch (_st)
        {
            case var c1_ when c1_ == TitanArchetype.Conch:
                _part("espiral", _spiral);
                _part("manto", _mantle);
                _part("tentáculos", _tentacles);
                break;
            case var c2_ when c2_ == TitanArchetype.IslandCrab:
                _part("caparazón", _carapace);
                _part("patas", _crabLegs);
                break;
            case var c3_ when c3_ == TitanArchetype.CloudWhale:
                _part("cola", _flukes);
                break;
            case var c4_ when c4_ == TitanArchetype.MountainSerpent:
                _part("crestas", _ridgeSpikes);
                break;
            case var c5_ when c5_ == TitanArchetype.Digger:
                _part("pala", _shovel);
                break;
            case var c6_ when c6_ == TitanArchetype.ForestBearer:
                _part("astas", _antlers);
                break;
            default:
                break;
        }
        if (!Reduced)
        {
            _shellLife();
        }
        // Al final: el color de cada cara gasta azar, y lo del lomo (rocas,
        // árboles) tiene que caer donde siempre.
        _part("uniones", _joins);
    }

    /// <summary>
    /// El esqueleto del planeta (`fauna_por_planeta.md` §7.1); null en modo
    /// clásico (todo como siempre).
    /// </summary>
    public TitanArchetype _st
    {
        get => Kind.Form.Generated ? (TitanArchetype)(Kind.Form.Archetype) : (TitanArchetype)(null);
    }

    /// <summary>
    /// Si el lomo lleva el caparazón de placas con borde dentado (solo el
    /// esqueleto caparazón y los de siempre).
    /// </summary>
    public bool _shellBack
    {
        get => (_st is null) || (_st == TitanArchetype.Shell);
    }

    public void _part(string name, System.Action build)
    {
        long from = Arrays.TriangleCount;
        build();
        PartNames.Add(name);
        var o7_ = PartRanges;
        o7_.Add(from);
        o7_.Add(Arrays.TriangleCount);
    }

    /// <summary>Una cápsula sólida (centro, eje, radio, medio largo) pegada a [joint].</summary>
    public void _prop(Vector3 c, Vector3 axis, double r, double half, long joint = 0)
    {
        if (Reduced)
        {
            return;
        }
        joint = _jz(c, joint);
        var a = axis.Normalized();
        Props.AddAll(DartList<double>.Of(new double[]
        {
            (double)joint,
            c.X,
            c.Y,
            c.Z,
            a.X,
            a.Y,
            a.Z,
            r,
            System.Math.Max(0.0, half),
        }));
    }

    /// <summary>
    /// Qué crece encima y la paleta base (`fauna_por_planeta.md` §7): la de
    /// la forma del planeta; en modo clásico, la misma especie.
    /// </summary>
    public ColossusKind _look
    {
        get => Kind.Form.Look;
    }

    // Medidas del caparazón: semiejes, borde y cima (de la especie).
    public double _rimY
    {
        get => Kind.RimY;
    }

    public double _topY
    {
        get => Kind.TopY;
    }

    public void _paint()
    {
        _bone = Vector3.Create(0.78, 0.72, 0.6);
        _eye = Vector3.Create(0.07, 0.06, 0.05);
        switch (_look)
        {
            case var c8_ when c8_ == ColossusKind.Tortuga:
                _plate = Vector3.Create(0.44, 0.37, 0.24);
                _groove = Vector3.Create(0.27, 0.22, 0.15);
                _moss = Vector3.Create(0.36, 0.5, 0.22);
                _skin = Vector3.Create(0.47, 0.49, 0.39);
                _belly = Vector3.Create(0.66, 0.6, 0.45);
                _rock = Vector3.Create(0.55, 0.53, 0.5);
                _grass = Vector3.Create(0.45, 0.62, 0.25);
                break;
            case var c9_ when c9_ == ColossusKind.Escarcha:
                // Gris azulado con nieve arriba (la «musgo» es nieve).
                _plate = Vector3.Create(0.5, 0.55, 0.62);
                _groove = Vector3.Create(0.3, 0.34, 0.4);
                _moss = Vector3.Create(0.9, 0.93, 0.97);
                // Piel azul profundo: patas, cuello y cabeza se leen contra el
                // caparazón nevado.
                _skin = Vector3.Create(0.22, 0.32, 0.44);
                _belly = Vector3.Create(0.58, 0.66, 0.74);
                _rock = Vector3.Create(0.62, 0.86, 0.95);
                // cristal de hielo
                _grass = Vector3.Create(0.85, 0.9, 0.95);
                break;
            case var c10_ when c10_ == ColossusKind.Arboleda:
                // Corteza con mucho musgo y pinos.
                _plate = Vector3.Create(0.4, 0.3, 0.2);
                _groove = Vector3.Create(0.24, 0.17, 0.11);
                _moss = Vector3.Create(0.3, 0.46, 0.2);
                _skin = Vector3.Create(0.36, 0.45, 0.28);
                _belly = Vector3.Create(0.66, 0.6, 0.42);
                _rock = Vector3.Create(0.22, 0.4, 0.22);
                // copa de pino
                _grass = Vector3.Create(0.4, 0.58, 0.24);
                break;
            case var c11_ when c11_ == ColossusKind.Cresta:
                // Pizarra gris oscura con lajas claras.
                _plate = Vector3.Create(0.38, 0.38, 0.4);
                _groove = Vector3.Create(0.22, 0.22, 0.24);
                _moss = Vector3.Create(0.42, 0.48, 0.3);
                _skin = Vector3.Create(0.56, 0.38, 0.25);
                _belly = Vector3.Create(0.76, 0.62, 0.46);
                _rock = Vector3.Create(0.66, 0.63, 0.58);
                // lajas
                _grass = Vector3.Create(0.5, 0.58, 0.32);
                break;
            case var c12_ when c12_ == ColossusKind.Duna:
                // Arena y ocre, matas secas.
                _plate = Vector3.Create(0.76, 0.62, 0.42);
                _groove = Vector3.Create(0.55, 0.42, 0.27);
                _moss = Vector3.Create(0.82, 0.7, 0.48);
                _skin = Vector3.Create(0.58, 0.35, 0.23);
                _belly = Vector3.Create(0.84, 0.7, 0.52);
                _rock = Vector3.Create(0.7, 0.55, 0.38);
                _grass = Vector3.Create(0.7, 0.62, 0.35);
                break;
            case var c13_ when c13_ == ColossusKind.Isla:
                // Verde de isla, roca oscura y piel de tortuga marina.
                _plate = Vector3.Create(0.36, 0.4, 0.3);
                _groove = Vector3.Create(0.2, 0.24, 0.2);
                _moss = Vector3.Create(0.34, 0.55, 0.26);
                _skin = Vector3.Create(0.38, 0.5, 0.48);
                _belly = Vector3.Create(0.7, 0.72, 0.6);
                _rock = Vector3.Create(0.45, 0.43, 0.4);
                _grass = Vector3.Create(0.42, 0.66, 0.28);
                break;
            case var c14_ when c14_ == ColossusKind.Caracola:
                // Nácar rosado y crema, con algas.
                _plate = Vector3.Create(0.86, 0.72, 0.66);
                _groove = Vector3.Create(0.66, 0.5, 0.46);
                _moss = Vector3.Create(0.36, 0.5, 0.36);
                _skin = Vector3.Create(0.55, 0.6, 0.58);
                _belly = Vector3.Create(0.85, 0.8, 0.72);
                _rock = Vector3.Create(0.72, 0.62, 0.58);
                _grass = Vector3.Create(0.3, 0.5, 0.36);
                break;
            case var c15_ when c15_ == ColossusKind.Manta:
                // Azul de cielo arriba, panza clara.
                _plate = Vector3.Create(0.44, 0.55, 0.7);
                _groove = Vector3.Create(0.3, 0.38, 0.52);
                _moss = Vector3.Create(0.82, 0.86, 0.92);
                _skin = Vector3.Create(0.25, 0.3, 0.52);
                // Panza oscura: desde abajo se recorta contra el cielo.
                _belly = Vector3.Create(0.3, 0.36, 0.5);
                _rock = Vector3.Create(0.88, 0.9, 0.95);
                _grass = Vector3.Create(0.78, 0.84, 0.9);
                break;
            case var c16_ when c16_ == ColossusKind.Ballena:
                // Gris pizarra con vetas blancas.
                _plate = Vector3.Create(0.42, 0.45, 0.52);
                _groove = Vector3.Create(0.26, 0.28, 0.34);
                _moss = Vector3.Create(0.75, 0.78, 0.82);
                _skin = Vector3.Create(0.2, 0.26, 0.38);
                _belly = Vector3.Create(0.3, 0.33, 0.42);
                _rock = Vector3.Create(0.8, 0.82, 0.86);
                _grass = Vector3.Create(0.6, 0.7, 0.62);
                break;
            default: throw new DartStateError("switch");
        }
        // El tono del planeta (§7): toda la paleta gira junta y se satura un
        // poco más o menos; los ojos y el hueso no.
        var f = Kind.Form;
        if ((f.HueShift != 0) || (f.Saturation != 1))
        {
            Vector3 g(Vector3 c)
            {
                return _shiftHue(c, f.HueShift, f.Saturation);
            }
            _plate = g(_plate);
            _groove = g(_groove);
            _moss = g(_moss);
            _skin = g(_skin);
            _belly = g(_belly);
            _rock = g(_rock);
            _grass = g(_grass);
        }
        // Los voladores del planeta: la panza clara, con el cielo (§7.1).
        if (f.Generated && (Kind.Realm == TitanRealm.Cielo))
        {
            _belly = (_belly * 0.45) + (Vector3.Create(0.8, 0.86, 0.92) * 0.55);
        }
    }

    /// <summary>[c] con el tono girado [dh] vueltas y la saturación por [k].</summary>
    public static Vector3 _shiftHue(Vector3 c, double dh, double k)
    {
        double mx = System.Math.Max(c.X, System.Math.Max(c.Y, c.Z));
        double mn = System.Math.Min(c.X, System.Math.Min(c.Y, c.Z));
        double d = mx - mn;
        double h = 0.0;
        if (d > 1e-6)
        {
            if (mx == c.X)
            {
                h = D.Mod(((c.Y - c.Z) / d), 6L);
            }
            else if (mx == c.Y)
            {
                h = ((c.Z - c.X) / d) + 2L;
            }
            else
            {
                h = ((c.X - c.Y) / d) + 4L;
            }
            h /= 6L;
        }
        double sat = (mx <= 0L) ? 0.0 : D.Clamp((double)((d / mx) * k), 0.0, 0.85);
        h = D.Mod((h + dh), 1.0);
        double v = mx;
        long i = D.Mod(D.Floor((h * 6L)), 6);
        double ff = h * 6L - D.Floor((h * 6L));
        double p = v * (1L - sat);
        double q = v * (1L - ff * sat);
        double t = v * (1L - (1L - ff) * sat);
        return ((Vector3)(i switch
        {
            0 => Vector3.Create(v, t, p),
            1 => Vector3.Create(q, v, p),
            2 => Vector3.Create(p, v, t),
            3 => Vector3.Create(p, q, v),
            4 => Vector3.Create(t, p, v),
            _ => Vector3.Create(v, p, q),
        }));
    }

    public double _jit(double a)
    {
        return (_rng.NextDouble() * 2L - 1L) * a;
    }

    public Vector3 _tint(Vector3 c, double a)
    {
        double k = 1L + _jit(a);
        return Vector3.Create(c.X * k, c.Y * k, c.Z * k);
    }

    /// <summary>Un triángulo con la cara hacia afuera de [inside].</summary>
    public void _t(Vector3 inside, Vector3 a, Vector3 b, Vector3 c, Vector3 col, long ja, long jb, long jc)
    {
        var (ka, kb, kc) = (_jz(a, ja), _jz(b, jb), _jz(c, jc));
        var n = (b - a).Cross(c - a);
        if (n.Dot(((a + b + c) / 3.0) - inside) >= 0L)
        {
            Arrays.Tri(a, b, c, col, col, col, ka, kb, kc);
        }
        else
        {
            Arrays.Tri(a, c, b, col, col, col, ka, kc, kb);
        }
    }

    /// <summary>
    /// La articulación de un punto que va con el cuerpo ([j] 0): en los sin
    /// patas, la vértebra de su z (§7.1); si no, la misma.
    /// </summary>
    public long _jz(Vector3 p, long j)
    {
        return ((j == 0) && Kind.Dims.Legless) ? Kind.Dims.SpineJoint(p.Z) : j;
    }

    /// <summary>Punto del marco de reposo de la articulación [j].</summary>
    public Vector3 _on(long j, double x, double y, double z)
    {
        long o = j * 12;
        double[] f = Rest;
        return Vector3.Create(f[o] + f[o + 3] * x + f[o + 6] * y + f[o + 9] * z, f[o + 1] + f[o + 4] * x + f[o + 7] * y + f[o + 10] * z, f[o + 2] + f[o + 5] * x + f[o + 8] * y + f[o + 11] * z);
    }

    public Vector3 _axis(long j, long a)
    {
        long o = j * 12 + 3 + a * 3;
        return Vector3.Create(Rest[o], Rest[o + 1], Rest[o + 2]);
    }

    /// <summary>
    /// Punto del caparazón; con plaza, lo de adentro queda plano a su
    /// altura ([flat] false: la cúpula sin aplanar, para las normales).
    /// </summary>
    public Vector3 _shellAt(double theta, double phi, double bump = 0.0, bool flat = true)
    {
        var p = Kind.DomeAt(theta, phi, bump);
        // Bajo las losas (sin el relieve: la plaza queda pareja).
        if (flat && Kind.Plaza > 0L)
        {
            p.Y = System.Math.Min(p.Y, Kind.PlazaY - 0.4);
        }
        return p;
    }

    /// <summary>
    /// La plaza de lo alto (§9.1): losas claras en anillos, con un borde de
    /// piedras más oscuras, apenas sobre el caparazón aplanado. Ahí nace el
    /// pueblo o la base.
    /// </summary>
    public void _plaza()
    {
        long segs = Reduced ? 12L : 48L;
        long rings = Reduced ? 1L : 6L;
        double y = Kind.PlazaY + 0.25;
        var inside = Vector3.Create(0.0, y - 10L, 0.0);
        // Losas claras; en la Guardaescarcha, azuladas (claro de nieve); en
        // la Arboleda, de tierra (claro del bosque) (§11.3).
        Vector3 stone = ((Vector3)(_look switch
        {
            var c18_ when c18_ == ColossusKind.Escarcha => Vector3.Create(0.78, 0.82, 0.88),
            var c19_ when c19_ == ColossusKind.Arboleda => Vector3.Create(0.56, 0.47, 0.34),
            var c20_ when c20_ == ColossusKind.Duna => Vector3.Create(0.84, 0.74, 0.56),
            var c21_ when c21_ == ColossusKind.Isla => Vector3.Create(0.42, 0.56, 0.3),
            var c22_ when c22_ == ColossusKind.Manta => Vector3.Create(0.34, 0.44, 0.62),
            var c23_ when c23_ == ColossusKind.Ballena => Vector3.Create(0.36, 0.39, 0.46),
            _ => Vector3.Create(0.7, 0.66, 0.58),
        }));
        Vector3 at(double u, long k)
        {
            double a = ((double)k / segs) * 2L * System.Math.PI;
            double z = Kind.ShellL * Kind.Plaza * u * System.Math.Cos(a);
            return Vector3.Create(Kind.ShellW * Kind.Form.WidthAt(z) * Kind.Plaza * u * System.Math.Sin(a), y, z);
        }
        for (long r = 0; r < rings; r++)
        {
            double u0 = (double)r / rings;
            double u1 = (double)(r + 1) / rings;
            for (long k = 0; k < segs; k++)
            {
                bool edge = (r == (rings - 1)) && (!Reduced);
                double shade = edge ? 0.72 : 1.0;
                // Los del cielo: anillos claros y oscuros con rayos (el piso se
                // lee como dibujo del animal, no un plano liso).
                if ((Kind.Realm == TitanRealm.Cielo) && (!Reduced) && (!edge))
                {
                    if (D.IsOdd(r))
                    {
                        shade = 1.45;
                    }
                    if ((D.Mod(k, 8)) == 0)
                    {
                        shade *= 0.75;
                    }
                }
                var col = _tint(stone * shade, edge ? 0.06 : 0.1);
                if (r == 0)
                {
                    _t(inside, Vector3.Create(0.0, y, 0.0), at(u1, k), at(u1, k + 1), col, 0L, 0L, 0L);
                }
                else
                {
                    _t(inside, at(u0, k), at(u1, k), at(u1, k + 1), col, 0L, 0L, 0L);
                    _t(inside, at(u0, k), at(u1, k + 1), at(u0, k + 1), col, 0L, 0L, 0L);
                }
            }
        }
    }

    public void _shell()
    {
        long rings = Reduced ? 5L : 16L;
        long segs = Reduced ? 16L : 48L;
        var inside = Vector3.Create(0.0, _rimY, 0.0);
        // Vértices con un poco de relieve (placas facetadas).
        var grid = DartList<DartList<Vector3>>.Generate(rings + 1, (long r) => DartList<Vector3>.Generate(segs, (long s) =>
        {
            double th = (((double)r / rings) * System.Math.PI) / 2L;
            double ph = ((double)s / segs) * 2L * System.Math.PI;
            // Sin relieve donde se camina (§9.1: el dibujo coincide con el
            // suelo del lomo; con placas más altas se caminaba por dentro).
            bool walk = System.Math.Sin(th) <= Kind.Form.Walkable + 0.03;
            if (walk || Reduced)
            {
                return _shellAt(th, ph);
            }
            return _shellAt(th, ph, _relief(r, th, ph));
        }));
        for (long r = 0; r < rings; r++)
        {
            for (long s = 0; s < segs; s++)
            {
                long s1 = D.Mod((s + 1), segs);
                var a = grid[r][s];
                var b = grid[r][s1];
                var c = grid[r + 1][s];
                var d = grid[r + 1][s1];
                // Placas: grupos de 2 anillos × 3 segmentos, corridos en filas
                // alternas; el borde de cada placa, más oscuro (surco).
                long row = D.DivInt(r, 2);
                long shift = D.IsOdd(row) ? 1L : 0L;
                bool groove = (!Reduced) && (((D.Mod(r, 2)) == 1) || ((D.Mod((s + shift), 3)) == 2));
                double top = 1L - ((double)r / rings);
                // 1 en la cima
                Vector3 col = _shellBack ? (groove ? _groove : _plate) : _backColor(r, rings, (a + d) * 0.5);
                // Los del cielo: una franja oscura por el lomo y manchas claras (se
                // lee el dibujo del animal, no una llanura gris).
                if ((Kind.Realm == TitanRealm.Cielo) && (!Reduced))
                {
                    double ph = ((double)s / segs) * 2L * System.Math.PI;
                    bool spine = System.Math.Abs(System.Math.Cos(ph)) > 0.97;
                    bool spot = (D.Mod((r * 7 + s * 13), 11)) == 0;
                    if (spine)
                    {
                        col = _groove * 0.9;
                    }
                    if (spot)
                    {
                        col = _rock;
                    }
                }
                // Musgo arriba (más en la cima, con manchas); los del cielo, sin
                // musgo: tapaba el dibujo y el lomo quedaba un plano gris claro.
                double moss = ((Kind.Realm == TitanRealm.Cielo) || (_st == TitanArchetype.Digger)) ? 0.0 : D.Clamp((double)(top - 0.45 + _jit(0.25)), 0.0, 1.0);
                col = (col * (1L - moss)) + (_moss * moss);
                col = _tint(col, 0.07);
                if (r == 0)
                {
                    _t(inside, a, c, d, col, 0L, 0L, 0L);
                }
                else
                {
                    _t(inside, a, c, b, col, 0L, 0L, 0L);
                    _t(inside, b, c, d, col, 0L, 0L, 0L);
                }
            }
        }
        _rim = grid[rings];
        // Borde dentado (escudos marginales) y la cara de abajo del borde: solo
        // en el caparazón (§7.1; los otros lomos siguen en el cuerpo).
        if (!_shellBack)
        {
            return;
        }
        var rim = grid[rings];
        for (long s = 0; s < segs; s++)
        {
            long s1 = D.Mod((s + 1), segs);
            var a = rim[s];
            var b = rim[s1];
            var mid = (a + b) * 0.5;
            var @out = Vector3.Create(mid.X, 0.0, mid.Z);
            @out.Normalize();
            var tip = mid + (@out * 9.0) + Vector3.Create(0.0, -12.0, 0.0);
            var col = _tint(_groove * 1.25, 0.08);
            Arrays.Tri2(a, b, tip, col, 0L, 0L, 0L);
            var inA = Vector3.Create(a.X * 0.82, _rimY + 14L, a.Z * 0.82);
            var inB = Vector3.Create(b.X * 0.82, _rimY + 14L, b.Z * 0.82);
            var under = _groove * 0.7;
            // Mira hacia abajo: medida desde la cima, en los anchos quedaba al
            // revés y desde abajo se veía el cielo (§12.6.6).
            var over = mid + Vector3.Create(0.0, 100.0, 0.0);
            _t(over, a, inA, b, under, 0L, 0L, 0L);
            _t(over, b, inA, inB, under, 0L, 0L, 0L);
        }
    }

    /// <summary>
    /// Relieve del costado del lomo (fuera de lo caminable, §7.1): placas
    /// con algo de azar en el caparazón; escalones en el que carga un
    /// bosque; escamas que se montan en el excavador.
    /// </summary>
    public double _relief(long r, double th, double ph)
    {
        switch (_st)
        {
            case var c25_ when c25_ == TitanArchetype.ForestBearer:
                return D.IsOdd(r) ? 4.5 : -1.0;
            case var c26_ when c26_ == TitanArchetype.Digger:
                double z = System.Math.Cos(ph) * System.Math.Sin(th);
                double f = D.Mod(((z + 1L) * 5.5), 1.0);
                return 5.5 * f - 1L;
            case var c27_ when c27_ == TitanArchetype.MountainSerpent:
                return _jit(1.5) + (D.IsOdd(r) ? 2.0 : 0.0);
            default:
                return _jit(2.5);
        }
    }

    /// <summary>
    /// Color del lomo sin caparazón (§7.1), por anillo [r] de [rings] y por
    /// dónde está ([p], marco del cuerpo).
    /// </summary>
    public Vector3 _backColor(long r, long rings, Vector3 p)
    {
        double low = (double)r / rings;
        // 0 cima, 1 borde
        double t = p.Z / Kind.ShellL;
        // -1..1
        switch (_st)
        {
            case var c28_ when c28_ == TitanArchetype.ForestBearer:
                // Terrazas de roca (líneas de nivel) y pelaje abajo.
                if (low > 0.8)
                {
                    return _skin * (D.IsOdd(r) ? 0.85 : 1.0);
                }
                return D.IsOdd(r) ? _groove : _plate;
            case var c29_ when c29_ == TitanArchetype.MountainSerpent:
                // Segmentos: bandas claras y oscuras a lo largo, surco en cada
                // unión.
                long seg = Kind.Form.Segments;
                double u = ((t + 1L) / 2L) * seg;
                double f = D.Mod(u, 1.0);
                if (f < 0.12 || f > 0.92)
                {
                    return _groove * 0.8;
                }
                return D.IsEven(D.Floor(u)) ? _plate : _plate * 0.86;
            case var c30_ when c30_ == TitanArchetype.Digger:
                // Placas en hilera (pangolín): cada fila, clara adelante y oscura
                // en el borde de atrás que se monta sobre la siguiente.
                double f2 = D.Mod(((t + 1L) * 5.5), 1.0);
                return (_plate * (0.72 + 0.4 * f2)) + (_groove * (0.1 * (1L - f2)));
            default:
                return D.IsOdd(r) ? _groove : _plate;
        }
    }

    /// <summary>
    /// Rocas y matas de pasto sobre el lomo (lo que más adelante será el
    /// suelo del pueblo, §8).
    /// </summary>
    public void _shellLife()
    {
        _part("borde", _deckEdge);
        if ((Kind.Realm == TitanRealm.Cielo) && (_st is null))
        {
            _part("cresta", _dorsal);
        }
        // Cresta de piedra: una fila de lajas a lo largo del lomo (§12.2).
        if (_look == ColossusKind.Cresta)
        {
            for (long i = 0; i < 16; i++)
            {
                double u = Kind.Plaza + 0.08 + ((double)(D.DivInt(i, 2)) / 8) * (0.85 - Kind.Plaza);
                double th = System.Math.Asin(D.Clamp((double)u, 0.0, 1.0));
                double ph = D.IsEven(i) ? 0.0 : System.Math.PI;
                var @base = _shellAt(th, ph, -1.0);
                var up = (_shellAt(th, ph, 10.0, false) - _shellAt(th, ph, -1.0, false));
                up.Normalize();
                _part("aguja", () => { _spire(@base, up); });
                _part("aguja", () => { _spire(@base, up); });
            }
        }
        // Los del cielo, nubecitas pegadas al lomo (blancas, redondas); la
        // duna, pocas rocas.
        long rocks = ((long)(Kind.Realm switch
        {
            var c31_ when c31_ == TitanRealm.Cielo => 22L,
            _ => (_look == ColossusKind.Duna) ? 10L : 34L,
        }));
        for (long i = 0; i < rocks; i++)
        {
            double th = System.Math.Sqrt(_rng.NextDouble()) * 0.75;
            double ph = _rng.NextDouble() * 2L * System.Math.PI;
            if (_onPlaza(th))
            {
                continue;
            }
            var @base = _shellAt(th, ph, -1.0);
            var up = (_shellAt(th, ph, 10.0, false) - _shellAt(th, ph, -1.0, false));
            up.Normalize();
            if (_look == ColossusKind.Escarcha)
            {
                _part("aguja", () => { _spire(@base, up); });
                continue;
            }
            // La isla, uno de cada tres es un árbol (asoma como una isla).
            if ((_look == ColossusKind.Arboleda) || ((_look == ColossusKind.Isla) && ((D.Mod(i, 3)) == 0)))
            {
                _part("pino", () => { _pine(@base, up); });
                continue;
            }
            if (Kind.Realm == TitanRealm.Cielo)
            {
                _part("nube", () => { _puff(@base, up); });
                continue;
            }
            double size = 4L + _rng.NextDouble() * 9L;
            var t = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
            t.Normalize();
            var b = up.Cross(t);
            b.Normalize();
            var pts = D.Build(new DartList<Vector3>(), l33_ =>
            {
                for (long k = 0; k < 5; k++)
                {
                    l33_.Add(@base + (t * (System.Math.Cos(k * 1.2566) * size * (0.8 + _jit(0.3)))) + (b * (System.Math.Sin(k * 1.2566) * size * (0.8 + _jit(0.3)))));
                }
            });
            double tall = size * (0.8 + _rng.NextDouble() * 0.6);
            var peak = @base + (up * tall);
            var col = _tint(_rock, 0.12);
            _part("roca", () =>
            {
                for (long k = 0; k < 5; k++)
                {
                    _t(@base, pts[k], pts[D.Mod((k + 1), 5)], peak, col, 0L, 0L, 0L);
                }
            });
            // Cono bajo: la cápsula hasta media altura, del ancho de la base.
            double r = size * 0.95;
            _prop(@base + (up * (tall * 0.3)), up, r, tall * 0.3 - r * 0.5);
        }
        long tufts = ((long)(_look switch
        {
            var c34_ when c34_ == ColossusKind.Isla => 160L,
            _ => (Kind.Realm == TitanRealm.Cielo) ? 30L : 90L,
        }));
        _part("pasto", () => { _tufts(tufts); });
    }

    public void _tufts(long tufts)
    {
        for (long i = 0; i < tufts; i++)
        {
            double th = System.Math.Sqrt(_rng.NextDouble()) * 0.95;
            double ph = _rng.NextDouble() * 2L * System.Math.PI;
            // En la isla también hay pasto en la plaza (va sobre sus losas).
            bool plazaGrass = (_look == ColossusKind.Isla) && _onPlaza(th);
            if (_onPlaza(th) && (!plazaGrass))
            {
                continue;
            }
            // Hundida 1,5 u: nada queda en el aire sobre una cara del lomo.
            Vector3 @base = plazaGrass ? Vector3.Create(Kind.ShellW * System.Math.Sin(th) * System.Math.Sin(ph), Kind.PlazaY - 0.5, Kind.ShellL * System.Math.Sin(th) * System.Math.Cos(ph)) : _shellAt(th, ph, -1.5);
            var up = (_shellAt(th, ph, 10.0, false) - _shellAt(th, ph, -1.5, false));
            up.Normalize();
            double h = 5L + _rng.NextDouble() * 7L;
            for (long k = 0; k < 3; k++)
            {
                double a = k * 2.094 + _jit(0.4);
                var side = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)) * 2.2;
                var lean = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)) * (h * 0.35);
                Arrays.Tri2(@base - side, @base + side, @base + (up * h) + lean, _tint(_grass, 0.15), _jz(@base, 0L), _jz(@base, 0L), _jz(@base, 0L));
            }
        }
    }

    /// <summary>
    /// El borde del lomo (§12.6.1): un anillo de piedras bajas donde ya no
    /// se puede seguir caminando ([ColossusCollider.edge]): avisa antes de
    /// la caída.
    /// </summary>
    public void _deckEdge()
    {
        const long n = 72;
        double th = System.Math.Asin(Kind.Form.Edge + 0.01);
        var col = _tint(_groove * 1.1, 0.05);
        for (long i = 0; i < n; i++)
        {
            double ph = ((i + _jit(0.2)) / n) * 2L * System.Math.PI;
            var @base = _shellAt(th, ph, -0.5, false);
            var up = (_shellAt(th, ph, 10.0, false) - _shellAt(th, ph, -1.0, false));
            up.Normalize();
            var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (t.Length2 < 1e-6)
            {
                continue;
            }
            t.Normalize();
            var b = up.Cross(t);
            b.Normalize();
            double w = 1.6 + _rng.NextDouble() * 0.8;
            double h = 2.2 + _rng.NextDouble() * 1.4;
            var pts = D.Build(new DartList<Vector3>(), l36_ =>
            {
                for (long k = 0; k < 4; k++)
                {
                    l36_.Add(@base + (t * (System.Math.Cos(((k * System.Math.PI) / 2L) + 0.6) * w * 1.6)) + (b * (System.Math.Sin(((k * System.Math.PI) / 2L) + 0.6) * w)));
                }
            });
            var tip = @base + (up * h);
            var under = @base - (up * 3.0);
            for (long k = 0; k < 4; k++)
            {
                _t(under, pts[k], pts[D.Mod((k + 1), 4)], tip, _tint(col, 0.06), 0L, 0L, 0L);
            }
            _prop(@base + (up * (h * 0.4)), up, w * 1.6, h * 0.4);
        }
    }

    /// <summary>
    /// Cresta dorsal de los del cielo (§12.2): aletas altas en fila por el
    /// lomo, adelante y atrás de la plaza, más altas que el piso de la
    /// plaza (se ven desde ahí sobre el horizonte del lomo: se lee el
    /// animal).
    /// </summary>
    public void _dorsal()
    {
        const long n = 7;
        var col = _tint(_groove * 0.85, 0.03);
        foreach (double ph in DartList<double>.Of(new double[] { 0.0, System.Math.PI }))
        {
            for (long i = 0; i < n; i++)
            {
                double u = Kind.Plaza + 0.1 + ((double)i / (n - 1)) * (0.78 - Kind.Plaza - 0.1);
                double th = System.Math.Asin(u);
                var @base = _shellAt(th, ph, -1.0, false);
                var up = (_shellAt(th, ph, 10.0, false) - _shellAt(th, ph, -1.0, false));
                up.Normalize();
                // Hasta unos 25 u sobre la plaza, más bajas hacia la punta.
                double above = Kind.PlazaY - @base.Y;
                double h = System.Math.Max(8.0, above + 16L - i * 2.0);
                var along = Vector3.Create(0.0, 0.0, (ph == 0) ? 1.0 : -1.0);
                var side = up.Cross(along);
                side.Normalize();
                double len = 26L - i * 2.0;
                // Hoja fina, inclinada hacia atrás (afuera).
                var a = @base + (along * len);
                var b = @base - (along * len);
                var tip = @base + (up * h) - (along * (len * 0.6));
                foreach (double sg in DartList<double>.Of(new double[] { 1.0, -1.0 }))
                {
                    var o = side * (1.2 * sg);
                    _t(@base - (side * (4L * sg)), a + o, tip + (o * 0.3), b + o, col, 0L, 0L, 0L);
                }
                var under = @base - (up * 5.0);
                _t(under, a + (side * 1.2), a - (side * 1.2), tip, col * 0.9, 0L, 0L, 0L);
                _t(under, b + (side * 1.2), b - (side * 1.2), tip, col * 0.9, 0L, 0L, 0L);
                // La hoja, a lo largo de su pie (también lo que sube del lomo).
                _prop(@base + (up * 3.0), along, 5.0, len);
            }
        }
    }

    /// <summary>
    /// Si el ángulo [theta] (desde la cima) cae en la plaza.
    /// Nubecita pegada al lomo de los del cielo (§12.2): tres bolas
    /// facetadas, chatas y blancas.
    /// </summary>
    public void _puff(Vector3 @base, Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        double r0 = 6L + _rng.NextDouble() * 7L;
        for (long k = 0; k < 3; k++)
        {
            double a = _rng.NextDouble() * 2L * System.Math.PI;
            var c = @base + (((t * System.Math.Cos(a)) + (b * System.Math.Sin(a))) * ((r0 * 0.7 * k) / 2L));
            double r = r0 * (1L - 0.2 * k);
            const long n = 6;
            var ring = D.Build(new DartList<Vector3>(), l37_ =>
            {
                for (long q = 0; q < n; q++)
                {
                    l37_.Add(c + (t * (System.Math.Cos((q * 2 * System.Math.PI) / n) * r)) + (b * (System.Math.Sin((q * 2 * System.Math.PI) / n) * r)) + (up * (r * 0.25)));
                }
            });
            var top = c + (up * (r * 0.8));
            var col = _tint(_rock, 0.04);
            for (long q = 0; q < n; q++)
            {
                _t(c, ring[q], ring[D.Mod((q + 1), n)], top, col, 0L, 0L, 0L);
                _t(top, ring[q], ring[D.Mod((q + 1), n)], c - (up * 2.0), col * 0.92, 0L, 0L, 0L);
            }
        }
    }

    public bool _onPlaza(double theta)
    {
        return Kind.Plaza > 0L && System.Math.Sin(theta) < Kind.Plaza + 0.04;
    }

    /// <summary>
    /// Aguja de cristal de hielo (Guardaescarcha): un prisma de 4 caras en
    /// punta, un poco inclinado.
    /// </summary>
    public void _spire(Vector3 @base, Vector3 up)
    {
        double h = 14L + _rng.NextDouble() * 22L;
        double w = 2.5 + _rng.NextDouble() * 2.5;
        var lean = Vector3.Create(_jit(0.3), 0.0, _jit(0.3));
        var axis = (up + lean);
        axis.Normalize();
        var t = axis.Cross(Vector3.Create(0.0, 0.0, 1.0));
        t.Normalize();
        var b = axis.Cross(t);
        b.Normalize();
        var ring = D.Build(new DartList<Vector3>(), l38_ =>
        {
            for (long k = 0; k < 4; k++)
            {
                l38_.Add(@base + ((D.IsEven(k) ? t : b) * ((k < 2) ? w : -w)));
            }
        });
        var tip = @base + (axis * h);
        var col = _tint(_rock, 0.08);
        for (long k = 0; k < 4; k++)
        {
            _t(@base, ring[k], ring[D.Mod((k + 1), 4)], tip, col, 0L, 0L, 0L);
        }
        _prop(@base + (axis * (h * 0.4)), axis, w * 1.2, h * 0.4);
    }

    /// <summary>Pino chico (Arboleda andante): tronco y dos conos de copa.</summary>
    public void _pine(Vector3 @base, Vector3 up)
    {
        double h = 16L + _rng.NextDouble() * 16L;
        var t = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        var trunk = Vector3.Create(0.36, 0.26, 0.17);
        void cone(Vector3 at, double r, double tall, Vector3 col, long n)
        {
            var tip = at + (up * tall);
            var pts = D.Build(new DartList<Vector3>(), l39_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l39_.Add(at + (t * (System.Math.Cos((k * 2 * System.Math.PI) / n) * r)) + (b * (System.Math.Sin((k * 2 * System.Math.PI) / n) * r)));
                }
            });
            for (long k = 0; k < n; k++)
            {
                _t(at, pts[k], pts[D.Mod((k + 1), n)], tip, _tint(col, 0.06), 0L, 0L, 0L);
            }
        }
        cone(@base, 1.4, h * 0.45, trunk, 4L);
        // El tronco (la copa empieza alta: se pasa por debajo).
        _prop(@base + (up * (h * 0.2)), up, 1.6, h * 0.2);
        cone(@base + (up * (h * 0.25)), h * 0.3, h * 0.5, _rock, 6L);
        cone(@base + (up * (h * 0.55)), h * 0.22, h * 0.45, _rock * 1.1, 6L);
    }

    // ── Cuerpo, cuello, cabeza y cola ───────────────────────────────────
    /// <summary>El torso: centro y medios ejes (ancho, arriba, abajo, largo).</summary>
    (Vector3 C, double X, double Up, double Down, double Z) _torso;

    /// <summary>Qué tan adentro del torso está [p]: menos de 1, adentro.</summary>
    public double InTorso(Vector3 p)
    {
        var d = p - _torso.C;
        double x = d.X / (_torso.X * System.Math.Max(0.05, Kind.Form.WidthAt(p.Z))), y = d.Y / (d.Y > 0 ? _torso.Up : _torso.Down), z = d.Z / _torso.Z;
        return System.Math.Sqrt(x * x + y * y + z * z);
    }

    /// <summary>
    /// De dónde nace una parte que empieza en [p] con radio [r]: metida en el
    /// torso hasta que su anillo entero queda adentro (§12.6.5). Si nacía en el
    /// borde, al moverse se veía el cielo por la unión.
    /// </summary>
    public (Vector3 At, double R, bool Moved) Root(Vector3 p, double r)
    {
        var core = Vector3.Create(p.X * 0.3, _torso.C.Y, _torso.C.Z + D.Clamp(p.Z - _torso.C.Z, -_torso.Z * 0.55, _torso.Z * 0.55));
        bool inside(Vector3 q, double w)
        {
            for (long k = 0; k < 8; k++)
            {
                double a = k * System.Math.PI / 4;
                if (InTorso(q + Vector3.Create(System.Math.Cos(a) * w, System.Math.Sin(a) * w, 0.0)) > 0.96) return false;
            }
            return true;
        }
        for (double t = 0; t <= 1.0; t += 0.1)
        {
            var q = p + ((core - p) * t);
            // Cuanto más adentro, más angosto: el torso de la raya es chato.
            double w = r * (1 - 0.6 * t);
            if (inside(q, w)) return (q, w, t > 0);
        }
        return (core, r * 0.25, true);
    }

    /// <summary>El borde del lomo, para cerrarlo por abajo.</summary>
    DartList<Vector3> _rim;

    /// <summary>
    /// Sin caparazón, el lomo sobresale un poco del torso: entre los dos se
    /// veía el cielo como un aro. Esta cara va del borde hasta dentro del torso.
    /// </summary>
    void _underRim()
    {
        if (_shellBack) return;
        for (long s = 0; s < _rim.Length; s++)
        {
            Vector3 a = _rim[s], b = _rim[D.Mod(s + 1, _rim.Length)], inA = UnderRim(a), inB = UnderRim(b);
            var col = _tint(_skin * 0.85, 0.05);
            var over = ((a + b) * 0.5) + Vector3.Create(0.0, 100.0, 0.0);
            _t(over, a, inA, b, col, 0L, 0L, 0L);
            _t(over, b, inA, inB, col, 0L, 0L, 0L);
        }
    }

    /// <summary>Hasta dónde entra en el torso la cara de abajo del borde [rim].</summary>
    public Vector3 UnderRim(Vector3 rim) => Vector3.Create(rim.X * 0.8, _rimY - 3.0, rim.Z * 0.8);

    /// <summary>El borde del lomo (para probar); vacío en los de caparazón, que tienen su cara propia.</summary>
    public DartList<Vector3> Rim => _shellBack ? new DartList<Vector3>() : _rim;

    /// <summary>
    /// Cuántos rayos hacia arriba, por dentro del borde del lomo, llegan al
    /// cielo sin chocar una cara que mire hacia abajo (para probar).
    /// </summary>
    public long SkyThroughRim()
    {
        var v = Arrays.Interleaved();
        long open = 0;
        for (long s = 0; s < _rim.Length; s += 2)
            foreach (var k in new[] { 0.84, 0.9, 0.96 })
            {
                double x = _rim[s].X * k, z = _rim[s].Z * k;
                var hit = false;
                for (long t = 0; t + 77 < v.Length && !hit; t += 78)
                {
                    double ax = v[t] - x, az = v[t + 2] - z, bx = v[t + 26] - x, bz = v[t + 28] - z, cx = v[t + 52] - x, cz = v[t + 54] - z;
                    double p = ax * bz - az * bx, q = bx * cz - bz * cx, w = cx * az - cz * ax;
                    // Visto desde abajo da la vuelta en un solo sentido.
                    hit = p >= 0 && q >= 0 && w >= 0 && p + q + w > 0;
                }
                if (!hit) open++;
            }
        return open;
    }

    /// <summary>
    /// Las uniones (§12.6.5): un tramo de piel de cada parte hasta dentro del
    /// torso, y la boca del cuello cerrada dentro de la cabeza.
    /// </summary>
    void _joins()
    {
        _underRim();
        const long body = ColossusShape.Body, nj = ColossusShape.NeckJ, hj = ColossusShape.HeadJ, tj = ColossusShape.TailJ;
        void sleeve(Vector3 born, double r, Vector3 next, double r2, long joint, long bornJoint)
        {
            var root = Root(born, r);
            if (!root.Moved) return;
            _tube(DartList<Vector3>.Of(new Vector3[] { root.At, born, next }), DartList<double>.Of(new double[] { root.R, r, r2 }), DartList<long>.Of(new long[] { body, bornJoint, joint }), _skin, wrinkles: false);
        }
        double nw = _neckWide, neck = Kind.Dims.Neck;
        sleeve(_on(nj, 0.0, -4.0, -30.0), 32 * nw, _on(nj, 0.0, 0.0, 0.0), 31 * nw, nj, body);
        // Donde el cuello es más ancho que la cabeza, su boca quedaba abierta y
        // se veía el cielo.
        _tube(DartList<Vector3>.Of(new Vector3[] { _on(nj, 0.0, 0.0, neck * 0.9), _on(nj, 0.0, 0.0, neck), _on(hj, 0.0, 2.0, 0.3 * Kind.Dims.Head) }), DartList<double>.Of(new double[] { 23.6 * nw, 23 * nw, 0.5 }), DartList<long>.Of(new long[] { nj, hj, hj }), _skin, wrinkles: false);
        sleeve(_on(tj, 0.0, 0.0, -20.0), 20 * _tailWide, _on(tj, 0.0, 0.0, 0.0), 19.5 * _tailWide, tj, body);
        for (long k = 0; k < 4 && !Kind.Dims.Legless; k++)
        {
            if (_st == TitanArchetype.SkyRay || (_st == TitanArchetype.CloudWhale && ColossusShape.Front(k) <= 0)) continue;
            long th = ColossusShape.Thigh(k);
            var hip = _on(th, 0.0, 0.0, 0.0);
            var up = (hip - _on(th + 1, 0.0, 0.0, 0.0)).Normalized();
            if (Kind.Fins) sleeve(hip + (up * 14.0), 20, hip, 19, th, th);
            else sleeve(hip + (up * 18.0), 30, hip, 29, th, th);
        }
    }

    /// <summary>De dónde nacía cada parte y con qué radio (para probar y medir).</summary>
    public DartList<(string Part, Vector3 At, double R)> Roots()
    {
        var @out = new DartList<(string, Vector3, double)>();
        @out.Add(("cuello", _on(ColossusShape.NeckJ, 0.0, -4.0, -30.0), 32 * _neckWide));
        @out.Add(("cola", _on(ColossusShape.TailJ, 0.0, 0.0, -20.0), 20 * _tailWide));
        for (long k = 0; k < 4 && !Kind.Dims.Legless; k++)
        {
            long th = ColossusShape.Thigh(k);
            var hip = _on(th, 0.0, 0.0, 0.0);
            @out.Add(("pata", hip + ((hip - _on(th + 1, 0.0, 0.0, 0.0)).Normalized() * 18.0), 30));
        }
        return @out;
    }

    public void _body()
    {
        // La piel que asoma entre el caparazón y el peto.
        long rings = Reduced ? 4L : 10L;
        long segs = Reduced ? 10L : 28L;
        var c = Vector3.Create(0.0, 70.0, 0.0);
        double rx = 112.0;
        double ry = 32.0;
        double rz = 152.0;
        double up = ry;
        if (_shellBack)
        {
            // Con caparazón, sigue a su borde (en los del planeta cambia de alto:
            // fijo a 70, entre el borde y el cuerpo se veía el cielo de lado a
            // lado). Arriba llega a 14 u sobre el borde al 82 % del radio, donde
            // empieza la cara de abajo, sin asomar por el lomo.
            rx = Kind.ShellW * 0.92;
            rz = Kind.ShellL * 0.905;
            c = Vector3.Create(0.0, System.Math.Max(70.0, _rimY - 22L), 0.0);
            ry = c.Y - 38L;
            up = System.Math.Min((_rimY + 14L - c.Y) / 0.455, _rimY + (_topY - _rimY) * 0.7 - c.Y);
        }
        if ((_st is not null) && (_st != TitanArchetype.Shell))
        {
            // Sin caparazón (§7.1): el cuerpo llena hasta el borde del lomo y se
            // lee el torso, no una cúpula sobre patas.
            ry = System.Math.Min(_rimY - Kind.Dims.HipHeight + 25L, (_rimY - 8L) / 1.35);
            ry = System.Math.Max(ry, 24.0);
            c = Vector3.Create(0.0, _rimY - ry * 0.35, 0.0);
            rx = Kind.ShellW * 1.02;
            rz = Kind.ShellL * ((_st == TitanArchetype.CloudWhale) ? 1.12 : 0.98);
            // La ballena: un cuerpo hondo, fusiforme (de costado, un huso).
            if (_st == TitanArchetype.CloudWhale)
            {
                ry = Kind.ShellW * 0.95;
                c = Vector3.Create(0.0, _rimY - ry * 0.25, 0.0);
            }
            up = ry;
        }
        _torso = (c, rx, up, ry, rz);
        var grid = DartList<DartList<Vector3>>.Generate(rings + 1, (long r) => DartList<Vector3>.Generate(segs, (long s) =>
        {
            double th = ((double)r / rings) * System.Math.PI;
            double ph = ((double)s / segs) * 2L * System.Math.PI;
            double z = c.Z + rz * System.Math.Sin(th) * System.Math.Cos(ph);
            return Vector3.Create(c.X + rx * Kind.Form.WidthAt(z) * System.Math.Sin(th) * System.Math.Sin(ph), c.Y + ((r * 2 < rings) ? up : ry) * System.Math.Cos(th), z);
        }));
        for (long r = 0; r < rings; r++)
        {
            for (long s = 0; s < segs; s++)
            {
                long s1 = D.Mod((s + 1), segs);
                var col = _tint((r > ((double)rings / 2)) ? _belly : _skin, 0.06);
                var a = grid[r][s];
                var b = grid[r][s1];
                var cc = grid[r + 1][s];
                var d = grid[r + 1][s1];
                _t(c, a, cc, b, col, 0L, 0L, 0L);
                _t(c, b, cc, d, col, 0L, 0L, 0L);
            }
        }
    }

    /// <summary>
    /// Un tubo por [centers] (anillos perpendiculares), con su articulación
    /// por anillo. Arrugas: los anillos alternan un poco el radio.
    /// </summary>
    public void _tube(DartList<Vector3> centers, DartList<double> radii, DartList<long> joints, Vector3 color, long? sides = default, bool wrinkles = true)
    {
        long n = sides ?? (Reduced ? 6L : 12L);
        DartList<DartList<Vector3>> rings = new DartList<DartList<Vector3>>();
        for (long q = 0; q < centers.Length; q++)
        {
            Vector3 along = (q + 1 < centers.Length) ? centers[q + 1] - centers[q] : centers[q] - centers[q - 1];
            along.Normalize();
            var @ref = Vector3.Create(0.0, 1.0, 0.0);
            if (System.Math.Abs(along.Dot(@ref)) > 0.9)
            {
                @ref = Vector3.Create(0.0, 0.0, 1.0);
            }
            var u = along.Cross(@ref);
            u.Normalize();
            var v = u.Cross(along);
            v.Normalize();
            double r = radii[q] * ((wrinkles && (!Reduced) && q > 0 && q < centers.Length - 1) ? (double)((D.IsEven(q) ? 1.06 : 0.95)) : (double)(1L));
            rings.Add(D.Build(new DartList<Vector3>(), l40_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l40_.Add(centers[q] + (u * (System.Math.Cos(((double)k / n) * 2L * System.Math.PI) * r)) + (v * (System.Math.Sin(((double)k / n) * 2L * System.Math.PI) * r)));
                }
            }));
        }
        for (long q = 0; q + 1 < rings.Length; q++)
        {
            var mid = (centers[q] + centers[q + 1]) * 0.5;
            for (long k = 0; k < n; k++)
            {
                long k1 = D.Mod((k + 1), n);
                var col = _tint(color, 0.05);
                _t(mid, rings[q][k], rings[q + 1][k], rings[q][k1], col, joints[q], joints[q + 1], joints[q]);
                _t(mid, rings[q][k1], rings[q + 1][k], rings[q + 1][k1], col, joints[q], joints[q + 1], joints[q + 1]);
            }
        }
    }

    public void _neckAndHead()
    {
        const long nj = 1;
        const long hj = 2;
        long steps = Reduced ? 2L : 6L;
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<double> radii = new DartList<double>();
        DartList<long> joints = new DartList<long>();
        // Empieza dentro del cuerpo (no se ve la unión al girar).
        double nw = _neckWide;
        pts.Add(_on(nj, 0.0, -4.0, -30.0));
        radii.Add(32L * nw);
        joints.Add(ColossusShape.Body);
        for (long q = 0; q <= steps; q++)
        {
            double t = (double)q / steps;
            pts.Add(_on(nj, 0.0, 0.0, t * Kind.Dims.Neck));
            radii.Add((31L - 8L * t) * nw);
            joints.Add((q == steps) ? hj : nj);
        }
        _tube(pts, radii, joints, _skin);
        // Cabeza: un bloque facetado, más ancho atrás, con pico y ojos.
        long segs = Reduced ? 6L : 10L;
        double len = Kind.Dims.Head;
        // Los de atrás van dentro del cuello: la cabeza mira más abajo que él y
        // sin ellos se abría una cuña de cielo en la nuca (2026-12-25).
        DartList<double> sections = Reduced ? DartList<double>.Of(new double[] { -0.4, 0.0, 0.6, 1.0 }) : DartList<double>.Of(new double[] { -0.45, -0.2, 0.0, 0.25, 0.55, 0.8, 1.0 });
        double hw = _headWide;
        var widths = D.Build(new DartList<double>(), l41_ =>
        {
            foreach (double v in Reduced ? DartList<double>.Of(new double[] { 16.0, 21.0, 18.0, 8.0 }) : DartList<double>.Of(new double[] { 15.0, 20.0, 21.0, 22.0, 18.0, 13.0, 6.0 }))
            {
                l41_.Add(v * hw);
            }
        });
        var heights = D.Build(new DartList<double>(), l42_ =>
        {
            foreach (double v in Reduced ? DartList<double>.Of(new double[] { 15.0, 19.0, 15.0, 6.0 }) : DartList<double>.Of(new double[] { 14.0, 18.5, 19.0, 19.0, 15.0, 11.0, 5.0 }))
            {
                l42_.Add(v * ((hw > 1L) ? 1L + (hw - 1L) * 0.7 : hw));
            }
        });
        DartList<DartList<Vector3>> rings = new DartList<DartList<Vector3>>();
        for (long q = 0; q < sections.Length; q++)
        {
            rings.Add(D.Build(new DartList<Vector3>(), l43_ =>
            {
                for (long k = 0; k < segs; k++)
                {
                    l43_.Add(_on(hj, System.Math.Cos(((double)k / segs) * 2L * System.Math.PI) * widths[q], System.Math.Sin(((double)k / segs) * 2L * System.Math.PI) * heights[q] + 2L, sections[q] * len));
                }
            }));
        }
        var hc = _on(hj, 0.0, 2.0, len * 0.45);
        for (long q = 0; q + 1 < rings.Length; q++)
        {
            for (long k = 0; k < segs; k++)
            {
                long k1 = D.Mod((k + 1), segs);
                // Pico (último tramo) del color del hueso; arriba más oscuro.
                bool lower = k > ((double)segs / 2);
                Vector3 col = (q == (rings.Length - 2)) ? _beak : _tint(lower ? _belly : _skin * 0.92, 0.05);
                _t(hc, rings[q][k], rings[q + 1][k], rings[q][k1], col, hj, hj, hj);
                _t(hc, rings[q][k1], rings[q + 1][k], rings[q + 1][k1], col, hj, hj, hj);
            }
        }
        // Punta del pico.
        var tip = _on(hj, 0.0, -2.0, len + 8L);
        var last = ((DartList<Vector3>)(object)rings.Last);
        for (long k = 0; k < segs; k++)
        {
            _t(hc, last[k], last[D.Mod((k + 1), segs)], tip, _beak, hj, hj, hj);
        }
        // Ojos: un rombo oscuro sobre un aro claro a cada lado, grandes para
        // que la cara se lea de lejos (pedido 2026-12-08).
        foreach (double side in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var c = _on(hj, side * 20.5 * hw, 8L * hw, len * 0.42);
            var @out = _axis(hj, 0L) * side;
            var up = _axis(hj, 1L);
            var fwd = _axis(hj, 2L);
            foreach (var it44_ in DartList<(double, double, double, Vector3)>.Of(new (double, double, double, Vector3)[]
            {
                (1.2, 7.0, 9.0, _bone * 1.15),
                (1.9, 4.6, 6.0, _eye),
            }))
            {
                double lift = it44_.Item1;
                double h = it44_.Item2;
                double w = it44_.Item3;
                var col = it44_.Item4;
                var e = c + (@out * lift);
                var pts2 = DartList<Vector3>.Of(new Vector3[] { e + (up * h), e + (fwd * w), e - (up * h), e - (fwd * w) });
                for (long k = 0; k < 4; k++)
                {
                    _t(c, pts2[k], pts2[D.Mod((k + 1), 4)], e + (@out * 0.6), col, hj, hj, hj);
                }
            }
        }
    }

    public void _tail()
    {
        const long tj = 3;
        long steps = Reduced ? 2L : 4L;
        _tube(D.Build(new DartList<Vector3>(), l45_ =>
        {
            l45_.Add(_on(tj, 0.0, 0.0, -20.0));
            for (long q = 0; q <= steps; q++)
            {
                l45_.Add(_on(tj, 0.0, 0.0, ((double)q / steps) * Kind.Dims.Tail));
            }
        }), D.Build(new DartList<double>(), l46_ =>
        {
            l46_.Add(20L * _tailWide);
            for (long q = 0; q <= steps; q++)
            {
                l46_.Add((19L * (1L - ((double)q / steps)) + 0.5) * _tailWide);
            }
        }), D.Build(new DartList<long>(), l47_ =>
        {
            l47_.Add(ColossusShape.Body);
            for (long q = 0; q <= steps; q++)
            {
                l47_.Add(tj);
            }
        }), _skin, sides: Reduced ? 5L : 9L, wrinkles: false);
    }

    /// <summary>
    /// Aleta (mar y cielo, §12.2): muslo fino y una paleta chata y ancha
    /// desde la rodilla, que sigue más allá del pie. Sin pie ni garras.
    /// </summary>
    public void _fin(long leg)
    {
        long th = ColossusShape.Thigh(leg);
        long sh = th + 1;
        var hip = _on(th, 0.0, 0.0, 0.0);
        var knee = _on(sh, 0.0, 0.0, 0.0);
        var foot = _on(sh, 0.0, Kind.Dims.Lower, 0.0);
        _tube(DartList<Vector3>.Of(new Vector3[] { hip + ((hip - knee).Normalized() * 14.0), hip, knee }), DartList<double>.Of(new double[] { 20.0, 19.0, 16.0 }), DartList<long>.Of(new long[] { th, th, sh }), _skin);
        var along = (foot - knee);
        along.Normalize();
        // Ancho hacia adelante (en reposo la pata baja y la paleta mira al
        // costado); la manta, enorme.
        double wide = (_st == TitanArchetype.CloudWhale) ? 0.6 : (_look == ColossusKind.Manta) ? 1.9 : 1.0;
        var fwd = Vector3.Create(0.0, 0.0, 1.0);
        var side = along.Cross(fwd);
        side.Normalize();
        double len = Kind.Dims.Lower * ((_st == TitanArchetype.CloudWhale) ? 3.0 : (_look == ColossusKind.Manta) ? 2.4 : 1.7);
        var stations = DartList<(double, double)>.Of(new (double, double)[]
        {
            (0.0, 22.0),
            (0.35, 55.0 * wide),
            (0.75, 48.0 * wide),
            (1.0, 12.0),
        });
        DartList<Vector3> top = new DartList<Vector3>();
        DartList<Vector3> bot = new DartList<Vector3>();
        foreach (var it48_ in stations)
        {
            double t = it48_.Item1;
            double w = it48_.Item2;
            var c = knee + (along * (len * t));
            // Barrida hacia atrás al ir hacia la punta.
            var back = fwd * ((-w) * 0.35 * t);
            top.Add(c + (fwd * (w * 0.5)) + back);
            bot.Add(c - (fwd * (w * 0.5)) + back);
        }
        // Sólida (§12.6.2): cápsulas a lo ancho de la paleta, de un tramo al
        // siguiente, tan juntas que nada pasa entre ellas.
        const long lines = 9;
        for (long q = 0; q < stations.Length - 1; q++)
        {
            for (long i = 0; i < lines; i++)
            {
                double f = (double)i / (lines - 1);
                var p0 = bot[q] + ((top[q] - bot[q]) * f);
                var p1 = bot[q + 1] + ((top[q + 1] - bot[q + 1]) * f);
                var d = p1 - p0;
                double gap = System.Math.Max((top[q] - bot[q]).Length, (top[q + 1] - bot[q + 1]).Length) / (lines - 1);
                double r = System.Math.Max(4.0, gap * 0.6);
                if (d.Length < 1e-3)
                {
                    continue;
                }
                _prop((p0 + p1) * 0.5, d, r, d.Length / 2L, sh);
            }
        }
        const double thick = 3.0;
        for (long q = 0; q < stations.Length - 1; q++)
        {
            var a = top[q];
            var b = top[q + 1];
            var c = bot[q + 1];
            var d = bot[q];
            var mid = (a + b + c + d) * 0.25;
            foreach (double sgn in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                var o = side * (thick * sgn);
                // Cada cara mira hacia su lado (el «adentro» queda del otro).
                var inner = mid - (side * (10L * sgn));
                var col = _tint((sgn > 0L) ? _skin : _belly * 0.9, 0.05);
                _t(inner, a + o, b + o, c + o, col, sh, sh, sh);
                _t(inner, a + o, c + o, d + o, col, sh, sh, sh);
            }
            // Bordes de adelante y de atrás.
            var rim = _skin * 0.8;
            var t = side * thick;
            _t(mid, a + t, a - t, b - t, rim, sh, sh, sh);
            _t(mid, a + t, b - t, b + t, rim, sh, sh, sh);
            _t(mid, d + t, c - t, d - t, rim, sh, sh, sh);
            _t(mid, d + t, c + t, c - t, rim, sh, sh, sh);
        }
    }

    /// <summary>Una bola facetada que tapa la unión de dos tubos.</summary>
    public void _knee(Vector3 c, double r, long joint)
    {
        long rings = Reduced ? 3L : 6L;
        long n = Reduced ? 6L : 12L;
        Vector3 at(long a, long b)
        {
            double th = ((double)a / rings) * System.Math.PI;
            double ph = ((double)b / n) * 2L * System.Math.PI;
            return c + (Vector3.Create(System.Math.Sin(th) * System.Math.Cos(ph), System.Math.Cos(th), System.Math.Sin(th) * System.Math.Sin(ph)) * r);
        }
        for (long a = 0; a < rings; a++)
        {
            for (long b = 0; b < n; b++)
            {
                var col = _tint(_skin, 0.05);
                var p = at(a, b);
                var q = at(a, b + 1);
                var u = at(a + 1, b);
                var v = at(a + 1, b + 1);
                if (a > 0)
                {
                    _t(c, p, u, q, col, joint, joint, joint);
                }
                if (a < rings - 1)
                {
                    _t(c, q, u, v, col, joint, joint, joint);
                }
            }
        }
    }

    public void _leg(long leg)
    {
        if (Kind.Fins)
        {
            _fin(leg);
            return;
        }
        long th = ColossusShape.Thigh(leg);
        long sh = th + 1;
        var hip = _on(th, 0.0, 0.0, 0.0);
        var knee = _on(sh, 0.0, 0.0, 0.0);
        var foot = _on(sh, 0.0, Kind.Dims.Lower, 0.0);
        long steps = Reduced ? 1L : 3L;
        // Muslo y canilla, dos tubos que se encuentran dentro de la rodilla: en
        // uno solo, al girar la canilla, el tramo que los unía se retorcía y
        // salían espinas (2026-12-25).
        // Desde dentro del cuerpo: la unión no se ve al mover la pata.
        _tube(D.Build(new DartList<Vector3>(), l49_ =>
        {
            l49_.Add(hip + ((hip - knee).Normalized() * 18.0));
            for (long q = 0; q <= steps; q++)
            {
                l49_.Add(hip + ((knee - hip) * ((double)q / steps)));
            }
        }), D.Build(new DartList<double>(), l50_ =>
        {
            l50_.Add(30.0);
            for (long q = 0; q <= steps; q++)
            {
                l50_.Add(29L - ((double)(3 * q) / steps));
            }
        }), DartList<long>.Filled(steps + 2, th), _skin);
        // Termina dentro del pie (la columna), sin bajar del suelo.
        _tube(D.Build(new DartList<Vector3>(), l51_ =>
        {
            for (long q = 0; q <= steps; q++)
            {
                l51_.Add(knee + ((foot - knee) * ((0.78 * q) / steps)));
            }
        }), D.Build(new DartList<double>(), l52_ =>
        {
            for (long q = 0; q <= steps; q++)
            {
                l52_.Add(26L + ((double)(3 * q) / steps));
            }
        }), DartList<long>.Filled(steps + 1, sh), _skin);
        _knee(knee, 27.0, sh);
        // Pie: una columna ancha y baja (como de elefante) con garras.
        long n = Reduced ? 6L : 12L;
        var top = foot + Vector3.Create(0.0, 15.0, 0.0);
        DartList<Vector3> ringTop = new DartList<Vector3>();
        DartList<Vector3> ringBot = new DartList<Vector3>();
        for (long k = 0; k < n; k++)
        {
            double a = ((double)k / n) * 2L * System.Math.PI;
            var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            ringTop.Add(top + (d * 30.0));
            ringBot.Add(foot + (d * 33.0));
        }
        var mid = (top + foot) * 0.5;
        for (long k = 0; k < n; k++)
        {
            long k1 = D.Mod((k + 1), n);
            var col = _tint(_skin * 0.85, 0.05);
            _t(mid, ringTop[k], ringBot[k], ringTop[k1], col, sh, sh, sh);
            _t(mid, ringTop[k1], ringBot[k], ringBot[k1], col, sh, sh, sh);
            _t(mid, ringTop[k], ringTop[k1], top, col, sh, sh, sh);
            _t(mid, ringBot[k1], ringBot[k], foot, _skin * 0.6, sh, sh, sh);
        }
        if (Reduced)
        {
            return;
        }
        double side = ColossusShape.Side(leg);
        // El excavador: garras enormes en las de adelante (§7.1).
        if ((_st == TitanArchetype.Digger) && ColossusShape.Front(leg) > 0L)
        {
            for (long c = 0; c < 3; c++)
            {
                double a = (c - 1) * 0.32 + side * 0.25;
                var d = Vector3.Create(System.Math.Sin(a), 0.0, System.Math.Cos(a));
                var @base = foot + (d * 26.0) + Vector3.Create(0.0, 10.0, 0.0);
                var t = d.Cross(Vector3.Create(0.0, 1.0, 0.0));
                t.Normalize();
                var mid2 = @base + (d * 30.0) + Vector3.Create(0.0, 4.0, 0.0);
                var tip = @base + (d * 58.0) + Vector3.Create(0.0, -10.0, 0.0);
                var p = DartList<Vector3>.Of(new Vector3[]
                {
                    @base + (t * 8.0),
                    @base + Vector3.Create(0.0, 12.0, 0.0),
                    @base - (t * 8.0),
                });
                for (long k = 0; k < 3; k++)
                {
                    var q0 = p[k];
                    var q1 = p[D.Mod((k + 1), 3)];
                    var m0 = mid2 + ((q0 - @base) * 0.55);
                    var m1 = mid2 + ((q1 - @base) * 0.55);
                    _t(@base - (d * 3.0), q0, q1, m1, _bone, sh, sh, sh);
                    _t(@base - (d * 3.0), q0, m1, m0, _bone, sh, sh, sh);
                    _t(@base - (d * 3.0), m0, m1, tip, _bone, sh, sh, sh);
                }
                _prop(mid2, d, 9.0, 28.0, sh);
            }
            return;
        }
        // Garras hacia adelante y afuera.
        for (long c = 0; c < 4; c++)
        {
            // De adelante (0) hacia afuera (~1 rad).
            double a = c * 0.33;
            var d = Vector3.Create(side * System.Math.Sin(a), 0.0, System.Math.Cos(a));
            var @base = foot + (d * 31.0) + Vector3.Create(0.0, 3.0, 0.0);
            var t = d.Cross(Vector3.Create(0.0, 1.0, 0.0));
            t.Normalize();
            var tip = @base + (d * 10.0) + Vector3.Create(0.0, -2.5, 0.0);
            var p = DartList<Vector3>.Of(new Vector3[]
            {
                @base + (t * 4.0),
                @base + Vector3.Create(0.0, 6.0, 0.0),
                @base - (t * 4.0),
            });
            for (long k = 0; k < 3; k++)
            {
                _t(@base - (d * 3.0), p[k], p[D.Mod((k + 1), 3)], tip, _bone, sh, sh, sh);
            }
        }
    }

    /// <summary>
    /// Un triángulo por las dos caras: [top] del lado de [up], [bottom]
    /// del otro.
    /// </summary>
    public void _two(Vector3 a, Vector3 b, Vector3 c, Vector3 up, Vector3 top, Vector3 bottom, long ja, long jb, long jc)
    {
        ja = _jz(a, ja);
        jb = _jz(b, jb);
        jc = _jz(c, jc);
        var n = (b - a).Cross(c - a);
        if (n.Dot(up) >= 0L)
        {
            Arrays.Tri(a, b, c, top, top, top, ja, jb, jc);
            Arrays.Tri(a, c, b, bottom, bottom, bottom, ja, jc, jb);
        }
        else
        {
            Arrays.Tri(a, c, b, top, top, top, ja, jc, jb);
            Arrays.Tri(a, b, c, bottom, bottom, bottom, ja, jb, jc);
        }
    }

    /// <summary>
    /// La punta de la cabeza: pico de hueso en el caparazón (y los de
    /// siempre); hocico de piel en los otros (§7.1).
    /// </summary>
    public Vector3 _beak
    {
        get => _shellBack ? _bone : _skin * 0.8;
    }

    /// <summary>El que carga un bosque: astas de rama, con dos horquillas.</summary>
    public void _antlers()
    {
        const long hj = 2;
        double len = Kind.Dims.Head;
        double hw = _headWide;
        var bark = _tint(_plate * 0.75, 0.04);
        foreach (double sd in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var @base = _on(hj, sd * 12L * hw, 16L * hw, len * 0.35);
            var mid = _on(hj, sd * 34L * hw, 46L * hw, len * 0.1);
            var top = _on(hj, sd * 46L * hw, 78L * hw, (-len) * 0.15);
            _tube(DartList<Vector3>.Of(new Vector3[] { @base, mid, top }), DartList<double>.Of(new double[] { 5.0, 3.6, 1.5 }), DartList<long>.Of(new long[] { hj, hj, hj }), bark, sides: Reduced ? 4L : 6L, wrinkles: false);
            if (Reduced)
            {
                continue;
            }
            foreach (var it53_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[]
            {
                (mid, _on(hj, sd * 52L * hw, 56L * hw, len * 0.4)),
                ((mid + top) * 0.5, _on(hj, sd * 24L * hw, 84L * hw, len * 0.1)),
            }))
            {
                var from = it53_.Item1;
                var to = it53_.Item2;
                _tube(DartList<Vector3>.Of(new Vector3[] { from, to }), DartList<double>.Of(new double[] { 2.8, 1.0 }), DartList<long>.Of(new long[] { hj, hj }), bark, sides: 5L, wrinkles: false);
            }
        }
    }

    /// <summary>Factor del ancho de la cabeza (la ballena, roma y enorme).</summary>
    public double _headWide
    {
        get => ((double)(_st switch
        {
            var c54_ when c54_ == TitanArchetype.CloudWhale => 2.4,
            var c55_ when c55_ == TitanArchetype.Digger => 1.5,
            var c56_ when c56_ == TitanArchetype.ForestBearer => 1.2,
            var c57_ when c57_ == TitanArchetype.MountainSerpent => 1.15,
            var c58_ when c58_ == TitanArchetype.SkyRay => 0.8,
            _ => 1.0,
        }));
    }

    /// <summary>Factor del grueso del cuello.</summary>
    public double _neckWide
    {
        get => ((double)(_st switch
        {
            var c60_ when c60_ == TitanArchetype.CloudWhale => 2.2,
            var c61_ when c61_ == TitanArchetype.Digger => 1.45,
            var c62_ when c62_ == TitanArchetype.ForestBearer => 1.3,
            _ => 1.0,
        }));
    }

    /// <summary>Factor del grueso de la cola.</summary>
    public double _tailWide
    {
        get => ((double)(_st switch
        {
            var c64_ when c64_ == TitanArchetype.CloudWhale => 2.4,
            var c65_ when c65_ == TitanArchetype.MountainSerpent => 1.5,
            var c66_ when c66_ == TitanArchetype.Digger => 1.5,
            var c67_ when c67_ == TitanArchetype.SkyRay => 0.35,
            _ => 1.0,
        }));
    }

    /// <summary>
    /// La raya: un ala chata enorme de cada lado, en rombo, del costado
    /// del cuerpo a la punta (sin patas). Rígida con el cuerpo: planea, y
    /// el cuerpo se mece y se inclina al girar.
    /// </summary>
    public void _rayWing(long leg)
    {
        double sd = ColossusShape.Side(leg);
        double l = Kind.ShellL;
        double w = Kind.ShellW;
        double span = w * 1.15;
        double y = _rimY - 2L;
        var pts = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(sd * w * 0.55, y + 4L, l * 0.95),
            Vector3.Create(sd * (w + span * 0.35), y + 2L, l * 0.55),
            Vector3.Create(sd * (w + span * 0.75), y - 4L, l * 0.05),
            Vector3.Create(sd * (w + span), y - 12L, (-l) * 0.25),
            Vector3.Create(sd * (w + span * 0.6), y - 4L, (-l) * 0.45),
            Vector3.Create(sd * (w + span * 0.2), y, (-l) * 0.75),
            Vector3.Create(sd * w * 0.4, y + 2L, (-l) * 0.95),
        });
        var root = Vector3.Create(sd * w * 0.3, y + 6L, 0.0);
        var upv = Vector3.Create(0.0, 1.0, 0.0);
        var top = _tint(_plate, 0.03);
        var under = _belly;
        for (long q = 0; q + 1 < pts.Length; q++)
        {
            // Un poco más claro hacia la punta (se lee el ala).
            double k = 1L + ((0.12 * q) / pts.Length);
            _two(root, pts[q], pts[q + 1], upv, top * k, under, 0L, 0L, 0L);
        }
        _two(root, ((Vector3)(object)pts.Last), ((Vector3)(object)pts.First), upv, top, under, 0L, 0L, 0L);
    }

    /// <summary>La ballena: aleta de cola horizontal en V.</summary>
    public void _flukes()
    {
        const long tj = 3;
        double t = Kind.Dims.Tail;
        double span = Kind.ShellW * 0.75;
        var @base = _on(tj, 0.0, 0.0, t * 0.8);
        var notch = _on(tj, 0.0, 0.0, t * 1.02);
        var up = _axis(tj, 1L);
        foreach (double sd in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var tip = _on(tj, sd * span, 4.0, t * 1.2);
            var lead = _on(tj, sd * span * 0.35, 0.0, t * 0.85);
            _two(@base, lead, tip, up, _skin, _belly, tj, tj, tj);
            _two(@base, tip, notch, up, _skin, _belly, tj, tj, tj);
        }
    }

    /// <summary>La serpiente: crestas en fila por el cuello y la cola.</summary>
    public void _ridgeSpikes()
    {
        if (Reduced)
        {
            return;
        }
        var col = _tint(_rock, 0.05);
        foreach (var it69_ in DartList<(long, double, double)>.Of(new (long, double, double)[]
        {
            (ColossusShape.NeckJ, Kind.Dims.Neck, 26.0),
            (ColossusShape.TailJ, Kind.Dims.Tail, 19.0 * _tailWide),
        }))
        {
            long j = it69_.Item1;
            double len = it69_.Item2;
            double r0 = it69_.Item3;
            long n = System.Math.Max(4L, D.Round((len / 14L)));
            for (long i = 0; i < n; i++)
            {
                double t = (i + 0.5) / n;
                double r = r0 * (1L - t * 0.85) + 1L;
                double h = 6L + 12L * (1L - t);
                var a = _on(j, 0.0, r - 1L, len * t - 6L);
                var b = _on(j, 0.0, r - 1L, len * t + 6L);
                var tip = _on(j, 0.0, r + h, len * t + 4L);
                Arrays.Tri2(a, b, tip, col, j, j, j);
            }
        }
    }

    /// <summary>El excavador: hocico de pala ancho y chato, y un cuerno encima.</summary>
    public void _shovel()
    {
        const long hj = 2;
        double len = Kind.Dims.Head;
        double w = 26.0 * _headWide;
        var up = _axis(hj, 1L);
        double back = len * 0.75;
        double front = len * 1.25;
        var a = _on(hj, (-w) * 0.6, -4.0, back);
        var b = _on(hj, w * 0.6, -4.0, back);
        var c = _on(hj, w, -10.0, front);
        var d = _on(hj, -w, -10.0, front);
        _two(a, b, c, up, _bone, _bone * 0.8, hj, hj, hj);
        _two(a, c, d, up, _bone, _bone * 0.8, hj, hj, hj);
        // Labio de la pala (grosor al frente).
        var c2 = c + (up * (-5.0));
        var d2 = d + (up * (-5.0));
        Arrays.Tri2(c, d, d2, _bone * 0.9, hj, hj, hj);
        Arrays.Tri2(c, d2, c2, _bone * 0.9, hj, hj, hj);
        if (Reduced)
        {
            return;
        }
        // Cuerno.
        var @base = _on(hj, 0.0, 18L * _headWide * 0.8, len * 0.6);
        var tip = _on(hj, 0.0, 18L * _headWide * 0.8 + 34L, len * 0.95);
        for (long k = 0; k < 4; k++)
        {
            double a0 = ((double)k / 4) * 2L * System.Math.PI;
            double a1 = ((double)(k + 1) / 4) * 2L * System.Math.PI;
            var p0 = @base + (_axis(hj, 0L) * (System.Math.Cos(a0) * 7L)) + (_axis(hj, 2L) * (System.Math.Sin(a0) * 7L));
            var p1 = @base + (_axis(hj, 0L) * (System.Math.Cos(a1) * 7L)) + (_axis(hj, 2L) * (System.Math.Sin(a1) * 7L));
            _t(@base, p0, p1, tip, _bone, hj, hj, hj);
        }
    }

    /// <summary>
    /// La caracola: la espiral sale bien fuera del agua, atrás de la plaza
    /// (en hélice, cada vuelta más angosta, con bandas).
    /// </summary>
    public void _spiral()
    {
        double pl = Kind.Plaza;
        double r0 = Kind.ShellL * pl * 0.42;
        double cz = (-Kind.ShellL) * pl * 0.42;
        double y0 = Kind.PlazaY - 2L;
        double h = r0 * 3.6;
        const double turns = 3.4;
        long n = Reduced ? 16L : 60L;
        var light = Vector3.Create(0.93, 0.85, 0.74);
        var band = Vector3.Create(0.78, 0.5, 0.42);
        var f = Kind.Form;
        Vector3 tone(Vector3 c)
        {
            return _shiftHue(c, f.HueShift, D.Clamp((double)f.Saturation, 0.8, 1.2));
        }
        DartList<Vector3> pts = new DartList<Vector3>();
        DartList<double> radii = new DartList<double>();
        for (long i = 0; i <= n; i++)
        {
            double t = (double)i / n;
            double a = t * turns * 2L * System.Math.PI;
            double rr = r0 * D.Pow(1L - t, 0.9);
            pts.Add(Vector3.Create(rr * System.Math.Sin(a), y0 + h * D.Pow(t, 0.85), cz + rr * System.Math.Cos(a)));
            radii.Add(r0 * 0.5 * (1L - t) + 1.5);
        }
        // El núcleo: un cono hasta la punta (no se ve a través).
        var core = DartList<Vector3>.Of(new Vector3[] { Vector3.Create(0.0, y0, cz), Vector3.Create(0.0, y0 + h * 0.98, cz) });
        _tube(core, DartList<double>.Of(new double[] { r0 * 0.75, 1.0 }), DartList<long>.Of(new long[] { 0L, 0L }), tone(light) * 0.9, wrinkles: false);
        long step = Reduced ? 2L : 3L;
        for (long i = 0; i + step <= n; i += step)
        {
            var seg = pts.Sublist(i, i + step + 1);
            var rad = radii.Sublist(i, i + step + 1);
            _tube(seg, rad, DartList<long>.Filled(seg.Length, 0L), tone(D.IsEven((D.DivInt(i, step))) ? light : band), wrinkles: false);
            var mid = (((Vector3)(object)seg.First) + ((Vector3)(object)seg.Last)) * 0.5;
            _prop(mid, ((Vector3)(object)seg.Last) - ((Vector3)(object)seg.First), D.R(rad.First), (((Vector3)(object)seg.Last) - ((Vector3)(object)seg.First)).Length / 2L);
        }
    }

    /// <summary>
    /// La caracola: el cuerpo blando, un labio carnoso alrededor de la
    /// plaza en el agua y la cabeza adelante con dos ojos en tallo.
    /// </summary>
    public void _mantle()
    {
        double pl = Kind.Plaza;
        long n = Reduced ? 12L : 40L;
        double y = Kind.PlazaY - 4L;
        var flesh = _tint(_skin * 1.1, 0.03);
        DartList<Vector3> ring = new DartList<Vector3>();
        for (long i = 0; i <= n; i++)
        {
            double a = ((double)i / n) * 2L * System.Math.PI;
            double z = Kind.ShellL * pl * 1.04 * System.Math.Cos(a);
            ring.Add(Vector3.Create(Kind.ShellW * _wz(z) * pl * 1.04 * System.Math.Sin(a), y, z));
        }
        _tube(ring, DartList<double>.Filled(ring.Length, 7.0), DartList<long>.Filled(ring.Length, 0L), flesh, wrinkles: false);
        // La cabeza: un bulto blando que sale al frente, sobre el agua.
        double front = Kind.ShellL * pl * 1.02;
        var head = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(0.0, y - 2L, front - 10L),
            Vector3.Create(0.0, y + 2L, front + 22L),
            Vector3.Create(0.0, y + 4L, front + 48L),
            Vector3.Create(0.0, y + 2L, front + 62L),
        });
        _tube(head, DartList<double>.Of(new double[] { 20.0, 17.0, 12.0, 4.0 }), DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L }), flesh, wrinkles: !Reduced);
        foreach (double sd in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var stalk = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(sd * 8L, y + 8L, front + 42L),
                Vector3.Create(sd * 12L, y + 22L, front + 48L),
                Vector3.Create(sd * 15L, y + 34L, front + 52L),
            });
            _tube(stalk, DartList<double>.Of(new double[] { 3.5, 2.6, 2.2 }), DartList<long>.Of(new long[] { 0L, 0L, 0L }), flesh, sides: 6L, wrinkles: false);
            var eye = ((Vector3)(object)stalk.Last) + Vector3.Create(0.0, 3.0, 0.0);
            _tube(DartList<Vector3>.Of(new Vector3[]
            {
                eye - Vector3.Create(0.0, 3.0, 0.0),
                eye + Vector3.Create(0.0, 3.0, 0.0),
            }), DartList<double>.Of(new double[] { 4.5, 4.5 }), DartList<long>.Of(new long[] { 0L, 0L }), _eye, sides: 6L, wrinkles: false);
        }
    }

    public double _wz(double z)
    {
        return Kind.Form.WidthAt(z);
    }

    /// <summary>
    /// La caracola: tentáculos que salen del labio y se apoyan en el agua,
    /// con la punta enroscada para arriba.
    /// </summary>
    public void _tentacles()
    {
        double pl = Kind.Plaza;
        double y = Kind.PlazaY - 5L;
        var flesh = _tint(_skin * 0.95, 0.04);
        long count = Reduced ? 4L : 8L;
        for (long i = 0; i < count; i++)
        {
            // Adelante y a los costados (de -110° a 110°).
            double a = (((-110L) + ((double)(220 * i) / (count - 1))) * System.Math.PI) / 180L;
            var dir = Vector3.Create(System.Math.Sin(a), 0.0, System.Math.Cos(a));
            var start = Vector3.Create(Kind.ShellW * pl * System.Math.Sin(a), y, Kind.ShellL * pl * System.Math.Cos(a));
            double len = 70.0 + ((double)(25 * (D.Mod((i * 37), 5))) / 4);
            var side = Vector3.Create(dir.Z, 0.0, -dir.X);
            var pts = DartList<Vector3>.Of(new Vector3[]
            {
                start - (dir * 6.0),
                start + (dir * (len * 0.35)) + Vector3.Create(0.0, -3.0, 0.0),
                start + (dir * (len * 0.7)) + (side * 6.0) + Vector3.Create(0.0, -2.0, 0.0),
                start + (dir * len) + (side * 12.0) + Vector3.Create(0.0, 6.0, 0.0),
                start + (dir * (len * 0.92)) + (side * 18.0) + Vector3.Create(0.0, 16.0, 0.0),
            });
            _tube(pts, DartList<double>.Of(new double[] { 9.0, 7.0, 5.0, 3.0, 1.2 }), DartList<long>.Filled(pts.Length, 0L), flesh, sides: Reduced ? 5L : 8L, wrinkles: false);
        }
    }

    /// <summary>
    /// El cangrejo: el caparazón ancho y chato a ras del agua alrededor de
    /// la isla (se lee de lejos), de borde dentado, y los ojos en tallo.
    /// </summary>
    public double _crabWater
    {
        get => Kind.WaterY / Kind.Scale;
    }

    public double _crabRx
    {
        get => Kind.ShellW * Kind.Plaza * 1.8;
    }

    public double _crabRz
    {
        get => Kind.ShellL * Kind.Plaza * 1.5;
    }

    public Vector3 _crabShell
    {
        get
        {
            var f = Kind.Form;
            return _shiftHue(Vector3.Create(0.74, 0.4, 0.27), f.HueShift, D.Clamp((double)f.Saturation, 0.8, 1.2));
        }
    }

    public void _carapace()
    {
        double pl = Kind.Plaza;
        long n = Reduced ? 16L : 48L;
        double yw = _crabWater;
        var shell = _crabShell;
        // Anillos: borde de la isla, lomo chato, borde de afuera y la
        // falda que entra al agua (de perfil se lee el caparazón).
        double ox = _crabRx / (Kind.ShellW * pl);
        double oz = _crabRz / (Kind.ShellL * pl);
        double py = Kind.PlazaY - 0.6;
        var rings = DartList<(double, double, double)>.Of(new (double, double, double)[]
        {
            (1.0, 1.0, py),
            (1.0 + (ox - 1L) * 0.5, 1.0 + (oz - 1L) * 0.5, py - (py - yw) * 0.12),
            (ox, oz, yw + 14L),
            (ox * 0.97, oz * 0.97, yw - 8L),
        });
        DartList<Vector3> ring(long r)
        {
            var (fx, fz, y) = rings[r];
            return D.Build(new DartList<Vector3>(), l70_ =>
            {
                for (long i = 0; i < n; i++)
                {
                    l70_.Add(Vector3.Create(Kind.ShellW * pl * fx * System.Math.Sin(((double)i / n) * 2L * System.Math.PI), y, Kind.ShellL * pl * fz * System.Math.Cos(((double)i / n) * 2L * System.Math.PI)));
                }
            });
        }
        var rs = D.Build(new DartList<DartList<Vector3>>(), l71_ =>
        {
            for (long r = 0; r < rings.Length; r++)
            {
                l71_.Add(ring(r));
            }
        });
        var inside = Vector3.Create(0.0, yw - 20L, 0.0);
        for (long r = 0; r < rings.Length - 1; r++)
        {
            for (long i = 0; i < n; i++)
            {
                long i1 = D.Mod((i + 1), n);
                bool spot = (!Reduced) && ((D.Mod((i * 7 + r * 3), 9)) == 0);
                var col = _tint((r == 0) ? shell * 0.88 : (r == 2) ? shell * 0.62 : (spot ? shell * 1.25 : shell), 0.05);
                _t(inside, rs[r][i], rs[r + 1][i], rs[r][i1], col, 0L, 0L, 0L);
                _t(inside, rs[r][i1], rs[r + 1][i], rs[r + 1][i1], col, 0L, 0L, 0L);
            }
        }
        // Borde dentado y la cara de abajo (se ve al agacharse en el agua).
        var rim = rs[2];
        var skirt = rs[3];
        for (long i = 0; i < n; i++)
        {
            var a = rim[i];
            var b = rim[D.Mod((i + 1), n)];
            var mid = (a + b) * 0.5;
            var @out = Vector3.Create(mid.X, 0.0, mid.Z);
            @out.Normalize();
            if ((!Reduced) && D.IsEven(i))
            {
                Arrays.Tri2(a, b, mid + (@out * 10.0) + Vector3.Create(0.0, -0.6, 0.0), shell * 0.8, 0L, 0L, 0L);
            }
            var c = (skirt[i] + skirt[D.Mod((i + 1), n)]) * 0.5;
            _t(Vector3.Create(0.0, yw + 20L, 0.0), skirt[i], skirt[D.Mod((i + 1), n)], Vector3.Create(c.X * 0.2, yw - 14L, c.Z * 0.2), shell * 0.55, 0L, 0L, 0L);
        }
        // Ojos en tallo, al frente.
        double front = _crabRz * 0.96;
        foreach (double sd in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var stalk = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(sd * 18L, yw + 8L, front - 6L),
                Vector3.Create(sd * 22L, yw + 30L, front),
                Vector3.Create(sd * 24L, yw + 44L, front + 2L),
            });
            _tube(stalk, DartList<double>.Of(new double[] { 5.0, 4.0, 3.2 }), DartList<long>.Of(new long[] { 0L, 0L, 0L }), shell * 0.9, sides: 6L, wrinkles: false);
            var eye = ((Vector3)(object)stalk.Last) + Vector3.Create(0.0, 4.0, 0.0);
            _tube(DartList<Vector3>.Of(new Vector3[]
            {
                eye - Vector3.Create(0.0, 4.0, 0.0),
                eye + Vector3.Create(0.0, 4.0, 0.0),
            }), DartList<double>.Of(new double[] { 6.0, 6.0 }), DartList<long>.Of(new long[] { 0L, 0L }), _eye, sides: 6L, wrinkles: false);
        }
    }

    /// <summary>
    /// El cangrejo isla: tres patas de cada lado que suben del borde por
    /// encima de la plaza y bajan al agua, y dos pinzas grandes al frente.
    /// </summary>
    public void _crabLegs()
    {
        double pl = Kind.Plaza;
        double y = _crabWater + 6L;
        double w = Kind.ShellW;
        var shell = _tint(_crabShell, 0.04);
        var tip = (_crabShell * 0.7) + (_bone * 0.3);
        foreach (double sd in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            foreach (var it72_ in DartList<(long, double)>.Of(new (long, double)[] { (0L, 0.45), (1L, 0.0), (2L, -0.45) }))
            {
                long k = it72_.Item1;
                double zf = it72_.Item2;
                double z = _crabRz * zf * 0.95;
                double rx = _crabRx * 0.92 * System.Math.Sqrt(System.Math.Max(0.0, 1L - zf * zf));
                var root2 = Vector3.Create(sd * rx, y, z);
                var knee = Vector3.Create(sd * (rx + 60L), y + 44L - k * 5, z + 14L * zf);
                var foot = Vector3.Create(sd * (rx + 120L), y - 95L, z + 36L * zf);
                _tube(DartList<Vector3>.Of(new Vector3[] { root2 - Vector3.Create(sd * 8L, 0.0, 0.0), root2, knee }), DartList<double>.Of(new double[] { 12.0, 11.0, 9.0 }), DartList<long>.Of(new long[] { 0L, 0L, 0L }), shell, wrinkles: false);
                _tube(DartList<Vector3>.Of(new Vector3[] { knee, (knee + foot) * 0.5, foot }), DartList<double>.Of(new double[] { 9.0, 7.0, 2.5 }), DartList<long>.Of(new long[] { 0L, 0L, 0L }), tip, wrinkles: false);
                _prop((root2 + knee) * 0.5, knee - root2, 11.0, (knee - root2).Length / 2L);
            }
            // Pinza: brazo que sube y una tenaza en dos hojas.
            var root = Vector3.Create(sd * w * pl * 0.7, y, _crabRz * 0.9);
            var elbow = Vector3.Create(sd * w * pl * 1.1, y + 44L, _crabRz + 40L);
            var hand = Vector3.Create(sd * w * pl * 0.75, y + 48L, _crabRz + 95L);
            _tube(DartList<Vector3>.Of(new Vector3[] { root, elbow, hand }), DartList<double>.Of(new double[] { 14.0, 12.0, 16.0 }), DartList<long>.Of(new long[] { 0L, 0L, 0L }), shell, wrinkles: false);
            var fwd = (hand - elbow);
            fwd.Normalize();
            var across = Vector3.Create(-sd, 0.0, 0.0);
            foreach (var it73_ in DartList<(double, Vector3)>.Of(new (double, Vector3)[] { (14.0, shell), (-10.0, tip) }))
            {
                double lift = it73_.Item1;
                var col = it73_.Item2;
                var a = hand + Vector3.Create(0.0, lift * 0.4, 0.0);
                var b = hand + (fwd * 55.0) + Vector3.Create(0.0, lift, 0.0) + (across * 8.0);
                var c = hand + (fwd * 20.0) + Vector3.Create(0.0, lift * 1.4, 0.0) - (across * 10.0);
                Arrays.Tri2(a, b, c, col, 0L, 0L, 0L);
                Arrays.Tri2(a, c, hand - (across * 12.0), col, 0L, 0L, 0L);
            }
            _prop(hand + (fwd * 25.0), fwd, 16.0, 30.0);
        }
    }
}

/// <summary>
/// Lo que sale del isolate: las dos mallas intercaladas y los marcos de
/// reposo.
/// </summary>
public partial class ColossusMeshData
{
    public readonly float[] Near;
    public readonly float[] Far;
    public readonly System.Array NearIdx;
    public readonly System.Array FarIdx;
    public readonly double[] Rest;
    /// <summary>Lo sólido de encima ([ColossusMesh.props]).</summary>
    public readonly float[] Props;

    public ColossusMeshData(float[] near, System.Array nearIdx, float[] far, System.Array farIdx, double[] rest, float[] props)
    {
        this.Near = near;
        this.NearIdx = nearIdx;
        this.Far = far;
        this.FarIdx = farIdx;
        this.Rest = rest;
        this.Props = props;
    }

    public static ColossusMeshData Build(ColossusKind kind = null)
    {
        kind ??= ColossusKind.Tortuga;
        var n = new ColossusMesh(kind: kind);
        var f = new ColossusMesh(reduced: true, kind: kind);
        return new ColossusMeshData(n.Arrays.Interleaved(), n.Arrays.Indices(), f.Arrays.Interleaved(), f.Arrays.Indices(), n.Rest, DartTyped.Float32ListFromList(n.Props));
    }
}
