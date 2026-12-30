// Traducido de features/map/presentation/mark_beams.dart.
#nullable disable
namespace Worldloom.Features.Map.Presentation;


/// <summary>
/// Los haces de luz de las marcas (`mapa_y_marcas.md` §5.2): una columna
/// vertical del color del ícono (el material de los santuarios), que se
/// afina con la distancia para verse como una línea y se apaga al llegar.
/// </summary>
public partial class MarkBeams
{
    /// <summary>Alto del haz (u).</summary>
    public const double Height = 300.0;
    /// <summary>A esta distancia se empieza a apagar; a [_gone], ya no está.</summary>
    public const double _near = 40.0;
    /// <summary>A esta distancia se empieza a apagar; a [_gone], ya no está.</summary>
    public const double _gone = 15.0;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly DartMap<MarkIcon, PreprocessedMaterial> _mats = new DartMap<MarkIcon, PreprocessedMaterial>();
    public readonly DartMap<long, Node> _nodes = new DartMap<long, Node>();
    public Geometry _cylinder;

    public MarkBeams(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        foreach (var icon in MarkIcon.Values)
        {
            MaterialRegistryLib.LoadFmatMaterial("assets/materials/beam.fmat").Then((PreprocessedMaterial m) =>
            {
                long c = icon.Rgb;
                m.Parameters.SetVec4("tint", Vector4.Create((double)((D.Shr(c, 16)) & 0xFF) / 255, (double)((D.Shr(c, 8)) & 0xFF) / 255, (double)(c & 0xFF) / 255, 0.55));
                _mats[icon] = m;
            });
        }
    }

    /// <summary>
    /// Ancho (radio, u) para que se vea como una línea a cualquier
    /// distancia.
    /// </summary>
    public static double WidthAt(double distance)
    {
        return System.Math.Max(1.5, 0.004 * distance);
    }

    /// <summary>Cada cuadro: los haces de [marks] con `beam`, vistos desde [camera].</summary>
    public void Update(DartList<MapMark> marks, Vector3 camera, double time, System.Func<Vector3, double> surface)
    {
        foreach (var m in _mats.Values)
        {
            var o1_ = m.Parameters;
            o1_.SetFloat("time", time);
            o1_.SetVec3("camera", camera);
        }
        var want = new DartSet<long>();
        foreach (var mark in marks)
        {
            if (!mark.Beam)
            {
                continue;
            }
            var mat = _mats[mark.Icon];
            if (mat is null)
            {
                continue;
            }
            want.Add(mark.Id);
            var node = _nodes.PutIfAbsent(mark.Id, () =>
            {
                var n = new Node(name: "haz-marca", mesh: new Mesh((_cylinder ??= new CylinderGeometry(bottomRadius: 1.0, topRadius: 1.0, height: 1.0, radialSegments: 12L, bottomCap: false, topCap: false)), mat));
                n.ShadowCastingMode = ShadowCastingMode.Off;
                Scene.Add(n);
                return n;
            });
            var up = mark.Dir;
            var @base = up * surface(up);
            double d = (@base - camera).Length;
            // Al llegar se afina hasta desaparecer (no encandila).
            double t = D.Clamp((double)((d - _gone) / (_near - _gone)), 0.0, 1.0);
            double w = WidthAt(d) * t * t * (3L - 2L * t);
            node.Visible = w > 0.01;
            node.Position = @base + (up * (Height / 2L));
            node.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
            node.Scale = Vector3.Create(w, Height, w);
        }
        var gone = _nodes.Keys.Where((long id) => !want.Contains(id)).ToList();
        foreach (long id in gone)
        {
            Scene.Remove(_nodes.Remove(id));
        }
    }

    public void Dispose()
    {
        foreach (var n in _nodes.Values)
        {
            Scene.Remove(n);
        }
        _nodes.Clear();
    }
}
