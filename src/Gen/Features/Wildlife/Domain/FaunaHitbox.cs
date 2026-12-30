// Traducido de features/wildlife/domain/fauna_hitbox.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// La caja de golpe de un animal con cuerpo de esqueleto
/// (`fauna_por_planeta.md` §6, F3a): sale del torso y las patas reales,
/// tal como se dibujan (el cuello levantado, la pata en el aire, echado o
/// muerto), no del dibujo simple (`AnimalHitbox`). Dueño, 2026-12-13:
/// «las flechas no les pegan a ciertos animales».
/// </summary>
public static partial class FaunaHitbox
{
    /// <summary>Margen sobre el volumen dibujado: la flecha que roza, pega.</summary>
    public const double Slack = 1.15;
    /// <summary>
    /// Radio mínimo de una pata (× largo de pata): las cañas finas también
    /// son blanco.
    /// </summary>
    public const double MinLeg = 0.12;

    /// <summary>
    /// Las esferas (centro, radio) en el mundo. [frames]: los marcos de las
    /// articulaciones del cuadro dibujado (12 por articulación, el origen
    /// primero); null: los del último paso de [body].
    /// </summary>
    public static DartList<(Vector3, double)> Of(CreatureBody body, DartList<double> frames = null)
    {
        var f = frames ?? body.Frames;
        Vector3 at(long j)
        {
            return Vector3.Create(f[j * 12], f[j * 12 + 1], f[j * 12 + 2]);
        }
        DartList<(Vector3, double)> @out = new DartList<(Vector3, double)>();
        var joints = body.Joints;
        double[] radii = body.Spine.Radii;
        // Torso y cuello: una esfera por eslabón y otra entre cada par.
        long prev = -1;
        long i = -1;
        for (long j = 0; j < joints.Length; j++)
        {
            if (joints[j].Kind != JointKind.Spine)
            {
                continue;
            }
            i++;
            double r = (i == 0) ? body.HeadRadius : radii[System.Math.Min(i, radii.Length - 1)];
            var p = at(j);
            if (prev >= 0)
            {
                var q = at(prev);
                double rq = (((Vector3, double))(object)@out.Last).Item2 / Slack;
                @out.Add(((p + q) * 0.5, (r + rq) * 0.5 * Slack));
            }
            @out.Add((p, r * Slack));
            prev = j;
        }
        // Patas: cada hueso, de su articulación a la siguiente (o al pie).
        double legR = System.Math.Max(body.Genome.LegRadius * 1.3, body.Genome.LegLength * MinLeg * 0.5);
        for (long l = 0; l < body.Feet.Length; l++)
        {
            var bones = D.Build(new DartList<long>(), l1_ =>
            {
                for (long j = 0; j < joints.Length; j++)
                {
                    if ((joints[j].Chain == l) && ((joints[j].Kind == JointKind.Thigh) || (joints[j].Kind == JointKind.Shin) || (joints[j].Kind == JointKind.Cannon)))
                    {
                        l1_.Add(j);
                    }
                }
            });
            for (long k = 0; k < bones.Length; k++)
            {
                var a = at(bones[k]);
                Vector3 b = (k + 1 < bones.Length) ? at(bones[k + 1]) : body.Feet[l].Planted.Clone();
                foreach (double t in DartList<double>.Unmodifiable(new double[] { 0.25, 0.75 }))
                {
                    @out.Add((a + ((b - a) * t), legR * Slack));
                }
            }
        }
        return @out;
    }

    /// <summary>Distancia de [p] a la superficie más cercana (negativa: adentro).</summary>
    public static double Distance(DartList<(Vector3, double)> spheres, Vector3 p)
    {
        double best = DartDouble.Infinity;
        foreach (var it2_ in spheres)
        {
            var c = it2_.Item1;
            double r = it2_.Item2;
            best = System.Math.Min(best, c.DistanceTo(p) - r);
        }
        return best;
    }
}
