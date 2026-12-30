// Traducido de features/sky/domain/cloud_field.dart.
#nullable disable
namespace Worldloom.Features.Sky.Domain;


/// <summary>
/// La capa de nubes del planeta (`clouds.md`).
///
/// Es la **misma** función que dibuja `shaders/clouds_raymarch.frag`: aquí
/// se usa para saber si la cámara está dentro de una nube (niebla blanca,
/// sonido amortiguado) y para los tests. Si cambias una, cambia la otra.
///
/// Determinista: depende solo de la posición y del tiempo del mundo (el
/// mismo reloj para todos en multijugador). El viento corre el dibujo.
/// </summary>
public partial class CloudField
{
    /// <summary>Hacia dónde y qué tan rápido corre el viento (unidades por segundo).</summary>
    public static readonly Vector3 Wind = Vector3.Create(3.2, 0.0, 1.1);
    public readonly double SeaRadius;
    /// <summary>
    /// Alturas de la capa sobre el mar. Es gruesa para que los cúmulos
    /// crezcan como torres y las cimas de las montañas las atraviesen.
    /// </summary>
    public readonly double Bottom;
    /// <summary>
    /// Alturas de la capa sobre el mar. Es gruesa para que los cúmulos
    /// crezcan como torres y las cimas de las montañas las atraviesen.
    /// </summary>
    public readonly double Top;
    /// <summary>Qué tanto del cielo cubren, de 0 a 1 (0,5 = medio cubierto).</summary>
    public readonly double Coverage;
    /// <summary>Tamaño de las manchas de nubes y de sus "bolitas", en unidades.</summary>
    public readonly double CoverageScale;
    /// <summary>Tamaño de las manchas de nubes y de sus "bolitas", en unidades.</summary>
    public readonly double ShapeScale;
    /// <summary>Corre el ruido para que cada semilla tenga sus propias nubes.</summary>
    public readonly long Seed;

    public CloudField(double seaRadius, double bottom = 50.0, double top = 170.0, double coverage = 0.45, double coverageScale = 220.0, double shapeScale = 28.0, long seed = 0)
    {
        this.SeaRadius = seaRadius;
        this.Bottom = bottom;
        this.Top = top;
        this.Coverage = coverage;
        this.CoverageScale = coverageScale;
        this.ShapeScale = shapeScale;
        this.Seed = seed;
    }

    /// <summary>
    /// La misma capa con otra [coverage] o base ([bottom]): lo que mueve el
    /// clima (`clima.md` §10.2).
    /// </summary>
    public CloudField CopyWith(double? coverage = default, double? bottom = default)
    {
        return new CloudField(seaRadius: SeaRadius, bottom: bottom ?? this.Bottom, top: Top, coverage: coverage ?? this.Coverage, coverageScale: CoverageScale, shapeScale: ShapeScale, seed: Seed);
    }

    public double InnerRadius
    {
        get => SeaRadius + Bottom;
    }

    public double OuterRadius
    {
        get => SeaRadius + Top;
    }

    /// <summary>
    /// La capa alta (§12), entre los titanes del cielo; más rala que esta
    /// y un poco más cargada cuando esta se carga (el clima).
    /// </summary>
    public HighClouds High
    {
        get => new HighClouds(seaRadius: SeaRadius, coverage: HighClouds.CoverageFor(Coverage), seedOffset: SeedOffset);
    }

    /// <summary>Desplazamiento del ruido según la semilla.</summary>
    public Vector3 SeedOffset
    {
        get => Vector3.Create((D.Mod(Seed, 997)) * 13.37, (D.Mod(Seed, 787)) * 7.71, (D.Mod(Seed, 563)) * 11.13);
    }

    /// <summary>
    /// Densidad de nube en [p] (coordenadas del mundo) al tiempo [time]:
    /// 0 aire limpio, 1 nube espesa.
    /// </summary>
    public double Density(Vector3 p, double time)
    {
        double h = p.Length - SeaRadius;
        if (h <= Bottom || h >= Top)
        {
            return 0.0;
        }
        var q = p + (Wind * time) + SeedOffset;
        double c = Patch(q);
        if (c <= 0.01)
        {
            return 0.0;
        }
        double t = (h - Bottom) / (Top - Bottom);
        double d = Cumulus(c, t, Fbm3(q / ShapeScale));
        if (d <= 0L)
        {
            return 0.0;
        }
        // Coliflor: bolitas chiquitas talladas en las orillas (el shader las
        // apaga de lejos; aquí siempre es "de cerca").
        double e = Noise((q / 7.0) + Vector3.All(3.1));
        return D.Clamp((double)(d - (1L - e) * 0.45 * (1L - 0.5 * d)), 0.0, 1.0);
    }

    /// <summary>
    /// Qué tan adentro de una mancha de nubes está [q] (0 en el borde o
    /// fuera, 1 en el centro). Manda en qué tan alto crece el cúmulo.
    /// </summary>
    public double Patch(Vector3 q)
    {
        return _smoothstep(1L - Coverage, 1L - Coverage + 0.2, Fbm2(q / CoverageScale));
    }

    /// <summary>
    /// La forma de un cúmulo: un domo que sube más en el centro de la
    /// mancha ([c]) que en la orilla, con la base y la cima abultadas por las
    /// bolitas ([shape]) y huecos por dentro (un racimo de nubecitas). [t] es la altura dentro de la capa (0 base, 1 cima).
    /// </summary>
    public static double Cumulus(double c, double t, double shape)
    {
        // La cima no llega al tope de la capa (si no, se ve cortada plana).
        double topEdge = c * 0.82 - t + (shape - 0.5) * 0.5;
        // Panza curva: baja en el centro de la mancha y sube hacia la orilla.
        // Así las nubes no comparten una base plana, que de lejos y a su
        // altura se ve como una línea recta.
        double baseEdge = t - 0.06 - (1L - c) * 0.4 - (0.5 - shape) * 0.3;
        // Huecos adentro: la nube es un racimo de nubecitas, no un bloque.
        double gaps = _smoothstep(0.42, 0.54, shape);
        return D.Clamp((double)(System.Math.Min(topEdge, baseEdge) * 6L), 0.0, 1.0) * _smoothstep(1.0, 0.9, t) * D.Clamp((double)(c * 5L), 0.0, 1.0) * gaps;
    }

    /// <summary>
    /// Cuánta nube hay en [q] (ya corrido por el viento) a la altura [h],
    /// sin las bolitas: lo barato, para sombras.
    /// </summary>
    public double CoverageAt(Vector3 q, double h)
    {
        double t = (h - Bottom) / (Top - Bottom);
        double c = Patch(q);
        return c * _smoothstep(c + 0.12, c - 0.08, t);
    }

    /// <summary>Hash 3D → [0, 1) sin senos (estable en GPU con números grandes).</summary>
    public static double Hash(double x, double y, double z)
    {
        double px = _fract(x * 0.1031);
        double py = _fract(y * 0.1031);
        double pz = _fract(z * 0.1031);
        double d = px * (pz + 31.32) + py * (py + 31.32) + pz * (px + 31.32);
        px += d;
        py += d;
        pz += d;
        return _fract((px + py) * pz);
    }

    /// <summary>Ruido de valor 3D suave en [0, 1].</summary>
    public static double Noise(Vector3 p)
    {
        double ix = System.Math.Floor((double)p.X);
        double iy = System.Math.Floor((double)p.Y);
        double iz = System.Math.Floor((double)p.Z);
        double fx = p.X - ix;
        double fy = p.Y - iy;
        double fz = p.Z - iz;
        fx = fx * fx * (3L - 2L * fx);
        fy = fy * fy * (3L - 2L * fy);
        fz = fz * fz * (3L - 2L * fz);
        double h(double a, double b, double c)
        {
            return Hash(ix + a, iy + b, iz + c);
        }
        double x00 = _mix(h(0.0, 0.0, 0.0), h(1.0, 0.0, 0.0), fx);
        double x10 = _mix(h(0.0, 1.0, 0.0), h(1.0, 1.0, 0.0), fx);
        double x01 = _mix(h(0.0, 0.0, 1.0), h(1.0, 0.0, 1.0), fx);
        double x11 = _mix(h(0.0, 1.0, 1.0), h(1.0, 1.0, 1.0), fx);
        return _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
    }

    /// <summary>Dos octavas (la cobertura).</summary>
    public static double Fbm2(Vector3 p)
    {
        return (Noise(p) * 0.65 + Noise((p * 2.03) + Vector3.All(17.1)) * 0.35);
    }

    /// <summary>Tres octavas (la forma de las bolitas).</summary>
    public static double Fbm3(Vector3 p)
    {
        return Noise(p) * 0.55 + Noise((p * 2.07) + Vector3.All(5.3)) * 0.3 + Noise((p * 4.11) + Vector3.All(11.7)) * 0.15;
    }

    public static double _fract(double x)
    {
        return x - System.Math.Floor((double)x);
    }

    public static double _mix(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static double _smoothstep(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}

/// <summary>
/// La capa alta de nubes (`clouds.md` §12): más rala, a la altura de los
/// titanes del cielo (~450 u), para que pasen entre nubes, unas arriba y
/// otras abajo. Cada mancha flota a su propia altura (base de [baseLow] a
/// [baseLow] + [baseSpan]) y es un domo de [thickness]; corre con el
/// viento [windScale] veces más rápido que la capa baja.
///
/// Es la misma cuenta que `HighDensity` de `shaders/clouds_raymarch.frag`.
/// </summary>
public partial class HighClouds
{
    /// <summary>Cobertura con el cielo de siempre (la baja en 0,45).</summary>
    public const double BaseCoverage = 0.42;
    /// <summary>Cáscara que la contiene (sobre el mar).</summary>
    public const double Bottom = 350.0;
    /// <summary>Cáscara que la contiene (sobre el mar).</summary>
    public const double Top = 600.0;
    /// <summary>La base más baja, cuánto puede subir cada mancha y lo alto del domo.</summary>
    public const double BaseLow = 360.0;
    /// <summary>La base más baja, cuánto puede subir cada mancha y lo alto del domo.</summary>
    public const double BaseSpan = 150.0;
    /// <summary>La base más baja, cuánto puede subir cada mancha y lo alto del domo.</summary>
    public const double Thickness = 80.0;
    /// <summary>Tamaño de las manchas y de las bolitas; cuánto más corre que la baja.</summary>
    public const double CoverageScale = 340.0;
    /// <summary>Tamaño de las manchas y de las bolitas; cuánto más corre que la baja.</summary>
    public const double ShapeScale = 40.0;
    /// <summary>Tamaño de las manchas y de las bolitas; cuánto más corre que la baja.</summary>
    public const double WindScale = 1.35;
    /// <summary>Corrimiento del ruido respecto de la capa baja (otras manchas).</summary>
    public static readonly Vector3 SeedShift = Vector3.Create(531.7, 211.3, 97.1);
    /// <summary>Siempre algo blanda (sin la octava fina del todo).</summary>
    public const double Lod = 0.5;
    public readonly double SeaRadius;
    /// <summary>Qué tanto del cielo cubre (0 = apagada).</summary>
    public readonly double Coverage;
    public readonly Vector3 _seed;

    public HighClouds(double seaRadius, double coverage = 0.42, Vector3 seedOffset = null)
    {
        this.SeaRadius = seaRadius;
        this.Coverage = coverage;
        this._seed = seedOffset;
    }

    /// <summary>
    /// La cobertura de la capa alta para la de la baja [low]: sigue al
    /// clima, la mitad de fuerte.
    /// </summary>
    public static double CoverageFor(double low)
    {
        return D.Clamp((double)(BaseCoverage + (low - 0.45) * 0.5), 0.25, 0.65);
    }

    public Vector3 _offset
    {
        get => (_seed ?? new Vector3(default(Vector3.CtorZero))) + SeedShift;
    }

    /// <summary>Densidad en [p] (mundo) al tiempo [time]: 0 aire limpio, 1 espesa.</summary>
    public double Density(Vector3 p, double time)
    {
        if (Coverage <= 0L)
        {
            return 0.0;
        }
        double h = p.Length - SeaRadius;
        if (h <= Bottom || h >= Top)
        {
            return 0.0;
        }
        var q = p + (CloudField.Wind * (time * WindScale)) + _offset;
        double c = Patch(q);
        if (c <= 0.01)
        {
            return 0.0;
        }
        double t = HeightIn(q, h);
        if (t <= 0L || t >= 1L)
        {
            return 0.0;
        }
        var s = q / ShapeScale;
        double shape = CloudField.Noise(s) * 0.55 + CloudField.Noise((s * 2.07) + Vector3.All(5.3)) * 0.3 + _mix(CloudField.Noise((s * 4.11) + Vector3.All(11.7)) * 0.15, 0.075, Lod);
        return Cumulus(c, t, shape, Lod);
    }

    /// <summary>
    /// Qué tan adentro de una mancha está [q] (ya corrido por el viento).
    /// Orilla de 0,1 (la baja, 0,2): con menos cobertura, si no, ninguna
    /// mancha llegaba a tener corazón (el ruido casi no pasa de 0,75).
    /// </summary>
    public double Patch(Vector3 q)
    {
        return _smoothstep(1L - Coverage, 1L - Coverage + 0.1, CloudField.Fbm2(q / CoverageScale));
    }

    /// <summary>
    /// Altura dentro del domo de su mancha (0 base, 1 tope) a [h] sobre el
    /// mar.
    /// </summary>
    public static double HeightIn(Vector3 q, double h)
    {
        double @base = BaseLow + BaseSpan * _smoothstep(0.3, 0.7, CloudField.Noise((q / 900.0) + Vector3.All(7.7)));
        return (h - @base) / Thickness;
    }

    /// <summary>El domo con orillas suavizadas por [lod] (como `Cumulus` del shader).</summary>
    public static double Cumulus(double c, double t, double shape, double lod)
    {
        double topEdge = c * 0.82 - t + (shape - 0.5) * 0.5;
        double baseEdge = t - 0.06 - (1L - c) * 0.4 - (0.5 - shape) * 0.3;
        double gaps = _smoothstep(0.42 - 0.12 * lod, 0.54 + 0.06 * lod, shape);
        return D.Clamp((double)(System.Math.Min(topEdge, baseEdge) * _mix(6.0, 2.0, lod)), 0.0, 1.0) * _smoothstep(1.0, 0.9, t) * D.Clamp((double)(c * 5L), 0.0, 1.0) * gaps;
    }

    public static double _mix(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static double _smoothstep(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}
