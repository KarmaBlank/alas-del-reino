#nullable disable
using System.Collections.Generic;
using Cell = (Worldloom.Engine.VectorMath.Vector3 At, bool Ground, Worldloom.Engine.VectorMath.Vector3 Up, Worldloom.Engine.VectorMath.Vector3 X, Worldloom.Engine.VectorMath.Vector3 Z);
namespace Worldloom.Features.Farm.Presentation;

/// <summary>Una huerta de vecinos en escena: sus celdas, en el mundo o en el marco del titán que la lleva.</summary>
public sealed class NeighborField
{
    public NeighborGarden G;
    public Village Of;
    public readonly Dictionary<long, Cell> Cells = [];
    /// <summary>Solo en un titán: el claro que la lleva y sus dibujos.</summary>
    public Node Carrier;
    public InstanceLayer Layer;
    public Node Node;
    public double Next, Born;
    public int Taken;
    public long TakenDay;
    public Vector3 Center;

    public Vector3 World(Vector3 p) => Carrier is null ? p : Carrier.LocalTransform.Transformed3(p.Clone());
    /// <summary>Un punto o (con [w] 0) una dirección del mundo, en su marco.</summary>
    public Vector3 Local(Vector3 p, double w)
    {
        if (Carrier is null) return p;
        var m = Carrier.LocalTransform;
        Vector3 x = Vector3.Create(m[0L], m[1L], m[2L]), y = Vector3.Create(m[4L], m[5L], m[6L]), z = Vector3.Create(m[8L], m[9L], m[10L]);
        var q = p - Vector3.Create(m[12L], m[13L], m[14L]) * w;
        return Vector3.Create(q.Dot(x), q.Dot(y), q.Dot(z));
    }
}

/// <summary>
/// Las huertas de las aldeas y del pueblo del titán (`granja.md` §4.8): se dibujan, se siembran
/// y se cosechan como las del jugador.
/// </summary>
public partial class FarmController
{
    readonly Dictionary<string, NeighborField> _fields = [];
    readonly Dictionary<string, Dictionary<long, (double At, string Plant)>> _fieldNotes = [];
    (NeighborField F, long Key)? _fieldAim;
    double _fieldScan;
    long _fieldRev;
    /// <summary>Cambia cuando hay que volver a mirar dónde crece pasto.</summary>
    long _fieldGrass;

    public static FarmController Live;

    public IEnumerable<NeighborField> Fields => _fields.Values;

    void _resetFields()
    {
        foreach (var f in _fields.Values) _dropField(f);
        _fields.Clear(); _fieldNotes.Clear(); _fieldAim = null; _fieldScan = 0; _fieldGrass++;
    }

    void _dropField(NeighborField f)
    {
        Game.FlightWorld.Obstacles.Remove(("granja", "vecinos", f.G.Id));
        f.Node?.Parent?.Remove(f.Node);
        foreach (long k in f.Cells.Keys) _view?.Remove(("vecinos", f.G.Id, k));
        _view?.Remove(("vecinos", f.G.Id, -1L));
    }

    NeighborGarden _garden(string id, long wide, long deep)
    {
        var g = new NeighborGarden(id, wide, deep, _seed ?? 0);
        if (_fieldNotes.TryGetValue(id, out var notes)) foreach (var (k, v) in notes) g.Touched[k] = v;
        return g;
    }

    void _updateFields(double dt)
    {
        if (_view is null) return;
        if ((_fieldScan -= dt) <= 0) { _fieldScan = 0.5; _scanFields(); }
        double now = _age;
        foreach (var f in _fields.Values)
        {
            if (_view.Clock < f.Next) continue;
            f.Next = _view.Clock + 1;
            bool near = f.World(f.Center).DistanceTo(Game.CameraPosition) < _shadowRange;
            foreach (var (k, c) in f.Cells)
            {
                var r = _plotRecords(c, k, f.G.At(k, now), now);
                if (f.Layer is null) _view.Put(("vecinos", f.G.Id, k), r, r.Length / _stride, shadow: near, born: f.Born);
                else { f.Layer.Remove(k); f.Layer.Put(k, r, new long[r.Length / _stride], born: f.Born, tier: PatchTier.Detail); }
            }
        }
    }

    void _scanFields()
    {
        var cam = Game.CameraPosition;
        var keep = new HashSet<string>();
        if (VillageController.Live?.World is { } world && Game.Config is { } config)
            foreach (var v in world.Villages)
            {
                if (v.Direction.DistanceTo(cam.Normalized()) * config.Radius > v.Radius + _drawRange + 20) continue;
                int n = 0;
                foreach (var b in v.Buildings)
                {
                    if (b.Kind != BuildingKind.Garden) continue;
                    string id = $"v{v.Id}:{n++}";
                    var up = v.At(b.U, b.V, config.Radius);
                    if ((up * (config.Radius + b.Floor)).DistanceTo(cam) > _drawRange) continue;
                    keep.Add(id);
                    if (!_fields.ContainsKey(id)) _fields[id] = _villageField(id, v, b, up);
                }
            }
        foreach (var l in ColossusController.Live?._live ?? [])
        {
            if (l.Yard is not { } yard || !l.Kind.HasTown || l.Town is null) continue;
            var bed0 = ColossusYard.Beds[0];
            var at = yard.Root.LocalTransform.Transformed3(Vector3.Create(bed0.X, l.Kind.PlazaY * l.Kind.Scale, bed0.Z));
            if (at.DistanceTo(cam) > _drawRange * 1.5) continue;
            for (int n = 0; n < ColossusYard.Beds.Length; n++)
            {
                string id = $"t{l.Id}:{n}";
                keep.Add(id);
                if (_fields.TryGetValue(id, out var had) && ReferenceEquals(had.Carrier, yard.Root)) continue;
                if (had is not null) _dropField(had);
                _fields[id] = _titanField(id, l, ColossusYard.Beds[n]);
            }
        }
        foreach (var (id, f) in System.Linq.Enumerable.ToArray(_fields))
            if (!keep.Contains(id)) { _dropField(f); _fields.Remove(id); _fieldGrass++; }
    }

    NeighborField _villageField(string id, Village v, global::Worldloom.Features.Villages.Domain.Building b, Vector3 up)
    {
        var (e1, e2) = v.Basis;
        var w = Game.FlightWorld;
        var z = e1 * System.Math.Cos(b.Yaw) + e2 * System.Math.Sin(b.Yaw);
        z = (z - up * z.Dot(up)).Normalized();
        var x = up.Cross(z).Normalized();
        long wide = System.Math.Max(1, D.Floor(b.Width / BaseRules.Cell)), deep = System.Math.Max(1, D.Floor(b.Depth / BaseRules.Cell));
        var f = new NeighborField { G = _garden(id, wide, deep), Of = v, Born = _view.Clock };
        var at = up * w.FloorRadius(up);
        f.Center = at;
        Vector3 On(double a, double c)
        {
            var d = (at + x * (a - wide * BaseRules.Cell / 2) + z * (c - deep * BaseRules.Cell / 2)).Normalized();
            return d * w.FloorRadius(d);
        }
        foreach (long k in f.G.Cells())
        {
            var (i, j) = PlotRules.Unkey(k);
            var (cx, cz) = PlotRules.Center(i, j);
            var c = _measure(On, cx, cz, p => (p - at).Dot(up));
            // Donde tú no podrías arar, ellos tampoco.
            if (c.Ground) f.Cells[k] = c;
        }
        w.Obstacles.Put(("granja", "vecinos", id), BedBorder.Solids(f.Cells.Keys, e => { var s = _side(f.Cells[PlotRules.Key(e.I, e.J)], e); return (Along: s.X, At: s.At, Up: s.Up); }));
        _putBorder(f);
        _fieldGrass++;
        return f;
    }

    NeighborField _titanField(string id, global::Worldloom.Features.Colossi.Presentation.Live l, (double X, double Z, double Turn) bed)
    {
        var f = new NeighborField { G = _garden(id, ColossusYard.BedWide, ColossusYard.BedDeep), Of = l.Town.Town.Village, Born = _view.Clock, Carrier = l.Yard.Root };
        double y = l.Kind.PlazaY * l.Kind.Scale + ColossusCollider.Skin;
        f.Center = Vector3.Create(bed.X, y, bed.Z);
        foreach (long k in f.G.Cells())
        {
            var (p, x, z) = ColossusYard.BedCell(bed, k);
            f.Cells[k] = (At: Vector3.Create(p.X, y + ColossusYard.Turf, p.Z), Ground: true, Up: Vector3.Create(0, 1, 0), X: x, Z: z);
        }
        (f.Layer, f.Node) = _view.Carried($"huerta-{id}");
        f.Carrier.Add(f.Node);
        _putBorder(f);
        return f;
    }

    static Cell _side(Cell c, (long Dx, long Dz, long I, long J) e)
    {
        var at = c.At + c.X * (e.Dx * 0.35) + c.Z * (e.Dz * 0.35);
        return e.Dx != 0 ? (At: at, c.Ground, c.Up, X: c.Z, Z: -c.X) : (At: at, c.Ground, c.Up, c.X, c.Z);
    }

    void _putBorder(NeighborField f)
    {
        var edges = BedBorder.Of(f.Cells.Keys).Fence;
        var all = new float[edges.Length * _stride];
        for (long n = 0; n < edges.Length; n++) all.SetAll(n * _stride, _record(_side(f.Cells[PlotRules.Key(edges[n].I, edges[n].J)], edges[n]), 1.0, FarmView.Border));
        if (edges.Length == 0) return;
        if (f.Layer is null) _view.Put(("vecinos", f.G.Id, -1L), all, edges.Length, shadow: true, born: f.Born);
        else f.Layer.Put(-1L, all, new long[edges.Length], born: f.Born, tier: PatchTier.Detail);
    }

    /// <summary>Sobre la tierra de una huerta de vecinos no crece pasto.</summary>
    bool _fieldCovers(Vector3 p)
    {
        foreach (var f in _fields.Values)
        {
            if (f.Carrier is not null || f.Center.DistanceTo(p) > 6) continue;
            foreach (var c in f.Cells.Values)
            {
                var d = p - c.At;
                if (System.Math.Abs(d.Dot(c.X)) < 0.85 && System.Math.Abs(d.Dot(c.Z)) < 0.85) return true;
            }
        }
        return false;
    }

    /// <summary>La guardia del pico: la huerta de los vecinos tampoco se pica.</summary>
    bool _fieldNear(Vector3 p, double reach)
    {
        foreach (var f in _fields.Values)
            if (f.Carrier is null && f.Center.DistanceTo(p) < 12)
                foreach (var c in f.Cells.Values) if (c.At.DistanceTo(p) < reach + 0.35) return true;
        return false;
    }

    // ── Apuntar, cosechar y sembrar ────────────────────────────────────
    /// <summary>La celda de vecinos en la mira; pone su aviso. Devuelve si había algo que hacer ahí.</summary>
    bool _aimField()
    {
        _fieldAim = null;
        Vector3 eye = Game.CameraPosition, dir = _cameraForward();
        double best = 8;
        foreach (var f in _fields.Values)
        {
            if (f.World(f.Center).DistanceTo(_pos) > 9) continue;
            Vector3 e = f.Local(eye, 1), d = f.Local(dir, 0);
            foreach (var (k, c) in f.Cells)
            {
                double down = d.Dot(c.Up);
                if (down > -0.01) continue;
                double t = (c.At + c.Up * PlotRules.BedTop - e).Dot(c.Up) / down;
                if (t < 0 || t >= best) continue;
                var q = e + d * t - c.At;
                if (System.Math.Abs(q.Dot(c.X)) > 0.35 || System.Math.Abs(q.Dot(c.Z)) > 0.35 || f.World(c.At).DistanceTo(_pos) > PlotRules.Reach) continue;
                best = t;
                _fieldAim = (f, k);
            }
        }
        if (_fieldAim is not { } a) return false;
        var plot = a.F.G.At(a.Key, _age);
        var seed = _tool == Tool.Seed ? Plants.OfSeed(Camp.InHand.Id) : null;
        string hint = plot.Ripe(_age) ? $"Clic o E  Cosechar {DartString.ToLowerCase(plot.Def.Name)}{_whose(a.F, a.Key)}"
            : plot.Plant is null && seed is not null ? $"Clic  Sembrar {DartString.ToLowerCase(seed.Name)}"
            : plot.Plant is not null && _tool is not null ? $"{plot.Def.Name}  {D.Round(plot.Growth(_age) * 100)} %" : null;
        if (hint is null) { _fieldAim = null; return false; }
        _setHint(hint);
        var w = a.F.Cells[a.Key];
        Vector3 Turn(Vector3 v) => a.F.World(v) - a.F.World(Vector3.Create(0, 0, 0));
        _view?.ShowCells(DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)>.Of([(a.F.World(w.At), true, Turn(w.Up), Turn(w.X), Turn(w.Z))]),
            a.F.Carrier is null ? DartObject.Hash(a.F.G.Id, a.Key) : ++_fieldRev);
        return true;
    }

    static string _whose(NeighborField f, long key) => f.G.Mine(key) ? "" : " (de los vecinos)";

    bool _useField()
    {
        if (_fieldAim is not { } a) return false;
        var plot = a.F.G.At(a.Key, _age);
        if (plot.Ripe(_age)) { HarvestField(a.F, a.Key); return true; }
        if (plot.Plant is not null || _tool != Tool.Seed) return plot.Plant is not null && _tool is not null;
        var item = Camp.InHand.Id;
        if (Camp.Inventory.Count(item) < 1) return true;
        Camp.Spend(new DartMap<string, long> { { item, 1L } });
        _noteField(a.F.G.Id, a.Key, _age, Plants.OfSeed(item).Id, tell: true);
        return true;
    }

    IEnumerable<InteractOffer> _fieldOffers()
    {
        int n = 0;
        double now = _age;
        foreach (var f in _fields.Values)
        {
            if (f.World(f.Center).DistanceTo(_pos) > 5) continue;
            foreach (var (k, c) in f.Cells)
            {
                var at = f.World(c.At + c.Up * 0.08);
                if (at.DistanceTo(_pos) > 2.5) continue;
                var plot = f.G.At(k, now);
                if (!plot.Ripe(now)) continue;
                if (n++ >= 8) yield break;
                yield return new InteractOffer(key: $"vecinos:{f.G.Id}:{k}", point: at, radius: 0.12, reach: 1.2, label: $"E  Cosechar {DartString.ToLowerCase(plot.Def.Name)}{_whose(f, k)}", name: plot.Def.Name, act: () => { HarvestField(f, k); return true; });
            }
        }
    }

    public void HarvestField(NeighborField f, long key)
    {
        var plot = f.G.At(key, _age);
        if (!plot.Ripe(_age)) return;
        bool mine = f.G.Mine(key);
        Camp.Receive(PlotState.Harvest(plot.Def, PlantsLib.MixRoll(NeighborGarden.Hash(f.G.Id), key, D.Floor(_age))));
        _noteField(f.G.Id, key, _age, null, tell: true);
        if (mine) return;
        // Un poco no molesta; vaciarles la huerta, sí: falta comida y te quieren menos.
        var v = VillageController.Live;
        if (v is null) return;
        if (f.TakenDay != v.Day) (f.TakenDay, f.Taken) = (v.Day, 0);
        TownController.Live?.Ate(f.Of, 0.03);
        if (++f.Taken <= NeighborGarden.Free) return;
        foreach (var p in f.Of.People) v._progress.AddFriend(p.Id, -1);
        v.MarkChanged();
        if (f.Taken == NeighborGarden.Free + 1) v.Say("Deja algo para nosotros, que de eso comemos.", f.Of.Name, 5);
    }

    // ── Guardar y repartir ─────────────────────────────────────────────
    public void _noteField(string id, long key, double at, string plant, bool tell)
    {
        if (!_fieldNotes.TryGetValue(id, out var notes)) _fieldNotes[id] = notes = [];
        notes[key] = (at, plant);
        if (_fields.TryGetValue(id, out var f)) { f.G.Touched[key] = (at, plant); f.Next = 0; }
        _dirty = true;
        if (tell) Coop.Session?.SendGame(new DartMap<string, object> { { "k", "grvecino" }, { "v", _packFields(id, key) } });
    }

    /// <summary>[huerta, celda, hora, planta] de una, o de todas.</summary>
    DartList<object> _packFields(string only = null, long key = -1)
    {
        var o = new DartList<object>();
        foreach (var (id, notes) in _fieldNotes)
            foreach (var (k, t) in notes)
                if (only is null || (id == only && k == key)) o.Add(DartList<object>.Of([id, k, t.At, t.Plant]));
        return o;
    }

    void _readFields(object v)
    {
        if (!D.IsList(v)) return;
        foreach (var x in D.AsList<object>(v))
        {
            if (!D.IsList(x) || D.AsList<object>(x) is not { Length: 4 } l) continue;
            if (l[0] is not string id || !D.IsNum(l[1]) || !D.IsNum(l[2])) continue;
            var plant = l[3] as string;
            if (plant is not null && !System.Linq.Enumerable.Any(Plants.All, p => p.Id == plant)) continue;
            _noteField(id, D.Whole(l[1]), D.Num(l[2]), plant, tell: false);
        }
    }
}
