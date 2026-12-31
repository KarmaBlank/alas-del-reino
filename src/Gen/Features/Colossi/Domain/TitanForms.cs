// Traducido de features/colossi/domain/titan_forms.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Las medidas del esqueleto de un titán (`colosales.md` §7.1) a escala 1:
/// las de [classic] son las de siempre; cada forma por planeta
/// (`fauna_por_planeta.md` §7) tiene las suyas. Datos puros: viajan a los
/// isolates de la malla y las rutas.
/// </summary>
public partial class ColossusDims
{
    public static readonly ColossusDims Classic = new ColossusDims();
    /// <summary>Altura de las caderas (y del origen del cuerpo) en reposo.</summary>
    public readonly double HipHeight;
    /// <summary>Caderas: x a los lados, z adelante (+) o atrás (−).</summary>
    public readonly double HipX;
    /// <summary>Caderas: x a los lados, z adelante (+) o atrás (−).</summary>
    public readonly double HipZ;
    /// <summary>Dónde apoya el pie, hacia afuera de la cadera.</summary>
    public readonly double FootX;
    /// <summary>Muslo y pierna.</summary>
    public readonly double Upper;
    /// <summary>Muslo y pierna.</summary>
    public readonly double Lower;
    /// <summary>Base del cuello (y, z), su largo y el de la cabeza.</summary>
    public readonly double NeckBaseY;
    /// <summary>Base del cuello (y, z), su largo y el de la cabeza.</summary>
    public readonly double NeckBaseZ;
    /// <summary>Base del cuello (y, z), su largo y el de la cabeza.</summary>
    public readonly double Neck;
    /// <summary>Base del cuello (y, z), su largo y el de la cabeza.</summary>
    public readonly double Head;
    /// <summary>Base de la cola (y, z) y su largo.</summary>
    public readonly double TailBaseY;
    /// <summary>Base de la cola (y, z) y su largo.</summary>
    public readonly double TailBaseZ;
    /// <summary>Base de la cola (y, z) y su largo.</summary>
    public readonly double Tail;
    /// <summary>Cuánto sube el cuello (rad; ~20° el de siempre).</summary>
    public readonly double NeckPitch;
    /// <summary>
    /// Hacia dónde dobla la rodilla: 1 afuera (tortuga, lagarto); 0 hacia
    /// adelante (patas de columna).
    /// </summary>
    public readonly double KneeOut;
    /// <summary>
    /// Sin patas (la serpiente, §7.1): medio largo del lomo (escala 1) por
    /// el que van las 8 vértebras que usan las articulaciones de las patas;
    /// 0: con patas.
    /// </summary>
    public readonly double SpineL;
    /// <summary>
    /// Ondulación al andar (fracción de [spineL] de amplitud en las
    /// puntas) y la parte del medio que no ondula (fracción de [spineL]:
    /// la meseta del pueblo).
    /// </summary>
    public readonly double Wave;
    /// <summary>
    /// Ondulación al andar (fracción de [spineL] de amplitud en las
    /// puntas) y la parte del medio que no ondula (fracción de [spineL]:
    /// la meseta del pueblo).
    /// </summary>
    public readonly double WaveStill;
    /// <summary>
    /// Aletas de mar y cielo: cuánto baten (arriba/abajo) y cuánto se
    /// estiran (1: rectas).
    /// </summary>
    public readonly double FinFlap;
    /// <summary>
    /// Aletas de mar y cielo: cuánto baten (arriba/abajo) y cuánto se
    /// estiran (1: rectas).
    /// </summary>
    public readonly double FinReach;
    /// <summary>
    /// Cuánto van barridas hacia atrás las aletas del cielo (se leen de
    /// perfil en vez de apuntar a la cámara).
    /// </summary>
    public readonly double FinSweep;

    public ColossusDims(double hipHeight = 70.0, double hipX = 95.0, double hipZ = 100.0, double footX = 128.0, double upper = 50.0, double lower = 46.0, double neckBaseY = 95.0, double neckBaseZ = 150.0, double neck = 72.0, double head = 46.0, double tailBaseY = 62.0, double tailBaseZ = -158.0, double tail = 46.0, double neckPitch = 0.34, double kneeOut = 1.0, double spineL = 0.0, double wave = 0.0, double waveStill = 0.0, double finFlap = 0.6, double finReach = 0.92, double finSweep = 0.15)
    {
        this.HipHeight = hipHeight;
        this.HipX = hipX;
        this.HipZ = hipZ;
        this.FootX = footX;
        this.Upper = upper;
        this.Lower = lower;
        this.NeckBaseY = neckBaseY;
        this.NeckBaseZ = neckBaseZ;
        this.Neck = neck;
        this.Head = head;
        this.TailBaseY = tailBaseY;
        this.TailBaseZ = tailBaseZ;
        this.Tail = tail;
        this.NeckPitch = neckPitch;
        this.KneeOut = kneeOut;
        this.SpineL = spineL;
        this.Wave = wave;
        this.WaveStill = waveStill;
        this.FinFlap = finFlap;
        this.FinReach = finReach;
        this.FinSweep = finSweep;
    }

    public bool Legless
    {
        get => SpineL > 0L;
    }

    /// <summary>Largo de onda de la ondulación (escala 1).</summary>
    public double WaveLength
    {
        get => SpineL * 1.3;
    }

    /// <summary>La z (escala 1) de la vértebra [i] (0 adelante … 7 atrás).</summary>
    public double SpineZ(long i)
    {
        return SpineL * (1L - ((double)(2 * i + 1) / 8));
    }

    /// <summary>
    /// La articulación que lleva un punto del cuerpo en [z] (escala 1): el
    /// cuerpo en la meseta; si no, la vértebra más cercana.
    /// </summary>
    public long SpineJoint(double z)
    {
        if ((!Legless) || System.Math.Abs(z) <= WaveStill * SpineL)
        {
            return 0;
        }
        long i = D.Clamp(D.Round(((1L - (z / SpineL)) * 4L - 0.5)), 0L, 7L);
        return 4 + i;
    }

    /// <summary>
    /// Corrimiento de costado (escala 1) y giro (rad) de la ondulación en
    /// [z] tras andar [travel] (escala 1): una S que corre hacia atrás.
    /// </summary>
    public (double, double) WaveAt(double z, double travel)
    {
        if (Wave == 0)
        {
            return (0.0, 0.0);
        }
        double a = ((System.Math.Abs(z) / SpineL) - WaveStill) / (1L - WaveStill);
        double ramp = (a <= 0L) ? 0.0 : ((a >= 1L) ? 1.0 : a * a * (3L - 2L * a));
        double amp = Wave * SpineL * ramp;
        double k = (2L * System.Math.PI) / WaveLength;
        double ph = k * (z + travel);
        return (amp * System.Math.Sin(ph), System.Math.Atan(amp * k * System.Math.Cos(ph)));
    }

    public Vector3 NeckBase
    {
        get => Vector3.Create(0.0, NeckBaseY, NeckBaseZ);
    }

    public Vector3 TailBase
    {
        get => Vector3.Create(0.0, TailBaseY, TailBaseZ);
    }

    /// <summary>El largo de la pata respecto del de siempre (el paso crece con él).</summary>
    public double LegScale
    {
        get => (Upper + Lower) / 96L;
    }

    public override bool Equals(object other)
    {
        return (other is ColossusDims) && (((ColossusDims)other).HipHeight == HipHeight) && (((ColossusDims)other).HipX == HipX) && (((ColossusDims)other).HipZ == HipZ) && (((ColossusDims)other).FootX == FootX) && (((ColossusDims)other).Upper == Upper) && (((ColossusDims)other).Lower == Lower) && (((ColossusDims)other).NeckBaseY == NeckBaseY) && (((ColossusDims)other).NeckBaseZ == NeckBaseZ) && (((ColossusDims)other).Neck == Neck) && (((ColossusDims)other).Head == Head) && (((ColossusDims)other).TailBaseY == TailBaseY) && (((ColossusDims)other).TailBaseZ == TailBaseZ) && (((ColossusDims)other).Tail == Tail) && (((ColossusDims)other).NeckPitch == NeckPitch) && (((ColossusDims)other).KneeOut == KneeOut) && (((ColossusDims)other).SpineL == SpineL) && (((ColossusDims)other).Wave == Wave) && (((ColossusDims)other).WaveStill == WaveStill) && (((ColossusDims)other).FinFlap == FinFlap) && (((ColossusDims)other).FinReach == FinReach) && (((ColossusDims)other).FinSweep == FinSweep);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(HipHeight, HipX, HipZ, FootX, Upper, Lower, NeckBaseY, NeckBaseZ, Neck, Head, TailBaseY, TailBaseZ, Tail, NeckPitch, KneeOut, DartObject.Hash(SpineL, Wave, WaveStill, FinFlap, FinReach, FinSweep)));
    }

    public static bool operator ==(ColossusDims a, ColossusDims b) => D.Eq(a, b);
    public static bool operator !=(ColossusDims a, ColossusDims b) => !D.Eq(a, b);
}

/// <summary>
/// Los esqueletos posibles de un titán (`fauna_por_planeta.md` §7), con su
/// rol: caminante, excavador, nadador o volador lento.
/// </summary>
public sealed partial class TitanArchetype : DartEnum
{
    /// <summary>Caparazón en cúpula sobre patas de columna (la tortuga de siempre).</summary>
    public static readonly TitanArchetype Shell = new("shell", 0, "caminante de caparazón", TitanRole.Walker);
    /// <summary>Cuadrúpedo alto que carga un bosque: patas largas, lomo más chato.</summary>
    public static readonly TitanArchetype ForestBearer = new("forestBearer", 1, "caminante que carga un bosque", TitanRole.Walker);
    /// <summary>Serpiente de montaña: largo y angosto, patas cortas, cola enorme.</summary>
    public static readonly TitanArchetype MountainSerpent = new("mountainSerpent", 2, "serpiente de montaña", TitanRole.Walker);
    /// <summary>Excavador: bajo y ancho, cabeza grande y pala, sin cuello.</summary>
    public static readonly TitanArchetype Digger = new("digger", 3, "excavador", TitanRole.Digger);
    /// <summary>Cangrejo isla: muy ancho y chato, patas abiertas, sin cuello.</summary>
    public static readonly TitanArchetype IslandCrab = new("islandCrab", 4, "cangrejo isla", TitanRole.Swimmer);
    /// <summary>Caracola: caparazón en cono que asoma como un peñón.</summary>
    public static readonly TitanArchetype Conch = new("conch", 5, "caracola nadadora", TitanRole.Swimmer);
    /// <summary>Ballena de nubes: larga, cola larga.</summary>
    public static readonly TitanArchetype CloudWhale = new("cloudWhale", 6, "ballena de nubes", TitanRole.Flyer);
    /// <summary>Raya del cielo: aletas enormes y lomo bajo.</summary>
    public static readonly TitanArchetype SkyRay = new("skyRay", 7, "raya del cielo", TitanRole.Flyer);

    public static readonly DartList<TitanArchetype> Values = DartList<TitanArchetype>.Unmodifiable(new TitanArchetype[] { Shell, ForestBearer, MountainSerpent, Digger, IslandCrab, Conch, CloudWhale, SkyRay });
    public readonly string Label;
    public readonly TitanRole Role;

    public TitanArchetype(string enumName, long enumIndex, string label, TitanRole role) : base(enumName, enumIndex)
    {
        this.Label = label;
        this.Role = role;
    }
}

/// <summary>
/// Los roles de los titanes de un planeta (todos los planetas tienen los
/// cuatro).
/// </summary>
public sealed partial class TitanRole : DartEnum
{
    public static readonly TitanRole Walker = new("walker", 0);
    public static readonly TitanRole Digger = new("digger", 1);
    public static readonly TitanRole Swimmer = new("swimmer", 2);
    public static readonly TitanRole Flyer = new("flyer", 3);

    public static readonly DartList<TitanRole> Values = DartList<TitanRole>.Unmodifiable(new TitanRole[] { Walker, Digger, Swimmer, Flyer });

    private TitanRole(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// La forma de un titán: su esqueleto, su caparazón, sus colores y su
/// nombre. En modo clásico, [TitanForm.classic] da los de siempre; en un
/// planeta generado sale de la semilla ([TitanForms.generate]).
/// </summary>
public partial class TitanForm
{
    /// <summary>Ancho en las puntas de la serpiente (fracción del de la meseta).</summary>
    public const double TaperEnd = 0.4;
    [System.ThreadStatic] static DartMap<ColossusKind, TitanForm> _classicOwn; [System.ThreadStatic] static bool _classicHas;
    public static DartMap<ColossusKind, TitanForm> _classic
    {
        get { if (!_classicHas) { _classicOwn = new DartMap<ColossusKind, TitanForm>(); _classicHas = true; } return _classicOwn; }
        set { _classicOwn = value; _classicHas = true; }
    }
    /// <summary>La ranura (el valor del enum: guardado, red e id).</summary>
    public readonly ColossusKind Slot;
    /// <summary>Qué crece encima y la paleta base (la de esa especie clásica).</summary>
    public readonly ColossusKind Look;
    public readonly TitanArchetype Archetype;
    public readonly string Name;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double Scale;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double ShellW;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double ShellL;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double RimY;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double TopY;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double Plaza;
    /// <summary>Tamaño, caparazón a escala 1 (suelo en y = 0) y plaza.</summary>
    public readonly double Cone;
    /// <summary>Aletas (paletas chatas) en vez de patas con pie.</summary>
    public readonly bool Fins;
    public readonly ColossusDims Dims;
    /// <summary>Giro del tono de la paleta (vueltas) y su saturación (1: la misma).</summary>
    public readonly double HueShift;
    /// <summary>Giro del tono de la paleta (vueltas) y su saturación (1: la misma).</summary>
    public readonly double Saturation;
    /// <summary>Rapidez respecto de la de siempre (los pesados, más lentos).</summary>
    public readonly double SpeedScale;
    /// <summary>
    /// Si salió de la semilla (false: la de siempre, modo clásico). Solo
    /// las generadas cambian el lomo según el esqueleto (§7.1).
    /// </summary>
    public readonly bool Generated;
    /// <summary>
    /// Forma del lomo de costado: 2 cúpula; más, lomo chato de costados
    /// empinados (`(1 − u^p)^½`).
    /// </summary>
    public readonly double BackPower;
    /// <summary>
    /// Segmentos a lo largo (la serpiente): el ancho se angosta [segments]
    /// veces en ±[segmentAmp] (0: sin segmentos).
    /// </summary>
    public readonly long Segments;
    public readonly double SegmentAmp;
    /// <summary>Alto de vuelo sobre el mar (null: el de siempre).</summary>
    public readonly double? FlyHeight;

    public TitanForm(ColossusKind slot, ColossusKind look, TitanArchetype archetype, string name, double scale, double shellW, double shellL, double rimY, double topY, double plaza, double cone, bool fins, ColossusDims dims, double hueShift = 0.0, double saturation = 1.0, double speedScale = 1.0, bool generated = false, double backPower = 2.0, long segments = 0, double segmentAmp = 0.0, double? flyHeight = default)
    {
        this.Slot = slot;
        this.Look = look;
        this.Archetype = archetype;
        this.Name = name;
        this.Scale = scale;
        this.ShellW = shellW;
        this.ShellL = shellL;
        this.RimY = rimY;
        this.TopY = topY;
        this.Plaza = plaza;
        this.Cone = cone;
        this.Fins = fins;
        this.Dims = dims;
        this.HueShift = hueShift;
        this.Saturation = saturation;
        this.SpeedScale = speedScale;
        this.Generated = generated;
        this.BackPower = backPower;
        this.Segments = segments;
        this.SegmentAmp = segmentAmp;
        this.FlyHeight = flyHeight;
    }

    /// <summary>
    /// Hasta dónde se camina y dónde avisa el borde (fracción radial del
    /// lomo): la serpiente solo en su meseta (lo demás ondula).
    /// </summary>
    public double Walkable
    {
        get => Dims.Legless ? Plaza + 0.1 : 0.92;
    }

    public double Edge
    {
        get => Dims.Legless ? Plaza + 0.05 : 0.85;
    }

    /// <summary>
    /// Hasta dónde llega quien camina: por fuera de las piedras del borde
    /// ([Edge]), para que entre las dos quepa y nunca quede apretado (§12.6.1).
    /// </summary>
    public double WalkLimit => Walkable - 0.012;

    /// <summary>
    /// Factor del ancho del lomo en [z] (escala 1): con segmentos, se
    /// angosta en cada unión.
    /// </summary>
    public double WidthAt(double z)
    {
        double t = z / ShellL;
        // -1..1
        double w = 1.0;
        if (Dims.Legless)
        {
            // La serpiente: ancha solo en la meseta del pueblo; hacia las puntas
            // se angosta a un tubo.
            double s = (Dims.WaveStill * Dims.SpineL) / ShellL;
            double a = D.Clamp((double)((System.Math.Abs(t) - s) / (1L - s)), 0.0, 1.0);
            w = 1L - (1L - TaperEnd) * a * a * (3L - 2L * a);
        }
        if (Segments == 0)
        {
            return w;
        }
        return w * (1L - SegmentAmp * (0.5 - 0.5 * System.Math.Cos(t * Segments * System.Math.PI)));
    }

    /// <summary>El rol en palabras, debajo del nombre.</summary>
    public string Descriptor
    {
        get => $"titán {Archetype.Label}";
    }

    /// <summary>La de siempre de [k] (`colosales.md` §12.2).</summary>
    public static TitanForm Classic(ColossusKind k)
    {
        return (_classic[k] ??= new TitanForm(slot: k, look: k, archetype: ((TitanArchetype)(k switch
        {
            var c1_ when (c1_ == ColossusKind.Tortuga || c1_ == ColossusKind.Escarcha) => TitanArchetype.Shell,
            var c2_ when c2_ == ColossusKind.Arboleda => TitanArchetype.ForestBearer,
            var c3_ when c3_ == ColossusKind.Cresta => TitanArchetype.MountainSerpent,
            var c4_ when c4_ == ColossusKind.Duna => TitanArchetype.Digger,
            var c5_ when c5_ == ColossusKind.Isla => TitanArchetype.IslandCrab,
            var c6_ when c6_ == ColossusKind.Caracola => TitanArchetype.Conch,
            var c7_ when c7_ == ColossusKind.Manta => TitanArchetype.SkyRay,
            var c8_ when c8_ == ColossusKind.Ballena => TitanArchetype.CloudWhale,
        })), name: k.BaseLabel, scale: k.BaseScale, shellW: k.BaseShellW, shellL: k.BaseShellL, rimY: k.BaseRimY, topY: k.BaseTopY, plaza: k.BasePlaza, cone: k.BaseCone, fins: k.BaseFins, dims: ColossusDims.Classic));
    }
}

/// <summary>Los titanes del planeta cargado (`fauna_por_planeta.md` §7).</summary>
public static partial class TitanForms
{
    /// <summary>Las formas del planeta, o null en modo clásico (las de siempre).</summary>
    [System.ThreadStatic] public static DartMap<ColossusKind, TitanForm> Active;
    [System.ThreadStatic] static DartMap<long, DartMap<ColossusKind, TitanForm>> _cacheOwn; [System.ThreadStatic] static bool _cacheHas;
    public static DartMap<long, DartMap<ColossusKind, TitanForm>> _cache
    {
        get { if (!_cacheHas) { _cacheOwn = new DartMap<long, DartMap<ColossusKind, TitanForm>>(); _cacheHas = true; } return _cacheOwn; }
        set { _cacheOwn = value; _cacheHas = true; }
    }

    /// <summary>La forma de [k] ahora.</summary>
    public static TitanForm Of(ColossusKind k)
    {
        return (Active is { } t9_ ? t9_[k] : default(TitanForm)) ?? TitanForm.Classic(k);
    }

    /// <summary>Las especies (ranuras) de [realm] en este planeta, en orden.</summary>
    public static DartList<ColossusKind> KindsOf(TitanRealm realm)
    {
        var a = Active;
        return D.Build(new DartList<ColossusKind>(), l10_ =>
        {
            foreach (var k in ColossusKind.Values)
            {
                if ((k.Realm == realm) && ((a is null) || a.ContainsKey(k)))
                {
                    l10_.Add(k);
                }
            }
        });
    }

    /// <summary>Pone las de [seed] (o las clásicas con [classic]).</summary>
    public static void Use(long seed, bool classic)
    {
        Active = classic ? (DartMap<ColossusKind, TitanForm>)(null) : (DartMap<ColossusKind, TitanForm>)(Generate(seed));
    }

    /// <summary>
    /// Las 4 a 6 especies de titán de [seed]:
    /// - tierra: la del inicio (ranura `tortuga`, lleva el pueblo; un
    ///   caminante que no tiene por qué ser tortuga) y un excavador, más a
    ///   veces otro caminante;
    /// - mar: 1 o 2 nadadores;
    /// - cielo: 1 volador lento.
    /// </summary>
    public static DartMap<ColossusKind, TitanForm> Generate(long seed)
    {
        return (_cache[seed] ??= DartMap<ColossusKind, TitanForm>.Unmodifiable(_build(seed)));
    }

    public static DartMap<ColossusKind, TitanForm> _build(long seed)
    {
        var r = new DartRandom(PlanetNamesLib.MixSeed(seed, 0x717aL));
        double hue = (r.NextDouble() * 2L - 1L) * 0.12;
        double sat = 0.85 + 0.35 * r.NextDouble();
        var walkers = DartList<TitanArchetype>.Unmodifiable(new TitanArchetype[]
        {
            TitanArchetype.Shell,
            TitanArchetype.ForestBearer,
            TitanArchetype.MountainSerpent,
        });
        var first = walkers[r.NextInt(walkers.Length)];
        var @out = new DartMap<ColossusKind, TitanForm>();
        void add(ColossusKind slot, TitanArchetype a)
        {
            @out[slot] = _make(seed, slot, a, hue, sat);
        }
        add(ColossusKind.Tortuga, first);
        // El excavador, en una ranura de tierra al azar.
        var landSlots = DartList<ColossusKind>.Of(new ColossusKind[]
        {
            ColossusKind.Escarcha,
            ColossusKind.Arboleda,
            ColossusKind.Cresta,
            ColossusKind.Duna,
        });
        landSlots.Shuffle(r);
        add(landSlots[0], TitanArchetype.Digger);
        long total = 4;
        if (r.NextDouble() < 0.6)
        {
            var other = walkers.Where((TitanArchetype w) => w != first).ToList();
            add(landSlots[1], other[r.NextInt(other.Length)]);
            total++;
        }
        // Mar: uno o dos.
        bool seaFirst = r.NextBool();
        add(seaFirst ? ColossusKind.Isla : ColossusKind.Caracola, seaFirst ? TitanArchetype.IslandCrab : TitanArchetype.Conch);
        if (total < 6 && r.NextDouble() < 0.5)
        {
            add(seaFirst ? ColossusKind.Caracola : ColossusKind.Isla, seaFirst ? TitanArchetype.Conch : TitanArchetype.IslandCrab);
            total++;
        }
        // Cielo: uno.
        bool ray = r.NextBool();
        add(ray ? ColossusKind.Manta : ColossusKind.Ballena, ray ? TitanArchetype.SkyRay : TitanArchetype.CloudWhale);
        return @out;
    }

    /// <summary>El look (lo que crece encima y la paleta base) de cada esqueleto.</summary>
    public static ColossusKind _lookOf(TitanArchetype a, DartRandom r)
    {
        return ((ColossusKind)(a switch
        {
            var c11_ when c11_ == TitanArchetype.Shell => r.NextBool() ? ColossusKind.Tortuga : ColossusKind.Escarcha,
            var c12_ when c12_ == TitanArchetype.ForestBearer => ColossusKind.Arboleda,
            var c13_ when c13_ == TitanArchetype.MountainSerpent => ColossusKind.Cresta,
            var c14_ when c14_ == TitanArchetype.Digger => ColossusKind.Duna,
            var c15_ when c15_ == TitanArchetype.IslandCrab => ColossusKind.Isla,
            var c16_ when c16_ == TitanArchetype.Conch => ColossusKind.Caracola,
            var c17_ when c17_ == TitanArchetype.CloudWhale => ColossusKind.Ballena,
            var c18_ when c18_ == TitanArchetype.SkyRay => ColossusKind.Manta,
        }));
    }

    public static TitanForm _make(long seed, ColossusKind slot, TitanArchetype a, double hue, double sat)
    {
        var r = new DartRandom(PlanetNamesLib.MixSeed(seed, 0x7174 + slot.Index * 7919));
        double j(double spread2)
        {
            return 1L + (r.NextDouble() * 2L - 1L) * spread2;
        }
        var look = _lookOf(a, r);
        var @base = TitanForm.Classic(look);
        // Medidas del esqueleto por arquetipo, con un poco de semilla.
        var c = ColossusDims.Classic;
        double w = @base.ShellW * j(0.08);
        double l = @base.ShellL * j(0.08);
        double rim = @base.RimY;
        double top = @base.TopY * j(0.06);
        double cone = @base.Cone;
        double plaza = @base.Plaza;
        double leg = 1.0;
        double hip = 1.0;
        double spread = 1.0;
        double neck = 1.0;
        double head = 1.0;
        double tail = 1.0;
        double speed = 1.0;
        double power = 2.0;
        double amp = 0.0;
        double pitch = 0.34;
        double knee = 1.0;
        bool under = false;
        bool legless = false;
        double flap = 0.6;
        double reach = 0.92;
        double sweep = 0.15;
        long segments = 0;
        double? fly = default;
        switch (a)
        {
            case var c19_ when c19_ == TitanArchetype.Shell:
                break;
            case var c20_ when c20_ == TitanArchetype.ForestBearer:
                // Patas de columna altas: el bosque va muy arriba, sobre un lomo
                // alargado y chato (sin cúpula), con cuello y hombros.
                leg = 1.75 * j(0.08);
                // Más alto que las patas dobladas: camina erguido, no agachado.
                hip = leg * 1.17;
                under = true;
                neck = 1.7;
                head = 1.2;
                w *= 0.72;
                l *= 1.3;
                top = rim + (top - rim) * 0.42;
                power = 5.0;
                pitch = 0.85;
                knee = 0.2;
                speed = 0.85;
                break;
            case var c21_ when c21_ == TitanArchetype.MountainSerpent:
                // Sin patas, angosto y ondulante (una S al andar), con la meseta
                // del pueblo en el medio del lomo.
                w *= 0.85;
                l *= 1.55;
                leg = 0.45;
                hip = 0.45;
                legless = true;
                plaza = 0.5;
                spread = 1.25;
                neck = 1.6;
                head = 1.1;
                tail = 3.2 * j(0.1);
                top = rim + (top - rim) * 0.42;
                segments = 11L;
                amp = 0.16;
                pitch = 0.4;
                power = 3.2;
                break;
            case var c22_ when c22_ == TitanArchetype.Digger:
                // Bajo y largo (pangolín, topo), sin cuello, cabeza de pala y
                // placas en hilera.
                w *= 0.95;
                l *= 1.2;
                leg = 0.72;
                hip = 0.72;
                spread = 1.3;
                neck = 0.35;
                head = 1.55;
                tail = 1.1;
                top = rim + (top - rim) * 0.75;
                power = 2.4;
                pitch = 0.08;
                speed = 0.8;
                break;
            case var c23_ when c23_ == TitanArchetype.IslandCrab:
                w *= 1.25;
                l *= 0.78;
                neck = 0.2;
                head = 0.8;
                tail = 0.35;
                spread = 1.45;
                break;
            case var c24_ when c24_ == TitanArchetype.Conch:
                // La espiral sale de la plaza (más ancha): ya no se corta el cono.
                cone = System.Math.Max(cone, 0.7) * j(0.1);
                plaza = 0.55;
                break;
            case var c25_ when c25_ == TitanArchetype.CloudWhale:
                // Fusiforme: largo, sin cuello, cabeza roma y cola con aleta. Las
                // pectorales casi rectas y baten poco: nunca bajan de −30°.
                flap = 0.28;
                reach = 0.995;
                sweep = 0.6;
                l *= 1.2 * j(0.06);
                w *= 0.85;
                neck = 0.25;
                head = 1.9;
                tail = 2.2 * j(0.1);
                power = 2.2;
                fly = 200.0;
                break;
            case var c26_ when c26_ == TitanArchetype.SkyRay:
                // Un ala chata enorme: lomo bajo, sin patas, cola de látigo.
                w *= 1.1 * j(0.08);
                top = rim + (top - rim) * 0.6;
                neck = 0.2;
                head = 0.7;
                tail = 2.6;
                power = 4.0;
                fly = 200.0;
                break;
            default: throw new DartStateError("switch");
        }
        double dy = c.HipHeight * (hip - 1L);
        double lk = l / @base.ShellL;
        var dims = new ColossusDims(hipHeight: c.HipHeight * hip, hipX: c.HipX * (w / @base.ShellW), hipZ: c.HipZ * lk, footX: under ? c.HipX * (w / @base.ShellW) * 1.05 : c.FootX * (w / @base.ShellW) * spread, upper: c.Upper * leg, lower: c.Lower * leg, neckBaseY: c.NeckBaseY + dy, neckBaseZ: c.NeckBaseZ * lk, neck: c.Neck * neck, head: c.Head * head, tailBaseY: c.TailBaseY + dy, tailBaseZ: c.TailBaseZ * lk, tail: c.Tail * tail, neckPitch: pitch, kneeOut: knee, spineL: legless ? l : 0.0, wave: legless ? 0.16 : 0.0, waveStill: legless ? plaza + 0.12 : 0.0, finFlap: flap, finReach: reach, finSweep: sweep);
        long region = ((long)(slot.Realm switch
        {
            var c27_ when c27_ == TitanRealm.Tierra => 1L,
            var c28_ when c28_ == TitanRealm.Mar => 4L,
            var c29_ when c29_ == TitanRealm.Cielo => 0L,
        }));
        return new TitanForm(slot: slot, look: look, archetype: a, name: Phonotactics.Of(seed, region).Name(r), scale: @base.Scale * j(0.08), shellW: w, shellL: l, rimY: rim + dy, topY: top + dy, plaza: plaza, cone: cone, fins: (slot.Realm != TitanRealm.Tierra) && (a != TitanArchetype.IslandCrab), dims: dims, hueShift: hue + (r.NextDouble() * 2L - 1L) * 0.03, saturation: sat, speedScale: speed, generated: true, backPower: power, segments: segments, segmentAmp: amp, flyHeight: fly);
    }
}
