// Traducido de features/digging/domain/cave_mouth.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>Las tres bocas de `cuevas_v3.md` §5 (etapa 5).</summary>
public sealed partial class MouthKind : DartEnum
{
    /// <summary>
    /// Cornisa: ladera de más de 35° o acantilado. El estrato duro del techo
    /// sobresale de 1 a 3 u; la boca es ancha y baja, con un talud de
    /// bloques al pie.
    /// </summary>
    public static readonly MouthKind Ledge = new("ledge", 0);
    /// <summary>
    /// Grieta: ladera en la línea de una fractura. Una ranura vertical de
    /// 0,8–2 u que sigue el plano de fractura hacia arriba y se cierra arriba
    /// con bordes rectos.
    /// </summary>
    public static readonly MouthKind Crack = new("crack", 1);
    /// <summary>
    /// Dolina: terreno llano sobre una sala. El techo hundido: un pozo de
    /// paredes casi verticales con el borde dado por las fracturas y el cono
    /// de bloques al fondo.
    /// </summary>
    public static readonly MouthKind Sinkhole = new("sinkhole", 2);

    public static readonly DartList<MouthKind> Values = DartList<MouthKind>.Unmodifiable(new MouthKind[] { Ledge, Crack, Sinkhole });

    private MouthKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una galería que sale al suelo por una boca. El suelo es local y
/// sintético (un plano o un acantilado), para la foto aislada; en la etapa
/// 6 lo da el terreno del planeta.
///
/// Todo son planos y conos: el SDF es max y min de distancias exactas a
/// semiespacios, y encima las facetas de §4.3.
/// </summary>
public partial class CaveMouth
{
    public const double FlatMax = 15.0;
    public const double CliffMin = 35.0;
    /// <summary>
    /// Medio alto de un puente entre prismas del pozo (&gt; el tope de una
    /// losa, 0,6 u).
    /// </summary>
    public const double Bridge = 1.4;
    /// <summary>La pendiente máxima del talud (35°, el reposo de los bloques).</summary>
    public const double MaxTalusSlope = 0.7;
    /// <summary>El ancho de la grieta al piso.</summary>
    public const double MinSlot = 0.8;
    /// <summary>El ancho de la grieta al piso.</summary>
    public const double MaxSlot = 2.0;
    /// <summary>La pendiente del resalte de roca donde sale la grieta.</summary>
    public const double ScarpAngle = 75.0;
    public readonly PhreaticGallery Gallery;
    public readonly MouthKind Kind;
    /// <summary>La sala (solo la dolina).</summary>
    public readonly CollapseRoom Room;
    public readonly CollapseCave Collapse;
    /// <summary>Dónde sale (a lo largo del eje) y el piso ahí (desde el techo).</summary>
    public double ExitAlong;
    /// <summary>Dónde sale (a lo largo del eje) y el piso ahí (desde el techo).</summary>
    public double ExitFloor;
    /// <summary>
    /// El marco de la boca: el punto del techo en el eje, hacia afuera
    /// (horizontal) y arriba (la vertical del planeta).
    /// </summary>
    public (double, double, double) Origin;
    /// <summary>
    /// El marco de la boca: el punto del techo en el eje, hacia afuera
    /// (horizontal) y arriba (la vertical del planeta).
    /// </summary>
    public (double, double, double) Out;
    /// <summary>
    /// El marco de la boca: el punto del techo en el eje, hacia afuera
    /// (horizontal) y arriba (la vertical del planeta).
    /// </summary>
    public (double, double, double) Up;
    // Cornisa.
    public double FaceAngle;
    // Cornisa.
    public double LedgeThickness;
    // Cornisa.
    public double LedgeOut;
    // Cornisa.
    public double SoftBottom;
    public double BandRecess;
    public double MouthRecess;
    public double MouthHalf;
    public double Plateau;
    public double Valley;
    public double TalusTop;
    public double TalusSlope;
    public double _talusNorm;
    public double _talusApex;
    public (double, double, double) _face;
    public FastNoiseLite _ledgeNoise;
    public readonly DartList<CollapseBlock> Talus = new DartList<CollapseBlock>();
    // Grieta.
    public double SlotWidth;
    // Grieta.
    public double SlotTop;
    // Grieta.
    public double SlopeAngle;
    // Grieta.
    public double Gap;
    // Grieta.
    public double ScarpHeight;
    public double _slotTaper;
    public double _slotStart;
    public (double, double, double) _slotN;
    public (double, double, double) _slotP;
    public (double, double, double) _slotStrike;
    public (double, double, double) _slopeN;
    public (double, double, double) _slopeP;
    public (double, double, double) _cutN;
    public (double, double, double) _cutP;
    public (double, double, double) _scarpN;
    public (double, double, double) _scarpTop;
    // Dolina.
    public double Cover;
    public (double, double, double) _groundP;
    public readonly DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)> _bridges = new DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)>();
    public readonly DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)> _pit = new DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)>();
    public FacetRock Facets;

    /// <summary>Cornisa en la punta de [gallery] (la de a &gt; 0).</summary>
    public struct CtorLedge { }
    public CaveMouth(CtorLedge _, PhreaticGallery gallery, long id = 0)
    {
        this.Gallery = gallery;
        this.Kind = MouthKind.Ledge;
        this.Room = null;
        this.Collapse = null;
        System.Func<double> next = CaveMouthLib._rng(Gallery.Geology.Seed * 613 + id * 37 + 1);
        var g = Gallery.Geology;
        // La boca: 8 u antes de la punta (el tubo sigue afuera, en el aire).
        ExitAlong = (Gallery.Length / 2L) - 8L;
        _frame(ExitAlong, 0.0);
        ExitFloor = Gallery.FloorAt(ExitAlong);
        FaceAngle = 60L + 20L * next();
        double th = (FaceAngle * System.Math.PI) / 180L;
        _face = CaveMouthLib._add(CaveMouthLib._scale(Out, System.Math.Sin(th)), CaveMouthLib._scale(Up, System.Math.Cos(th)));
        // La cornisa: el estrato duro del techo, todo su espesor.
        LedgeThickness = g.LayerBottom(Gallery.CeilingLayer + 1) - Gallery.Ceiling;
        LedgeOut = 1L + 2L * next();
        // La capa blanda de abajo, comida 0,3–0,8 u a lo largo de todo el
        // acantilado; en la boca, 1–2,5 u.
        SoftBottom = g.LayerBottom(Gallery.CeilingLayer - 1) - Gallery.Ceiling;
        BandRecess = 0.3 + 0.5 * next();
        MouthRecess = 1L + 1.5 * next();
        double height = -ExitFloor;
        double width = Gallery.WidthAt(ExitAlong + (Gallery.Length / 2L));
        MouthHalf = 0.5 * D.Clamp((double)(width + 1L), 2.2 * height, 4L * height);
        // El acantilado: de una meseta a 2–5 u sobre la cornisa hasta un valle
        // a 2,5–5 u bajo el piso de la boca.
        Plateau = LedgeThickness + 2L + 3L * next();
        Valley = ExitFloor - 2.5 - 2.5 * next();
        var o1_ = new FastNoiseLite(seed: g.Seed * 71 + id + 3);
        o1_.NoiseType = NoiseType.OpenSimplex2;
        o1_.Frequency = (double)1L / 7L;
        _ledgeNoise = o1_;
        // El talud: un cono de bloques contra el pie, bajo la boca, hasta
        // 0,4 u bajo el labio (da subida).
        TalusTop = ExitFloor - 0.4;
        TalusSlope = MaxTalusSlope;
        _talusNorm = System.Math.Sqrt(1L + TalusSlope * TalusSlope);
        _talusApex = (-TalusTop) / System.Math.Tan(th);
        _talusBlocks(next);
        _facets(g.Seed * 977 + id * 13 + 71);
    }

    /// <summary>
    /// Grieta: el tubo termina adentro de una ladera y sale por una ranura
    /// en el plano de una fractura de la familia principal.
    /// </summary>
    public struct CtorCrack { }
    public CaveMouth(CtorCrack _, PhreaticGallery gallery, long id = 0)
    {
        this.Gallery = gallery;
        this.Kind = MouthKind.Crack;
        this.Room = null;
        this.Collapse = null;
        System.Func<double> next = CaveMouthLib._rng(Gallery.Geology.Seed * 619 + id * 41 + 2);
        var g = Gallery.Geology;
        // Dónde: desde 6 u antes de la punta hacia adentro, el primer punto
        // del eje con una fractura de la familia principal a menos de 0,3
        // anchos (la ranura tiene que cortar el tubo).
        double aCut = (Gallery.Length / 2L) - 6L;
        (double, double, double)? onPlane = default;
        (double, double, double)? planeN = default;
        for (double a = aCut; a > (Gallery.Length / 2L) - 30L; a -= 0.5)
        {
            (double, double, double) p = Gallery.OnCurve(a, 0.0, Gallery.FloorAt(a) / 2L).P;
            (double Distance, long Family) f = g.FractureAt(p.Item1, p.Item2, p.Item3);
            if ((f.Family != 0) || f.Distance > 0.3 * Gallery.WidthAt(a + (Gallery.Length / 2L)))
            {
                continue;
            }
            // La normal real del tramo (girado hasta ±13° del polo): el
            // gradiente de la distancia, medido de un lado del plano.
            (double, double, double) side2 = CaveMouthLib._unit(CaveMouthLib._sub(g.Families[0].Pole, CaveMouthLib._scale(Gallery.Up, CaveMouthLib._dot(g.Families[0].Pole, Gallery.Up))));
            (double, double, double) probe = CaveMouthLib._add(p, CaveMouthLib._scale(side2, (f.Distance < 0.15) ? 0.3 : 0.0));
            (double, double, double) n = _fractureNormal(probe);
            double dd = g.FractureAt(probe.Item1, probe.Item2, probe.Item3).Distance;
            aCut = a;
            onPlane = CaveMouthLib._sub(probe, CaveMouthLib._scale(n, dd));
            planeN = n;
            break;
        }
        ExitAlong = aCut;
        ExitFloor = Gallery.FloorAt(aCut);
        (double, double, double) tan0 = Gallery.OnCurve(aCut, 0.0, 0.0).Tangent;
        _cutN = CaveMouthLib._unit(tan0);
        _cutP = Gallery.OnCurve(aCut, 0.0, 0.0).P;
        (double, double, double) ahead = CaveMouthLib._unit(CaveMouthLib._sub(tan0, CaveMouthLib._scale(Gallery.Up, CaveMouthLib._dot(tan0, Gallery.Up))));
        // Sin fractura cerca (no pasa con las familias de hoy): el plano del
        // eje.
        _slotN = planeN ?? CaveMouthLib._cross(Gallery.Up, ahead);
        _slotP = onPlane ?? Gallery.OnCurve(aCut, 0.0, 0.0).P;
        // La traza de la ranura, horizontal en el plano, hacia afuera. La
        // ladera cae a lo largo de ella: la grieta sale derecho por la
        // pendiente (la fractura puede ir hasta ~35° del tubo).
        (double, double, double) strike = CaveMouthLib._unit(CaveMouthLib._cross(Gallery.Up, _slotN));
        if (CaveMouthLib._dot(strike, ahead) < 0L)
        {
            strike = CaveMouthLib._scale(strike, -1.0);
        }
        _slotStrike = strike;
        _frame(aCut, 0.0, outDir: strike);
        (double, double, double) side = CaveMouthLib._cross(Up, Out);
        // Empieza 4 u adentro del tubo.
        (double, double, double) back = Gallery.OnCurve(aCut - 4L, 0.0, ExitFloor).P;
        _slotStart = CaveMouthLib._dot(CaveMouthLib._sub(back, _slotP), strike);
        SlotWidth = MinSlot + (MaxSlot - MinSlot) * next();
        // Las paredes se cierran arriba: se juntan a 4–8 u del piso, o antes
        // en el techo plano de un estrato (un dintel). Bordes rectos.
        double apex = 4L + 4L * next();
        _slotTaper = (0.5 * SlotWidth) / apex;
        SlotTop = System.Math.Min(ExitFloor + apex, g.LayerBottom(Gallery.CeilingLayer + ((next() < 0.5) ? 1L : 2L)) - Gallery.Ceiling);
        // La ladera: 30–45°, con un resalte de roca de 75° donde sale la
        // ranura (1 u más alto que ella y ≥ 1,5 u sobre el techo del tubo).
        // Sin el resalte, en una ladera pareja la cuña salía como una zanja
        // larga cuesta arriba, no como una grieta. La ranura cruza 2,5–4,5 u
        // de roca (más si la traza va cruzada al tubo, para que la punta del
        // tubo no asome).
        SlopeAngle = 30L + 15L * next();
        double th = (SlopeAngle * System.Math.PI) / 180L;
        double skew = System.Math.Abs(CaveMouthLib._dot(side, ahead)) * 0.5 * Gallery.WidthAt(aCut + (Gallery.Length / 2L));
        Gap = skew + 2.5 + 2L * next();
        ScarpHeight = System.Math.Max(SlotTop - ExitFloor, 1.5 - ExitFloor) + 1L;
        const double sa = 1.3089969389957472;
        _scarpN = CaveMouthLib._add(CaveMouthLib._scale(Out, System.Math.Sin(sa)), CaveMouthLib._scale(Up, System.Math.Cos(sa)));
        _slopeN = CaveMouthLib._add(CaveMouthLib._scale(Out, System.Math.Sin(th)), CaveMouthLib._scale(Up, System.Math.Cos(th)));
        // El pie del resalte, al piso de la ranura; el borde de arriba.
        _slopeP = CaveMouthLib._add(CaveMouthLib._add(Origin, CaveMouthLib._scale(Out, Gap)), CaveMouthLib._scale(Up, ExitFloor));
        _scarpTop = CaveMouthLib._add(CaveMouthLib._add(Origin, CaveMouthLib._scale(Out, Gap - (ScarpHeight / System.Math.Tan(sa)))), CaveMouthLib._scale(Up, ExitFloor + ScarpHeight));
        _facets(g.Seed * 977 + id * 13 + 73);
    }

    /// <summary>Dolina: el techo de la sala de colapso se hundió hasta el suelo llano.</summary>
    public struct CtorSinkhole { }
    public CaveMouth(CtorSinkhole _, PhreaticGallery gallery, CollapseRoom room, long id = 0)
    {
        this.Gallery = gallery;
        this.Room = room;
        this.Kind = MouthKind.Sinkhole;
        this.Collapse = new CollapseCave(gallery, room);
        var room2 = this.Room;
        System.Func<double> next = CaveMouthLib._rng(Gallery.Geology.Seed * 631 + id * 43 + 3);
        var g = Gallery.Geology;
        (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) top = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room2.Steps.Last);
        ExitAlong = room2.Along;
        _frame(room2.Along, room2.Center.Item2 - Gallery.MeanderAt(room2.Along));
        ExitFloor = room2.Floor;
        // El suelo: horizontal, 2,5–5 u sobre el techo del escalón alto en el
        // medio.
        (double, double, double) mid = Gallery.PointAt(room2.Center.Item1, room2.Center.Item2, top.Roof);
        Cover = 2.5 + 2.5 * next();
        _groundP = CaveMouthLib._add(mid, CaveMouthLib._scale(Up, Cover));
        // El pozo: un prisma por estrato desde el escalón alto hasta el suelo,
        // con la planta del escalón corrida por lado y por estrato. Los duros
        // entran 0,2–0,7 u (sobresalen); los blandos salen 0–0,4 u (comidos).
        long k0 = Gallery.CeilingLayer + room2.Steps.Length;
        double topT = top.Roof + Cover + 3L;
        for (long k = k0; g.LayerBottom(k) - Gallery.Ceiling < topT; k++)
        {
            bool hard = g.IsHard(k);
            double inset()
            {
                return hard ? 0.2 + 0.5 * next() : (-0.4) * next();
            }
            _pit.Add(D.Let<(double, double, double, double, double, double), (double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)>((top.Lo1 + inset(), top.Hi1 - inset(), top.Lo2 + inset(), top.Hi2 - inset(), g.LayerBottom(k) - Gallery.Ceiling, g.LayerBottom(k + 1) - Gallery.Ceiling), static r_ => (Bottom: r_.Item5, Hi1: r_.Item2, Hi2: r_.Item4, Lo1: r_.Item1, Lo2: r_.Item3, Top: r_.Item6)));
        }
        // El de arriba abre al cielo.
        (double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top) last = _pit.RemoveLast();
        _pit.Add((Bottom: last.Bottom, Hi1: last.Hi1, Hi2: last.Hi2, Lo1: last.Lo1, Lo2: last.Lo2, Top: DartDouble.Infinity));
        // Los puentes: en cada borde entre dos prismas (y entre la sala y el
        // primero), la intersección de sus plantas, ±1,4 u. No sacan roca
        // (están adentro de la unión) pero sin ellos el min de los dos daba,
        // en pleno aire, la distancia a la cara de adentro (el techo viejo de
        // la sala): −0,4 u, y las facetas ponían ahí losas sueltas en el aire.
        var below = D.Build(new DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)>(), l2_ =>
        {
            l2_.Add((Bottom: DartDouble.NegativeInfinity, Hi1: top.Hi1, Hi2: top.Hi2, Lo1: top.Lo1, Lo2: top.Lo2, Top: top.Roof));
            l2_.AddAll(_pit);
        });
        for (long i = 0; i < _pit.Length; i++)
        {
            (double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top) a = below[i];
            (double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top) b = _pit[i];
            double thin = System.Math.Min(a.Top - a.Bottom, b.Top - b.Bottom);
            double o = System.Math.Min(Bridge, 0.5 * thin);
            _bridges.Add((Bottom: b.Bottom - o, Hi1: System.Math.Min(a.Hi1, b.Hi1), Hi2: System.Math.Min(a.Hi2, b.Hi2), Lo1: System.Math.Max(a.Lo1, b.Lo1), Lo2: System.Math.Max(a.Lo2, b.Lo2), Top: b.Bottom + o));
        }
        _facets(g.Seed * 977 + id * 13 + 79);
    }

    /// <summary>
    /// Qué boca le toca a una galería según dónde corta el suelo (§5):
    /// - llano (&lt; [flatMax]°) sobre una sala: dolina;
    /// - ladera de más de [cliffMin]°: cornisa;
    /// - ladera más suave en la línea de una fractura: grieta;
    /// - el resto de las laderas: cornisa.
    /// </summary>
    public static MouthKind Choose(double slopeDeg, bool onFracture, bool overRoom)
    {
        if (slopeDeg < FlatMax && overRoom)
        {
            return MouthKind.Sinkhole;
        }
        if (slopeDeg >= CliffMin)
        {
            return MouthKind.Ledge;
        }
        return onFracture ? MouthKind.Crack : MouthKind.Ledge;
    }

    /// <summary>Un punto del suelo llano de la dolina (horizontal, normal [up]).</summary>
    public (double, double, double) GroundPoint
    {
        get => _groundP;
    }

    /// <summary>
    /// La planta del pozo de la dolina por estrato (para la vegetación del
    /// borde, más adelante).
    /// </summary>
    public DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)> Pit
    {
        get => _pit;
    }

    public void _frame(double a, double lat, (double, double, double)? outDir = default)
    {
        ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent) at = Gallery.OnCurve(a, lat, 0.0);
        Origin = at.P;
        Up = Gallery.Up;
        Out = outDir ?? CaveMouthLib._unit(CaveMouthLib._sub(at.Tangent, CaveMouthLib._scale(Up, CaveMouthLib._dot(at.Tangent, Up))));
    }

    /// <summary>
    /// La normal de la fractura más cercana en [p] (el gradiente de la
    /// distancia; [p] no tiene que estar sobre el plano).
    /// </summary>
    public (double, double, double) _fractureNormal((double, double, double) p)
    {
        var g = Gallery.Geology;
        const double e = 0.05;
        double f(double x, double y, double z)
        {
            return g.FractureAt(x, y, z).Distance;
        }
        (double, double, double) n = CaveMouthLib._unit((f(p.Item1 + e, p.Item2, p.Item3) - f(p.Item1 - e, p.Item2, p.Item3), f(p.Item1, p.Item2 + e, p.Item3) - f(p.Item1, p.Item2 - e, p.Item3), f(p.Item1, p.Item2, p.Item3 + e) - f(p.Item1, p.Item2, p.Item3 - e)));
        // Vertical: sin la parte de arriba.
        return CaveMouthLib._unit(CaveMouthLib._sub(n, CaveMouthLib._scale(Gallery.Up, CaveMouthLib._dot(n, Gallery.Up))));
    }

    /// <summary>
    /// Los bloques del talud: losas caídas de la cornisa (0,6–2,4 u, más
    /// anchas que altas), apoyadas en el talud y hundidas un 50 %.
    /// </summary>
    public void _talusBlocks(System.Func<double> next)
    {
        (double, double, double) side = CaveMouthLib._cross(Up, Out);
        double reach = TalusTop - Valley;
        double radius = reach / TalusSlope;
        long count = 5 + D.Floor((4L * next()));
        long tries = 0;
        while (Talus.Length < count && tries++ < count * 10)
        {
            double u = next();
            double size = 0.3 + 0.9 * u * u;
            double hx = size;
            double hz = size * (0.6 + 0.4 * next());
            double hy = size * (0.35 + 0.25 * next());
            double r = radius * (0.25 + 0.65 * next());
            double phi = (next() - 0.5) * 2.6;
            double du = _talusApex + r * System.Math.Cos(phi);
            double dv = r * System.Math.Sin(phi);
            // Afuera del acantilado y sobre el valle.
            if (du < _faceU(Valley) + hx)
            {
                continue;
            }
            double h = System.Math.Max(Valley, TalusTop - TalusSlope * r) + hy * 0.5;
            (double, double, double) c = CaveMouthLib._add(CaveMouthLib._add(CaveMouthLib._add(Origin, CaveMouthLib._scale(Out, du)), CaveMouthLib._scale(side, dv)), CaveMouthLib._scale(Up, h));
            bool clash = false;
            foreach (var o in Talus)
            {
                double dd = System.Math.Sqrt(CaveMouthLib._dot(CaveMouthLib._sub(o.C, c), CaveMouthLib._sub(o.C, c)));
                if (dd < 0.8 * (o.Reach + System.Math.Sqrt(hx * hx + hy * hy + hz * hz)))
                {
                    clash = true;
                    break;
                }
            }
            if (clash)
            {
                continue;
            }
            Talus.Add(CollapseBlock.Tumbled(c, (hx, hy, hz), next, Out, side, Up));
        }
    }

    /// <summary>Dónde está la cara del acantilado (hacia afuera) a la altura [h].</summary>
    public double _faceU(double h)
    {
        double th = (FaceAngle * System.Math.PI) / 180L;
        return ((-h) * System.Math.Cos(th)) / System.Math.Sin(th);
    }

    public void _facets(long seed)
    {
        var g = Gallery.Geology;
        Facets = new FacetRock(seed: seed, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) =>
        {
            var s = EvaluateBase(x, y, z).Surface;
            if ((Kind == MouthKind.Crack) && System.Math.Abs(_slotAir(x, y, z, null)) < 1.0)
            {
                // La ranura es angosta: facetas del cañón (no la cierran).
                return (s == GallerySurface.Wall) ? FacetKind.Canyon : FacetKind.None;
            }
            if ((s != GallerySurface.Wall) && (s != GallerySurface.Roof))
            {
                return FacetKind.None;
            }
            // Lo de afuera (lejos del tubo o la sala): escala grande sola.
            double inner = System.Math.Abs(((Collapse is { } t3_ ? t3_.EvaluateBase(x, y, z).Distance : default(double?)) ?? Gallery.EvaluateBase(x, y, z).Distance));
            if (inner > 0.5)
            {
                return FacetKind.Outdoor;
            }
            return PhreaticGallery.FacetKindOf(s);
        }, bias: D.Build(new DartList<(double, double, double)>(), l4_ =>
        {
            l4_.Add(Gallery.Normal);
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in g.Families)
            {
                l4_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => g.FractureAt(x, y, z).Distance < PhreaticGallery.BlockFracture);
    }

    public double Distance(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Distance;
    }

    public GallerySurface SurfaceAt(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Surface;
    }

    /// <summary>Con facetas (§4.3). Un bloque y el suelo de afuera no se facetan.</summary>
    public (double Distance, GallerySurface Surface) Evaluate(double px, double py, double pz)
    {
        (double Distance, GallerySurface Surface) b = EvaluateBase(px, py, pz);
        if (b.Surface == GallerySurface.Block)
        {
            return b;
        }
        (double Distance, bool Facet) f = Facets.Apply(px, py, pz, b.Distance);
        if (!f.Facet)
        {
            return b;
        }
        // Ninguna losa sobre el suelo llano de afuera: el borde de la dolina
        // y la meseta de la cornisa quedaban con losas blancas paradas sobre
        // el pasto. Cortar de nuevo con el plano del suelo (solo saca la
        // punta de arriba: nada queda suelto).
        double ground = ((double)(Kind switch
        {
            var c5_ when c5_ == MouthKind.Sinkhole => -CaveMouthLib._dot((px - _groundP.Item1, py - _groundP.Item2, pz - _groundP.Item3), Up),
            var c6_ when c6_ == MouthKind.Ledge => Plateau - CaveMouthLib._dot((px - Origin.Item1, py - Origin.Item2, pz - Origin.Item3), Up),
            var c7_ when c7_ == MouthKind.Crack => DartDouble.Infinity,
        }));
        if (ground < f.Distance)
        {
            return (Distance: ground, Surface: GallerySurface.Ground);
        }
        return (Distance: f.Distance, Surface: GallerySurface.Wall);
    }

    /// <summary>Sin facetas: la galería (o la sala), el suelo y la boca.</summary>
    public (double Distance, GallerySurface Surface) EvaluateBase(double px, double py, double pz)
    {
        return (((double Distance, GallerySurface Surface))(Kind switch
        {
            var c8_ when c8_ == MouthKind.Ledge => _ledge(px, py, pz),
            var c9_ when c9_ == MouthKind.Crack => _crack(px, py, pz),
            var c10_ when c10_ == MouthKind.Sinkhole => _sinkhole(px, py, pz),
        }));
    }

    public (double Distance, GallerySurface Surface) _ledge(double px, double py, double pz)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) at = Gallery.Coords(px, py, pz);
        (double Distance, GallerySurface Surface) tube = Gallery.EvaluateBase(px, py, pz, at: at);
        double t = at.T;
        (double, double, double) q = (px - Origin.Item1, py - Origin.Item2, pz - Origin.Item3);
        double h = CaveMouthLib._dot(q, Up);
        double v = CaveMouthLib._dot(q, CaveMouthLib._cross(Up, Out));
        // La roca del acantilado (positiva adentro): detrás de la cara o bajo
        // el valle, y bajo la meseta.
        double face = -CaveMouthLib._dot(q, _face);
        double below = Valley - h;
        double top = Plateau - h;
        double rock = System.Math.Min(System.Math.Max(face, below), top);
        GallerySurface kindOut = (rock == top) ? GallerySurface.Ground : ((face >= below) ? GallerySurface.Wall : GallerySurface.Ground);
        // La cornisa: el estrato duro sobresale 1–3 u (con ±25 % a lo largo).
        double out1 = LedgeOut * (1L + 0.25 * _ledgeNoise.GetNoise2(v, 0.0));
        double ledge = System.Math.Min(System.Math.Min(t, LedgeThickness - t), face + out1);
        if (ledge > rock)
        {
            rock = ledge;
            kindOut = (ledge == t) ? GallerySurface.Roof : GallerySurface.Wall;
        }
        double d = rock;
        var kindD = kindOut;
        // Aire: el tubo y la capa blanda comida bajo la cornisa (en todo el
        // acantilado, y más hondo en la boca).
        double band = System.Math.Max(System.Math.Max(SoftBottom - t, t), System.Math.Max(face - BandRecess, Valley + 0.5 - h));
        double mouth = System.Math.Max(System.Math.Max(ExitFloor - t, t), System.Math.Max(System.Math.Abs(v) - MouthHalf, face - MouthRecess));
        foreach (var it11_ in DartList<(double, GallerySurface)>.Of(new (double, GallerySurface)[]
        {
            (tube.Distance, tube.Surface),
            (band, (band == t) ? GallerySurface.Roof : GallerySurface.Wall),
            (mouth, (mouth == t) ? GallerySurface.Roof : (mouth == (ExitFloor - t)) ? GallerySurface.Sediment : GallerySurface.Wall),
        }))
        {
            double air = it11_.Item1;
            var k = it11_.Item2;
            if (air < d)
            {
                d = air;
                kindD = k;
            }
        }
        // El talud: roca de derrubios contra el pie, bajo la boca.
        double side = v;
        double du = CaveMouthLib._dot(q, Out) - _talusApex;
        double r = System.Math.Sqrt(du * du + side * side);
        double cone = (TalusTop - TalusSlope * r - h) / _talusNorm;
        if (cone > d)
        {
            d = cone;
            // Derrubio solo delante de la cara: detrás es la roca del acantilado.
            kindD = (face < 0.3) ? GallerySurface.Sediment : kindOut;
        }
        foreach (var bl in Talus)
        {
            double dx = px - bl.C.Item1;
            double dy = py - bl.C.Item2;
            double dz = pz - bl.C.Item3;
            if (System.Math.Sqrt(dx * dx + dy * dy + dz * dz) - bl.Reach > (-d))
            {
                continue;
            }
            double e = -bl.Distance(px, py, pz);
            if (e > d)
            {
                d = e;
                kindD = GallerySurface.Block;
            }
        }
        return (Distance: d, Surface: kindD);
    }

    /// <summary>
    /// El aire de la ranura (negativo adentro). [t]: la altura estratigráfica
    /// desde el techo, si ya se sabe.
    /// </summary>
    public double _slotAir(double px, double py, double pz, double? t)
    {
        double tt = t ?? Gallery.Local(px, py, pz).T;
        (double, double, double) q = (px - _slotP.Item1, py - _slotP.Item2, pz - _slotP.Item3);
        double w = System.Math.Abs(CaveMouthLib._dot(q, _slotN));
        double s = CaveMouthLib._dot(q, _slotStrike);
        double half = 0.5 * SlotWidth - _slotTaper * (tt - ExitFloor);
        // Las paredes inclinadas: |∇| = √(1 + taper²) ≤ 1,01.
        double walls = (w - half) / System.Math.Sqrt(1L + _slotTaper * _slotTaper);
        return System.Math.Max(System.Math.Max(walls, ExitFloor - tt), System.Math.Max(tt - SlotTop, _slotStart - s));
    }

    public (double Distance, GallerySurface Surface) _crack(double px, double py, double pz)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) at = Gallery.Coords(px, py, pz);
        (double Distance, GallerySurface Surface) tube = Gallery.EvaluateBase(px, py, pz, at: at);
        // El tubo termina en el corte: un plano ⟂ al eje (exacto; la
        // coordenada a lo largo de la curva tiene |∇| de hasta 1,5 en las
        // curvas). Las facetas lo rompen.
        double cut = CaveMouthLib._dot((px - _cutP.Item1, py - _cutP.Item2, pz - _cutP.Item3), _cutN);
        double d = tube.Distance;
        var k = tube.Surface;
        if (cut > d)
        {
            d = cut;
            k = GallerySurface.Wall;
        }
        double t = at.T;
        double slot = _slotAir(px, py, pz, t);
        if (slot < d)
        {
            d = slot;
            k = (slot == (ExitFloor - t)) ? GallerySurface.Sediment : (slot == (t - SlotTop)) ? GallerySurface.Roof : GallerySurface.Wall;
        }
        // La ladera con el resalte (roca positiva): bajo la ladera de arriba y
        // detrás del resalte, o bajo la ladera de abajo.
        (double, double, double) q = (px - _slopeP.Item1, py - _slopeP.Item2, pz - _slopeP.Item3);
        (double, double, double) qt = (px - _scarpTop.Item1, py - _scarpTop.Item2, pz - _scarpTop.Item3);
        double upper = -CaveMouthLib._dot(qt, _slopeN);
        double scarp = -CaveMouthLib._dot(q, _scarpN);
        double lower = -CaveMouthLib._dot(q, _slopeN);
        double cliff = System.Math.Min(upper, scarp);
        double rock = System.Math.Max(cliff, lower);
        if (rock < d)
        {
            d = rock;
            k = ((rock == lower) || (cliff == upper)) ? GallerySurface.Ground : GallerySurface.Wall;
        }
        return (Distance: d, Surface: k);
    }

    public (double Distance, GallerySurface Surface) _sinkhole(double px, double py, double pz)
    {
        (double Distance, GallerySurface Surface) c = Collapse.EvaluateBase(px, py, pz);
        double d = c.Distance;
        var k = c.Surface;
        (double A, double B, double T) l = Gallery.Local(px, py, pz);
        var r = Room;
        double s1 = l.A * r.N1.Item1 + l.B * r.N1.Item2;
        double s2 = l.A * r.N2.Item1 + l.B * r.N2.Item2;
        foreach ((double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top) p in D.Build(new DartList<(double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top)>(), l12_ =>
        {
            l12_.AddAll(_pit);
            l12_.AddAll(_bridges);
        }))
        {
            double wall = System.Math.Max(System.Math.Max(p.Lo1 - s1, s1 - p.Hi1), System.Math.Max(p.Lo2 - s2, s2 - p.Hi2));
            double air = System.Math.Max(wall, System.Math.Max(p.Bottom - l.T, l.T - p.Top));
            if (air < d)
            {
                d = air;
                k = GallerySurface.Wall;
            }
        }
        (double, double, double) q = (px - _groundP.Item1, py - _groundP.Item2, pz - _groundP.Item3);
        double sky = -CaveMouthLib._dot(q, Up);
        if (sky < d)
        {
            d = sky;
            k = GallerySurface.Ground;
        }
        return (Distance: d, Surface: k);
    }
}
public static partial class CaveMouthLib
{

    public static System.Func<double> _rng(long seed)
    {
        long h = seed & 0x7FFFFFFF;
        return () =>
        {
            h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
            return (double)((D.Shr(h, 8)) & 0xFFFFF) / 0x100000;
        };
    }

    public static double _dot((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static (double, double, double) _add((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 + b.Item1, a.Item2 + b.Item2, a.Item3 + b.Item3);
    }

    public static (double, double, double) _sub((double, double, double) a, (double, double, double) b)
    {
        return (a.Item1 - b.Item1, a.Item2 - b.Item2, a.Item3 - b.Item3);
    }

    public static (double, double, double) _scale((double, double, double) a, double k)
    {
        return (a.Item1 * k, a.Item2 * k, a.Item3 * k);
    }

    public static (double, double, double) _cross((double, double, double) a, (double, double, double) b)
    {
        return (a.Item2 * b.Item3 - a.Item3 * b.Item2, a.Item3 * b.Item1 - a.Item1 * b.Item3, a.Item1 * b.Item2 - a.Item2 * b.Item1);
    }

    public static (double, double, double) _unit((double, double, double) a)
    {
        double l = System.Math.Sqrt(CaveMouthLib._dot(a, a));
        return (a.Item1 / l, a.Item2 / l, a.Item3 / l);
    }
}
