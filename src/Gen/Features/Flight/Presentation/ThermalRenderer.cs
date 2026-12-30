// Traducido de features/flight/presentation/thermal_renderer.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// Hace visibles las corrientes ascendentes: una columna de luz muy tenue y
/// motas doradas que suben flotando. Así el jugador aprende solo dónde
/// ganar altura.
/// </summary>
public partial class ThermalRenderer
{
    /// <summary>
    /// Hasta dónde se ven columnas y motas. Antes se movían las ~5900 motas
    /// del planeta entero cada cuadro (2–6 ms de CPU) aunque se vieran
    /// unas pocas.
    /// </summary>
    public const double _reach = 700.0;
    public Node Root;
    public InstancedMesh _motes;
    public readonly DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)> _seeds = new DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)>();
    public readonly DartList<Node> _columns = new DartList<Node>();
    /// <summary>Las motas de las corrientes cercanas (las únicas que se mueven).</summary>
    public readonly DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)> _near = new DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)>();
    public double _time = 0.0;
    public double _sinceCheck = DartDouble.Infinity;
    /// <summary>Las motas de [_near] se acaban de armar: hay que ponerlas en su lugar.</summary>
    public bool _fresh = true;
    /// <summary>Cuándo se movieron por última vez.</summary>
    public double _movedAt = DartDouble.NegativeInfinity;

    public ThermalRenderer(ThermalField @field)
    {
        Root = new Node(name: "thermals");
        var columnMaterial = new UnlitMaterial();
        columnMaterial.BaseColorFactor = Vector4.Create(1.0, 0.9, 0.65, 0.07);
        columnMaterial.AlphaMode = AlphaMode.Blend;
        var moteMaterial = new UnlitMaterial();
        moteMaterial.BaseColorFactor = Vector4.Create(2.2, 1.8, 1.0, 0.9);
        moteMaterial.AlphaMode = AlphaMode.Blend;
        _motes = new InstancedMesh(geometry: new SphereGeometry(radius: 0.06, segments: 8L, rings: 6L), material: moteMaterial, cullInstances: true);
        var rng = new DartRandom(7L);
        foreach (var t in @field.Thermals)
        {
            var up = t.Direction;
            (Vector3 X, Vector3 Y, Vector3 Z) basis = _basis(up);
            // Columna: un cilindro alineado con el "arriba" local.
            var column = new Node(mesh: new Mesh(new CylinderGeometry(bottomRadius: t.Radius * 0.8, topRadius: t.Radius, height: t.Height), columnMaterial));
            column.LocalTransform = _frame(basis, up * (t.BaseRadius + (t.Height / 2L)));
            column.ShadowCastingMode = ShadowCastingMode.Off;
            Root.Add(column);
            _columns.Add(column);
            for (long i = 0; i < 14; i++)
            {
                double angle = rng.NextDouble() * System.Math.PI * 2L;
                double dist = System.Math.Sqrt(rng.NextDouble()) * t.Radius * 0.85;
                _seeds.Add((Basis: basis, OffsetX: System.Math.Cos(angle) * dist, OffsetZ: System.Math.Sin(angle) * dist, Phase: rng.NextDouble(), Speed: 0.6 + rng.NextDouble() * 0.6, Thermal: t));
            }
        }
        Root.Add(D.Also(new Node(name: "motes"), o1_ =>
        {
            o1_.AddComponent(new InstancedMeshComponent(_motes));
            o1_.ShadowCastingMode = ShadowCastingMode.Off;
        }));
    }

    /// <summary>
    /// Mueve las motas hacia arriba en bucle (solo las cercanas a
    /// [camera]). Con [view], solo si alguna columna queda frente a la cámara
    /// y no más seguido de lo que se nota (`rendimiento.md` §10.19).
    /// </summary>
    public void Update(double dt, Vector3 camera, ViewCone view = null)
    {
        _time += dt;
        _sinceCheck += dt;
        if (_sinceCheck > 0.5)
        {
            _sinceCheck = 0.0;
            _pickNear(camera);
        }
        if (_near.IsEmpty)
        {
            return;
        }
        if ((!_fresh) && (!FarMotion.Always) && _time - _movedAt < _wait(camera, view))
        {
            return;
        }
        _fresh = false;
        _movedAt = _time;
        _motes.UpdateInstanceTransforms((DartList<Matrix4> list) =>
        {
            for (long i = 0; i < _near.Length; i++)
            {
                ((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal) s = _near[i];
                var t = s.Thermal;
                double cycle = D.Mod((s.Phase + _time * s.Speed * 0.08), 1.0);
                double h = cycle * t.Height;
                var p = (t.Direction * (t.BaseRadius + h)) + (s.Basis.X * s.OffsetX) + (s.Basis.Z * s.OffsetZ);
                // Las motas nacen y se desvanecen encogiéndose.
                double size = D.Clamp((double)System.Math.Sin(cycle * System.Math.PI), 0.05, 1.0);
                var o2_ = list[i];
                o2_.SetIdentity();
                o2_.SetTranslation(p);
                o2_.ScaleByDouble(size, size, size, 1.0);
            }
        });
    }

    /// <summary>
    /// Todo a la vista para que el motor precompile sus materiales (luego
    /// el primer [update] deja solo lo cercano).
    /// </summary>
    public void ShowAllForWarmUp()
    {
        foreach (var c in _columns)
        {
            c.Visible = true;
        }
        if (_motes.InstanceCount == 0)
        {
            _motes.AddInstance(Matrix4.Identity());
        }
        _near.Clear();
        _sinceCheck = DartDouble.Infinity;
    }

    /// <summary>Cuánto pueden esperar las motas; infinito si no se ve ninguna.</summary>
    public double _wait(Vector3 camera, ViewCone view)
    {
        double wait = DartDouble.Infinity;
        // De a 14 por columna.
        for (long i = 0; i < _near.Length; i += 14L)
        {
            var t = _near[i].Thermal;
            var middle = t.Direction * (t.BaseRadius + (t.Height / 2L));
            double reach = (t.Height / 2L) + t.Radius;
            if ((view is not null) && view.Hides(middle, reach))
            {
                continue;
            }
            double near = System.Math.Max(0.0, middle.DistanceTo(camera) - reach);
            // La más rápida: 1,2 × 0,08 de la altura por segundo.
            wait = System.Math.Min(wait, FarMotion.Period(near, t.Height * 0.096));
        }
        return wait;
    }

    public void _pickNear(Vector3 camera)
    {
        DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)> near = new DartList<((Vector3 X, Vector3 Y, Vector3 Z) Basis, double OffsetX, double OffsetZ, double Phase, double Speed, Thermal Thermal)>();
        for (long i = 0; i < _columns.Length; i++)
        {
            var t = _seeds[i * 14].Thermal;
            var @base = t.Direction * (t.BaseRadius + (t.Height / 2L));
            bool close = @base.DistanceToSquared(camera) < _reach * _reach;
            if (_columns[i].Visible != close)
            {
                _columns[i].Visible = close;
            }
            if (close)
            {
                near.AddAll(_seeds.GetRange(i * 14, i * 14 + 14));
            }
        }
        if (near.Length != _near.Length)
        {
            _fresh = true;
            _motes.ClearInstances();
            // Siempre al menos una (sin motas a la vista, una en el origen de
            // tamaño cero): con cero instancias el motor no precompila su
            // material y al aparecer la primera daba un congelón.
            _motes.AddInstance(new Matrix4(default(Matrix4.CtorZero)));
            for (long i = 1; i < near.Length; i++)
            {
                _motes.AddInstance(Matrix4.Identity());
            }
        }
        var o3_ = _near;
        o3_.Clear();
        o3_.AddAll(near);
    }

    /// <summary>Dos ejes tangentes y el normal para un punto del planeta.</summary>
    public static (Vector3 X, Vector3 Y, Vector3 Z) _basis(Vector3 up)
    {
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var x = helper.Cross(up);
        x.Normalize();
        var z = x.Cross(up);
        z.Normalize();
        // Que x × y = z con y = up (base derecha, sin espejo).
        return (X: D.Also(up.Cross(z), o4_ => { o4_.Normalize(); }), Y: up, Z: z);
    }

    public static Matrix4 _frame((Vector3 X, Vector3 Y, Vector3 Z) b, Vector3 position)
    {
        return Matrix4.Create(b.X.X, b.X.Y, b.X.Z, 0.0, b.Y.X, b.Y.Y, b.Y.Z, 0.0, b.Z.X, b.Z.Y, b.Z.Z, 0.0, position.X, position.Y, position.Z, 1.0);
    }
}
