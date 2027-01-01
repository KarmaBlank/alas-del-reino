// Traducido de features/scenery/presentation/rock_break_view.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// Las piedras que se pican, dibujadas con **su propia forma** lascada
/// (`recursos.md` §5.12): mientras una tiene lascas o se parte, la
/// escenografía no la dibuja ([hides]) y aquí va una copia con el mismo
/// registro (variante, giro, inclinación, ancho, tono y musgo), así el
/// cambio no se nota.
///
/// - picada: la misma piedra con una lasca por etapa ([chip]);
/// - partida: 4 pedazos que saltan con física ([shatter], [RockShard]),
///   se duermen, se hunden y se achican en 1 s.
/// </summary>
public partial class RockBreakView
{
    /// <summary>Dormido, el pedazo se hunde y se achica en esto (s).</summary>
    public const double _fadeTime = 1.0;
    public readonly PreprocessedMaterial Material;
    public readonly long Seed;
    public readonly Node Root = new Node(name: "rock-breaks");
    /// <summary>El registro de la piedra [id] si está cargada.</summary>
    public readonly System.Func<long, float[]> _recordOf;
    public readonly DartMap<long, Rock> _rocks = new DartMap<long, Rock>();
    /// <summary>
    /// Donde se anotan los cortes de cada piedra para el choque (los planos
    /// del pico, o vacío si se partió): `SceneryObstacles.rockCuts`.
    /// </summary>
    public DartMap<long, float[]> SolidCuts;
    /// <summary>Sube cuando cambia [hides] (la escenografía vuelve a filtrar).</summary>
    public long Revision = 0;

    public RockBreakView(PreprocessedMaterial material, long seed, System.Func<long, float[]> _recordOf)
    {
        this.Material = material;
        this.Seed = seed;
        this._recordOf = _recordOf;
    }

    public bool Hides(long id)
    {
        return _rocks.ContainsKey(id);
    }

    public IEnumerable<long> Ids
    {
        get => _rocks.Keys;
    }

    /// <summary>Está partiéndose (los pedazos siguen a la vista).</summary>
    public bool Breaking(long id)
    {
        return (_rocks[id] is { } t1_ ? t1_.Shards : default(DartList<Shard>)) is not null;
    }

    /// <summary>El color de piedra de [id] (para las lascas), o null.</summary>
    public Vector3 StoneColor(long id)
    {
        float[] r = (_rocks[id] is { } t2_ ? t2_.Record : default(float[])) ?? _recordOf(id);
        if (r is null)
        {
            return null;
        }
        return Vector3.Create((double)r[20], (double)r[21], (double)r[22]);
    }

    /// <summary>
    /// La piedra [id] con una lasca por cada lado de [sidesWorld] (en el
    /// mundo, en orden). False si no está cargada.
    /// </summary>
    public bool Chip(long id, DartList<Vector3> sidesWorld)
    {
        var c = _rocks[id] ?? _open(id);
        if (c is null)
        {
            return false;
        }
        if (c.Shards is not null)
        {
            return true;
        }
        if ((c.Chips == sidesWorld.Length) && (c.Whole is not null))
        {
            return true;
        }
        var local = D.Build(new DartList<Vector3>(), l3_ =>
        {
            foreach (var s in sidesWorld)
            {
                l3_.Add(c.ToLocal(s));
            }
        });
        (float[] Planes, RockSolid Solid) cut = RockBreaker.Chip(c.Full, local);
        c.Solid = cut.Solid;
        c.Chips = sidesWorld.Length;
        NoteCuts(SolidCuts, id, cut.Planes);
        if (c.Whole is { } t5_) t5_.Dispose(Root);
        c.Whole = new SceneryPiece(Material, c.Solid.Mesh, c.Record, Root, "piedra", shadowLods: new DartSet<long>());
        return true;
    }

    /// <summary>
    /// Anota los cortes de una piedra que sigue en pie. Golpeada pero aún sin
    /// lasca no hay cortes: choca entera, así que no se anota nada (vacío quiere
    /// decir partida, y dejaba la piedra sin choque y fuera del alcance del pico).
    /// </summary>
    public static void NoteCuts(DartMap<long, float[]> cuts, long id, float[] planes)
    {
        if (cuts is null) return;
        if (planes.Length == 0) cuts.Remove(id); else cuts[id] = planes;
    }

    /// <summary>
    /// La piedra [id] se parte (con sus lascas de [sidesWorld]): 4 pedazos
    /// que saltan. Devuelve dónde estaba su centro (para el polvo), o null
    /// si no está cargada.
    /// </summary>
    public Vector3 Shatter(long id, DartList<Vector3> sidesWorld)
    {
        var c = _rocks[id] ?? _open(id);
        if (c is null)
        {
            return null;
        }
        if (c.Shards is not null)
        {
            return c.World(c.Solid.Center);
        }
        if ((c.Whole is null) || (c.Chips != sidesWorld.Length))
        {
            c.Solid = RockBreaker.Chipped(c.Full, D.Build(new DartList<Vector3>(), l6_ =>
            {
                foreach (var s in sidesWorld)
                {
                    l6_.Add(c.ToLocal(s));
                }
            }));
        }
        if (c.Whole is { } t7_) t7_.Dispose(Root);
        c.Whole = null;
        // Partida: los pedazos no chocan, la piedra ya no está.
        if (SolidCuts is { } t8_) t8_[id] = new float[0L];
        // El giro de los cortes sale del id (el mismo en todas las PCs).
        double angle = ((double)((id * 2654435761L) & 0xFFFF) / 0xFFFF) * System.Math.PI;
        var parts = RockBreaker.Shatter(c.Solid, angle);
        var rockCenter = c.World(c.Solid.Center);
        c.Shards = new DartList<Shard>();
        for (long i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            var local = p.Center;
            var center = c.World(local);
            var corners = D.Build(new DartList<Vector3>(), l9_ =>
            {
                foreach (var v in p.Vertices)
                {
                    l9_.Add(c.World(v) - center);
                }
            });
            double size = 0.0;
            foreach (var k in corners)
            {
                size = System.Math.Max(size, k.Length);
            }
            var shard = RockShard.Burst(center, corners, rockCenter, c.Up, size, id * 31 + i);
            c.Shards.Add(new Shard(shard, center.Clone(), new SceneryPiece(Material, p.Mesh, c.Record, Root, "pedazo", shadowLods: new DartSet<long>())));
        }
        return rockCenter;
    }

    /// <summary>Avanza los pedazos (paso fijo) con el suelo [floor].</summary>
    public void Update(double dt, System.Func<Vector3, double> floor)
    {
        foreach (long id in _rocks.Keys.ToList())
        {
            var c = _rocks[id];
            var shards = c.Shards;
            if (shards is null)
            {
                continue;
            }
            c.Acc += dt;
            while (c.Acc >= RockShard.Step)
            {
                c.Acc -= RockShard.Step;
                foreach (var s in shards)
                {
                    s.Body.Advance(RockShard.Step, floor);
                }
            }
            bool alive = false;
            foreach (var s in shards)
            {
                if (s.Body.Asleep)
                {
                    s.Fade += dt;
                }
                double k = 1L - D.Clamp((double)(s.Fade / _fadeTime), 0.0, 1.0);
                if (k > 0L)
                {
                    alive = true;
                }
                _place(c, s, k);
            }
            if (!alive)
            {
                Forget(id);
            }
        }
    }

    public void _place(Rock c, Shard s, double k)
    {
        var b = s.Body;
        var up = b.Center.Normalized();
        var at = b.Center - (up * ((1L - k) * 0.05));
        var m = Matrix4.Translation(at);
        m.Multiply(Matrix4.Compose(new Vector3(default(Vector3.CtorZero)), b.Orientation, Vector3.All(System.Math.Max(k, 1e-3))));
        m.TranslateByVector3(-s.Center0);
        m.Multiply(c.Frame);
        s.Piece.Place(m);
    }

    /// <summary>
    /// Deja de dibujar la piedra [id] (vuelve a la escenografía si sigue
    /// entera, o ya no está).
    /// </summary>
    public void Forget(long id)
    {
        var c = _rocks.Remove(id);
        if (SolidCuts is { } t10_) t10_.Remove(id);
        if (c is null)
        {
            return;
        }
        if (c.Whole is { } t11_) t11_.Dispose(Root);
        foreach (var s in c.Shards ?? new DartList<Shard>())
        {
            s.Piece.Dispose(Root);
        }
        Revision++;
    }

    public Rock _open(long id)
    {
        float[] r = _recordOf(id);
        if (r is null)
        {
            return null;
        }
        var c = new Rock(r, RockSolid.Variant(Seed, SceneryRecordsLib.PrototypeOf(r, 0L)));
        _rocks[id] = c;
        Revision++;
        return c;
    }
}

/// <summary>Una piedra que se pica: su registro, su marco y su forma.</summary>
public partial class Rock
{
    public readonly float[] Record;
    public readonly Matrix4 Frame;
    public readonly RockSolid Full;
    public Vector3 X;
    public Vector3 Up;
    public Vector3 Z;
    public RockSolid Solid;
    public long Chips = -1;
    public SceneryPiece Whole;
    public DartList<Shard> Shards;
    public double Acc = 0.0;

    public Rock(float[] source, RockSolid full)
    {
        this.Full = full;
        this.Record = DartTyped.Float32ListFromList(source.Sublist(0L, SceneryRecordsLib.RecordStride));
        this.Frame = Matrix4.FromList(D.Wide(source.Sublist(0L, 16L)));
        // Una sola forma por capa: el prototipo 0.
        Record[28] = (float)(0.0);
        var lin = Frame.GetRotation();
        var o12_ = lin.GetColumn(0L);
        o12_.Normalize();
        X = o12_;
        var o13_ = lin.GetColumn(1L);
        o13_.Normalize();
        Up = o13_;
        var o14_ = lin.GetColumn(2L);
        o14_.Normalize();
        Z = o14_;
        Solid = Full;
    }

    /// <summary>Una dirección del mundo en el marco de la variante.</summary>
    public Vector3 ToLocal(Vector3 d)
    {
        return Vector3.Create(d.Dot(X), d.Dot(Up), d.Dot(Z));
    }

    /// <summary>Un punto de la variante en el mundo.</summary>
    public Vector3 World(Vector3 p)
    {
        return Frame.Transformed3(p);
    }
}

public partial class Shard
{
    public readonly RockShard Body;
    public readonly Vector3 Center0;
    public readonly SceneryPiece Piece;
    public double Fade = 0.0;

    public Shard(RockShard body, Vector3 center0, SceneryPiece piece)
    {
        this.Body = body;
        this.Center0 = center0;
        this.Piece = piece;
    }
}
