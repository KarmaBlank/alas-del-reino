// Traducido de features/fire/presentation/fire_view.dart.
#nullable disable
namespace Worldloom.Features.Fire.Presentation;


/// <summary>
/// Lo que se ve del fuego (`fuego.md` §3): las llamas de las celdas que
/// arden y de las flechas encendidas (1 draw), el humo (1 draw) y las
/// manchas quemadas (1 draw). Sin luz, sin sombra y fuera del reflejo del
/// agua. Sin fuego, los nodos se esconden.
/// </summary>
public partial class FireView
{
    /// <summary>Llamas: las celdas ([FireField.maxActive]) y las flechas encendidas.</summary>
    public const long MaxFlames = 240;
    /// <summary>Llamas: las celdas ([FireField.maxActive]) y las flechas encendidas.</summary>
    public const long MaxScorch = 256;
    /// <summary>Bocanadas de humo: una por cada celda que arde, hasta 48 (§18.32).</summary>
    public const long MaxSmoke = 48;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public static readonly Vector3 _yAxis = Vector3.Create(0.0, 1.0, 0.0);
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public const long TreeSparks = 6;
    public readonly Node Root = new Node(name: "fuego");
    public InstancedMesh _flames;
    public InstancedMesh _scorch;
    public InstancedMesh _smoke;
    public Node _flamesNode;
    public Node _scorchNode;
    public Node _smokeNode;
    public long _scorchStep = -1;
    public readonly Matrix4 _m = new Matrix4(default(Matrix4.CtorZero));
    public readonly Quaternion _q = Quaternion.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));

    public FireView()
    {
        _flames = new InstancedMesh(geometry: _geo(FireMeshes.Flame()), material: D.Also(new UnlitMaterial(), o1_ =>
        {
            o1_.AlphaMode = AlphaMode.Blend;
            o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        _scorch = new InstancedMesh(geometry: _geo(FireMeshes.Scorch()), material: D.Also(new UnlitMaterial(), o2_ =>
        {
            o2_.AlphaMode = AlphaMode.Blend;
            o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        for (long i = 0; i < MaxFlames; i++)
        {
            _flames.AddInstance(_zero, color: Vector4.Create(1.0, 1.0, 1.0, 1.0));
        }
        for (long i = 0; i < MaxScorch; i++)
        {
            _scorch.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
        }
        _smoke = new InstancedMesh(geometry: _geo(FireMeshes.Smoke()), material: D.Also(new UnlitMaterial(), o3_ =>
        {
            o3_.AlphaMode = AlphaMode.Blend;
            o3_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        for (long i = 0; i < MaxSmoke; i++)
        {
            _smoke.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
        }
        _flamesNode = _layer("fuego-llamas", _flames);
        _scorchNode = _layer("fuego-quemado", _scorch);
        _smokeNode = _layer("fuego-humo", _smoke);
        var o4_ = Root;
        o4_.Add(_scorchNode);
        o4_.Add(_flamesNode);
        o4_.Add(_smokeNode);
    }

    public static Node _layer(string name, InstancedMesh m)
    {
        var o5_ = new Node(name: name);
        o5_.AddComponent(new InstancedMeshComponent(m));
        o5_.ShadowCastingMode = ShadowCastingMode.Off;
        o5_.Layers = RenderLayers.Clouds;
        o5_.Visible = false;
        return o5_;
    }

    public static MeshGeometry _geo(FireArrays a)
    {
        return MeshGeometry.FromArrays(positions: a.Positions, normals: a.Normals, colors: a.Colors, indices: D.Wide(a.Indices), retainCpuData: false);
    }

    /// <summary>
    /// Alto y ancho de la llama de cada combustible (u; el viajero mide
    /// ~0,5 u). Algo más grandes que al principio, para que se lean entre
    /// el pasto (`combate.md` §18.32).
    /// </summary>
    public static (double, double) Size(FireFuel f)
    {
        return (((double, double))(f switch
        {
            var c6_ when c6_ == FireFuel.Grass => (0.6, 0.45),
            var c7_ when c7_ == FireFuel.DryGrass => (0.95, 0.6),
            var c8_ when c8_ == FireFuel.Tree => (2.6, 1.0),
            var c9_ when c9_ == FireFuel.None => (0.0, 0.0),
        }));
    }

    /// <summary>
    /// Pone las llamas de [field] y de las flechas encendidas [arrows] (sus
    /// puntas), con la hora [time] para el titilar.
    /// </summary>
    public void Update(FireField @field, IEnumerable<Vector3> arrows, double time)
    {
        long i = 0;
        foreach (var c in @field.Burning.Values)
        {
            if (i >= MaxFlames)
            {
                break;
            }
            var (h, w) = Size(c.Fuel);
            // Crece al prender, titila y se achica al apagarse.
            double s = c.Strength;
            double grow = System.Math.Min(1.0, (c.Fuel.BurnTime - c.Left) / 0.6);
            double k = System.Math.Sqrt(s) * (0.35 + 0.65 * grow);
            double flick = 0.85 + 0.15 * System.Math.Sin(time * 11L + (D.Mod(c.Key, 97)));
            _q.SetFrom(Quaternion.FromTwoVectors(_yAxis, c.Center.Normalized()));
            _m.SetFromTranslationRotationScale(c.Center, _q, Vector3.Create(w * k, h * k * flick, w * k));
            _flames.SetInstanceTransform(i, _m);
            bool tree = c.Fuel == FireFuel.Tree;
            // El árbol, más naranja: a pleno sol la llama grande se leía como
            // un parche amarillo pálido (§7.1).
            if (tree)
            {
                _c.SetValues(1.0, 0.5 + 0.15 * flick, 0.22, 1.0);
            }
            else
            {
                _c.SetValues(1.0, 0.75 + 0.25 * flick, 0.7, 1.0);
            }
            _flames.SetInstanceColor(i, _c);
            i++;
            if (tree)
            {
                i = _treeTongues(c, k, time, i);
            }
        }
        foreach (var p in arrows)
        {
            if (i >= MaxFlames)
            {
                break;
            }
            double flick = 0.8 + 0.2 * System.Math.Sin(time * 17L + i);
            _q.SetFrom(Quaternion.FromTwoVectors(_yAxis, p.Normalized()));
            _m.SetFromTranslationRotationScale(p, _q, Vector3.Create(0.07, 0.18 * flick, 0.07));
            _flames.SetInstanceTransform(i, _m);
            _c.SetValues(1.0, 1.0, 1.0, 1.0);
            _flames.SetInstanceColor(i, _c);
            i++;
        }
        bool any = i > 0;
        for (; i < MaxFlames; i++)
        {
            _flames.SetInstanceTransform(i, _zero);
        }
        _flamesNode.Visible = any;
        _smokeAll(@field, time);
        // Las manchas cambian solo a cada paso del fuego (4 por segundo).
        if (@field.Step != _scorchStep)
        {
            _scorchStep = @field.Step;
            _scorchAll(@field);
        }
    }

    /// <summary>
    /// Lenguas y chispas de un árbol que arde (§7.1): dos lenguas más
    /// chicas a los lados del tronco, rojizas, y [treeSparks] chispas que
    /// suben y se apagan. Todo en el mismo draw de las llamas.
    /// </summary>
    public long _treeTongues(FireCell c, double k, double time, long i)
    {
        const long tongues = 2;
        var up = c.Center.Normalized();
        var side = up.Cross((System.Math.Abs(up.X) < 0.9) ? _xAxis : _yAxis);
        side.Normalize();
        var side2 = up.Cross(side);
        side2.Normalize();
        var (h, w) = Size(c.Fuel);
        for (long t = 0; t < tongues && i < MaxFlames; t++)
        {
            double a = (D.Mod(c.Key, 31)) * 0.7 + t * System.Math.PI;
            var off = ((side * System.Math.Cos(a)) + (side2 * System.Math.Sin(a))) * (w * 0.35 * k);
            double flick = 0.75 + 0.25 * System.Math.Sin(time * 13L + t * 2.1 + (D.Mod(c.Key, 17)));
            _m.SetFromTranslationRotationScale(c.Center + off, _q, Vector3.Create(w * 0.5 * k, h * 0.6 * k * flick, w * 0.5 * k));
            _flames.SetInstanceTransform(i, _m);
            _c.SetValues(1.0, 0.35 + 0.1 * flick, 0.12, 1.0);
            _flames.SetInstanceColor(i, _c);
            i++;
        }
        for (long s = 0; s < TreeSparks && i < MaxFlames; s++)
        {
            double phase = D.Mod((time * 0.9 + ((double)s / TreeSparks) + ((double)(D.Mod(c.Key, 13)) / 13)), 1L);
            double a = s * 2.4 + c.Key;
            var drift = ((side * System.Math.Cos(a)) + (side2 * System.Math.Sin(a))) * (w * (0.2 + 0.5 * phase));
            var p = c.Center + (up * (h * k * (0.4 + 1.1 * phase))) + drift;
            double r = 0.05 * (1L - phase);
            _m.SetFromTranslationRotationScale(p, _q, Vector3.Create(r, r * 2L, r));
            _flames.SetInstanceTransform(i, _m);
            _c.SetValues(1.0, 0.6, 0.15, 1.0);
            _flames.SetInstanceColor(i, _c);
            i++;
        }
        return i;
    }

    /// <summary>
    /// El humo: de cada celda que arde (hasta [maxSmoke]) sube una
    /// bocanada que crece y se desvanece, cada una con su fase.
    /// </summary>
    public void _smokeAll(FireField @field, double time)
    {
        long i = 0;
        foreach (var c in @field.Burning.Values)
        {
            if (i >= MaxSmoke)
            {
                break;
            }
            var (h, _) = Size(c.Fuel);
            var up = c.Center.Normalized();
            double phase = D.Mod((time * 0.45 + ((double)(D.Mod(c.Key, 101)) / 101)), 1L);
            double rise = h * (0.9 + phase * 2.6);
            double r = h * (0.18 + 0.4 * phase);
            _q.SetFrom(Quaternion.FromTwoVectors(_yAxis, up));
            _m.SetFromTranslationRotationScale(c.Center + (up * rise), _q, Vector3.All(r));
            _smoke.SetInstanceTransform(i, _m);
            double a = System.Math.Sqrt(c.Strength) * (1L - phase) * System.Math.Min(1.0, phase * 6L);
            _c.SetValues(0.32, 0.31, 0.3, 0.55 * a);
            _smoke.SetInstanceColor(i, _c);
            i++;
        }
        bool any = i > 0;
        for (; i < MaxSmoke; i++)
        {
            _smoke.SetInstanceTransform(i, _zero);
        }
        _smokeNode.Visible = any;
    }

    public void _scorchAll(FireField @field)
    {
        long i = 0;
        void put(Vector3 at, double dark)
        {
            var up = at.Normalized();
            _q.SetFrom(Quaternion.FromTwoVectors(_yAxis, up));
            _m.SetFromTranslationRotationScale(at + (up * 0.03), _q, Vector3.All(FireField.Cell * 0.95));
            _scorch.SetInstanceTransform(i, _m);
            _c.SetValues(0.04, 0.035, 0.03, 0.95 * dark);
            _scorch.SetInstanceColor(i, _c);
            i++;
        }
        foreach (var c in @field.Burning.Values)
        {
            if (i >= MaxScorch)
            {
                break;
            }
            put(c.Center, 1L - 0.6 * c.Strength);
        }
        // Las quemadas más nuevas primero (las del final del mapa).
        var burned = @field.Burned.Values.ToList();
        for (long k = burned.Length - 1; k >= 0 && i < MaxScorch; k--)
        {
            put(burned[k].Center, 1L - @field.Recovered(burned[k]));
        }
        bool any = i > 0;
        for (; i < MaxScorch; i++)
        {
            _scorch.SetInstanceTransform(i, _zero);
        }
        _scorchNode.Visible = any;
    }

    /// <summary>Draws de este cuadro (para el presupuesto).</summary>
    public long Draws
    {
        get => (_flamesNode.Visible ? 1L : 0L) + (_scorchNode.Visible ? 1L : 0L) + (_smokeNode.Visible ? 1L : 0L);
    }
}
