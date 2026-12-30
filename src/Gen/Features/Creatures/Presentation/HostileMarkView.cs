// Traducido de features/creatures/presentation/hostile_mark_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Las marcas de las que te pueden atacar (`criaturas.md` §5.2.3): un
/// rombo facetado chico sobre la cabeza, sin sombra, que gira despacio.
/// Un solo draw instanciado, hasta [HostileMark.maxShown].
/// </summary>
public partial class HostileMarkView
{
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public static readonly Vector3 _y = Vector3.Create(0.0, 1.0, 0.0);
    public InstancedMesh _mesh;
    public Node Root;
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Quaternion _q = Quaternion.Identity();
    public readonly Quaternion _turn = Quaternion.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));
    public double _spin = 0.0;

    public HostileMarkView()
    {
        _mesh = new InstancedMesh(geometry: new SphereGeometry(radius: 1.0, segments: 4L, rings: 2L), material: D.Also(new UnlitMaterial(), o1_ =>
        {
            o1_.AlphaMode = AlphaMode.Blend;
            o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        for (long i = 0; i < HostileMark.MaxShown; i++)
        {
            _mesh.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
        }
        var o2_ = new Node(name: "marcas-hostiles");
        o2_.AddComponent(new InstancedMeshComponent(_mesh));
        o2_.ShadowCastingMode = ShadowCastingMode.Off;
        o2_.Layers = RenderLayers.Clouds;
        o2_.Visible = false;
        Root = o2_;
    }

    /// <summary>
    /// Dibuja [marks] (cabeza, arriba, tamaño de la criatura y cuánto se
    /// ve), las más cercanas primero.
    /// </summary>
    public void Update(double dt, DartList<(double Alpha, Vector3 Head, double Size, Vector3 Up)> marks)
    {
        _spin += dt * 0.8;
        long k = 0;
        var (r, g, b) = HostileMark.Color;
        foreach ((double Alpha, Vector3 Head, double Size, Vector3 Up) mk in marks)
        {
            if (k >= HostileMark.MaxShown)
            {
                break;
            }
            if (mk.Alpha < 0.01)
            {
                continue;
            }
            double s = HostileMark.Side(mk.Size);
            double bob = System.Math.Sin(_spin * 2.2 + k) * s * 0.25;
            var at = mk.Head + (mk.Up * (HostileMark.Lift(mk.Size) + bob));
            // Su Y local al arriba del planeta, girando despacio sobre él;
            // alargado en vertical (rombo).
            _turn.SetAxisAngle(_y, _spin);
            var o3_ = _q;
            o3_.SetFromTwoVectors(_y, mk.Up);
            o3_.SetFrom(_q * _turn);
            _m.SetFromTranslationRotationScale(at, _q, Vector3.Create(s, s * 1.6, s));
            _mesh.SetInstanceTransform(k, _m);
            _c.SetValues(r, g, b, HostileMark.Opacity * mk.Alpha);
            _mesh.SetInstanceColor(k, _c);
            k++;
        }
        for (long i = k; i < HostileMark.MaxShown; i++)
        {
            _mesh.SetInstanceTransform(i, _zero);
        }
        Root.Visible = k > 0;
    }
}
