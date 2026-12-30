#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;
using Node = Worldloom.Motor.Node;
using Material = Worldloom.Motor.Material;

/// <summary>
/// Muchas copias de una malla en un dibujo. Las que se recortan una por una
/// se vuelven a elegir solo cuando la cámara se movió o giró lo suficiente:
/// se eligen con holgura, así entre medio no falta ninguna. Las sombras van
/// aparte, con lo que está cerca hacia todos lados.
/// </summary>
public sealed class Copias : System.IDisposable
{
    const float ShadowReach = 235, ShadowStep = 12;
    const float Slack = 5, SlackAngle = 0.07f, Turn = 0.05f, Step = 4;

    readonly InstancedMeshComponent _c;
    readonly InstancedMesh _m;
    readonly Rid _multi, _inst;
    Rid _shadeMulti, _shadeInst;
    long _revision = -1, _place = -1;
    int _room, _shadeRoom, _layers = -1, _count = -1;
    bool _shown = true;
    RS.ShadowCastingSetting _cast = (RS.ShadowCastingSetting)(-1);
    float[] _buffer, _shade, _spheres;
    InstanceRange _range;
    Vector3 _rangeEye;
    Vector3 _cutAt = Vector3.Inf, _cutLook, _shadeAt = Vector3.Inf;
    long _occluder = -1;
    bool _mirrored;

    /// <summary>Lo que se contó en el cuadro.</summary>
    public static long Drawn, Moved;

    public Copias(InstancedMeshComponent c, Rid scenario)
    {
        (_c, _m) = (c, c.InstancedMesh);
        (_multi, _inst) = Make(scenario);
        Freeze(_multi);
    }

    (Rid, Rid) Make(Rid scenario)
    {
        var multi = RS.MultimeshCreate();
        RS.MultimeshSetMesh(multi, Malla.Of(_m.Geometry).Rid);
        var i = RS.InstanceCreate2(multi, scenario);
        RS.InstanceGeometrySetMaterialOverride(i, Acabado.Of(_m.Material).Rid);
        return (multi, i);
    }

    static void Freeze(Rid multi) => RS.MultimeshSetCustomAabb(multi, new Aabb(Vector3.One * -1e5f, Vector3.One * 2e5f));

    static void Put(Rid multi, ref int room, float[] buffer, int count)
    {
        const int f = InstancePack.Floats;
        // Sin copias también se pide lugar: Godot no dibuja bien un grupo sin nada.
        if (room == 0 || count > room || count < room / 4 && room > 4)
        {
            room = System.Math.Max(count + count / 4, 4);
            RS.MultimeshAllocateData(multi, room, RS.MultimeshTransformFormat.Transform3D, true, true);
        }
        if (count > 0)
        {
            Moved += count;
            if (buffer.Length < room * f) System.Array.Resize(ref buffer, room * f);
            RS.MultimeshSetBuffer(multi, System.MemoryExtensions.AsSpan(buffer, 0, room * f));
        }
        RS.MultimeshSetVisibleInstances(multi, count);
    }

    int Full => _m.Material is PreprocessedMaterial p ? p.Info.FullRow : 0;

    void Write(int i, float[] to, int at)
    {
        const int f = InstancePack.Floats;
        var own = _m.Attributes is { } a ? System.MemoryExtensions.AsSpan(a, i * _m.Material.InstanceFloats, _m.Material.InstanceFloats) : default;
        var color = _m.Colors is { } c ? System.MemoryExtensions.AsSpan(c, i * 4, 4) : default;
        InstancePack.Write(_m.Instances[i].Storage, color, own, Full, System.MemoryExtensions.AsSpan(to, at * f, f));
    }

    /// <summary>La esfera de cada copia: centro y radio.</summary>
    void Measure()
    {
        var n = (int)_m.InstanceCount;
        if (_spheres == null || _spheres.Length < n * 4) _spheres = new float[n * 5];
        var b = _m.Geometry.LocalBounds;
        Vector3 mid = default;
        float r = 1e6f;
        if (b != null) { var box = Mates.Box(b); mid = box.GetCenter(); r = box.Size.Length() / 2; }
        for (var i = 0; i < n; i++)
        {
            var s = _m.Instances[i].Storage;
            _spheres[i * 4] = s[0] * mid.X + s[4] * mid.Y + s[8] * mid.Z + s[12];
            _spheres[i * 4 + 1] = s[1] * mid.X + s[5] * mid.Y + s[9] * mid.Z + s[13];
            _spheres[i * 4 + 2] = s[2] * mid.X + s[6] * mid.Y + s[10] * mid.Z + s[14];
            float L(int c) => s[c] * s[c] + s[c + 1] * s[c + 1] + s[c + 2] * s[c + 2];
            _spheres[i * 4 + 3] = r * System.MathF.Sqrt(System.Math.Max(L(0), System.Math.Max(L(4), L(8))));
        }
    }

    public void Update(Vista eye)
    {
        var node = _c.Node;
        var shown = _c.Enabled && Dibujante.ShownInTree(node);
        if (shown != _shown)
        {
            _shown = shown;
            RS.InstanceSetVisible(_inst, shown);
            if (_shadeInst.IsValid) RS.InstanceSetVisible(_shadeInst, shown);
        }
        if (!shown) return;
        if (node.WorldTransformVersion != _place)
        {
            _place = node.WorldTransformVersion;
            var t = Mates.At(node.GlobalTransform);
            RS.InstanceSetTransform(_inst, t);
            if (_shadeInst.IsValid) RS.InstanceSetTransform(_shadeInst, t);
            _cutAt = _shadeAt = Vector3.Inf;
        }
        if ((int)node.Layers != _layers) RS.InstanceSetLayerMask(_inst, (uint)(_layers = (int)node.Layers) & 0xFFFFF);
        Acabado.Of(_m.Material);
        var cut = _m.CullInstances;
        var casts = node.ShadowCastingMode;
        // Lo recortado no hace sombra desde aquí: para eso está el otro dibujo.
        var cast = cut ? RS.ShadowCastingSetting.Off : (RS.ShadowCastingSetting)casts.Index;
        if (cast != _cast) RS.InstanceGeometrySetCastShadowsSetting(_inst, _cast = cast);
        if (cut && casts == ShadowCastingMode.ShadowsOnly && _shown) RS.InstanceSetVisible(_inst, false);
        PutRange();

        var planes = eye.Planes;
        var n = _c.WriteVisible(planes, ref _buffer, out var same);
        if (n >= 0)
        {
            if (!same || n != _count || _room == 0) Put(_multi, ref _room, _buffer, _count = n);
            Drawn += n;
            return;
        }
        var fresh = _revision != _m.Revision;
        if (fresh && Sonda.On)
        {
            var neg = 0;
            foreach (var i in _m.Instances) if (i.Determinant() < 0) neg++;
            if (neg > 0 && _m.InstanceCount > 0) Sonda.Say($"espejadas {neg}/{_m.InstanceCount} {(_m.Material as PreprocessedMaterial)?.Shader ?? _m.Material.GetType().Name} {(_m.Material.DoubleSided ? "dos lados" : "")}");
        }
        if (fresh) { _m.Fit(); _revision = _m.Revision; _cutAt = _shadeAt = Vector3.Inf; }
        var all = (int)_m.InstanceCount;
        if (!cut)
        {
            if (fresh)
            {
                Need(ref _buffer, all);
                for (var i = 0; i < all; i++) Write(i, _buffer, i);
                Put(_multi, ref _room, _buffer, _count = all);
            }
            Drawn += all;
            return;
        }
        if (fresh) Measure();
        // Todo se compara en el lugar del nodo.
        var to = Mates.At(node.GlobalTransform).AffineInverse();
        var at = to * eye.Position;
        // Lo que tapa una loma igual puede verse en el agua.
        var occluder = eye.Mirrored ? null : eye.Occluder;
        var hides = occluder?.Version ?? -1;
        if (at.DistanceTo(_cutAt) > Step || eye.Mirrored != _mirrored || eye.Look.Dot(_cutLook) < System.MathF.Cos(Turn) || hides != _occluder && Engine.GetFramesDrawn() % 8 == GetHashCode() % 8)
        {
            (_cutAt, _cutLook, _occluder) = (at, eye.Look, hides);
            _mirrored = eye.Mirrored;
            Need(ref _buffer, all);
            var place = Mates.At(node.GlobalTransform);
            float min = 0, max = float.PositiveInfinity;
            if (_m.Range is { } g) (min, max) = ((float)g.Min, (float)g.Max);
            var eyeAt = _m.Range != null ? to * Mates.V(_m.Range.Eye) : at;
            _count = 0;
            for (var i = 0; i < all; i++)
            {
                var c = new Vector3(_spheres[i * 4], _spheres[i * 4 + 1], _spheres[i * 4 + 2]);
                var r = _spheres[i * 4 + 3];
                var far = c.DistanceTo(eyeAt);
                if (far > max + Step * 2 + r || far < min - Step * 2 - r) continue;
                var w = place * c;
                if (!eye.Sees(w, r + Slack + SlackAngle * far)) continue;
                if (occluder != null && occluder.Hides(w.X - r, w.Y - r, w.Z - r, w.X + r, w.Y + r, w.Z + r)) continue;
                Write(i, _buffer, _count++);
            }
            Put(_multi, ref _room, _buffer, _count);
        }
        Drawn += _count;
        if (casts != ShadowCastingMode.Off && at.DistanceTo(_shadeAt) > ShadowStep) Shade(at, all, casts);
    }

    void Shade(Vector3 at, int all, ShadowCastingMode casts)
    {
        _shadeAt = at;
        if (!_shadeInst.IsValid)
        {
            (_shadeMulti, _shadeInst) = Make(Dibujante.Scenario);
            Freeze(_shadeMulti);
            RS.InstanceGeometrySetCastShadowsSetting(_shadeInst, RS.ShadowCastingSetting.ShadowsOnly);
            RS.InstanceSetTransform(_shadeInst, Mates.At(_c.Node.GlobalTransform));
            _range = null;
            PutRange();
        }
        Need(ref _shade, all);
        var n = 0;
        for (var i = 0; i < all; i++)
        {
            var c = new Vector3(_spheres[i * 4], _spheres[i * 4 + 1], _spheres[i * 4 + 2]);
            if (c.DistanceTo(at) < ShadowReach + _spheres[i * 4 + 3]) Write(i, _shade, n++);
        }
        Put(_shadeMulti, ref _shadeRoom, _shade, n);
    }

    static void Need(ref float[] a, int copies)
    {
        var n = copies * InstancePack.Floats;
        if (a == null || a.Length < n) a = new float[n + n / 4];
    }

    void PutRange()
    {
        if (_m.Range is not { } r) return;
        var e = Mates.V(r.Eye);
        if (ReferenceEquals(r, _range) && e == _rangeEye) return;
        (_range, _rangeEye) = (r, e);
        var span = new Vector2((float)r.Min, (float)System.Math.Min(r.Max, 1e9));
        foreach (var i in new[] { _inst, _shadeInst })
        {
            if (!i.IsValid) continue;
            RS.InstanceGeometrySetShaderParameter(i, "instance_range", span);
            RS.InstanceGeometrySetShaderParameter(i, "instance_eye", e);
        }
    }

    public void Dispose()
    {
        foreach (var r in new[] { _inst, _multi, _shadeInst, _shadeMulti }) if (r.IsValid) RS.FreeRid(r);
    }
}
