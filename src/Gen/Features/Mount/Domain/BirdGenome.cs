// Traducido de features/mount/domain/bird_genome.dart.
#nullable disable
namespace Worldloom.Features.Mount.Domain;


/// <summary>
/// Linajes de aves míticas, inspirados en mitos de Asia (`mount.md` §14).
/// Se toman las ideas de los mitos, no un dibujo en particular.
/// </summary>
public sealed partial class BirdLineage : DartEnum
{
    /// <summary>Fenghuang y Hō-ō: esbelta, cuello largo, cintas largas en la cola.</summary>
    public static readonly BirdLineage Phoenix = new("phoenix", 0, "fénix");
    /// <summary>Garuda: rapaz grande con corona y alas en franjas de colores.</summary>
    public static readonly BirdLineage Garuda = new("garuda", 1, "garuda");
    /// <summary>Hongsa: cisne de cuello en S, penacho y plumas que se enroscan.</summary>
    public static readonly BirdLineage Hamsa = new("hamsa", 2, "hamsa");
    /// <summary>Ibong Adarna: ave cantora de plumaje arcoíris y cola de llamas.</summary>
    public static readonly BirdLineage Adarna = new("adarna", 3, "adarna");

    public static readonly DartList<BirdLineage> Values = DartList<BirdLineage>.Unmodifiable(new BirdLineage[] { Phoenix, Garuda, Hamsa, Adarna });
    public readonly string Label;

    public BirdLineage(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>Cómo termina la cola.</summary>
public sealed partial class TailStyle : DartEnum
{
    /// <summary>Abanico de plumas (rapaz).</summary>
    public static readonly TailStyle Fan = new("fan", 0);
    /// <summary>Abanico y cintas largas con un ojo en la punta, que ondean (fénix).</summary>
    public static readonly TailStyle Ribbons = new("ribbons", 1);
    /// <summary>Abanico y plumas de llama largas, abiertas, que ondean (adarna).</summary>
    public static readonly TailStyle Flames = new("flames", 2);
    /// <summary>Plumas que se enroscan hacia arriba, como volutas (hamsa).</summary>
    public static readonly TailStyle Curls = new("curls", 3);

    public static readonly DartList<TailStyle> Values = DartList<TailStyle>.Unmodifiable(new TailStyle[] { Fan, Ribbons, Flames, Curls });

    private TailStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Adorno de la cabeza.</summary>
public sealed partial class CrestStyle : DartEnum
{
    public static readonly CrestStyle None = new("none", 0);
    public static readonly CrestStyle Plume = new("plume", 1);
    public static readonly CrestStyle Twin = new("twin", 2);
    /// <summary>Varillas finas abiertas en abanico, con un ojo en la punta (fénix).</summary>
    public static readonly CrestStyle Fan = new("fan", 3);
    /// <summary>Corona de puntas doradas (garuda).</summary>
    public static readonly CrestStyle Crown = new("crown", 4);
    /// <summary>Penacho que se enrosca hacia atrás (hamsa).</summary>
    public static readonly CrestStyle Curl = new("curl", 5);

    public static readonly DartList<CrestStyle> Values = DartList<CrestStyle>.Unmodifiable(new CrestStyle[] { None, Plume, Twin, Fan, Crown, Curl });

    private CrestStyle(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Una paleta de ave mítica (`mount.md` §13.2 y §14.2).</summary>
public partial class BirdPalette
{
    public readonly string Name;
    public readonly BirdLineage Lineage;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Back;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Coverts;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Flight;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Tip;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Belly;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Head;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Beak;
    /// <summary>
    /// Lomo, coberteras (filas de arriba del ala), plumas de vuelo, puntas,
    /// pecho, cabeza, pico y ojo.
    /// </summary>
    public readonly Vector3 Eye;
    /// <summary>
    /// Oro de la corona, de los ojos de las cintas y de los adornos (si no,
    /// el del pico).
    /// </summary>
    public readonly Vector3 Ornament;
    /// <summary>
    /// Un color por fila del ala, de arriba hacia abajo: coberteras chicas,
    /// grandes y secundarias (franjas). Si no, coverts/flight.
    /// </summary>
    public readonly DartList<Vector3> WingRows;
    /// <summary>Colores de las cintas o llamas de la cola, uno por pluma (se repiten).</summary>
    public readonly DartList<Vector3> Ribbons;
    /// <summary>Primarias en arcoíris (cada pluma de otro tono).</summary>
    public readonly bool Rainbow;
    /// <summary>Puntas encendidas (brillo propio).</summary>
    public readonly bool Glow;

    public BirdPalette(string name, BirdLineage lineage, Vector3 back, Vector3 coverts, Vector3 flight, Vector3 tip, Vector3 belly, Vector3 head, Vector3 beak, Vector3 eye, Vector3 ornament = null, DartList<Vector3> wingRows = null, DartList<Vector3> ribbons = null, bool rainbow = false, bool glow = false)
    {
        this.Name = name;
        this.Lineage = lineage;
        this.Back = back;
        this.Coverts = coverts;
        this.Flight = flight;
        this.Tip = tip;
        this.Belly = belly;
        this.Head = head;
        this.Beak = beak;
        this.Eye = eye;
        this.Ornament = ornament;
        this.WingRows = wingRows;
        this.Ribbons = ribbons;
        this.Rainbow = rainbow;
        this.Glow = glow;
    }

    public Vector3 Gold
    {
        get => Ornament ?? Beak;
    }
}

/// <summary>
/// Todo lo que define a un ave (`mount.md` §13.2 y §14). Sale entero de
/// [seed]: la misma semilla da la misma ave en cualquier máquina.
/// </summary>
public partial class BirdGenome
{
    /// <summary>
    /// Escala del ave. Con la mínima el cuerpo ya mide [bodyLength] ×
    /// [minSize] ≈ 0,69 u: 2,5 veces el viajero, lo justo para ir agachado
    /// en el lomo; la máxima, ~4,5 veces (la referencia del dueño).
    /// </summary>
    public const double MinSize = 0.65;
    public const double MaxSize = 1.15;
    /// <summary>Largo del cuerpo a escala 1 (pecho a cola, sin cola).</summary>
    public const double BodyLength = 1.06;
    public readonly long Seed;
    public readonly double Size;
    public readonly BirdPalette Palette;
    /// <summary>Corrimiento pequeño del tono de la paleta (cada ave algo distinta).</summary>
    public readonly double HueShift;
    public readonly double WingLength;
    public readonly double TailLength;
    public readonly double NeckLength;
    public readonly double BeakHook;
    public readonly double Plumpness;
    public readonly TailStyle Tail;
    public readonly CrestStyle Crest;
    /// <summary>Bandas oscuras en las plumas de vuelo (0–2).</summary>
    public readonly long Bands;
    /// <summary>Cintas o llamas de la cola que ondean (cadenas de tramos, §14.3).</summary>
    public readonly long RibbonCount;

    public struct CtorPrivate { }
    public BirdGenome(CtorPrivate _, long seed, double size, BirdPalette palette, double hueShift, double wingLength, double tailLength, TailStyle tail, CrestStyle crest, double neckLength, double beakHook, long bands, double plumpness, long ribbonCount)
    {
        this.Seed = seed;
        this.Size = size;
        this.Palette = palette;
        this.HueShift = hueShift;
        this.WingLength = wingLength;
        this.TailLength = tailLength;
        this.Tail = tail;
        this.Crest = crest;
        this.NeckLength = neckLength;
        this.BeakHook = beakHook;
        this.Bands = bands;
        this.Plumpness = plumpness;
        this.RibbonCount = ribbonCount;
    }

    public static BirdGenome FromSeed(long seed)
    {
        var r = new DartRandom(seed * 7919 + 17);
        double between(double a, double b)
        {
            return a + (b - a) * r.NextDouble();
        }
        var lineage = BirdLineage.Values[r.NextInt(BirdLineage.Values.Length)];
        var options = D.Build(new DartList<BirdPalette>(), l1_ =>
        {
            foreach (var p in BirdGenomeLib.BirdPalettes)
            {
                if (p.Lineage == lineage)
                {
                    l1_.Add(p);
                }
            }
        });
        var palette = options[r.NextInt(options.Length)];
        double size = between(MinSize, MaxSize);
        double hueShift = between(-0.04, 0.04);
        long bands = r.NextInt(3L);
        return ((BirdGenome)(lineage switch
        {
            var c2_ when c2_ == BirdLineage.Phoenix => new BirdGenome(default(BirdGenome.CtorPrivate), seed: seed, size: size, palette: palette, hueShift: hueShift, wingLength: between(1.05, 1.3), tailLength: between(1.1, 1.4), tail: TailStyle.Ribbons, crest: CrestStyle.Fan, neckLength: between(1.25, 1.5), beakHook: between(0.15, 0.35), bands: bands, plumpness: between(0.85, 0.95), ribbonCount: 3 + r.NextInt(2L)),
            var c3_ when c3_ == BirdLineage.Garuda => new BirdGenome(default(BirdGenome.CtorPrivate), seed: seed, size: size, palette: palette, hueShift: hueShift, wingLength: between(1.1, 1.3), tailLength: between(0.8, 1.1), tail: TailStyle.Fan, crest: CrestStyle.Crown, neckLength: between(0.85, 1.05), beakHook: between(0.8, 1.0), bands: bands, plumpness: between(1.0, 1.15), ribbonCount: 0L),
            var c4_ when c4_ == BirdLineage.Hamsa => new BirdGenome(default(BirdGenome.CtorPrivate), seed: seed, size: size, palette: palette, hueShift: hueShift, wingLength: between(0.95, 1.15), tailLength: between(0.9, 1.2), tail: TailStyle.Curls, crest: CrestStyle.Curl, neckLength: between(1.3, 1.6), beakHook: 0.0, bands: 0L, plumpness: between(1.05, 1.15), ribbonCount: 0L),
            var c5_ when c5_ == BirdLineage.Adarna => new BirdGenome(default(BirdGenome.CtorPrivate), seed: seed, size: size, palette: palette, hueShift: hueShift, wingLength: between(0.95, 1.2), tailLength: between(1.0, 1.3), tail: TailStyle.Flames, crest: r.NextBool() ? CrestStyle.Plume : CrestStyle.Twin, neckLength: between(0.9, 1.1), beakHook: between(0.2, 0.4), bands: 0L, plumpness: between(0.95, 1.05), ribbonCount: 4L),
        }));
    }

    public BirdLineage Lineage
    {
        get => Palette.Lineage;
    }

    /// <summary>De punta a punta de ala (u), aproximado.</summary>
    public double Wingspan
    {
        get => Size * (0.72 + 2L * 1.45 * WingLength);
    }

    /// <summary>Altura del centro del cuerpo sobre los pies.</summary>
    public double GroundOffset
    {
        get => 0.55 * Size;
    }

    /// <summary>Radio para chocar con rocas y árboles.</summary>
    public double BodyRadius
    {
        get => 0.45 * Size;
    }

    /// <summary>Cuánto arriba del centro va sentado el viajero.</summary>
    public double SaddleHeight
    {
        get => 0.36 * Size;
    }

    /// <summary>
    /// Física del ave montada: la de siempre, escalada a su tamaño. Las más
    /// grandes son algo más rápidas y pesadas al girar.
    /// </summary>
    public FlightTuning Tuning
    {
        get => new FlightTuning(walkSpeed: 2.4 * Size, runSpeed: 6L * Size, groundTurnRate: 2L / Size, groundOffset: GroundOffset, bodyRadius: BodyRadius, jumpLift: 4.5, stepDownToFall: 0.6 * Size, cruiseSpeed: 6L + Size, minAirSpeed: 2.5, maxSpeed: 22L + 3L * Size, boostAccel: 6.0, airTurnRate: 1.5 / System.Math.Sqrt(Size), diveMinSink: 1e9, hoverOverWater: true, faceTurnRate: 4L / Size);
    }

    /// <summary>
    /// Un color de la paleta con el corrimiento de tono de esta ave, más
    /// saturado: la luz del cielo y el rebote del pasto lavaban los rojos y
    /// los oros hacia el oliva (medido en el juego, §14.2).
    /// </summary>
    public Vector3 Tint(Vector3 color)
    {
        return _saturate(_hueRotate(color, HueShift), 1.4);
    }

    public static Vector3 _saturate(Vector3 c, double amount)
    {
        double gray = c.X * 0.299 + c.Y * 0.587 + c.Z * 0.114;
        var @out = Vector3.All(gray) + ((c - Vector3.All(gray)) * amount);
        return Vector3.Create(D.Clamp((double)@out.X, 0.0, 1.0), D.Clamp((double)@out.Y, 0.0, 1.0), D.Clamp((double)@out.Z, 0.0, 1.0));
    }

    public static Vector3 _hueRotate(Vector3 c, double turns)
    {
        // Rotación de tono alrededor del eje gris (Rodrigues en RGB).
        double a = turns * 2L * System.Math.PI;
        var k = Vector3.All(1L / System.Math.Sqrt(3L));
        double cos = System.Math.Cos(a);
        double sin = System.Math.Sin(a);
        var @out = (c * cos) + (k.Cross(c) * sin) + (k * (k.Dot(c) * (1L - cos)));
        return Vector3.Create(D.Clamp((double)@out.X, 0.0, 1.0), D.Clamp((double)@out.Y, 0.0, 1.0), D.Clamp((double)@out.Z, 0.0, 1.0));
    }
}
public static partial class BirdGenomeLib
{
    public static readonly DartList<BirdPalette> BirdPalettes = DartList<BirdPalette>.Of(new BirdPalette[]
    {
        new BirdPalette(name: "fénix carmesí", lineage: BirdLineage.Phoenix, back: BirdGenomeLib._c(0x8a1a12L), coverts: BirdGenomeLib._c(0xd2401aL), flight: BirdGenomeLib._c(0xf08a24L), tip: BirdGenomeLib._c(0xffd35aL), belly: BirdGenomeLib._c(0xe8742aL), head: BirdGenomeLib._c(0xd8401cL), beak: BirdGenomeLib._c(0xf3d27aL), eye: BirdGenomeLib._c(0xfff0a0L), ornament: BirdGenomeLib._c(0xffc93aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xd2401aL),
            BirdGenomeLib._c(0xf0a020L),
            BirdGenomeLib._c(0x1f8a63L),
        }), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xd8401cL),
            BirdGenomeLib._c(0xf0a020L),
            BirdGenomeLib._c(0x1f8a63L),
            BirdGenomeLib._c(0x3f63a8L),
        }), glow: true),
        new BirdPalette(name: "fénix bermellón y turquesa", lineage: BirdLineage.Phoenix, back: BirdGenomeLib._c(0x1d6f7aL), coverts: BirdGenomeLib._c(0x2aa3a0L), flight: BirdGenomeLib._c(0xc8362aL), tip: BirdGenomeLib._c(0xf2c14aL), belly: BirdGenomeLib._c(0xf2d39aL), head: BirdGenomeLib._c(0xd94a2cL), beak: BirdGenomeLib._c(0xf2c14aL), eye: BirdGenomeLib._c(0x2a1410L), ornament: BirdGenomeLib._c(0xf2c14aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2aa3a0L),
            BirdGenomeLib._c(0xf2c14aL),
            BirdGenomeLib._c(0xc8362aL),
        }), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xc8362aL),
            BirdGenomeLib._c(0x2aa3a0L),
            BirdGenomeLib._c(0x6c3f8fL),
            BirdGenomeLib._c(0xf2c14aL),
        })),
        new BirdPalette(name: "fénix de jade", lineage: BirdLineage.Phoenix, back: BirdGenomeLib._c(0x0f5a45L), coverts: BirdGenomeLib._c(0x1f8a63L), flight: BirdGenomeLib._c(0x2a5fa0L), tip: BirdGenomeLib._c(0xe2b84aL), belly: BirdGenomeLib._c(0xe8d6a0L), head: BirdGenomeLib._c(0x16735aL), beak: BirdGenomeLib._c(0xe8c86aL), eye: BirdGenomeLib._c(0xffd84aL), ornament: BirdGenomeLib._c(0xe2b84aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x1f8a63L),
            BirdGenomeLib._c(0xe2b84aL),
            BirdGenomeLib._c(0x2a5fa0L),
        }), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x1f8a63L),
            BirdGenomeLib._c(0x2a5fa0L),
            BirdGenomeLib._c(0xd2401aL),
            BirdGenomeLib._c(0xe2b84aL),
        })),
        new BirdPalette(name: "obsidiana y brasa", lineage: BirdLineage.Phoenix, back: BirdGenomeLib._c(0x17141cL), coverts: BirdGenomeLib._c(0x2c2530L), flight: BirdGenomeLib._c(0x201b24L), tip: BirdGenomeLib._c(0xff7a1aL), belly: BirdGenomeLib._c(0x3a2e33L), head: BirdGenomeLib._c(0x241f29L), beak: BirdGenomeLib._c(0xd8b070L), eye: BirdGenomeLib._c(0xff6a20L), ornament: BirdGenomeLib._c(0xff9a2aL), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2c2530L),
            BirdGenomeLib._c(0x8a1a12L),
            BirdGenomeLib._c(0xff7a1aL),
        }), glow: true),
        new BirdPalette(name: "garuda de oro y carmín", lineage: BirdLineage.Garuda, back: BirdGenomeLib._c(0x8a2a18L), coverts: BirdGenomeLib._c(0xc8361fL), flight: BirdGenomeLib._c(0x1f6a4aL), tip: BirdGenomeLib._c(0xf2c14aL), belly: BirdGenomeLib._c(0xe8b04aL), head: BirdGenomeLib._c(0xc8913fL), beak: BirdGenomeLib._c(0xf0c75aL), eye: BirdGenomeLib._c(0xffd23aL), ornament: BirdGenomeLib._c(0xf6c845L), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xc8361fL),
            BirdGenomeLib._c(0xf2c14aL),
            BirdGenomeLib._c(0x1f6a4aL),
        })),
        new BirdPalette(name: "garuda de oro y zafiro", lineage: BirdLineage.Garuda, back: BirdGenomeLib._c(0x23306aL), coverts: BirdGenomeLib._c(0x2f55b0L), flight: BirdGenomeLib._c(0x8a1f2aL), tip: BirdGenomeLib._c(0xf2c14aL), belly: BirdGenomeLib._c(0xe8c070L), head: BirdGenomeLib._c(0xd09a3cL), beak: BirdGenomeLib._c(0xf0c75aL), eye: BirdGenomeLib._c(0xffe070L), ornament: BirdGenomeLib._c(0xf6c845L), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2f55b0L),
            BirdGenomeLib._c(0xf2c14aL),
            BirdGenomeLib._c(0x8a1f2aL),
        })),
        new BirdPalette(name: "bronce dorado", lineage: BirdLineage.Garuda, back: BirdGenomeLib._c(0x6b3a1fL), coverts: BirdGenomeLib._c(0xa0522dL), flight: BirdGenomeLib._c(0x4a4250L), tip: BirdGenomeLib._c(0x2b2833L), belly: BirdGenomeLib._c(0xc98a4bL), head: BirdGenomeLib._c(0xc8913fL), beak: BirdGenomeLib._c(0xf0c75aL), eye: BirdGenomeLib._c(0xffc23aL), ornament: BirdGenomeLib._c(0xe8b84aL)),
        new BirdPalette(name: "tormenta", lineage: BirdLineage.Garuda, back: BirdGenomeLib._c(0x4a525eL), coverts: BirdGenomeLib._c(0x6c7886L), flight: BirdGenomeLib._c(0x2c3442L), tip: BirdGenomeLib._c(0x161c28L), belly: BirdGenomeLib._c(0xb8c2ccL), head: BirdGenomeLib._c(0x5c6672L), beak: BirdGenomeLib._c(0xd8d0b8L), eye: BirdGenomeLib._c(0xa8f0ffL), ornament: BirdGenomeLib._c(0xc8d8e8L)),
        new BirdPalette(name: "hamsa violeta y turquesa", lineage: BirdLineage.Hamsa, back: BirdGenomeLib._c(0x4a2a7aL), coverts: BirdGenomeLib._c(0x2a9ab0L), flight: BirdGenomeLib._c(0x6c3f8fL), tip: BirdGenomeLib._c(0xf2b84aL), belly: BirdGenomeLib._c(0xd8c8f0L), head: BirdGenomeLib._c(0x5a3a9aL), beak: BirdGenomeLib._c(0xf29a3aL), eye: BirdGenomeLib._c(0xffe07aL), ornament: BirdGenomeLib._c(0xf2c14aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2a9ab0L),
            BirdGenomeLib._c(0x6c3f8fL),
            BirdGenomeLib._c(0x2f55b0L),
        })),
        new BirdPalette(name: "hamsa de nieve y oro", lineage: BirdLineage.Hamsa, back: BirdGenomeLib._c(0xf1ece2L), coverts: BirdGenomeLib._c(0xe6dccbL), flight: BirdGenomeLib._c(0xd8c49aL), tip: BirdGenomeLib._c(0xc99a3aL), belly: BirdGenomeLib._c(0xfbf8f2L), head: BirdGenomeLib._c(0xf6f2eaL), beak: BirdGenomeLib._c(0xe8a040L), eye: BirdGenomeLib._c(0x3a2a20L), ornament: BirdGenomeLib._c(0xe0b040L)),
        new BirdPalette(name: "escarcha", lineage: BirdLineage.Hamsa, back: BirdGenomeLib._c(0xc7d8eeL), coverts: BirdGenomeLib._c(0x7fa3d8L), flight: BirdGenomeLib._c(0x3f63a8L), tip: BirdGenomeLib._c(0x1f2f66L), belly: BirdGenomeLib._c(0xeef3fbL), head: BirdGenomeLib._c(0xe4eefaL), beak: BirdGenomeLib._c(0xb9c7d8L), eye: BirdGenomeLib._c(0x8fe8ffL), ornament: BirdGenomeLib._c(0x9fe0ffL)),
        new BirdPalette(name: "crepúsculo violeta", lineage: BirdLineage.Hamsa, back: BirdGenomeLib._c(0x3c2459L), coverts: BirdGenomeLib._c(0x6c3f8fL), flight: BirdGenomeLib._c(0x2a1f4aL), tip: BirdGenomeLib._c(0xf28a5aL), belly: BirdGenomeLib._c(0xc58fb8L), head: BirdGenomeLib._c(0x5a3880L), beak: BirdGenomeLib._c(0xf2c27aL), eye: BirdGenomeLib._c(0xffb0e0L), ornament: BirdGenomeLib._c(0xf2a07aL)),
        new BirdPalette(name: "adarna arcoíris cálido", lineage: BirdLineage.Adarna, back: BirdGenomeLib._c(0xc8401cL), coverts: BirdGenomeLib._c(0xf08a24L), flight: BirdGenomeLib._c(0x2a8a5aL), tip: BirdGenomeLib._c(0xffe070L), belly: BirdGenomeLib._c(0xf2c14aL), head: BirdGenomeLib._c(0xe0502aL), beak: BirdGenomeLib._c(0x3a2a20L), eye: BirdGenomeLib._c(0x1a1010L), ornament: BirdGenomeLib._c(0xffd84aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xf08a24L),
            BirdGenomeLib._c(0xf2d04aL),
            BirdGenomeLib._c(0x2a9a5aL),
        }), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0xd8401cL),
            BirdGenomeLib._c(0xf08a24L),
            BirdGenomeLib._c(0xf2d04aL),
            BirdGenomeLib._c(0x2a9a5aL),
        }), rainbow: true, glow: true),
        new BirdPalette(name: "adarna arcoíris frío", lineage: BirdLineage.Adarna, back: BirdGenomeLib._c(0x2a5fa0L), coverts: BirdGenomeLib._c(0x2aa3a0L), flight: BirdGenomeLib._c(0x6c3f8fL), tip: BirdGenomeLib._c(0xf0e0ffL), belly: BirdGenomeLib._c(0x9bd08aL), head: BirdGenomeLib._c(0x2a8ab0L), beak: BirdGenomeLib._c(0x3a2a20L), eye: BirdGenomeLib._c(0x1a1010L), ornament: BirdGenomeLib._c(0xf2c14aL), wingRows: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2aa3a0L),
            BirdGenomeLib._c(0x9bd08aL),
            BirdGenomeLib._c(0x6c3f8fL),
        }), ribbons: DartList<Vector3>.Of(new Vector3[]
        {
            BirdGenomeLib._c(0x2a5fa0L),
            BirdGenomeLib._c(0x2aa3a0L),
            BirdGenomeLib._c(0x6c3f8fL),
            BirdGenomeLib._c(0xd84a8aL),
        }), rainbow: true),
    });

    public static Vector3 _c(long hex)
    {
        return Vector3.Create((double)((D.Shr(hex, 16)) & 255) / 255, (double)((D.Shr(hex, 8)) & 255) / 255, (double)(hex & 255) / 255);
    }

    /// <summary>Un color del arcoíris: [hue] en vueltas (0 rojo, 1/3 verde, 2/3 azul).</summary>
    public static Vector3 RainbowColor(double hue, double sat = 0.8, double val = 0.95)
    {
        double h = (D.Mod(hue, 1L)) * 6L;
        long i = D.Floor(h);
        double f = h - i;
        double p = val * (1L - sat);
        double q = val * (1L - sat * f);
        double t = val * (1L - sat * (1L - f));
        return ((Vector3)(i switch
        {
            0 => Vector3.Create(val, t, p),
            1 => Vector3.Create(q, val, p),
            2 => Vector3.Create(p, val, t),
            3 => Vector3.Create(p, q, val),
            4 => Vector3.Create(t, p, val),
            _ => Vector3.Create(val, p, q),
        }));
    }

    /// <summary>El primer ave de [lineage] desde la semilla [from] (galería de prueba).</summary>
    public static long FirstSeedOf(BirdLineage lineage, long from = 0)
    {
        long s = from;
        while (BirdGenome.FromSeed(s).Lineage != lineage)
        {
            s++;
        }
        return s;
    }
}
