// Traducido de features/colossi/domain/colossus_kinds.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Domain;


/// <summary>
/// Los tres reinos de los titanes (`colosales.md` §12). El nombre va al
/// guardado: no renombrar.
/// </summary>
public sealed partial class TitanRealm : DartEnum
{
    public static readonly TitanRealm Tierra = new("tierra", 0);
    public static readonly TitanRealm Mar = new("mar", 1);
    public static readonly TitanRealm Cielo = new("cielo", 2);

    public static readonly DartList<TitanRealm> Values = DartList<TitanRealm>.Unmodifiable(new TitanRealm[] { Tierra, Mar, Cielo });

    private TitanRealm(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las especies de colosales de tierra (`colosales.md` §9.4). Todas usan
/// el esqueleto de cuatro patas de `ColossusWalker` con su escala; cambian
/// el caparazón, los colores y lo que crece encima. El nombre del valor va
/// al guardado y a la red: no renombrar.
/// </summary>
public sealed partial class ColossusKind : DartEnum
{
    /// <summary>
    /// La tortuga de montaña del continente de inicio: musgo, pasto y
    /// rocas, con la **plaza** plana en lo alto (donde nace el pueblo o la
    /// base).
    /// </summary>
    public static readonly ColossusKind Tortuga = new("tortuga", 0, "Tortuga de montaña", baseScale: 1.25, baseShellW: 122.0, baseShellL: 168.0, baseRimY: 92.0, baseTopY: 200.0, basePlaza: 0.55);
    /// <summary>
    /// Guardaescarcha: caparazón más bajo y ancho, gris azulado, nieve en
    /// el lomo y agujas de cristal de hielo, con un claro de nieve arriba
    /// (§11.3).
    /// </summary>
    public static readonly ColossusKind Escarcha = new("escarcha", 1, "Guardaescarcha", baseScale: 1.15, baseShellW: 130.0, baseShellL: 160.0, baseRimY: 82.0, baseTopY: 178.0, basePlaza: 0.45);
    /// <summary>
    /// Arboleda andante: caparazón alto de corteza con un bosquecito de
    /// pinos encima y un claro en el medio (§11.3).
    /// </summary>
    public static readonly ColossusKind Arboleda = new("arboleda", 2, "Arboleda andante", baseScale: 1.1, baseShellW: 118.0, baseShellL: 165.0, baseRimY: 92.0, baseTopY: 210.0, basePlaza: 0.45);
    /// <summary>
    /// Cresta de piedra: larga y angosta, con una fila de lajas de roca a lo
    /// largo del lomo (§12.2).
    /// </summary>
    public static readonly ColossusKind Cresta = new("cresta", 3, "Cresta de piedra", baseScale: 1.15, baseShellW: 95.0, baseShellL: 190.0, baseRimY: 90.0, baseTopY: 190.0, basePlaza: 0.4);
    /// <summary>Duna andante: muy baja y ancho, color arena, con matas secas.</summary>
    public static readonly ColossusKind Duna = new("duna", 4, "Duna andante", baseScale: 1.2, baseShellW: 150.0, baseShellL: 165.0, baseRimY: 78.0, baseTopY: 150.0, basePlaza: 0.5);
    /// <summary>
    /// Isla nadadora (mar): ancha y chata; asoma como una isla con pasto y
    /// rocas. Aletas.
    /// </summary>
    public static readonly ColossusKind Isla = new("isla", 5, "Isla nadadora", realm: TitanRealm.Mar, baseFins: true, baseScale: 1.3, baseShellW: 160.0, baseShellL: 185.0, baseRimY: 80.0, baseTopY: 160.0, basePlaza: 0.55);
    /// <summary>
    /// Caracola errante (mar): caparazón en cono alto que asoma como un
    /// peñón. Aletas.
    /// </summary>
    public static readonly ColossusKind Caracola = new("caracola", 6, "Caracola errante", realm: TitanRealm.Mar, baseFins: true, baseCone: 0.85, baseScale: 1.2, baseShellW: 110.0, baseShellL: 120.0, baseRimY: 85.0, baseTopY: 260.0, basePlaza: 0.3);
    /// <summary>
    /// Manta de nubes (cielo): lomo angosto y bajo entre aletas enormes
    /// que baten por encima de él (prueba 2026-12-08: desde un lomo alto y
    /// ancho no se veían ni las aletas ni la cabeza; era una llanura gris).
    /// </summary>
    public static readonly ColossusKind Manta = new("manta", 7, "Manta de nubes", realm: TitanRealm.Cielo, baseFins: true, baseScale: 1.2, baseShellW: 115.0, baseShellL: 150.0, baseRimY: 80.0, baseTopY: 118.0, basePlaza: 0.4);
    /// <summary>Ballena de viento (cielo): larga y alta, cola larga.</summary>
    public static readonly ColossusKind Ballena = new("ballena", 8, "Ballena de viento", realm: TitanRealm.Cielo, baseFins: true, baseScale: 1.15, baseShellW: 100.0, baseShellL: 210.0, baseRimY: 88.0, baseTopY: 185.0, basePlaza: 0.4);

    public static readonly DartList<ColossusKind> Values = DartList<ColossusKind>.Unmodifiable(new ColossusKind[] { Tortuga, Escarcha, Arboleda, Cresta, Duna, Isla, Caracola, Manta, Ballena });
    /// <summary>El nombre de siempre.</summary>
    public readonly string BaseLabel;
    /// <summary>Tierra, mar o cielo (§12).</summary>
    public readonly TitanRealm Realm;
    /// <summary>Los valores de siempre (modo clásico, `colosales.md` §12.2).</summary>
    public readonly bool BaseFins;
    public readonly double BaseCone;
    public readonly double BaseScale;
    public readonly double BaseShellW;
    public readonly double BaseShellL;
    public readonly double BaseRimY;
    public readonly double BaseTopY;
    public readonly double BasePlaza;

    public ColossusKind(string enumName, long enumIndex, string baseLabel, double baseScale, double baseShellW, double baseShellL, double baseRimY, double baseTopY, double basePlaza, TitanRealm realm = null, bool baseFins = false, double baseCone = 0.0) : base(enumName, enumIndex)
    {
        realm ??= TitanRealm.Tierra;
        this.BaseLabel = baseLabel;
        this.Realm = realm;
        this.BaseFins = baseFins;
        this.BaseCone = baseCone;
        this.BaseScale = baseScale;
        this.BaseShellW = baseShellW;
        this.BaseShellL = baseShellL;
        this.BaseRimY = baseRimY;
        this.BaseTopY = baseTopY;
        this.BasePlaza = basePlaza;
    }

    /// <summary>
    /// La forma de ahora: la del planeta (`fauna_por_planeta.md` §7) o la
    /// de siempre en modo clásico.
    /// </summary>
    public TitanForm Form
    {
        get => TitanForms.Of(this);
    }

    /// <summary>El nombre que se muestra (en un planeta generado, el de la semilla).</summary>
    public string Label
    {
        get => Form.Name;
    }

    /// <summary>Las medidas del esqueleto.</summary>
    public ColossusDims Dims
    {
        get => Form.Dims;
    }

    /// <summary>Aletas (paletas chatas) en vez de patas con pie (mar y cielo).</summary>
    public bool Fins
    {
        get => Form.Fins;
    }

    /// <summary>Caparazón: 0 cúpula, 1 cono (§12.2).</summary>
    public double Cone
    {
        get => Form.Cone;
    }

    /// <summary>Tamaño respecto de las medidas base de `ColossusShape`.</summary>
    public double Scale
    {
        get => Form.Scale;
    }

    /// <summary>
    /// Caparazón en el marco del cuerpo a escala 1 (suelo en y = 0):
    /// semiejes de costado y de largo, altura del borde y de la cima.
    /// </summary>
    public double ShellW
    {
        get => Form.ShellW;
    }

    public double ShellL
    {
        get => Form.ShellL;
    }

    public double RimY
    {
        get => Form.RimY;
    }

    public double TopY
    {
        get => Form.TopY;
    }

    /// <summary>
    /// Radio de la plaza plana de lo alto, como fracción del caparazón (0:
    /// sin plaza).
    /// </summary>
    public double Plaza
    {
        get => Form.Plaza;
    }

    /// <summary>Alto total (u), ya escalado: el de la marcha (`ColossusGait.land`).</summary>
    public double Height
    {
        get => TopY * Scale;
    }

    /// <summary>Medio ancho para los desvíos (u, escalado): el pie más afuera.</summary>
    public double HalfWidth
    {
        get => System.Math.Max(140.0, ShellW + 20L) * Scale;
    }

    /// <summary>
    /// Alto del caparazón (0–1 sobre el borde) a la fracción radial [u]:
    /// cúpula, o cono con [cone].
    /// </summary>
    public double Profile(double u)
    {
        double dome = _round(u);
        return (Cone == 0) ? dome : dome * (1L - Cone) + (1L - u) * Cone;
    }

    /// <summary>
    /// La cúpula (`backPower` 2) o un lomo más chato de costados empinados
    /// (`fauna_por_planeta.md` §7.1).
    /// </summary>
    public double _round(double u)
    {
        double p = Form.BackPower;
        double uu = (p == 2) ? u * u : D.Pow(System.Math.Abs(u), p);
        return System.Math.Sqrt(System.Math.Max(0.0, 1L - uu));
    }

    /// <summary>Altura de la plaza (marco del cuerpo, escala 1).</summary>
    public double PlazaY
    {
        get => RimY + (TopY - RimY) * Profile(Plaza);
    }

    /// <summary>
    /// Los de mar: el agua en el marco del cuerpo ya escalado (la plaza
    /// asoma 5 u; el cangrejo lleva la isla alta, sobre su caparazón).
    /// </summary>
    public double WaterY
    {
        get => PlazaY * Scale - (((Form.Archetype == TitanArchetype.IslandCrab) && Form.Generated) ? 48L : 5L);
    }

    /// <summary>
    /// Las especies de [realm], en orden.
    /// (En un planeta generado, solo las que tiene: `TitanForms.kindsOf`.)
    /// </summary>
    public static DartList<ColossusKind> Of(TitanRealm realm)
    {
        return TitanForms.KindsOf(realm);
    }

    /// <summary>Solo la tortuga lleva el pueblo del lomo (§10).</summary>
    public bool HasTown
    {
        get => this == ColossusKind.Tortuga;
    }

    /// <summary>
    /// La piedra del lomo (§11.2), en el marco del cuerpo ya escalado: al
    /// frente de la plaza, sobre las losas.
    /// </summary>
    public Vector3 Stone
    {
        get => Vector3.Create(0.0, PlazaY * Scale, ShellL * Plaza * 0.75 * Scale);
    }

    /// <summary>
    /// El centro de la obra del lomo (§11.3), en el marco del cuerpo ya
    /// escalado: detrás del pueblo en la tortuga, al centro en los otros.
    /// </summary>
    public Vector3 BaseCenter
    {
        get => Vector3.Create(0.0, PlazaY * Scale, HasTown ? (-ShellL) * Plaza * 0.4 * Scale : 0.0);
    }

    /// <summary>
    /// Si (x, z) del marco del cuerpo ya escalado cae en lo plano de la
    /// plaza (con un margen al borde).
    /// </summary>
    public bool OnPlaza(double x, double z)
    {
        return Plaza > 0L && Radial(x / Scale, z / Scale) <= Plaza * 0.95;
    }

    public static ColossusKind ByName(object name)
    {
        foreach (var k in Values)
        {
            if (D.Eq(k.EnumName, name))
            {
                return k;
            }
        }
        return null;
    }

    /// <summary>
    /// Fracción radial del caparazón (0 en el centro, 1 en el borde) del
    /// punto (x, z) del marco del cuerpo a escala 1.
    /// </summary>
    public double Radial(double x, double z)
    {
        double w = ShellW * Form.WidthAt(z);
        return System.Math.Sqrt((x / w) * (x / w) + (z / ShellL) * (z / ShellL));
    }

    /// <summary>
    /// Altura del lomo en (x, z), a escala 1: la cúpula, aplanada en la
    /// plaza. null fuera del caparazón.
    /// </summary>
    public double? ShellTop(double x, double z)
    {
        double u = Radial(x, z);
        if (u >= 1L)
        {
            return null;
        }
        double dome = RimY + (TopY - RimY) * Profile(u);
        return (Plaza > 0L) ? System.Math.Min(dome, PlazaY) : dome;
    }

    /// <summary>
    /// Punto de la cúpula (sin aplanar) en ángulos de esfera: [theta] desde
    /// la cima, [phi] alrededor (0 adelante). [bump] la agranda.
    /// </summary>
    public Vector3 DomeAt(double theta, double phi, double bump = 0.0)
    {
        double s = System.Math.Sin(theta);
        double c = System.Math.Cos(theta);
        // Lomo chato (§7.1): la misma altura que [profile] sobre el borde.
        if (c >= 0L && (Form.BackPower != 2))
        {
            c = _round(s);
        }
        // El cono, solo sobre el borde (lo de abajo sigue la cúpula).
        double h = ((Cone == 0) || c < 0L) ? c : c * (1L - Cone) + (1L - s) * Cone;
        double z = (ShellL + bump) * s * System.Math.Cos(phi);
        return Vector3.Create((ShellW * Form.WidthAt((z * ShellL) / (ShellL + bump)) + bump) * s * System.Math.Sin(phi), RimY + (TopY - RimY + bump) * h, z);
    }
}
