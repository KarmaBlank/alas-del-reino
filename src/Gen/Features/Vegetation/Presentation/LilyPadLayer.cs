// Traducido de features/vegetation/presentation/lily_pad_layer.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Presentation;


/// <summary>
/// Dibuja los nenúfares cercanos (`water.md` §13.3): dos dibujos
/// instanciados (hojas y flores). Cada hoja se mece con las ondas del
/// agua y se aparta al pasar nadando; solo se tocan las instancias de lo
/// que está cerca de ti o todavía se mueve.
/// </summary>
public partial class LilyPadLayer
{
    /// <summary>Hasta dónde se dibujan (u). Son chicas: más lejos no se leen.</summary>
    public const double Range = 40.0;
    /// <summary>Lo que se mece y se aparta, a menos de esto de ti (u).</summary>
    public const double LiveRange = 6.0;
    public const double FadeTime = 0.4;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly LilyPadField Field;
    public readonly Node Root = new Node(name: "nenufares");
    public InstancedMesh _pads;
    public InstancedMesh _flowers;
    public readonly DartList<LilyPadLayerShown> _shown = new DartList<LilyPadLayerShown>();
    public readonly DartMap<long, LilyPadLayerShown> _byId = new DartMap<long, LilyPadLayerShown>();
    public double _now = 0.0;
    public double _refreshAt = -10.0;
    public long _fieldRev = -1;
    public Vector3 _refreshFrom;
    public readonly Matrix4 _m = new Matrix4(default(Matrix4.CtorZero));
    public readonly Vector3 _p = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _away = new Vector3(default(Vector3.CtorZero));

    public LilyPadLayer(global::Worldloom.Motor.Scene scene, LilyPadField @field)
    {
        this.Scene = scene;
        this.Field = @field;
        var lit = new PhysicallyBasedMaterial();
        lit.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        lit.RoughnessFactor = 0.55;
        _pads = new InstancedMesh(geometry: LilyPadLayerLib._geo(LilyPadMesh.Pad()), material: lit);
        _flowers = new InstancedMesh(geometry: LilyPadLayerLib._geo(LilyPadMesh.Flower()), material: lit);
        foreach (var it1_ in DartList<(string, InstancedMesh)>.Of(new (string, InstancedMesh)[]
        {
            ("nenufares", _pads),
            ("nenufar-flores", _flowers),
        }))
        {
            var name = it1_.Item1;
            var mesh = it1_.Item2;
            Root.Add(D.Also(new Node(name: name), o2_ =>
            {
                o2_.AddComponent(new InstancedMeshComponent(mesh));
                o2_.ShadowCastingMode = ShadowCastingMode.Off;
                o2_.Layers = RenderLayers.Clouds;
            }));
        }
        Scene.Add(Root);
    }

    /// <summary>
    /// Avanza [dt] s. [camera] decide qué se dibuja; [swimmer] (el viajero,
    /// o su montura) empuja si está a ras del agua; [ripple] da el alto de
    /// las ondas.
    /// </summary>
    public void Update(double dt, Vector3 camera, Vector3 swimmer, System.Func<Vector3, double> ripple)
    {
        _now += dt;
        if (_now - _refreshAt > 0.5 && ((_fieldRev != Field.Revision) || (_refreshFrom is null) || _refreshFrom.DistanceTo(camera) > 2L))
        {
            _refresh(camera);
        }
        double r = Field.Grid.Sampler.Config.Radius;
        for (long i = 0; i < _shown.Length; i++)
        {
            var s = _shown[i];
            var pos = s.Pad.Dir * r;
            // Solo quien está en el agua (no volando por encima).
            bool near = (swimmer is not null) && pos.DistanceToSquared(swimmer) < LiveRange * LiveRange && System.Math.Abs((swimmer.Length - s.Pad.Level)) < 0.6;
            bool fading = (s.Dying is not null) || _now - s.Born < FadeTime;
            if ((!near) && s.Push.Resting && (!fading) && (!s.Moved))
            {
                continue;
            }
            Vector3 away = default;
            if (near)
            {
                var up = s.Pad.Dir;
                var o3_ = _away;
                o3_.SetFrom(pos);
                o3_.Sub(swimmer);
                _away.AddScaled(up, -_away.Dot(up));
                away = _away;
            }
            s.Push.Advance(dt, away);
            s.Moved = (!s.Push.Resting) || near;
            _place(i, s, ripple, r);
        }
        _shown.RemoveWhere((LilyPadLayerShown s) =>
        {
            if ((s.Dying is null) || _now - s.Dying.Value < FadeTime)
            {
                return false;
            }
            _byId.Remove(s.Pad.Id);
            return true;
        });
        // Al quitar se rearma el orden de las instancias.
        if (_pads.InstanceCount != _shown.Length)
        {
            _rebuild(ripple, r);
        }
    }

    public void _refresh(Vector3 camera)
    {
        _refreshAt = _now;
        _fieldRev = Field.Revision;
        _refreshFrom = camera.Clone();
        Field.ForgetFar(camera, Range * 3L);
        var want = new DartSet<long>();
        foreach (var pad in Field.Near(camera, Range))
        {
            want.Add(pad.Id);
            var had = _byId[pad.Id];
            if (had is not null)
            {
                if (had.Dying is not null)
                {
                    had.Dying = null;
                    had.Born = _now;
                }
                continue;
            }
            var s = new LilyPadLayerShown(pad, _now);
            _shown.Add(s);
            _byId[pad.Id] = s;
        }
        foreach (var s in _shown)
        {
            if ((!want.Contains(s.Pad.Id)) && (s.Dying is null))
            {
                s.Dying = _now;
            }
        }
    }

    public void _rebuild(System.Func<Vector3, double> ripple, double r)
    {
        _pads.ClearInstances();
        _flowers.ClearInstances();
        for (long i = 0; i < _shown.Length; i++)
        {
            var s = _shown[i];
            s.FlowerSlot = -1L;
            _pads.AddInstance(new Matrix4(default(Matrix4.CtorZero)));
            if (s.Pad.Flower)
            {
                s.FlowerSlot = _flowers.AddInstance(new Matrix4(default(Matrix4.CtorZero)));
            }
            _place(i, s, ripple, r);
        }
    }

    public void _place(long i, LilyPadLayerShown s, System.Func<Vector3, double> ripple, double r)
    {
        if (i >= _pads.InstanceCount)
        {
            return;
        }
        var pad = s.Pad;
        var up = pad.Dir;
        var o4_ = _p;
        o4_.SetFrom(up);
        o4_.Scale(r);
        o4_.Add(s.Push.Offset);
        var d = _p.Normalized();
        double wave = (ripple is null) ? 0.0 : ripple(d * pad.Level);
        var o5_ = _p;
        o5_.SetFrom(d);
        o5_.Scale(pad.Level + wave + 0.004);
        // Fundido de entrada y salida (escala), nada aparece de golpe.
        double tIn = D.Clamp((double)((_now - s.Born) / FadeTime), 0.0, 1.0);
        double tOut = (s.Dying is null) ? 1.0 : 1L - D.Clamp((double)((_now - s.Dying.Value) / FadeTime), 0.0, 1.0);
        double k = System.Math.Max(0.001, _smooth(System.Math.Min(tIn, tOut)));
        // Gira apenas al correrse (se nota que la empujaron).
        double yaw = pad.Yaw + s.Push.Offset.Length * 1.5;
        var q = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), d) * Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), yaw);
        double size = pad.Radius * k;
        _m.SetFromTranslationRotationScale(_p, q, Vector3.All(size));
        _pads.SetInstanceTransform(i, _m);
        if (s.FlowerSlot >= 0)
        {
            _flowers.SetInstanceTransform(s.FlowerSlot, _m);
        }
    }

    public static double _smooth(double t)
    {
        return t * t * (3L - 2L * t);
    }

    public void Dispose()
    {
        Scene.Remove(Root);
    }
}

public partial class LilyPadLayerShown
{
    public readonly LilyPad Pad;
    public double Born;
    public double? Dying;
    public long FlowerSlot = -1;
    public bool Moved = true;
    public readonly LilyPush Push = new LilyPush();

    public LilyPadLayerShown(LilyPad pad, double born)
    {
        this.Pad = pad;
        this.Born = born;
    }
}
public static partial class LilyPadLayerLib
{

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }
}
