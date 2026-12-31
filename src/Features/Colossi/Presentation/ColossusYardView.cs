#nullable disable
using Worldloom.Features.Colossi.Data;
using Worldloom.Features.Colossi.Domain;
using Worldloom.Features.Villages.Data;
using M = System.Math;
namespace Worldloom.Features.Colossi.Presentation;

/// <summary>
/// El claro del lomo en escena (`colosales.md` §10.5). Va con la pose del titán;
/// todo sale del piso al acercarse y se hunde al alejarse.
/// </summary>
public sealed class ColossusYardView
{
    /// <summary>Desde dónde se ven el piso, el monte y el pasto (u).</summary>
    const double GroundReach = 1400, WoodReach = 900, GrassReach = 230, Fade = 0.8;
    static readonly PreprocessedMaterial Skin = new("pueblo");

    public readonly Node Root = new(name: "claro-lomo");
    readonly Node _ground = new(name: "claro-piso"), _wood = new(name: "claro-monte"), _grass = new(name: "claro-pasto");
    readonly double[] _shown = new double[3];

    public ColossusYardView(ColossusKind kind, ColossusYard yard)
    {
        foreach (var n in new[] { _ground, _wood, _grass })
        {
            n.Position = Vector3.Create(0, kind.PlazaY * kind.Scale + ColossusCollider.Skin, 0);
            n.Visible = false;
            Root.Add(n);
        }
        _ground.Add(Plain(yard.Ground, false));
        if (yard.Built.Indices.Length > 0) _wood.Add(Plain(yard.Built, true));
        foreach (var k in yard.Kinds)
        {
            if (k.Copies.Length == 0 || k.Mesh.Indices.Length == 0) continue;
            var many = new InstancedMesh(Geo(k.Mesh), Skin);
            for (var i = 0; i < k.Copies.Length; i += YardKind.Stride)
            {
                float c = System.MathF.Cos(k.Copies[i + 3]) * k.Copies[i + 4], s = System.MathF.Sin(k.Copies[i + 3]) * k.Copies[i + 4];
                var m = Matrix4.Identity();
                var t = m.Storage;
                t[0] = c; t[2] = s; t[5] = k.Copies[i + 4]; t[8] = -s; t[10] = c;
                t[12] = k.Copies[i]; t[13] = k.Copies[i + 1]; t[14] = k.Copies[i + 2];
                many.AddInstance(m, color: Vector4.Create(k.Copies[i + 5], k.Copies[i + 6], k.Copies[i + 7], 1));
            }
            var node = new Node(name: "claro-copias");
            node.AddComponent(new InstancedMeshComponent(many));
            node.ShadowCastingMode = k.Shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            node.Layers = RenderLayers.Clouds;
            (k.Near ? _grass : _wood).Add(node);
        }
    }

    static MeshGeometry Geo(VillageMesh m) =>
        MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));

    static Node Plain(VillageMesh m, bool shadow) => new(name: "claro-malla", mesh: new Mesh(Geo(m), Skin))
    {
        ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off,
        Layers = RenderLayers.Clouds,
    };

    public static bool Wanted(double distance) => distance < GroundReach;

    public void Update(double dt, ColossusPose pose, Vector3 camera)
    {
        var m = Matrix4.Identity();
        m.SetColumn(0L, Vector4.Create(pose.Right.X, pose.Right.Y, pose.Right.Z, 0.0));
        m.SetColumn(1L, Vector4.Create(pose.Up.X, pose.Up.Y, pose.Up.Z, 0.0));
        m.SetColumn(2L, Vector4.Create(pose.Forward.X, pose.Forward.Y, pose.Forward.Z, 0.0));
        m.SetColumn(3L, Vector4.Create(pose.Origin.X, pose.Origin.Y, pose.Origin.Z, 1.0));
        Root.LocalTransform = m;
        var d = pose.ToWorld(_ground.Position).DistanceTo(camera);
        Step(0, _ground, d < GroundReach);
        Step(1, _wood, d < WoodReach);
        Step(2, _grass, d < GrassReach);
        void Step(int i, Node n, bool on)
        {
            _shown[i] = M.Clamp(_shown[i] + (on ? dt : -dt) / Fade, 0, 1);
            var k = _shown[i] * _shown[i] * (3 - 2 * _shown[i]);
            n.Visible = k > 0.002;
            n.Scale = Vector3.Create(1, M.Max(k, 0.002), 1);
        }
    }

    public void Dispose() => Root.Parent?.Remove(Root);
}
