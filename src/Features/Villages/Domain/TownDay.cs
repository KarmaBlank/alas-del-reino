#nullable disable
using System.Collections.Generic;
using M = System.Math;
namespace Worldloom.Features.Villages.Domain;

/// <summary>Un lugar del pueblo que no es casa: el almacén (Craft null) o donde trabaja un oficio.</summary>
public sealed record TownSpot(Craft? For, double U, double V, double Yaw, double H, double Radius)
{
    /// <summary>Donde se para quien lo usa: al frente.</summary>
    public (double U, double V) Front(double k) => (U + M.Cos(Yaw) * (Radius + 0.1 * k), V + M.Sin(Yaw) * (Radius + 0.1 * k));
}

public enum TownAct { Sleep, Work, Stow, Eat, Visit, Gather }

/// <summary>Un rato del día: a qué hora sale, por dónde, qué hace al llegar y si va cargado.</summary>
public sealed record TownLeg(double From, float[] Path, TownAct Act, bool Loaded);

/// <summary>
/// Los lugares y los caminos de un pueblo (`vida_y_economia.md` §13.3): función de la
/// aldea y su suelo. Los caminos rodean casas, vallas y puestos.
/// </summary>
public sealed class TownYard
{
    public readonly Village Town;
    public readonly TownSpot Store;
    /// <summary>Uno por oficio, en el orden de [Craft]; null si no cupo.</summary>
    public readonly TownSpot[] Spots = new TownSpot[7];
    readonly System.Func<double, double, double> _h;
    readonly double _cell, _half, _k;
    readonly int _n;
    readonly bool[] _block, _shut;
    // Lo de buscar caminos, que se reutiliza.
    readonly float[] _cost; readonly int[] _from, _seen; int _turn;
    readonly PriorityQueue<int, float> _open = new();
    /// <summary>Caminos que no encontró (van en línea recta).</summary>
    public int Lost { get; private set; }

    /// <summary>El del planeta [c], con el mismo suelo con que se planeó la aldea. Corre en otro hilo.</summary>
    public static TownYard For(PlanetConfig c, Village v)
    {
        var t = new TerrainSampler(c);
        var (e1, e2) = v.Basis;
        Vector3 At(double a, double b) => (v.Direction + (e1 * a + e2 * b) / c.Radius).Normalized();
        double Ground(Vector3 d) => t.Elevation(d.X, d.Y, d.Z) * c.MaxElevation;
        return new(v, (a, b) => Ground(At(a, b)), (a, b) =>
        {
            var d = At(a, b);
            double h = Ground(d);
            return h < 0.6 || t.LakeLevel(d.X, d.Y, d.Z) is { } lake && h < lake + 0.3;
        });
    }

    public TownYard(Village v, System.Func<double, double, double> ground, System.Func<double, double, bool> wet = null)
    {
        (Town, _h, _k) = (v, ground, v.Scale);
        double far = v.Radius;
        foreach (var b in v.Buildings) far = M.Max(far, M.Sqrt(b.U * b.U + b.V * b.V) + b.Width);
        _half = far + 1.5 * _k;
        _cell = 0.14 * _k;
        _n = (int)M.Ceiling(2 * _half / _cell);
        _block = new bool[_n * _n]; _cost = new float[_n * _n]; _from = new int[_n * _n]; _seen = new int[_n * _n];
        foreach (var b in v.Buildings)
            if (b.Kind != BuildingKind.Garden && b.Kind != BuildingKind.Wall) Box(b.U, b.V, b.Yaw, b.Depth / 2 + 0.05 * _k, b.Width / 2 + 0.05 * _k);
        foreach (var p in v.Plans)
        {
            if (p.Building >= 0) continue;
            foreach (var x in p.Pieces)
            {
                var (u, w) = p.UvOf(x.X, x.Z);
                // Cada tramo es una celda de largo; los postes y faroles, su grueso.
                double half = x.Type is Pieces.VallaTablas or Pieces.MuroBajo ? FolkHouses.C / 2 : 0.03;
                double ax = M.Cos(x.Yaw) * half, az = -M.Sin(x.Yaw) * half;
                var (u1, w1) = p.UvOf(x.X + ax, x.Z + az);
                for (int s = -4; s <= 4; s++) Disc(u + (u1 - u) * s / 4, w + (w1 - w) * s / 4, 0.05 * _k);
            }
        }
        if (wet is not null)
            for (int i = 0; i < _n; i += 4) for (int j = 0; j < _n; j += 4)
                if (wet((i + 2) * _cell - _half, (j + 2) * _cell - _half)) for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) if (i + a < _n && j + b < _n) _block[(i + a) * _n + j + b] = true;
        Store = Place(null, 0.42 * _k, 1.9 * _k, 0);
        for (int c = 0; c < 7; c++) Spots[c] = Place((Craft)c, 0.22 * _k, 2.4 * _k, c + 1);
        _shut = Shut();
    }

    /// <summary>Lo libre a lo que no se llega desde afuera: rincones entre casas.</summary>
    bool[] Shut()
    {
        var o = new bool[_n * _n];
        for (int i = 0; i < o.Length; i++) o[i] = true;
        var q = new Queue<int>();
        void Add(int i, int j) { int c = i * _n + j; if (!_block[c] && o[c]) { o[c] = false; q.Enqueue(c); } }
        for (int i = 0; i < _n; i++) { Add(i, 0); Add(i, _n - 1); Add(0, i); Add(_n - 1, i); }
        while (q.TryDequeue(out int c))
        {
            int i = c / _n, j = c % _n;
            if (i > 0) Add(i - 1, j); if (j > 0) Add(i, j - 1); if (i < _n - 1) Add(i + 1, j); if (j < _n - 1) Add(i, j + 1);
        }
        return o;
    }

    /// <summary>Cuánto se corre un lugar y dónde cae: el más cercano a la plaza donde cabe.</summary>
    TownSpot Place(Craft? c, double r, double ring, int salt)
    {
        double turn = TownLife.Roll(Town.Id, Town.Id, 0, 200 + salt) * M.Tau;
        for (double far = ring; far < _half - r; far += 0.35 * _k)
            for (int t = 0; t < 24; t++)
            {
                double a = turn + t * M.Tau / 24, u = M.Cos(a) * far, v = M.Sin(a) * far;
                if (!Clear(u, v, r + 0.32 * _k) || Street(u, v, r + 0.06 * _k) || Steep(u, v, r)) continue;
                var s = new TownSpot(c, u, v, M.Atan2(-v, -u), _h(u, v), r);
                Disc(u, v, r + 0.02 * _k);
                return s;
            }
        return null;
    }

    bool Steep(double u, double v, double r)
    {
        double lo = double.MaxValue, hi = double.MinValue;
        for (int n = 0; n < 8; n++) { double h = _h(u + M.Cos(n * M.PI / 4) * r, v + M.Sin(n * M.PI / 4) * r); lo = M.Min(lo, h); hi = M.Max(hi, h); }
        return hi - lo > r * 0.6;
    }

    bool Street(double u, double v, double r)
    {
        double rs = Town.StreetWidth / 2 + r;
        foreach (var l in Town.Streets)
            for (int i = 0; i + 1 < l.Length; i += 3) if ((u - l[i]) * (u - l[i]) + (v - l[i + 1]) * (v - l[i + 1]) < rs * rs) return true;
        return false;
    }

    int Cell(double x) => M.Clamp((int)((x + _half) / _cell), 0, _n - 1);
    double Mid(int i) => (i + 0.5) * _cell - _half;
    public bool Blocked(double u, double v) => _block[Cell(u) * _n + Cell(v)];

    bool Clear(double u, double v, double r)
    {
        for (int i = Cell(u - r); i <= Cell(u + r); i++) for (int j = Cell(v - r); j <= Cell(v + r); j++)
            if (_block[i * _n + j] && (Mid(i) - u) * (Mid(i) - u) + (Mid(j) - v) * (Mid(j) - v) < r * r) return false;
        // Ni dentro de una huerta.
        foreach (var b in Town.Buildings)
            if (b.Kind == BuildingKind.Garden && (b.U - u) * (b.U - u) + (b.V - v) * (b.V - v) < M.Pow(r + 0.6 * M.Max(b.Width, b.Depth), 2)) return false;
        return true;
    }

    void Disc(double u, double v, double r)
    {
        for (int i = Cell(u - r); i <= Cell(u + r); i++) for (int j = Cell(v - r); j <= Cell(v + r); j++)
            if ((Mid(i) - u) * (Mid(i) - u) + (Mid(j) - v) * (Mid(j) - v) <= r * r + _cell * _cell * 0.3) _block[i * _n + j] = true;
    }

    void Box(double u, double v, double yaw, double f, double s)
    {
        double c = M.Cos(yaw), n = M.Sin(yaw), r = M.Sqrt(f * f + s * s);
        for (int i = Cell(u - r); i <= Cell(u + r); i++) for (int j = Cell(v - r); j <= Cell(v + r); j++)
        {
            double x = Mid(i) - u, y = Mid(j) - v;
            if (M.Abs(x * c + y * n) <= f && M.Abs(-x * n + y * c) <= s) _block[i * _n + j] = true;
        }
    }

    /// <summary>La casilla libre más cercana.</summary>
    int Free(double u, double v)
    {
        int ci = Cell(u), cj = Cell(v);
        for (int r = 0; r < 40; r++)
        {
            int best = -1; double near = double.MaxValue;
            for (int i = M.Max(0, ci - r); i <= M.Min(_n - 1, ci + r); i++) for (int j = M.Max(0, cj - r); j <= M.Min(_n - 1, cj + r); j++)
            {
                if (M.Max(M.Abs(i - ci), M.Abs(j - cj)) != r || _shut[i * _n + j]) continue;
                double d = (Mid(i) - u) * (Mid(i) - u) + (Mid(j) - v) * (Mid(j) - v);
                if (d < near) (best, near) = (i * _n + j, d);
            }
            if (best >= 0) return best;
        }
        return ci * _n + cj;
    }

    /// <summary>El camino de un punto a otro, rodeando; null si no hay.</summary>
    public List<(double U, double V)> Way((double U, double V) a, (double U, double V) b)
    {
        int from = Free(a.U, a.V), to = Free(b.U, b.V), ti = to / _n, tj = to % _n;
        _turn++; _open.Clear();
        (_cost[from], _from[from], _seen[from]) = (0, -1, _turn);
        _open.Enqueue(from, 0);
        bool found = false;
        while (_open.TryDequeue(out int at, out float f))
        {
            if (at == to) { found = true; break; }
            int i = at / _n, j = at % _n;
            float here = _cost[at];
            if (f > here + Ahead(i, j) + 1e-3f) continue;
            for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++)
            {
                if (di == 0 && dj == 0) continue;
                int x = i + di, y = j + dj;
                if (x < 0 || y < 0 || x >= _n || y >= _n || _block[x * _n + y]) continue;
                // En diagonal no se cuela entre dos esquinas.
                if (di != 0 && dj != 0 && (_block[i * _n + y] || _block[x * _n + j])) continue;
                int to2 = x * _n + y;
                float c = here + (di != 0 && dj != 0 ? 1.41421f : 1f);
                if (_seen[to2] == _turn && _cost[to2] <= c) continue;
                (_seen[to2], _cost[to2], _from[to2]) = (_turn, c, at);
                _open.Enqueue(to2, c + Ahead(x, y));
            }
        }
        float Ahead(int i, int j) { int x = M.Abs(i - ti), y = M.Abs(j - tj); return M.Max(x, y) + 0.41421f * M.Min(x, y); }
        if (!found) return null;
        var cells = new List<(double U, double V)>();
        for (int at = to; at >= 0; at = _from[at]) cells.Add((Mid(at / _n), Mid(at % _n)));
        cells.Reverse();
        // Se queda con las esquinas que hacen falta: lo demás, en línea recta.
        var way = new List<(double U, double V)> { a };
        if (!Sees(a, cells[0]) || Blocked(a.U, a.V)) way.Add(cells[0]);
        int k = 0;
        while (k < cells.Count - 1)
        {
            int next = k + 1;
            for (int step = M.Min(cells.Count - 1 - k, 200); step > 1; step = step * 3 / 4) if (Sees(cells[k], cells[k + step])) { next = k + step; break; }
            way.Add(cells[k = next]);
        }
        way.Add(b);
        return way;
    }

    bool Sees((double U, double V) a, (double U, double V) b)
    {
        double du = b.U - a.U, dv = b.V - a.V;
        int n = (int)M.Ceiling(M.Sqrt(du * du + dv * dv) / (_cell * 0.45));
        for (int s = 0; s <= n; s++) if (Blocked(a.U + du * s / M.Max(1, n), a.V + dv * s / M.Max(1, n))) return false;
        return true;
    }

    /// <summary>Puntos (u, v, h) cada medio paso, siguiendo el suelo.</summary>
    void Lay(List<float> o, List<(double U, double V)> way)
    {
        for (int i = 0; i + 1 < way.Count; i++)
        {
            double du = way[i + 1].U - way[i].U, dv = way[i + 1].V - way[i].V;
            int n = (int)M.Max(1, M.Ceiling(M.Sqrt(du * du + dv * dv) / (0.4 * _k)));
            for (int s = i == 0 ? 0 : 1; s <= n; s++) { double u = way[i].U + du * s / n, v = way[i].V + dv * s / n; o.Add((float)u); o.Add((float)v); o.Add((float)_h(u, v)); }
        }
    }

    /// <summary>De [a] a [b]; sale y entra por la puerta si es su casa.</summary>
    float[] Path((double U, double V) a, (double U, double V) b, List<Vector3> outOf = null, List<Vector3> into = null)
    {
        var o = new List<float>();
        if (outOf is not null) foreach (var p in outOf) { o.Add((float)p.X); o.Add((float)p.Y); o.Add((float)p.Z); }
        var way = Way(a, b);
        if (way is null) Lost++;
        Lay(o, way ?? [a, b]);
        if (into is not null) for (int i = into.Count - 1; i >= 0; i--) { o.Add((float)into[i].X); o.Add((float)into[i].Y); o.Add((float)into[i].Z); }
        return [.. o];
    }

    /// <summary>De adentro al umbral de su casa; y el punto de afuera.</summary>
    (List<Vector3> Inside, (double U, double V) Door) HomeOf(Villager p)
    {
        foreach (var plan in Town.Plans)
        {
            if (plan.House is not { } h) continue;
            var s = plan.VillagePoint(h.Stand);
            if (M.Abs(s.X - p.Home.X) > 1e-3 || M.Abs(s.Y - p.Home.Y) > 1e-3) continue;
            var l = new List<Vector3> { p.Home, plan.VillagePoint(h.Threshold) };
            foreach (var a in h.Approach) l.Add(plan.VillagePoint(a));
            var o = plan.VillagePoint(h.Outside);
            return (l, (o.X, o.Y));
        }
        return (null, (p.Home.X, p.Home.Y));
    }

    /// <summary>Dónde trabaja hoy el vecino número [n] con ese oficio (varios en un puesto se reparten).</summary>
    public (double U, double V) WorkOf(Villager p, Craft c, int nth)
    {
        if (c == Craft.Farmer)
        {
            var f = new List<Building>();
            foreach (var b in Town.Buildings) if (b.Kind == BuildingKind.Garden) f.Add(b);
            if (f.Count > 0)
            {
                var g = f[nth % f.Count];
                double s = (((nth / f.Count * 0.37 + 0.25) % 1) - 0.5) * g.Width * 0.7;
                return (g.U - M.Sin(g.Yaw) * s, g.V + M.Cos(g.Yaw) * s);
            }
        }
        if (Spots[(int)c] is not { } at) return (p.Work.X, p.Work.Y);
        double a = at.Yaw + (nth % 2 == 0 ? 1 : -1) * ((nth + 1) / 2) * 1.05, r = at.Radius + 0.07 * _k;
        return (at.U + M.Cos(a) * r, at.V + M.Sin(a) * r);
    }

    /// <summary>El día [day] de cada uno; null para quien no sigue esto (el sereno, el maestro).</summary>
    public TownLeg[][] Day(Craft[] crafts, long day, double secondsPerHour)
    {
        var all = new TownLeg[Town.People.Length][];
        double pace = Routine.Speed * _k * secondsPerHour;
        var homes = new (List<Vector3> Inside, (double U, double V) Door)[all.Length];
        for (int i = 0; i < all.Length; i++) homes[i] = HomeOf(Town.People[i]);
        var nth = new int[7];
        int worker = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var p = Town.People[i];
            Craft? craft = TownBrief.Works(p) && worker < crafts.Length ? crafts[worker++] : null;
            if (p.Night || p.Role == VillagerRole.Master || p.Patrol is not null) continue;
            var (inside, door) = homes[i];
            (double U, double V) work = craft is { } c ? WorkOf(p, c, nth[(int)c]++) : (p.Work.X, p.Work.Y), plaza = (p.Plaza.X, p.Plaza.Y);
            var legs = new List<TownLeg>();
            var at = door;
            double now = Routine.WorkAt;
            bool home = true;
            void Go(double from, (double U, double V) to, TownAct act, double stay, bool loaded = false, bool back = false)
            {
                var path = Path(at, to, home ? inside : null, back ? inside : null);
                from = M.Max(from, now);
                legs.Add(new(from, path, act, loaded));
                now = from + Routine.Length(path) / pace + stay;
                (at, home) = (to, back);
            }
            Go(now, work, TownAct.Work, 1.2);
            // Cada uno come en otro lado de la plaza, no siempre en el mismo.
            double turn = TownLife.Roll(Town.Id, i, day, 300) * 1.2 - 0.6;
            (double U, double V) table = (plaza.U * M.Cos(turn) - plaza.V * M.Sin(turn), plaza.U * M.Sin(turn) + plaza.V * M.Cos(turn));
            if (Blocked(table.U, table.V)) table = plaza;
            bool carries = craft is not null && Store is not null;
            (double U, double V) drop = default;
            if (carries)
            {
                // Cada quien llega por su lado del almacén.
                double a = Store.Yaw + (i % 5 - 2) * 0.42, r = Store.Radius + 0.2 * _k;
                drop = (Store.U + M.Cos(a) * r, Store.V + M.Sin(a) * r);
                if (Blocked(drop.U, drop.V)) drop = Store.Front(_k);
                Go(9.6 + TownLife.Roll(Town.Id, i, day, 301) * 1.2, drop, TownAct.Stow, 0.25, loaded: true);
                Go(now, work, TownAct.Work, 0.6);
            }
            Go(12.3 + TownLife.Roll(Town.Id, i, day, 302) * 0.6, table, TownAct.Eat, 0.9);
            Go(now, work, TownAct.Work, 1.2);
            if (carries) Go(16.2 + TownLife.Roll(Town.Id, i, day, 303) * 0.8, drop, TownAct.Stow, 0.2, loaded: true);
            // Unos días pasa a ver a otro antes de la plaza.
            int other = (int)(TownLife.Roll(Town.Id, i, day, 304) * all.Length);
            if (other != i && now < 17.6 && TownLife.Roll(Town.Id, i, day, 305) < 0.4) Go(now, homes[other].Door, TownAct.Visit, 0.7);
            Go(carries ? now : Routine.PlazaAt, plaza, TownAct.Gather, 0.3);
            Go(Routine.HomeAt, door, TownAct.Sleep, 0, back: true);
            all[i] = [.. legs];
        }
        return all;
    }

    /// <summary>Dónde está a la hora [hour] quien sigue [legs]; devuelve qué rato del día es.</summary>
    public static TownLeg Pose(TownLeg[] legs, double shift, double hour, double secondsPerHour, VillagerPose o, double pace)
    {
        double hh = D.Mod(hour - shift, 24.0);
        if (hh < legs[0].From) hh += 24;
        int n = legs.Length - 1;
        while (n > 0 && legs[n].From > hh) n--;
        var l = legs[n];
        bool there = Routine._along(l.Path, (hh - l.From) * secondsPerHour * pace, o);
        o.Moving = !there;
        o.Working = there && l.Act is (TownAct.Work or TownAct.Stow);
        o.Visible = true;
        return l;
    }
}
