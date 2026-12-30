// Traducido de features/wildlife/domain/animal_hitbox.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// El volumen de un animal para las flechas (`combate.md` §5.0, dueño
/// 2026-12-13: «las flechas no les pegan a ciertos animales»). Sale de las
/// piezas del rig (`AnimalRig.parts`), así cubre lo que se ve: el torso
/// en esferas a lo largo y la cabeza. Antes era una esfera de medio largo
/// a 0,3 largos del suelo: al ciervo y al uro no les tocaba la grupa ni
/// el pecho, y los animales de caza ni siquiera eran blanco.
/// </summary>
public static partial class AnimalHitbox
{
    /// <summary>Piezas más chicas que esto (× largo) no cuentan: orejas, cuernos.</summary>
    public const double MinPart = 0.05;
    /// <summary>Las esferas en el marco del animal, × largo: (x, y, z, radio).</summary>
    [System.ThreadStatic] static DartMap<AnimalKind, DartList<(double, double, double, double)>> _localOwn; [System.ThreadStatic] static bool _localHas;
    public static DartMap<AnimalKind, DartList<(double, double, double, double)>> _local
    {
        get { if (!_localHas) { _localOwn = new DartMap<AnimalKind, DartList<(double, double, double, double)>>(); _localHas = true; } return _localOwn; }
        set { _localOwn = value; _localHas = true; }
    }

    public static DartList<(double, double, double, double)> Local(AnimalKind k)
    {
        return (_local[k] ??= _build(k));
    }

    public static DartList<(double, double, double, double)> _build(AnimalKind k)
    {
        DartList<(double, double, double, double)> @out = new DartList<(double, double, double, double)>();
        foreach (var p in AnimalRig.Parts[k])
        {
            if ((p.Role != PartRole.Body) && (p.Role != PartRole.Head))
            {
                continue;
            }
            double big = System.Math.Max(p.Rx, System.Math.Max(p.Ry, p.Rz));
            if (big < MinPart)
            {
                continue;
            }
            double x = p.Px + p.Ox;
            double y = p.Py + p.Oy;
            double z = p.Pz + p.Oz;
            // Lo largo (de adelante atrás o de arriba abajo, como un cuello), en
            // esferas del grueso de lo corto.
            bool alongY = p.Ry > p.Rz;
            double @long = alongY ? p.Ry : p.Rz;
            double thick = alongY ? System.Math.Max(p.Rx, p.Rz) : System.Math.Max(p.Rx, p.Ry);
            if (@long <= thick * 1.2)
            {
                @out.Add((x, y, z, big));
                continue;
            }
            // Separadas ≤ 0,6 del grueso: entre dos, el borde baja < 5 %.
            double span = @long - thick;
            long n = D.Clamp(D.Ceil(((2L * span) / (0.6 * thick))), 1L, 7L) + 1;
            for (long i = 0; i < n; i++)
            {
                double t = (-1L) + ((double)(2 * i) / (n - 1));
                @out.Add(alongY ? (x, y + span * t, z, thick) : (x, y, z + span * t, thick));
            }
        }
        return @out;
    }

    /// <summary>
    /// Las esferas en el mundo de un animal [def] de largo [len] (u), con
    /// los pies en [feet] y mirando a [heading] (el cangrejo camina de lado,
    /// como se dibuja).
    /// </summary>
    public static DartList<(Vector3, double)> Spheres(AnimalDef def, double len, Vector3 feet, Vector3 heading)
    {
        var up = feet.Normalized();
        var fwd = heading - (up * heading.Dot(up));
        if (fwd.Length2 < 1e-10)
        {
            fwd = up.Cross(Vector3.Create(up.Y, -up.X, 0.3));
        }
        fwd.Normalize();
        if (def.Kind == AnimalKind.Crab)
        {
            var o1_ = up.Cross(fwd);
            o1_.Normalize();
            fwd = o1_;
        }
        var right = up.Cross(fwd);
        right.Normalize();
        return D.Build(new DartList<(Vector3, double)>(), l2_ =>
        {
            foreach (var it3_ in Local(def.Kind))
            {
                double x = it3_.Item1;
                double y = it3_.Item2;
                double z = it3_.Item3;
                double r = it3_.Item4;
                l2_.Add((feet + (right * (x * len)) + (up * (y * len)) + (fwd * (z * len)), r * len));
            }
        });
    }
}
