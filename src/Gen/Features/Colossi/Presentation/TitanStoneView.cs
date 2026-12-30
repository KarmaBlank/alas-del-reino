// Traducido de features/colossi/presentation/titan_stone_view.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Presentation;


/// <summary>
/// La piedra del lomo dibujada (`colosales.md` §11.2): un nodo con la
/// pose del titán y, adentro, el menhir y sus runas (2 dibujos), que
/// aparecen con fundido a ≤ [showReach] u del viajero. Las runas: azul
/// tenue salvaje, latiendo durante la calma, doradas domado.
/// </summary>
public partial class TitanStoneView
{
    public static readonly (VillageMesh Runes, VillageMesh Stone) _meshes = TitanStoneMesh.Build();
    public const double ShowReach = 1500.0;
    public const double _fadeTime = 0.8;
    public readonly ColossusKind Kind;
    public readonly Node Root = new Node(name: "piedra-lomo");
    public readonly Node _stone = new Node(name: "piedra-nodo");
    public double _fade = 0.0;
    public double _clock = 0.0;
    public double _glowK = 0.0;
    public readonly PhysicallyBasedMaterial _rock = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.02, 0.02, 0.02, 1.0);
        o1_.RoughnessFactor = 0.95;
    });
    public readonly PhysicallyBasedMaterial _glow = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(0.2, 0.3, 0.45, 1.0);
        o2_.VertexColorWeight = 0.0;
        o2_.RoughnessFactor = 0.5;
    });

    public TitanStoneView(ColossusKind kind)
    {
        this.Kind = kind;
        var r3_ = _meshes;
        var stone = r3_.Stone;
        var runes = r3_.Runes;
        _stone.Position = Kind.Stone;
        var o4_ = _stone;
        o4_.Add(D.Also(new Node(name: "piedra", mesh: new Mesh(_geo(stone), _rock)), o5_ =>
        {
            o5_.ShadowCastingMode = ShadowCastingMode.Off;
            o5_.Layers = RenderLayers.Clouds;
        }));
        o4_.Add(D.Also(new Node(name: "runas", mesh: new Mesh(_geo(runes), _glow)), o6_ =>
        {
            o6_.ShadowCastingMode = ShadowCastingMode.Off;
            o6_.Layers = RenderLayers.Clouds;
        }));
        o4_.Scale = Vector3.All(0.001);
        o4_.Visible = false;
        Root.Add(_stone);
    }

    public static MeshGeometry _geo(VillageMesh m)
    {
        return MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
    }

    /// <summary>
    /// Cada cuadro: sigue la [pose], funde por la distancia del viajero
    /// [me] y pinta las runas ([calm]: 0–1 de la calma, o null).
    /// </summary>
    public void Update(double dt, ColossusPose pose, Vector3 me, bool tamed, double? calm = default)
    {
        _clock += dt;
        Root.LocalTransform = Matrix4.Columns(Vector4.Create(pose.Right.X, pose.Right.Y, pose.Right.Z, 0.0), Vector4.Create(pose.Up.X, pose.Up.Y, pose.Up.Z, 0.0), Vector4.Create(pose.Forward.X, pose.Forward.Y, pose.Forward.Z, 0.0), Vector4.Create(pose.Origin.X, pose.Origin.Y, pose.Origin.Z, 1.0));
        double d = pose.ToWorld(Kind.Stone).DistanceTo(me);
        double step = dt / _fadeTime;
        _fade = D.Clamp((double)(_fade + ((d < ShowReach) ? step : -step)), 0.0, 1.0);
        double k = _fade * _fade * (3L - 2L * _fade);
        var o7_ = _stone;
        o7_.Visible = k > 0.001;
        o7_.Scale = Vector3.All(System.Math.Max(k, 0.001));
        if (!_stone.Visible)
        {
            return;
        }
        // Dorado domado; durante la calma late y va de azul a dorado.
        double want = tamed ? 1.0 : (calm ?? 0.0) * 0.8;
        _glowK += (want - _glowK) * (1L - System.Math.Exp((-3L) * dt));
        double pulse = (calm is not null) ? (double)(0.35 * (0.5 + 0.5 * System.Math.Sin(_clock * 6L))) : (double)(0L);
        var blue = Vector3.Create(0.12, 0.3, 0.55);
        var gold = Vector3.Create(1.3, 0.9, 0.35);
        var c = (blue * (1L - _glowK)) + (gold * _glowK);
        double e = 1L + pulse;
        _glow.EmissiveFactor = Vector4.Create(c.X * e, c.Y * e, c.Z * e, 1.0);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t8_) t8_.Remove(Root);
    }
}
