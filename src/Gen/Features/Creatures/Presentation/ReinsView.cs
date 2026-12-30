// Traducido de features/creatures/presentation/reins_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Las riendas en tus manos mientras la aguantas (`progreso_doma.md` §3):
/// dos cuerdas que cuelgan de cada mano al costado de la cabeza. Con el
/// agarre se tensan. Las mismas en primera y tercera persona.
/// </summary>
public partial class ReinsView
{
    public const long _segments = 10;
    /// <summary>Fibra clara, cuero y cuero negro (en luz lineal).</summary>
    public static readonly DartList<long> Colors = DartList<long>.Unmodifiable(new long[] { 0x8A6A2AL, 0x5A2A10L, 0x1C1512L });
    public PartBatch _batch;
    public bool _shown = false;

    public ReinsView(Scene scene)
    {
        var m = PartMesh.Tube();
        _batch = new PartBatch(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false), D.Also(new PhysicallyBasedMaterial(), o1_ =>
        {
            o1_.VertexColorWeight = 1.0;
            o1_.MetallicFactor = 0.0;
            o1_.RoughnessFactor = 0.9;
        }), shadow: false);
        scene.Add(_batch.Node);
    }

    public void Hide()
    {
        if (!_shown)
        {
            return;
        }
        _shown = false;
        var o2_ = _batch;
        o2_.Begin();
        o2_.End();
    }

    /// <summary>
    /// [level] 1–3; [hand] la mano 0 (izquierda) y la 1; [head] el centro de la cabeza y [side] hacia su derecha
    /// con su medio ancho; [taut] 0 flojas, 1 tensas.
    /// </summary>
    public void Show(long level, System.Func<long, Vector3> hand, Vector3 head, Vector3 side, Vector3 up, double taut, Vector3 eye)
    {
        if (level <= 0)
        {
            Hide();
            return;
        }
        _shown = true;
        long rgb = Colors[level - 1];
        _batch.Begin();
        for (long i = 0; i < 2; i++)
        {
            var from = hand(i);
            var to = head + (side * ((i == 0) ? -1.0 : 1.0));
            double d = from.DistanceTo(to);
            double sag = d * (0.16 * (1L - taut) + 0.01);
            Vector3 at(double t)
            {
                return from + ((to - from) * t) - (up * (4L * sag * t * (1L - t)));
            }
            double w = System.Math.Max(0.011, 0.0025 * from.DistanceTo(eye));
            var a = at(0.0);
            for (long k = 1; k <= _segments; k++)
            {
                var b = at((double)k / _segments);
                var over = (b - a) * 0.03;
                _batch.Stretch(a - over, b + over, w, rgb);
                a = b;
            }
        }
        _batch.End();
    }
}
