#nullable disable
using Worldloom.Features.Villages.Data;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>
/// La gente en la placa (`aldeas_y_liga.md` §18.2): un dibujo por raza y
/// vestuario. Aquí va dónde está cada uno, su fase y qué hace; el resto del
/// movimiento es de `gente.gdshader`.
/// </summary>
public sealed class FolkCrowd(Node root, FolkRoster roster)
{
    sealed class Group
    {
        public FolkForm Form;
        public FolkDress Dress;
        public InstancedMesh Mesh;
        public FolkSkin Skin;
        public int Count;
    }
    sealed class One
    {
        public Group Of;
        public int Slot;
        public float Size;
        public readonly float[] Own = new float[8];
    }

    readonly Dictionary<(FolkForm, FolkDress), Group> _groups = [];
    readonly List<One> _all = [];
    readonly Matrix4 _at = new(default(Matrix4.CtorZero));

    public void Clear()
    {
        foreach (var g in _groups.Values) { g.Count = 0; g.Mesh?.ClearInstances(); }
        _all.Clear();
    }

    /// <summary>Suma a [id], de la raza [folk], con ropa [tint] (0xRRGGBB). Devuelve su lugar.</summary>
    public int Add(long folk, string id, bool sage, long tint)
    {
        var form = FolkForm.Of(roster, folk);
        var dress = FolkForm.DressOf(id, sage);
        if (!_groups.TryGetValue((form, dress), out var g)) _groups[(form, dress)] = g = new Group { Form = form, Dress = dress };
        var luck = FolkForm.Stable(id);
        var one = new One { Of = g, Slot = g.Count++, Size = 0.94f + 0.12f * (luck % 97 / 96f) };
        for (var i = 0; i < 3; i++) one.Own[i] = (float)System.Math.Pow((tint >> 16 - 8 * i & 255) / 255.0, 2.2);
        one.Own[6] = 0.65f + 0.7f * (luck % 53 / 52f);
        one.Own[7] = luck % 61 / 60f * 6.28f;
        _all.Add(one);
        if (g.Mesh != null) Fill(g); else TryMake(g);
        return _all.Count - 1;
    }

    static void Fill(Group g) { while (g.Mesh.InstanceCount < g.Count) g.Mesh.AddInstance(new Matrix4(default(Matrix4.CtorZero))); }

    void TryMake(Group g)
    {
        if (FolkSkin.Ready(g.Form, g.Dress) is not { } s) return;
        var m = s.Mesh;
        var look = new PreprocessedMaterial("gente");
        look.Parameters.SetVec4("joints", Vector4.Create(s.ShoulderY, s.ShoulderX, s.ElbowY, s.HipY));
        look.Parameters.SetVec4("joints2", Vector4.Create(s.KneeY, s.NeckY, 0, 0));
        g.Skin = s;
        g.Mesh = new InstancedMesh(MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), look);
        var node = new Node(name: "gente") { ShadowCastingMode = ShadowCastingMode.On, Layers = RenderLayers.Clouds };
        node.AddComponent(new InstancedMeshComponent(g.Mesh));
        root.Add(node);
        Fill(g);
    }

    /// <summary>Si su cuerpo ya se armó (se arma en otro hilo).</summary>
    public bool Ready(int i)
    {
        var g = _all[i].Of;
        if (g.Mesh == null) TryMake(g);
        return g.Mesh != null;
    }

    /// <summary>Cuánto avanza la fase por segundo para que el pie no patine a [speed] u/s con esa escala.</summary>
    public double Pace(int i, double speed, double scale) =>
        _all[i].Of.Skin is { } s ? System.Math.Clamp(speed * System.Math.PI / (2 * s.HipY * scale * _all[i].Size * 0.523), 3, 16) : 8;

    /// <summary>Su mano derecha en el marco del cuerpo y cuánto se alzó el antebrazo: lo mismo que mueve la placa.</summary>
    public (double X, double Y, double Z, double Raise) Hand(int i)
    {
        var o = _all[i];
        if (o.Of.Skin is not { } s) return (0.044, 0.09, 0.012, 0.3);
        double phase = o.Own[3], walk = o.Own[4], work = o.Own[5], beat = System.Math.Sin(phase + o.Own[7]);
        double e = 0.14 + 0.4 * walk + work * (0.7 + 0.35 * beat), a = System.Math.Sin(phase) * walk * 0.6 + 0.03 * beat * (1 - walk) + work * (0.55 + 0.45 * beat);
        double y = s.ElbowY - s.ShoulderY - s.Forearm * System.Math.Cos(e), z = s.Forearm * System.Math.Sin(e);
        return (s.ShoulderX * o.Size, (s.ShoulderY + y * System.Math.Cos(a) + z * System.Math.Sin(a)) * o.Size, (z * System.Math.Cos(a) - y * System.Math.Sin(a)) * o.Size, e + a);
    }

    /// <summary>Lo pone en [at] (derecha, arriba y frente parejos), con su fase y qué hace.</summary>
    public void Set(int i, Matrix4 at, double phase, bool walks, bool works, double dt)
    {
        var o = _all[i];
        if (o.Of.Mesh == null) return;
        _at.SetFrom(at);
        for (var k = 0; k < 11; k++) _at.Storage[k] *= o.Size;
        var ease = (float)(1 - System.Math.Exp(-7 * dt));
        o.Own[3] = (float)(phase % (System.Math.PI * 200));
        o.Own[4] += ((walks ? 1 : 0) - o.Own[4]) * ease;
        o.Own[5] += ((works ? 1 : 0) - o.Own[5]) * ease;
        o.Of.Mesh.Instances[o.Slot].SetFrom(_at);
        o.Of.Mesh.SetInstanceAttributes(o.Slot, o.Own);
    }
}
