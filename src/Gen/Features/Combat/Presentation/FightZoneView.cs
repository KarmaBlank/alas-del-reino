// Traducido de features/combat/presentation/fight_zone_view.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>Medidas del muñeco a la vista (§18.5).</summary>
public static partial class TrainingDummyLook
{
    /// <summary>Centro del saco sobre los pies.</summary>
    public const double SackY = 0.36;
}

/// <summary>Las piezas del claro de práctica (`tutorial_combate.md` §2).</summary>
public sealed partial class PropKind : DartEnum
{
    public static readonly PropKind Sack = new("sack", 0);
    public static readonly PropKind Arm = new("arm", 1);
    public static readonly PropKind Target = new("target", 2);

    public static readonly DartList<PropKind> Values = DartList<PropKind>.Unmodifiable(new PropKind[] { Sack, Arm, Target });

    private PropKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Medidas de la diana y del armero a la vista.</summary>
public static partial class PropLook
{
    /// <summary>Centro del disco de la diana sobre los pies y su radio.</summary>
    public const double TargetY = 0.5;
    /// <summary>Centro del disco de la diana sobre los pies y su radio.</summary>
    public const double TargetRadius = 0.32;
    /// <summary>Se dibujan a menos de esto de la cámara (§2).</summary>
    public const double DrawRange = 60.0;
    /// <summary>El brazo del muñeco de brazo: largo (u).</summary>
    public const double ArmLength = 0.55;
    /// <summary>
    /// El estandarte junto al armero (§2.1): alto del poste, tamaño del
    /// banderín y hasta dónde se ve (u).
    /// </summary>
    public const double BannerHeight = 3.2;
    /// <summary>
    /// El estandarte junto al armero (§2.1): alto del poste, tamaño del
    /// banderín y hasta dónde se ve (u).
    /// </summary>
    public const double FlagLength = 0.9;
    /// <summary>
    /// El estandarte junto al armero (§2.1): alto del poste, tamaño del
    /// banderín y hasta dónde se ve (u).
    /// </summary>
    public const double FlagWidth = 0.5;
    public const double BannerRange = 400.0;
}

/// <summary>
/// Lo que se dibuja de las peleas (`combate.md` §3.5 y §11): pared de cada
/// zona (≤ 2 a la vez, la más cercana primero), marcas en el suelo (1
/// draw), efectos (1 draw) y flechas (1 draw). Sin sombra y fuera del
/// reflejo del agua. Todo nace y se va con fundido.
/// </summary>
public partial class FightZoneView
{
    public const long MaxMarks = 12;
    public const long MaxSparks = 360;
    public const long MaxArrows = 48;
    public const long MaxRings = 8;
    public const long MaxDomes = 4;
    public const long MaxWalls = 2;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public static readonly Vector3 _yUp = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>
    /// El rojo de las áreas (§18.8). Tenue: de pie adentro, en 1.ª persona
    /// el disco llena la mitad de abajo de la pantalla, así que nunca la
    /// tiñe (antes, 0,6 de opacidad ×1,4: un velo naranja).
    /// </summary>
    public static readonly Vector3 AreaRed = Vector3.Create(1.0, 0.12, 0.08);
    /// <summary>Opacidad del área entera y del disco que se llena (§18.8).</summary>
    public const double AreaAlpha = 0.1;
    /// <summary>Opacidad del área entera y del disco que se llena (§18.8).</summary>
    public const double AreaFillAlpha = 0.22;
    /// <summary>
    /// Las chispas se achican y se apagan cerca de la cámara (§18.6):
    /// enteras a [nearFull] u, nada a [nearNone] u.
    /// </summary>
    public const double NearFull = 1.4;
    /// <summary>
    /// Las chispas se achican y se apagan cerca de la cámara (§18.6):
    /// enteras a [nearFull] u, nada a [nearNone] u.
    /// </summary>
    public const double NearNone = 0.5;
    /// <summary>
    /// El estallido de un golpe tuyo cuerpo a cuerpo (§18.16): a 1/3 del
    /// tamaño y más breve; de cerca tapaba media pantalla.
    /// </summary>
    public const double HitScale = 0.3333333333333333;
    /// <summary>
    /// El estallido de un golpe tuyo cuerpo a cuerpo (§18.16): a 1/3 del
    /// tamaño y más breve; de cerca tapaba media pantalla.
    /// </summary>
    public const double HitLife = 0.6;
    /// <summary>
    /// El fundido cercano de la estela del filo: llega más cerca que las
    /// chispas (se ve cruzar la pantalla, §18.10).
    /// </summary>
    public const double EdgeNear = 0.4;
    /// <summary>
    /// El fundido cercano de la estela pegada a la hoja de la vista: nada
    /// a 0,06 u, entera a 0,17 u.
    /// </summary>
    public const double BladeNear = 0.12;
    /// <summary>
    /// Las piezas del claro van en **una malla cada una** con colores por
    /// vértice (§2: ≤ 12 draws; antes eran 31): muñecos 1 y 2, el de brazo
    /// (cuerpo y brazo), la diana y el armero = 6, más el estandarte (3).
    /// </summary>
    public static readonly PhysicallyBasedMaterial _propMat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.RoughnessFactor = 0.95;
        o1_.MetallicFactor = 0.0;
    });
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _sackGeo;
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _armBodyGeo;
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _armGeo;
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _targetGeo;
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _rackGeo;
    // Hechas una vez y compartidas (los dos muñecos usan la misma).
    public static MeshGeometry _dummyGeo;
    public const string _rackKey = "armero";
    /// <summary>Cuánto entra en lo que la clava (u, §18.17).</summary>
    public const double Buried = 0.04;
    /// <summary>Cuánto más grande se ve la flecha quieta.</summary>
    public const double RestScale = 1.5;
    public readonly Node Root = new Node(name: "peleas");
    public InstancedMesh _marks;
    public InstancedMesh _sparks;
    public readonly InstancedMesh[] _arrows = new InstancedMesh[4];
    public InstancedMesh _trails;
    public InstancedMesh _rings;
    public InstancedMesh _domes;
    public Node _marksNode;
    public Node _sparksNode;
    public readonly global::Worldloom.Motor.Node[] _arrowsNode = new global::Worldloom.Motor.Node[4];
    public Node _trailsNode;
    public Node _ringsNode;
    public Node _domesNode;
    public readonly DartList<global::Worldloom.Features.Combat.Presentation.Ring> _rg = new DartList<global::Worldloom.Features.Combat.Presentation.Ring>();
    public readonly DartList<global::Worldloom.Features.Combat.Presentation.Ring> _dm = new DartList<global::Worldloom.Features.Combat.Presentation.Ring>();
    public long _nextRing = 0;
    public long _nextDome = 0;
    public readonly DartMap<long, Wall> _walls = new DartMap<long, Wall>();
    public readonly DartList<Spark> _sp = new DartList<Spark>();
    public readonly DartList<FightZoneViewArrow> _ar = new DartList<FightZoneViewArrow>();
    public long _nextSpark = 0;
    public double _time = 0.0;
    public readonly DartRandom _rng = new DartRandom(11L);
    // ── Marcas en el suelo (técnicas al jugador, nocturnas) ──────────────
    public readonly DartList<(Vector3 At, Vector3 Color, double Fill, double Radius)> _markList = new DartList<(Vector3 At, Vector3 Color, double Fill, double Radius)>();
    // ── Muñeco de práctica (§18.5) ──────────────────────────────────────
    public Node _dummyNode;
    public readonly Quaternion _dummyBase = Quaternion.Identity();
    public readonly Vector3 _dummySwayAxis = Vector3.Create(1.0, 0.0, 0.0);
    public double _dummySway = 0.0;
    // ── Piezas del claro de práctica (`tutorial_combate.md` §2) ─────────
    public readonly DartMap<string, PropNode> _propNodes = new DartMap<string, PropNode>();
    // El estandarte del claro (`tutorial_combate.md` §2.1): un poste alto
    // con un banderín que ondea y una luz suave arriba, visible de lejos
    // para encontrar el claro. 3 draws.
    public Node _banner;
    // El estandarte del claro (`tutorial_combate.md` §2.1): un poste alto
    // con un banderín que ondea y una luz suave arriba, visible de lejos
    // para encontrar el claro. 3 draws.
    public Node _flag;
    public UnlitMaterial _flagMat;
    public UnlitMaterial _lampMat;
    // ── Cuadro ───────────────────────────────────────────────────────────
    public readonly Vector3 _camera = new Vector3(default(Vector3.CtorZero));
    public readonly Matrix4 _m = new Matrix4(default(Matrix4.CtorZero));
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));
    public readonly Quaternion _q = Quaternion.Identity();

    public FightZoneView()
    {
        _marks = new InstancedMesh(geometry: _geo(ZoneWallMesh.Disk(20L)), material: D.Also(new UnlitMaterial(), o2_ =>
        {
            o2_.AlphaMode = AlphaMode.Blend;
            o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        _sparks = new InstancedMesh(geometry: SparkQuad(), material: Light());
        // La flecha de verdad (§18.17): astil, punta y plumas, con luz.
        foreach (var kind in ArrowKind.All)
        {
        var arrow = ArrowMesh.Build(kind: kind);
        _arrows[kind.Index] = new InstancedMesh(geometry: MeshGeometry.FromArrays(positions: arrow.Positions, normals: arrow.Normals, colors: arrow.Colors, indices: D.Wide(arrow.Indices), bounds: arrow.Bounds, retainCpuData: false), material: D.Also(new PhysicallyBasedMaterial(), o4_ =>
        {
            o4_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            o4_.RoughnessFactor = 0.8;
            o4_.MetallicFactor = 0.0;
        }));
        }
        // Estela clara detrás de cada flecha en vuelo (§17.3).
        _trails = new InstancedMesh(geometry: new SphereGeometry(radius: 1.0, segments: 5L, rings: 3L), material: D.Also(new UnlitMaterial(), o5_ =>
        {
            o5_.AlphaMode = AlphaMode.Blend;
            o5_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        for (long i = 0; i < MaxMarks; i++)
        {
            _marks.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
        }
        // Anillos del impacto de los hechizos (§18.31).
        _rings = new InstancedMesh(geometry: _geo(ZoneWallMesh.FlatRing(28L, 0.72)), material: _wave(dome: false));
        for (long i = 0; i < MaxRings; i++)
        {
            _rings.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _rg.Add(new global::Worldloom.Features.Combat.Presentation.Ring());
        }
        // Cúpulas del impacto de los hechizos (§18.32): una media esfera que
        // se infla y se apaga, del color del elemento.
        _domes = new InstancedMesh(geometry: new SphereGeometry(radius: 1.0, segments: 24L, rings: 12L), material: _wave(dome: true));
        for (long i = 0; i < MaxDomes; i++)
        {
            _domes.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _dm.Add(new global::Worldloom.Features.Combat.Presentation.Ring());
        }
        for (long i = 0; i < MaxSparks; i++)
        {
            _sparks.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _sp.Add(new Spark());
        }
        for (long i = 0; i < MaxArrows; i++)
        {
            foreach (var m in _arrows)
            {
                m.AddInstance(_zero, color: Vector4.Create(1.0, 1.0, 1.0, 1.0));
            }
            _trails.AddInstance(_zero, color: Vector4.Create(0.95, 0.95, 0.9, 0.35));
            _ar.Add(new FightZoneViewArrow());
        }
        _marksNode = _layer("marcas", _marks);
        _sparksNode = _layer("efectos", _sparks);
        for (int i = 0; i < 4; i++)
        {
            _arrowsNode[i] = _layer($"flechas-{i}", _arrows[i]);
        }
        _trailsNode = _layer("estelas", _trails);
        _ringsNode = _layer("anillos", _rings);
        _domesNode = _layer("cupulas", _domes);
        var o8_ = Root;
        o8_.Add(_marksNode);
        o8_.Add(_ringsNode);
        o8_.Add(_domesNode);
        o8_.Add(_sparksNode);
        foreach (var n in _arrowsNode)
        {
            o8_.Add(n);
        }
        o8_.Add(_trailsNode);
    }

    public static Node _layer(string name, InstancedMesh m)
    {
        var o9_ = new Node(name: name);
        o9_.AddComponent(new InstancedMeshComponent(m));
        o9_.ShadowCastingMode = ShadowCastingMode.Off;
        o9_.Layers = RenderLayers.Clouds;
        o9_.Visible = false;
        return o9_;
    }

    public static MeshGeometry _geo(WallArrays a)
    {
        return MeshGeometry.FromArrays(positions: a.Positions, normals: a.Normals, colors: a.Colors, indices: a.Idx, bounds: _bounds(a), retainCpuData: false);
    }

    public static Aabb3 _bounds(WallArrays a)
    {
        var min = Vector3.All(DartDouble.Infinity);
        var max = Vector3.All(-DartDouble.Infinity);
        for (long i = 0; i < a.Pos.Length; i += 3L)
        {
            var v = Vector3.Create(a.Pos[i], a.Pos[i + 1], a.Pos[i + 2]);
            min.SetValues(System.Math.Min(min.X, v.X), System.Math.Min(min.Y, v.Y), System.Math.Min(min.Z, v.Z));
            max.SetValues(System.Math.Max(max.X, v.X), System.Math.Max(max.Y, v.Y), System.Math.Max(max.Z, v.Z));
        }
        return new Aabb3(default(Aabb3.CtorMinMax), min, max);
    }

    /// <summary>Gira +Y hacia [up].</summary>
    public static Quaternion _orient(Vector3 up)
    {
        return Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up.Normalized());
    }

    /// <summary>
    /// Arma la pared de [z]. [ground]: altura del suelo en 32 puntos del
    /// borde (tierra).
    /// </summary>
    public void AddZone(FightZone z, DartList<double> ground = null)
    {
        RemoveZone(z.Id);
        WallArrays arrays = ((WallArrays)(z.Shape switch
        {
            var c10_ when c10_ == ZoneShape.Ground => ZoneWallMesh.Ring(z.Radius, FightZone.WallHeight, ground ?? DartList<double>.Filled(ZoneWallMesh.Sides, 0.0), seed: z.Id),
            var c11_ when c11_ == ZoneShape.Air => ZoneWallMesh.Sphere(z.Radius, seed: z.Id),
            var c12_ when c12_ == ZoneShape.Water => ZoneWallMesh.Cylinder(z.Radius, -(z.WaterDepth + 0.5), FightZone.WaterTop, seed: z.Id),
        }));
        Vector3 tint = ((Vector3)(z.Shape switch
        {
            var c13_ when c13_ == ZoneShape.Ground => Vector3.Create(1.0, 0.82, 0.45),
            var c14_ when c14_ == ZoneShape.Air => Vector3.Create(0.6, 0.85, 1.0),
            var c15_ when c15_ == ZoneShape.Water => Vector3.Create(0.45, 0.95, 0.85),
        }));
        var mat = new UnlitMaterial();
        mat.AlphaMode = AlphaMode.Blend;
        mat.BaseColorFactor = Vector4.Create(tint.X, tint.Y, tint.Z, 0.0);
        var node = new Node(name: $"zona-{z.Id}", mesh: new Mesh(_geo(arrays), mat));
        node.LocalTransform = Matrix4.Compose(z.Center, _orient(z.Up), Vector3.All(1.0));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        node.Layers = RenderLayers.Clouds;
        node.Visible = false;
        Root.Add(node);
        _walls[z.Id] = new Wall(z, node, mat, tint);
    }

    public void RemoveZone(long id)
    {
        var w = _walls.Remove(id);
        if (w is not null)
        {
            Root.Remove(w.Node);
        }
    }

    /// <summary>Esta marca se dibuja en este cuadro ([fill] 0–1: cuánto falta).</summary>
    public void Mark(Vector3 at, double radius, double fill, Vector3 color = null)
    {
        if (_markList.Length * 2 + 2 > MaxMarks)
        {
            return;
        }
        _markList.Add((At: at, Color: color ?? AreaRed, Fill: D.Clamp((double)fill, 0.0, 1.0), Radius: radius));
    }

    /// <summary>
    /// Color de cada elemento.
    /// Saturados, con el canal más fuerte ≤ 1,4 (§18.6: más se lava a
    /// blanco o rosa).
    /// </summary>
    public static Vector3 ElementColor(CreatureElement e)
    {
        return ((Vector3)(e switch
        {
            var c16_ when c16_ == CreatureElement.Fire => Vector3.Create(1.4, 0.4, 0.06),
            var c17_ when c17_ == CreatureElement.Water => Vector3.Create(0.15, 0.5, 1.35),
            var c18_ when c18_ == CreatureElement.Wind => Vector3.Create(0.6, 1.3, 1.0),
            var c19_ when c19_ == CreatureElement.Plant => Vector3.Create(0.35, 1.25, 0.25),
            var c20_ when c20_ == CreatureElement.Earth => Vector3.Create(0.75, 0.5, 0.25),
            var c21_ when c21_ == CreatureElement.Stone => Vector3.Create(0.8, 0.76, 0.7),
            var c22_ when c22_ == CreatureElement.Light => Vector3.Create(1.4, 1.2, 0.5),
        }));
    }

    /// <summary>Un proyectil de chispas de [from] a [to] en [time] s.</summary>
    public void Bolt(Vector3 from, Vector3 to, Vector3 color, double time = 0.35)
    {
        // Una bola compacta con estela (§18.8): las de atrás salen después y
        // más chicas, todas llegan juntas al blanco.
        var v = (to - from) / time;
        for (long i = 0; i < 16; i++)
        {
            var s = _take();
            s.Pos.SetFrom(from + _jitter(0.05));
            s.Vel.SetFrom(v + _jitter(0.12));
            s.Life = time + 0.04;
            s.Age = (-0.012) * i;
            s.Size = (i == 0) ? 0.16 : 0.11 * (1L - ((double)i / 20));
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// Estallido en [at] ([big]: reacción o quiebre). [scale] achica el
    /// tamaño y la apertura; [life], la duración (el golpe cuerpo a cuerpo
    /// usa [hitScale] y [hitLife], §18.16).
    /// </summary>
    public void Burst(Vector3 at, Vector3 color, bool big = false, double scale = 1.0, double life = 1.0, long? count = default)
    {
        long n = count ?? (big ? 40L : 18L);
        for (long i = 0; i < n; i++)
        {
            var s = _take();
            s.Pos.SetFrom(at);
            s.Vel.SetFrom(_jitter((big ? (double)(4L) : (double)(2.2)) * scale));
            s.Life = (big ? 0.9 : 0.55) * life;
            s.Age = 0.0;
            // Saltan como chispas: finas y alargadas por donde van.
            s.Size = (big ? 0.03 : 0.024) * scale;
            s.Stretch = 3.0;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>Un punto de luz quieto por este cuadro (la marca de un golpe).</summary>
    public void Glow(Vector3 at, Vector3 color, double size)
    {
        var s = _take();
        s.Pos.SetFrom(at);
        s.Vel.SetZero();
        s.Life = 0.03;
        s.Age = 0.0;
        s.Size = size;
        s.Color.SetFrom(color);
    }

    /// <summary>
    /// Un estallido chico y suave (las técnicas de las salvajes, §18.6):
    /// pocas chispas pequeñas que se abren bajo y despacio.
    /// </summary>
    public void Soft(Vector3 at, Vector3 color)
    {
        for (long i = 0; i < 14; i++)
        {
            var s = _take();
            s.Pos.SetFrom(at + _jitter(0.15));
            s.Vel.SetFrom(_jitter(1.2));
            s.Life = 0.6;
            s.Age = (-0.01) * i;
            s.Size = 0.05;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// La estela de un hechizo en vuelo (§17.6): unas chispas por cuadro;
    /// con [core], además el núcleo caliente (más grande y claro) donde va
    /// el proyectil, para que se lo vea viajar.
    /// </summary>
    public void Trail(Vector3 at, Vector3 color, double size = 0.11, Vector3 core = null)
    {
        if (core is not null)
        {
            var s = _take();
            s.Pos.SetFrom(at);
            s.Vel.SetZero();
            s.Life = 0.05;
            s.Age = 0.0;
            s.Size = size * 2.2;
            s.Color.SetFrom(core);
        }
        for (long i = 0; i < 3; i++)
        {
            var s = _take();
            s.Pos.SetFrom(at + _jitter(0.06));
            s.Vel.SetFrom(_jitter(0.5));
            s.Life = 0.3;
            s.Age = 0.0;
            s.Size = size;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// El anillo de un hechizo (§18.31): se abre plano en [at] (sobre el
    /// suelo de normal [up]) hasta [radius] u en [time] s y se apaga.
    /// </summary>
    public void Ring(Vector3 at, Vector3 up, Vector3 color, double radius = 1.0, double time = 0.45)
    {
        var r = _rg[_nextRing];
        _nextRing = D.Mod((_nextRing + 1), MaxRings);
        r.Pos.SetFrom(at);
        r.Up.SetFrom(up.Normalized());
        r.Color.SetFrom(color);
        r.Radius = radius;
        r.Life = time;
        r.Age = 0.0;
    }

    /// <summary>
    /// La carga (§18.31): [n] motas nacen a [reach] u de [to] y se cierran
    /// hacia ella en [time] s (llegan apenas antes de apagarse).
    /// </summary>
    public void Gather(Vector3 to, Vector3 color, long n = 1, double reach = 0.4, double time = 0.35, double size = 0.03)
    {
        for (long i = 0; i < n; i++)
        {
            var s = _take();
            var off = _jitter(1.0);
            if (off.Length2 < 1e-4)
            {
                off.SetValues(0.0, 1.0, 0.0);
            }
            off.Normalize();
            off.Scale(reach);
            s.Pos.SetFrom(to + off);
            // Con el freno del aire (×(1 − 1,5·dt)) llega cerca del centro.
            s.Vel.SetFrom(off * ((-1.35) / time));
            s.Life = time;
            s.Age = 0.0;
            s.Size = size;
            s.Near = 0.3;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// Motas que suben de [at] por [up] (§18.31): curación, brasas, polvo.
    /// [fall] &gt; 0: además caen (gotas).
    /// </summary>
    public void Rise(Vector3 at, Vector3 up, Vector3 color, long n = 12, double spread = 0.5, double speed = 1.2, double fall = 0.0, double life = 0.9, double size = 0.05)
    {
        var u = up.Normalized();
        for (long i = 0; i < n; i++)
        {
            var s = _take();
            var side = _jitter(spread);
            side.AddScaled(u, -side.Dot(u));
            s.Pos.SetFrom(at + (side * 0.6));
            var o23_ = s.Vel;
            o23_.SetFrom(side);
            o23_.AddScaled(u, speed * (0.6 + 0.4 * _rng.NextDouble()));
            s.Acc.SetFrom(u * (-fall));
            s.Life = life * (0.7 + 0.3 * _rng.NextDouble());
            s.Age = (-0.015) * i;
            s.Size = size;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>Un destello breve y grande en [at] (al soltar un hechizo, §18.31).</summary>
    public void Flash(Vector3 at, Vector3 color, double size = 0.3)
    {
        var s = _take();
        s.Pos.SetFrom(at);
        s.Vel.SetZero();
        s.Life = 0.12;
        s.Age = 0.0;
        s.Size = size * 0.6;
        s.Near = 0.6;
        s.Color.SetFrom(color);
    }

    /// <summary>
    /// La cúpula de un impacto (§18.32): media esfera en [at] (suelo de
    /// normal [up]) que se infla hasta [radius] u en [time] s, achatada
    /// × [squash] en su alto, y se apaga.
    /// </summary>
    public void Dome(Vector3 at, Vector3 up, Vector3 color, double radius = 1.0, double time = 0.4, double squash = 0.7)
    {
        var d = _dm[_nextDome];
        _nextDome = D.Mod((_nextDome + 1), MaxDomes);
        d.Pos.SetFrom(at);
        d.Up.SetFrom(up.Normalized());
        d.Color.SetFrom(color);
        d.Radius = radius;
        d.Life = time;
        d.Age = 0.0;
        d.Squash = squash;
    }

    /// <summary>
    /// Chispas alargadas que salen de [at] en abanico (§18.32): brasas,
    /// gotas, astillas. Se estiran × [stretch] por donde van; [lift] las
    /// abre hacia [up] (0: en todas direcciones).
    /// </summary>
    public void Streaks(Vector3 at, Vector3 up, Vector3 color, long n = 12, double speed = 2.5, double lift = 0.6, double fall = 0.0, double life = 0.6, double size = 0.035, double stretch = 3.0)
    {
        var u = up.Normalized();
        for (long i = 0; i < n; i++)
        {
            var s = _take();
            var dir = _jitter(1.0);
            if (dir.Length2 < 1e-4)
            {
                dir.SetFrom(u);
            }
            dir.Normalize();
            dir.AddScaled(u, lift);
            if (dir.Dot(u) < 0.05)
            {
                dir.AddScaled(u, 0.05 - dir.Dot(u));
            }
            dir.Normalize();
            s.Pos.SetFrom(at + (dir * 0.05));
            s.Vel.SetFrom(dir * speed * (0.6 + 0.4 * _rng.NextDouble()));
            s.Acc.SetFrom(u * (-fall));
            s.Life = life * (0.75 + 0.25 * _rng.NextDouble());
            s.Age = 0.0;
            s.Size = size;
            s.Stretch = stretch;
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// Astillas quietas que brotan de [at] (el hielo, §18.32): [n] puntas
    /// de [length] u, hacia arriba y abiertas, que crecen y se quedan
    /// [life] s.
    /// </summary>
    public void Spikes(Vector3 at, Vector3 up, Vector3 color, long n = 7, double length = 0.5, double life = 1.0, double size = 0.05)
    {
        var u = up.Normalized();
        var (t, b) = _tangents(u);
        for (long i = 0; i < n; i++)
        {
            var s = _take();
            double a = ((i * 2 * System.Math.PI) / n) + _rng.NextDouble() * 0.5;
            double open = 0.35 + 0.4 * _rng.NextDouble();
            var dir = (u + (((t * System.Math.Cos(a)) + (b * System.Math.Sin(a))) * open));
            dir.Normalize();
            double len = length * (0.6 + 0.4 * _rng.NextDouble());
            s.Pos.SetFrom(at + (dir * (len / 2L)));
            s.Vel.SetZero();
            s.Axis.SetFrom(dir);
            s.Life = life;
            s.Age = 0.0;
            s.Size = size;
            s.Stretch = len / (2L * size);
            s.Color.SetFrom(color);
        }
    }

    /// <summary>
    /// Un rayo que cae de [from] a [to] (§18.32): un zigzag de [segments]
    /// tramos finos y claros, breve, con una rama.
    /// </summary>
    public void Lightning(Vector3 from, Vector3 to, Vector3 color, long segments = 7, double width = 0.025, double life = 0.22)
    {
        var along = to - from;
        double len = along.Length;
        if (len < 1e-4)
        {
            return;
        }
        var dir = along / len;
        var (t, b) = _tangents(dir);
        var pts = DartList<Vector3>.Of(new Vector3[] { from.Clone() });
        for (long i = 1; i < segments; i++)
        {
            double k = (double)i / segments;
            var off = ((t * (_rng.NextDouble() * 2L - 1L)) + (b * (_rng.NextDouble() * 2L - 1L))) * (len * 0.06);
            pts.Add(from + (along * k) + off);
        }
        pts.Add(to.Clone());
        void seg(Vector3 a, Vector3 c, double w)
        {
            var d = c - a;
            double l = d.Length;
            if (l < 1e-4)
            {
                return;
            }
            var s = _take();
            s.Pos.SetFrom((a + c) * 0.5);
            s.Vel.SetZero();
            s.Axis.SetFrom(d / l);
            s.Life = life;
            s.Age = 0.0;
            s.Size = w;
            s.Stretch = l / (2L * w);
            s.Near = 0.3;
            s.Color.SetFrom(color);
        }
        for (long i = 0; i < pts.Length - 1; i++)
        {
            seg(pts[i], pts[i + 1], width);
        }
        // Una rama corta desde el medio.
        var mid = pts[D.DivInt(segments, 2)];
        seg(mid, mid + ((dir + (t * 0.8)).Normalized() * (len * 0.18)), width * 0.7);
    }

    /// <summary>Dos tangentes de [n] (unitario).</summary>
    public static (Vector3, Vector3) _tangents(Vector3 n)
    {
        Vector3 a = (System.Math.Abs(n.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 1.0, 0.0);
        var t = n.Cross(a);
        t.Normalize();
        return (t, D.Also(n.Cross(t), o24_ => { o24_.Normalize(); }));
    }

    /// <summary>Chispas donde algo choca con la pared (lanzado desde fuera).</summary>
    public void Fizzle(Vector3 at)
    {
        Burst(at, Vector3.Create(1.6, 1.4, 0.9));
    }

    /// <summary>
    /// Las flechas en vuelo de este cuadro (`combate.md` §5): se dibujan
    /// donde las deja su física; las clavadas se encogen en 1 s.
    /// </summary>
    public void Arrows(DartList<Arrow> list)
    {
        for (long i = 0; i < MaxArrows; i++)
        {
            var a = _ar[i];
            if (i >= list.Length)
            {
                a.Alive = false;
                continue;
            }
            var f = list[i];
            a.Alive = true;
            a.From.SetFrom(f.Position);
            // Siempre la de su velocidad (la clavada guarda la del impacto): el
            // lugar de la lista cambia cuando se va otra, y una clavada se
            // quedaba con la dirección de la que estaba antes en ese lugar.
            if (f.Velocity.Length2 > 1e-6)
            {
                a.To.SetFrom(f.Velocity.Normalized());
            }
            a.T = 1L - f.Shown;
            a.Speed = f.Stuck ? 0.0 : f.Velocity.Length;
            a.Kind = f.Kind.Index;
        }
    }

    /// <summary>Saca la flecha [i] de la malla donde estaba.</summary>
    public void _clearArrow(long i)
    {
        var a = _ar[i];
        if (a.Shown >= 0)
        {
            _arrows[a.Shown].SetInstanceTransform(i, _zero);
        }
        a.Shown = -1;
    }

    public Spark _take()
    {
        var s = _sp[_nextSpark];
        _nextSpark = D.Mod((_nextSpark + 1), MaxSparks);
        s.Near = 1.0;
        s.Stretch = 1.0;
        s.Whole = false;
        s.Acc.SetZero();
        s.Axis.SetZero();
        return s;
    }

    /// <summary>
    /// Un punto de la estela del filo (§18.10): quieto, fino y breve.
    /// [near]: su fundido cercano (la hoja de la vista, a 0,2–0,6 u del
    /// ojo, usa [bladeNear], §18.16).
    /// </summary>
    public void Edge(Vector3 at, Vector3 color, double size = 0.022, double near = 0.4)
    {
        var s = _take();
        s.Pos.SetFrom(at);
        s.Vel.SetZero();
        s.Life = 0.16;
        s.Age = 0.0;
        s.Size = size;
        s.Near = near;
        s.Color.SetFrom(color);
    }

    public Vector3 _jitter(double k)
    {
        var o25_ = Vector3.Create(_rng.NextDouble() * 2L - 1L, _rng.NextDouble() * 2L - 1L, _rng.NextDouble() * 2L - 1L);
        o25_.Scale(k);
        return o25_;
    }

    /// <summary>
    /// Pone el muñeco con los pies en [at] (null lo quita), con la cara
    /// hacia [facing]. Un poste, un travesaño, el saco y la cabeza de paja.
    /// </summary>
    public void Dummy(Vector3 at, Vector3 facing = null)
    {
        var old = _dummyNode;
        if (old is not null)
        {
            Root.Remove(old);
        }
        _dummyNode = null;
        if (at is null)
        {
            return;
        }
        // Una sola malla (1 draw, `tutorial_combate.md` §2).
        var n = new Node(name: "muneco", mesh: new Mesh((_dummyGeo ??= _meshGeo(PracticePropMeshes.Sack(sackAt: TrainingDummyLook.SackY, crossbar: true, rope: true))), _propMat));
        var up = at.Normalized();
        // De +Y al «arriba» del lugar, y luego girado para mirar a [facing].
        var q = _orient(up);
        if (facing is not null)
        {
            var f = facing - (up * facing.Dot(up));
            if (f.Length2 > 1e-6)
            {
                var localF = q.Conjugated().Rotated(f.Normalized());
                q.SetFrom(q * Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), System.Math.Atan2(localF.X, localF.Z)));
            }
        }
        _dummyBase.SetFrom(q);
        n.Position = at;
        n.Rotation = q;
        _dummyNode = n;
        _dummySway = 0.0;
        Root.Add(n);
    }

    /// <summary>
    /// El muñeco recibió un golpe que viene en [dir] (del jugador al saco):
    /// se mece hacia allá y vuelve.
    /// </summary>
    public void DummyHit(Vector3 dir)
    {
        var n = _dummyNode;
        if (n is null)
        {
            return;
        }
        var local = _dummyBase.Conjugated().Rotated(dir);
        // Eje horizontal perpendicular al golpe (se inclina hacia donde va).
        _dummySwayAxis.SetValues(local.Z, 0.0, -local.X);
        if (_dummySwayAxis.Length2 < 1e-6)
        {
            _dummySwayAxis.SetValues(1.0, 0.0, 0.0);
        }
        _dummySwayAxis.Normalize();
        _dummySway = 1.0;
    }

    public void _tickDummy(double dt)
    {
        var n = _dummyNode;
        if ((n is null) || _dummySway <= 0L)
        {
            return;
        }
        _dummySway = System.Math.Max(0.0, _dummySway - (dt / 0.8));
        double t = 1L - _dummySway;
        double a = 0.28 * _dummySway * System.Math.Sin(t * System.Math.PI * 4L);
        n.Rotation = _dummyBase * Quaternion.AxisAngle(_dummySwayAxis, a);
    }

    public static Node _part(Geometry g, Material m, double x, double y, double z)
    {
        var o26_ = new Node(mesh: new Mesh(g, m));
        o26_.Position = Vector3.Create(x, y, z);
        return o26_;
    }

    public static MeshGeometry _meshGeo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    /// <summary>De +Y al «arriba» de [at], girado para que +Z mire a [facing].</summary>
    public Quaternion _place(Vector3 at, Vector3 facing)
    {
        var up = at.Normalized();
        var q = _orient(up);
        if (facing is not null)
        {
            var f = facing - (up * facing.Dot(up));
            if (f.Length2 > 1e-6)
            {
                var localF = q.Conjugated().Rotated(f.Normalized());
                q.SetFrom(q * Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), System.Math.Atan2(localF.X, localF.Z)));
            }
        }
        return q;
    }

    /// <summary>
    /// Pone la pieza [key] de clase [kind] con los pies en [at], de cara a
    /// [facing]; [kind] null la quita.
    /// </summary>
    public void Prop(string key, PropKind kind, Vector3 at = null, Vector3 facing = null)
    {
        var old = _propNodes.Remove(key);
        if (old is not null)
        {
            Root.Remove(old.Node);
        }
        if ((kind is null) || (at is null))
        {
            return;
        }
        Node arm = default;
        Node n = default;
        switch (kind)
        {
            case var c27_ when c27_ == PropKind.Sack:
                n = new Node(name: key, mesh: new Mesh((_sackGeo ??= _meshGeo(PracticePropMeshes.Sack(sackAt: TrainingDummyLook.SackY, cross: false))), _propMat));
                break;
            case var c28_ when c28_ == PropKind.Arm:
                // El brazo: un listón rojo que gira en el hombro (derecho del
                // muñeco), y la diana de frente en el pecho: se distingue de los
                // otros muñecos de lejos y se sabe dónde pegar (§3). Cuerpo y
                // brazo: 2 draws.
                n = new Node(name: key, mesh: new Mesh((_armBodyGeo ??= _meshGeo(PracticePropMeshes.Sack(sackAt: TrainingDummyLook.SackY, cross: false, diana: true))), _propMat));
                var o29_ = new Node(name: $"{key}-brazo", mesh: new Mesh((_armGeo ??= _meshGeo(PracticePropMeshes.Arm(PropLook.ArmLength))), _propMat));
                o29_.Position = Vector3.Create(-0.15, 0.46, 0.0);
                arm = o29_;
                n.Add(arm);
                break;
            case var c30_ when c30_ == PropKind.Target:
                // Un caballete con el disco: paja, anillo rojo y centro.
                n = new Node(name: key, mesh: new Mesh((_targetGeo ??= _meshGeo(PracticePropMeshes.Target(radius: PropLook.TargetRadius, y: PropLook.TargetY))), _propMat));
                break;
            default: throw new DartStateError("switch");
        }
        var q = _place(at, facing);
        n.Position = at;
        n.Rotation = q;
        Root.Add(n);
        _propNodes[key] = new PropNode(n, q, arm);
    }

    /// <summary>
    /// El armero (`tutorial_combate.md` §2): un estante con los 4 estilos
    /// colgados; null lo quita. No se golpea.
    /// </summary>
    public void Rack(Vector3 at, Vector3 facing = null)
    {
        var old = _propNodes.Remove(_rackKey);
        if (old is not null)
        {
            Root.Remove(old.Node);
        }
        _bannerAt(at, facing);
        if (at is null)
        {
            return;
        }
        // Espada y escudo, mandoble, arco y bastón: 1 draw.
        var n = new Node(name: _rackKey, mesh: new Mesh((_rackGeo ??= _meshGeo(PracticePropMeshes.Rack())), _propMat));
        var q = _place(at, facing);
        n.Position = at;
        n.Rotation = q;
        Root.Add(n);
        _propNodes[_rackKey] = new PropNode(n, q, null);
    }

    public void _bannerAt(Vector3 rackAt, Vector3 facing)
    {
        var old = _banner;
        if (old is not null)
        {
            Root.Remove(old);
        }
        _banner = _flag = null;
        if (rackAt is null)
        {
            return;
        }
        const double h = 3.2;
        var flagMat = (_flagMat ??= D.Also(new UnlitMaterial(), o31_ => { o31_.BaseColorFactor = Vector4.Create(1.0, 0.62, 0.22, 1.0); }));
        var lampMat = (_lampMat ??= D.Also(new UnlitMaterial(), o32_ => { o32_.BaseColorFactor = Vector4.Create(1.0, 0.9, 0.6, 1.0); }));
        // El banderín cuelga del poste por su borde (+X del nodo).
        var flag = new Node();
        flag.Position = Vector3.Create(0.0, h - (PropLook.FlagWidth / 2L) - 0.05, 0.0);
        flag.Add(_part(new CuboidGeometry(Vector3.Create(PropLook.FlagLength, PropLook.FlagWidth, 0.02)), flagMat, PropLook.FlagLength / 2L, 0.0, 0.0));
        var q = _place(rackAt, facing);
        var n = new Node(name: "estandarte");
        n.Add(new Node(mesh: new Mesh(_meshGeo(PracticePropMeshes.BannerPole(h)), _propMat)));
        n.Add(flag);
        n.Add(_part(new SphereGeometry(radius: 0.1, segments: 8L, rings: 6L), lampMat, 0.0, h + 0.08, 0.0));
        // A la izquierda del armero, visto de frente.
        n.Position = rackAt + q.Rotated(Vector3.Create(-1.05, 0.0, -0.2));
        n.Rotation = q;
        Root.Add(n);
        _banner = n;
        _flag = flag;
    }

    public void _tickBanner()
    {
        var n = _banner;
        var flag = _flag;
        if ((n is null) || (flag is null))
        {
            return;
        }
        n.Visible = n.Position.DistanceTo(_camera) < PropLook.BannerRange;
        if (!n.Visible)
        {
            return;
        }
        // Ondea con el viento y la luz late despacio.
        double a = 0.5 * System.Math.Sin(_time * 1.7) + 0.18 * System.Math.Sin(_time * 4.3);
        flag.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), a);
        double k = 0.85 + 0.15 * System.Math.Sin(_time * 2.1);
        if (_lampMat is { } t33_) t33_.BaseColorFactor = Vector4.Create(k, 0.9 * k, 0.6 * k, 1.0);
    }

    /// <summary>La pieza [key] recibió un golpe que viene en [dir]: se mece.</summary>
    public void PropHit(string key, Vector3 dir)
    {
        var p = _propNodes[key];
        if (p is null)
        {
            return;
        }
        var local = p.Base.Conjugated().Rotated(dir);
        p.Axis.SetValues(local.Z, 0.0, -local.X);
        if (p.Axis.Length2 < 1e-6)
        {
            p.Axis.SetValues(1.0, 0.0, 0.0);
        }
        p.Axis.Normalize();
        p.Sway = 1.0;
    }

    /// <summary>
    /// El brazo del muñeco [key] (§3, dueño 2026-12-15: legible):
    /// - quieto, **cuelga** al costado sin moverse;
    /// - en el aviso ([warning] &gt; 0) se **alza** por el costado ([raise]),
    ///   **tiembla** y **brilla** en ámbar;
    /// - [swing] 0–1: un barrido horizontal de su derecha, por el frente, a
    ///   su izquierda.
    /// </summary>
    public void ArmPose(string key, double raise, double swing, double warning = 0.0)
    {
        var arm = (_propNodes[key] is { } t34_ ? t34_.Arm : default(Node));
        if (arm is null)
        {
            return;
        }
        double yaw = default;
        double pitch = default;
        if (swing > 0L)
        {
            // Suave al salir y al llegar: se lee el recorrido entero.
            double e = swing * swing * (3L - 2L * swing);
            yaw = ((-System.Math.PI) / 2L) + System.Math.PI * e;
            pitch = 0.0;
        }
        else
        {
            // Colgando (pitch +0,95: abajo y afuera, la punta sin tocar el
            // suelo) → alzado (−1,2: arriba), siempre por su costado.
            double shake = (warning > 0L) ? 0.09 * System.Math.Sin(_time * 45L) : 0.0;
            yaw = ((-System.Math.PI) / 2L) + shake;
            pitch = 0.95 - 2.15 * raise + shake;
        }
        arm.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), yaw) * Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), pitch);
        // El brillo ámbar del aviso, en todo el listón (como la mordida).
        if (warning > 0L || (swing > 0L && swing < 0.5))
        {
            var g = arm.GlobalTransform;
            var o = Vector3.Create(g[12L], g[13L], g[14L]);
            var dir = Vector3.Create(g[8L], g[9L], g[10L]);
            dir.Normalize();
            for (long i = 0; i < 2; i++)
            {
                double along = PropLook.ArmLength * (0.3 + 0.7 * _rng.NextDouble());
                Trail(o + (dir * along), Vector3.Create(3.0, 1.9, 0.4), size: 0.045);
            }
        }
    }

    public void _tickProps(double dt)
    {
        foreach (var p in _propNodes.Values)
        {
            p.Node.Visible = p.Node.Position.DistanceTo(_camera) < PropLook.DrawRange;
            if (p.Sway <= 0L)
            {
                continue;
            }
            p.Sway = System.Math.Max(0.0, p.Sway - (dt / 0.8));
            double t = 1L - p.Sway;
            double a = 0.28 * p.Sway * System.Math.Sin(t * System.Math.PI * 4L);
            p.Node.Rotation = p.Base * Quaternion.AxisAngle(p.Axis, a);
        }
    }

    /// <summary>
    /// Avanza efectos y fundidos. [camera]: para elegir las paredes que se
    /// dibujan (≤ [maxWalls], las más cercanas).
    /// </summary>
    public void Update(double dt, Vector3 camera)
    {
        _time += dt;
        _camera.SetFrom(camera);
        _tickDummy(dt);
        _tickProps(dt);
        _tickBanner();
        _tickRings(dt);
        // Paredes: fundido de la zona y latido suave de las runas.
        var walls = _walls.Values.ToList();
        walls.Sort((Wall a, Wall b) => D.Compare((a.Zone.Center.DistanceTo(camera) - a.Zone.Radius), b.Zone.Center.DistanceTo(camera) - b.Zone.Radius));
        for (long i = 0; i < walls.Length; i++)
        {
            var w = walls[i];
            // Sin sala (§18.1): la pared solo asoma a < 3 u del borde.
            double edge = D.Clamp((double)(1L - (System.Math.Abs((w.Zone.Radius - w.Zone.FlatDistance(camera))) / 3L)), 0.0, 1.0);
            double f = w.Zone.Fade * edge * 0.7;
            bool show = i < MaxWalls && f > 0.01;
            w.Node.Visible = show;
            if (show)
            {
                double pulse = 0.85 + 0.15 * System.Math.Sin(_time * 1.3 + w.Zone.Id);
                w.Mat.BaseColorFactor = Vector4.Create(w.Tint.X, w.Tint.Y, w.Tint.Z, f * pulse);
            }
        }
        // Marcas: anillo tenue y disco que se llena.
        long k = 0;
        foreach ((Vector3 At, Vector3 Color, double Fill, double Radius) mk in _markList)
        {
            var up = mk.At.Normalized();
            _q.SetFrom(_orient(up));
            var pos = mk.At + (up * 0.05);
            _m.SetFromTranslationRotationScale(pos, _q, Vector3.Create(mk.Radius, 1.0, mk.Radius));
            _marks.SetInstanceTransform(k, _m);
            _c.SetValues(mk.Color.X, mk.Color.Y, mk.Color.Z, AreaAlpha);
            _marks.SetInstanceColor(k++, _c);
            double r = mk.Radius * mk.Fill;
            _m.SetFromTranslationRotationScale(pos + (up * 0.01), _q, Vector3.Create(r, 1.0, r));
            _marks.SetInstanceTransform(k, _m);
            _c.SetValues(mk.Color.X, mk.Color.Y, mk.Color.Z, AreaFillAlpha);
            _marks.SetInstanceColor(k++, _c);
        }
        for (long i = k; i < MaxMarks; i++)
        {
            _marks.SetInstanceTransform(i, _zero);
        }
        _marksNode.Visible = k > 0;
        _markList.Clear();
        // Chispas: nacen y mueren con fundido de tamaño.
        bool any = false;
        for (long i = 0; i < MaxSparks; i++)
        {
            var s = _sp[i];
            if (s.Life <= 0L)
            {
                continue;
            }
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                s.Life = 0.0;
                _sparks.SetInstanceTransform(i, _zero);
                continue;
            }
            if (s.Age < 0L)
            {
                continue;
            }
            any = true;
            s.Pos.AddScaled(s.Vel, dt);
            var o35_ = s.Vel;
            o35_.Scale(1L - 1.5 * dt);
            o35_.AddScaled(s.Acc, dt);
            double t = s.Age / s.Life;
            // Nunca en la cara de la cámara (§18.6): se achica y se apaga.
            double near = D.Clamp((double)((s.Pos.DistanceTo(_camera) - NearNone * s.Near) / ((NearFull - NearNone) * s.Near)), 0.0, 1.0);
            double fade = System.Math.Min(1.0, System.Math.Min(t * 8L, (1L - t) * 3L)) * near;
            double sz = s.Size * fade;
            if (s.Stretch > 1L)
            {
                // Alargada por donde va (o por su eje, las quietas, §18.32).
                Vector3 ax = (s.Axis.Length2 > 0.5) ? s.Axis : s.Vel;
                if (ax.Length2 > 1e-8)
                {
                    _q.SetFrom(Quaternion.FromTwoVectors(_yUp, ax.Normalized()));
                }
                else
                {
                    _q.SetValues(0.0, 0.0, 0.0, 1.0);
                }
                _m.SetFromTranslationRotationScale(s.Pos, _q, Vector3.Create(sz, (s.Whole ? s.Size : sz) * s.Stretch, sz));
            }
            else
            {
                _m.SetFromTranslationRotationScale(s.Pos, Quaternion.Identity(), Vector3.All(sz));
            }
            _sparks.SetInstanceTransform(i, _m);
            _c.SetValues(s.Color.X, s.Color.Y, s.Color.Z, fade);
            _sparks.SetInstanceColor(i, _c);
        }
        _sparksNode.Visible = any;
        // Flechas.
        System.Span<bool> arrows = stackalloc bool[4];
        bool trails = false;
        for (long i = 0; i < MaxArrows; i++)
        {
            var a = _ar[i];
            if ((!a.Alive) || a.To.Length2 < 0.5)
            {
                _clearArrow(i);
                _trails.SetInstanceTransform(i, _zero);
                continue;
            }
            // La estela: corta y fina detrás de las plumas (lo de 0,03 s, tope
            // 0,9 u). Antes medía hasta 5 u y la flecha se veía como una línea
            // (§18.30).
            if (a.Speed > 1L)
            {
                trails = true;
                double len = System.Math.Min(a.Speed * 0.03, 0.9);
                _q.SetFrom(Quaternion.FromTwoVectors(Vector3.Create(0.0, 0.0, 1.0), a.To));
                _m.SetFromTranslationRotationScale(a.From - (a.To * (ArrowMesh.Length + (len / 2L))), _q, Vector3.Create(0.005, 0.005, len / 2L));
                _trails.SetInstanceTransform(i, _m);
            }
            else
            {
                _trails.SetInstanceTransform(i, _zero);
            }
            arrows[a.Kind] = true;
            if (a.Shown != a.Kind)
            {
                _clearArrow(i);
            }
            a.Shown = a.Kind;
            // `to` guarda la dirección; `t` el encogerse de la clavada. La
            // malla tiene la punta en el origen: en vuelo, en la posición; la
            // clavada entra [buried] u (la punta y un poco de astil).
            // La quieta (clavada o tirada) se dibuja [restScale] veces más
            // grande: a tamaño real la tapaba el pasto (§18.32).
            double rest = (a.Speed > 0L) ? 1.0 : RestScale;
            double k2 = (1L - D.Clamp((double)a.T, 0.0, 1.0)) * rest;
            _q.SetFrom(ArrowPose.Rotation(a.To, a.From));
            _m.SetFromTranslationRotationScale((a.Speed > 0L) ? a.From : a.From + (a.To * (Buried * rest)), _q, Vector3.All(k2));
            _arrows[a.Kind].SetInstanceTransform(i, _m);
        }
        for (int i = 0; i < 4; i++)
        {
            _arrowsNode[i].Visible = arrows[i];
        }
        _trailsNode.Visible = trails;
    }

    /// <summary>Los anillos (§18.31): se abren rápido al principio y se apagan.</summary>
    public void _tickRings(double dt)
    {
        bool any = false;
        for (long i = 0; i < MaxRings; i++)
        {
            var r = _rg[i];
            if (r.Life <= 0L)
            {
                continue;
            }
            r.Age += dt;
            if (r.Age >= r.Life)
            {
                r.Life = 0.0;
                _rings.SetInstanceTransform(i, _zero);
                continue;
            }
            any = true;
            double t = r.Age / r.Life;
            double open = 1L - (1L - t) * (1L - t) * (1L - t);
            double rad = System.Math.Max(0.02, r.Radius * (0.15 + 0.85 * open));
            _q.SetFrom(_orient(r.Up));
            _m.SetFromTranslationRotationScale(r.Pos + (r.Up * 0.04), _q, Vector3.Create(rad, 1.0, rad));
            _rings.SetInstanceTransform(i, _m);
            _c.SetValues(r.Color.X, r.Color.Y, r.Color.Z, 0.85 * (1L - t));
            _rings.SetInstanceColor(i, _c);
        }
        _ringsNode.Visible = any;
        bool domes = false;
        for (long i = 0; i < MaxDomes; i++)
        {
            var d = _dm[i];
            if (d.Life <= 0L)
            {
                continue;
            }
            d.Age += dt;
            if (d.Age >= d.Life)
            {
                d.Life = 0.0;
                _domes.SetInstanceTransform(i, _zero);
                continue;
            }
            domes = true;
            double t = d.Age / d.Life;
            double open = 1L - (1L - t) * (1L - t);
            double rad = System.Math.Max(0.02, d.Radius * (0.35 + 0.65 * open));
            _q.SetFrom(_orient(d.Up));
            _m.SetFromTranslationRotationScale(d.Pos, _q, Vector3.Create(rad, rad * d.Squash, rad));
            _domes.SetInstanceTransform(i, _m);
            // Translúcida: se lee el borde que se infla sin tapar el blanco.
            double a = 0.45 * (1L - t * t);
            _domes.SetInstanceColor(i, D.Also(_c, o36_ => { o36_.SetValues(d.Color.X, d.Color.Y, d.Color.Z, a); }));
        }
        _domesNode.Visible = domes;
    }

    /// <summary>Draws de este cuadro (para el presupuesto, §11).</summary>
    public long Draws
    {
        get => _walls.Values.Where((Wall w) => w.Node.Visible).Length + (_marksNode.Visible ? 1L : 0L) + (_sparksNode.Visible ? 1L : 0L) + System.Linq.Enumerable.Count(_arrowsNode, n => n.Visible) + (_trailsNode.Visible ? 1L : 0L) + (_ringsNode.Visible ? 1L : 0L) + (_domesNode.Visible ? 1L : 0L);
    }
}

public partial class Wall
{
    public readonly FightZone Zone;
    public readonly global::Worldloom.Motor.Node Node;
    public readonly UnlitMaterial Mat;
    public readonly Vector3 Tint;

    public Wall(FightZone zone, global::Worldloom.Motor.Node node, UnlitMaterial mat, Vector3 tint)
    {
        this.Zone = zone;
        this.Node = node;
        this.Mat = mat;
        this.Tint = tint;
    }
}

public partial class Ring
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0);
    public readonly Vector3 Color = new Vector3(default(Vector3.CtorZero));
    public double Age = 0.0;
    public double Life = 0.0;
    public double Radius = 1.0;
    /// <summary>Las cúpulas: cuánto se achatan en su alto.</summary>
    public double Squash = 1.0;
}

public partial class Spark
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Vel = new Vector3(default(Vector3.CtorZero));
    /// <summary>Aceleración propia (las gotas que caen, §18.31); cero casi siempre.</summary>
    public readonly Vector3 Acc = new Vector3(default(Vector3.CtorZero));
    /// <summary>El eje de las alargadas quietas (astillas, rayo; cero: por donde va).</summary>
    public readonly Vector3 Axis = new Vector3(default(Vector3.CtorZero));
    /// <summary>Cuánto se alarga por su eje (1: redonda, §18.32).</summary>
    public double Stretch = 1.0;
    /// <summary>Al apagarse adelgaza sin acortarse (los tramos de un rayo).</summary>
    public bool Whole;
    public readonly Vector3 Color = new Vector3(default(Vector3.CtorZero));
    public double Age = 0.0;
    public double Life = 0.0;
    public double Size = 0.0;
    /// <summary>
    /// Escala de la distancia del fundido cercano (1: chispas; la estela
    /// del filo puede ir más cerca, [FightZoneView.edgeNear]).
    /// </summary>
    public double Near = 1.0;
}

public partial class FightZoneViewArrow
{
    public readonly Vector3 From = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 To = new Vector3(default(Vector3.CtorZero));
    public double T = 0.0;
    public double Speed = 0.0;
    /// <summary>De cuáles es, y en qué malla está puesta (−1: en ninguna).</summary>
    public int Kind = 0;
    public int Shown = -1;
    public bool Alive = false;
}

/// <summary>
/// Una pieza del claro a la vista: su nodo, su giro de base, el brazo (si
/// tiene) y el mecerse tras un golpe.
/// </summary>
public partial class PropNode
{
    public readonly global::Worldloom.Motor.Node Node;
    public readonly Quaternion Base;
    public readonly global::Worldloom.Motor.Node Arm;
    public readonly Vector3 Axis = Vector3.Create(1.0, 0.0, 0.0);
    public double Sway = 0.0;

    public PropNode(global::Worldloom.Motor.Node node, Quaternion @base, global::Worldloom.Motor.Node arm)
    {
        this.Node = node;
        this.Base = @base;
        this.Arm = arm;
    }
}
