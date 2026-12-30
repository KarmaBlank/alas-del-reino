// Traducido de features/raft/domain/raft_body.dart.
#nullable disable
namespace Worldloom.Features.Raft.Domain;


/// <summary>Lo que empuja a la balsa en un paso.</summary>
public partial class RaftDrive
{
    /// <summary>Remo (−1 atrás, 1 adelante) y giro (1 a la derecha).</summary>
    public readonly double Row;
    /// <summary>Remo (−1 atrás, 1 adelante) y giro (1 a la derecha).</summary>
    public readonly double Turn;
    public readonly bool Hoisted;
    /// <summary>Viento del clima (0..1) y hacia dónde sopla.</summary>
    public readonly double Wind;
    public readonly Vector3OfVector3 WindTo;
    /// <summary>El hechizo Soplo (0..1) y hacia dónde.</summary>
    public readonly double Blow;
    public readonly Vector3OfVector3 BlowTo;

    public RaftDrive(double row = 0.0, double turn = 0.0, bool hoisted = false, double wind = 0.0, Vector3OfVector3 windTo = null, double blow = 0.0, Vector3OfVector3 blowTo = null)
    {
        this.Row = row;
        this.Turn = turn;
        this.Hoisted = hoisted;
        this.Wind = wind;
        this.WindTo = windTo;
        this.Blow = blow;
        this.BlowTo = blowTo;
    }
}

/// <summary>
/// La balsa en el agua (`balsa_y_viento.md` §3): un cuerpo con paso fijo
/// que sigue la altura y la inclinación de las olas. Dart puro, en doble
/// precisión (a 12 500 u del centro la simple salta de a 1 mm).
/// </summary>
public partial class RaftBody
{
    public const double Step = 0.016666666666666666;
    public const double RowSpeed = 2.6;
    public const double BackSpeed = 1.3;
    public const double _drag = 0.25;
    public const double _calm = 0.12;
    public const double _keel = 2.5;
    public const double _heaveW = 9.0;
    public const double _tiltW = 6.0;
    public const double _maxTilt = 0.35;
    /// <summary>Lo que se hunde bajo la cubierta, y lo que asoma según la carga.</summary>
    public const double Draft = 0.16;
    public const double _probe = 0.2;
    /// <summary>Radio del agua y del fondo en una dirección unitaria.</summary>
    public readonly System.Func<Vector3OfVector3, double> Water;
    /// <summary>Radio del agua y del fondo en una dirección unitaria.</summary>
    public readonly System.Func<Vector3OfVector3, double> Floor;
    /// <summary>Dónde está el centro de los troncos, su radio y la proa (tangente).</summary>
    public readonly Vector3OfVector3 Radial;
    /// <summary>Dónde está el centro de los troncos, su radio y la proa (tangente).</summary>
    public readonly Vector3OfVector3 Bow;
    public double Radius;
    /// <summary>Rapidez a lo largo y de costado (u/s), giro (rad/s) y al subir.</summary>
    public double Speed = 0.0;
    /// <summary>Rapidez a lo largo y de costado (u/s), giro (rad/s) y al subir.</summary>
    public double Slip = 0.0;
    /// <summary>Rapidez a lo largo y de costado (u/s), giro (rad/s) y al subir.</summary>
    public double Spin = 0.0;
    /// <summary>Rapidez a lo largo y de costado (u/s), giro (rad/s) y al subir.</summary>
    public double Rise = 0.0;
    /// <summary>Pendiente a lo largo y de costado, y cuánto cambian.</summary>
    public double Pitch = 0.0;
    /// <summary>Pendiente a lo largo y de costado, y cuánto cambian.</summary>
    public double Roll = 0.0;
    /// <summary>Pendiente a lo largo y de costado, y cuánto cambian.</summary>
    public double _pitchV = 0.0;
    /// <summary>Pendiente a lo largo y de costado, y cuánto cambian.</summary>
    public double _rollV = 0.0;
    /// <summary>
    /// Lo que pedía el agua en el paso anterior: los resortes siguen también
    /// lo rápido que cambia, y no se atrasan en cada cresta.
    /// </summary>
    public double? _top;
    /// <summary>
    /// Lo que pedía el agua en el paso anterior: los resortes siguen también
    /// lo rápido que cambia, y no se atrasan en cada cresta.
    /// </summary>
    public double? _tp;
    /// <summary>
    /// Lo que pedía el agua en el paso anterior: los resortes siguen también
    /// lo rápido que cambia, y no se atrasan en cada cresta.
    /// </summary>
    public double? _tr;
    /// <summary>Toca el fondo.</summary>
    public bool Aground = false;
    public double _left = 0.0;
    /// <summary>
    /// El tiempo del agua del paso que corre: [water] la mira en ese
    /// instante, así 30 FPS dan lo mismo que 60.
    /// </summary>
    public double Time = 0.0;
    public readonly RaftBodySnap _was = new RaftBodySnap();
    public readonly RaftBodySnap _now = new RaftBodySnap();

    public RaftBody(Vector3OfVector3 pivot, Vector3OfVector3 bow, System.Func<Vector3OfVector3, double> water, System.Func<Vector3OfVector3, double> floor)
    {
        this.Water = water;
        this.Floor = floor;
        this.Radial = pivot.Normalized();
        this.Radius = pivot.Length;
        this.Bow = bow.Clone();
        _straighten();
        _save();
    }

    public static double Freeboard(double load)
    {
        return 0.17 - 0.09 * load;
    }

    /// <summary>A la derecha de la proa, vista desde arriba.</summary>
    public Vector3OfVector3 Side
    {
        get => Bow.Cross(Radial);
    }

    public void _straighten()
    {
        Radial.Normalize();
        var o1_ = Bow;
        o1_.Sub(Radial * Bow.Dot(Radial));
        o1_.Normalize();
    }

    /// <summary>Avanza [dt] s en pasos de [step]; no depende de los FPS.</summary>
    public void Advance(double dt, RaftLayout l, RaftDrive d, double now = 0.0)
    {
        _left = System.Math.Min(_left + dt, 0.25);
        while (_left >= Step - 1e-9)
        {
            _left -= Step;
            Time = now - _left;
            _was.Copy(_now);
            _tick(l, d);
            _save();
        }
    }

    public void _save()
    {
        var o2_ = _now;
        o2_.Radial.SetFrom(Radial);
        o2_.Bow.SetFrom(Bow);
        o2_.Radius = Radius;
        o2_.Pitch = Pitch;
        o2_.Roll = Roll;
    }

    public static double _force(double v)
    {
        return _drag * v * System.Math.Abs(v) + _calm * v;
    }

    public void _tick(RaftLayout l, RaftDrive d)
    {
        double slow = 1L - 0.4 * l.Load;
        var right = Side;
        // Lo que empuja a lo largo: remo, viento y soplo.
        double push = 0.0;
        if (l.Oar is not null)
        {
            push += _force(((d.Row >= 0L) ? RowSpeed : BackSpeed) * d.Row * slow);
        }
        double n = d.Hoisted ? RaftWind.Sails(l.Sails) : 0.0;
        void blow(double strength, Vector3OfVector3 to)
        {
            if ((n == 0) || strength <= 0L || (to is null))
            {
                return;
            }
            var flat = to - (Radial * to.Dot(Radial));
            if (flat.Length2 < 1e-9)
            {
                return;
            }
            flat.Normalize();
            push += n * _force(RaftWind.Speed(strength, Bow.Dot(flat)) * slow);
        }
        blow(d.Wind, d.WindTo);
        blow(d.Blow, d.BlowTo);
        double shove = 0.0;
        if (d.Blow > 0L && (d.BlowTo is not null))
        {
            // Al casco también lo corre un poco.
            push += 0.8 * d.Blow * Bow.Dot(d.BlowTo);
            shove = 1.5 * d.Blow * right.Dot(d.BlowTo);
        }
        Speed += (push - _force(Speed)) * Step;
        Slip += (shove - _keel * Slip) * Step;
        double heavy = 1L / (0.6 + 0.2 * l.HalfLength);
        double want = (l.Oar is null) ? 0.0 : d.Turn * heavy * (0.55 + 0.1 * D.Clamp((double)System.Math.Abs(Speed), 0.0, 4.0));
        Spin += (want - Spin) * Step * 2.2;
        // Mueve; si el fondo sube hasta los troncos, no avanza hacia allá.
        var r0 = Radial.Clone();
        var b0 = Bow.Clone();
        Radial.Add(((Bow * Speed) + (right * Slip)) * (Step / Radius));
        Radial.Normalize();
        double cs = System.Math.Cos(Spin * Step);
        double sn = System.Math.Sin(Spin * Step);
        Bow.SetFrom((Bow * cs) + (right * sn));
        _straighten();
        Aground = _shallow(l, Radial, Bow) < Draft;
        if (Aground && _climbs(l, right))
        {
            Radial.SetFrom(r0);
            Bow.SetFrom(b0);
            Speed *= 0.6;
            Slip = 0.0;
            Spin *= 0.6;
        }
        // Sigue la ola con resortes críticos.
        var s = Side;
        double hb = _height(Bow * l.HalfLength);
        double hs = _height(Bow * (-l.HalfLength));
        double hr = _height(s * l.HalfWidth);
        double hl = _height(s * (-l.HalfWidth));
        double mid = (_height(new Vector3OfVector3(default(Vector3OfVector3.CtorZero))) * 2L + hb + hs + hr + hl) / 6L;
        double top = mid + Freeboard(l.Load);
        double up = _rate(_top, top);
        _top = top;
        Rise += (_heaveW * _heaveW * (top - Radius) - 2L * _heaveW * (Rise - up)) * Step;
        Radius += Rise * Step;
        double tp = D.Clamp((double)((hb - hs) / (2L * l.HalfLength)), -_maxTilt, _maxTilt);
        double tr = D.Clamp((double)((hr - hl) / (2L * l.HalfWidth)), -_maxTilt, _maxTilt);
        double dp = _rate(_tp, tp);
        double dr = _rate(_tr, tr);
        _tp = tp;
        _tr = tr;
        _pitchV += (_tiltW * _tiltW * (tp - Pitch) - 2L * _tiltW * (_pitchV - dp)) * Step;
        Pitch += _pitchV * Step;
        _rollV += (_tiltW * _tiltW * (tr - Roll) - 2L * _tiltW * (_rollV - dr)) * Step;
        Roll += _rollV * Step;
    }

    public static double _rate(double? was, double now)
    {
        return (was is null) ? 0.0 : D.Clamp((double)((now - was.Value) / Step), -6.0, 6.0);
    }

    /// <summary>La altura donde se apoya: el agua o el fondo si no la hay.</summary>
    public double _height(Vector3OfVector3 off)
    {
        var d = ((Radial * Radius) + off);
        d.Normalize();
        return System.Math.Max(Water(d), Floor(d) + Draft);
    }

    /// <summary>
    /// Si hacia donde va el fondo sube. Se mira a [_probe] u, no en el paso
    /// mismo: así una ola que baja no parece tierra.
    /// </summary>
    public bool _climbs(RaftLayout l, Vector3OfVector3 right)
    {
        var v = (Bow * Speed) + (right * Slip);
        if (v.Length2 < 1e-10)
        {
            return System.Math.Abs(Spin) > 1e-4;
        }
        v.Scale(_probe / v.Length);
        double highest(Vector3OfVector3 at2)
        {
            var s = Side;
            double most = 0.0;
            foreach (var it3_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
            {
                long a = it3_.Item1;
                long b = it3_.Item2;
                var d = (at2 + (Bow * (a * l.HalfLength)) + (s * (b * l.HalfWidth)));
                d.Normalize();
                most = System.Math.Max(most, Floor(d));
            }
            return most;
        }
        var at = Radial * Radius;
        return highest(at + v) > highest(at) + 0.004;
    }

    /// <summary>La hondura del punto menos hondo bajo la balsa.</summary>
    public double _shallow(RaftLayout l, Vector3OfVector3 at, Vector3OfVector3 ahead)
    {
        var s = ahead.Cross(at);
        double least = DartDouble.Infinity;
        foreach (var it4_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
        {
            long a = it4_.Item1;
            long b = it4_.Item2;
            var d = ((at * Radius) + (ahead * (a * l.HalfLength)) + (s * (b * l.HalfWidth)));
            d.Normalize();
            least = System.Math.Min(least, Water(d) - Floor(d));
        }
        return least;
    }

    /// <summary>
    /// El marco de la obra ahora (interpolado entre dos pasos): su centro,
    /// arriba y su eje este.
    /// </summary>
    public (Vector3OfVector3 Center, Vector3OfVector3 East, Vector3OfVector3 Up) Frame(RaftLayout l)
    {
        double k = D.Clamp((double)(_left / Step), 0.0, 1.0);
        double mix(double a, double b2)
        {
            return a + (b2 - a) * k;
        }
        var r = ((_was.Radial * (1L - k)) + (_now.Radial * k));
        r.Normalize();
        var b = (_was.Bow * (1L - k)) + (_now.Bow * k);
        var s = b.Cross(r);
        var up = (r - (b * mix(_was.Pitch, _now.Pitch)) - (s * mix(_was.Roll, _now.Roll)));
        up.Normalize();
        b.Sub(up * b.Dot(up));
        b.Normalize();
        // Los ejes de la obra desde la proa: proa = este·bx + norte·bz, con
        // norte = este × arriba.
        var q = up.Cross(b);
        var east = (b * l.BowX) + (q * l.BowZ);
        var north = east.Cross(up);
        var center = (r * mix(_was.Radius, _now.Radius)) - (east * l.Cx) - (north * l.Cz);
        return (Center: center, East: east, Up: up);
    }

    /// <summary>La pone en el marco de su obra (al cargar, o si cambió de forma).</summary>
    public void SetFrame(RaftLayout l, Vector3OfVector3 center, Vector3OfVector3 up, Vector3OfVector3 east)
    {
        var u = up.Normalized();
        var e = (east - (u * east.Dot(u)));
        e.Normalize();
        var north = e.Cross(u);
        var p = center + (e * l.Cx) + (north * l.Cz);
        Radius = p.Length;
        Radial.SetFrom(p);
        Bow.SetFrom((e * l.BowX) + (north * l.BowZ));
        // La inclinación que ya traía, para que no salte.
        var r = p.Normalized();
        double along = u.Dot(r);
        _straighten();
        Pitch = (-u.Dot(Bow)) / along;
        Roll = (-u.Dot(Side)) / along;
        _save();
        _was.Copy(_now);
    }

    /// <summary>Lo que manda quien la mueve (§7) y cómo lo sigue el resto.</summary>
    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "r", DartList<double>.Of(new double[] { Radial.X, Radial.Y, Radial.Z }) },
            { "p", DartList<double>.Of(new double[] { Bow.X, Bow.Y, Bow.Z }) },
            { "v", DartList<double>.Of(new double[] { Speed, Slip, Spin }) },
        };
    }

    /// <summary>Se acerca a lo que mandó quien la mueve; [k] 1: de una.</summary>
    public void Follow(DartMap<string, object> j, double k)
    {
        var r = j["r"];
        var p = j["p"];
        var v = j["v"];
        if ((!(D.IsList(r))) || (!(D.IsList(p))) || (!(D.IsList(v))))
        {
            return;
        }
        if ((D.AsList<object>(r).Length != 3) || (D.AsList<object>(p).Length != 3) || (D.AsList<object>(v).Length != 3))
        {
            return;
        }
        double at(DartList<object> l, long i)
        {
            return (D.Num(l[i]));
        }
        Radial.SetFrom((Radial * (1L - k)) + (Vector3OfVector3.Create(at(D.AsList<object>(r), 0L), at(D.AsList<object>(r), 1L), at(D.AsList<object>(r), 2L)) * k));
        Bow.SetFrom((Bow * (1L - k)) + (Vector3OfVector3.Create(at(D.AsList<object>(p), 0L), at(D.AsList<object>(p), 1L), at(D.AsList<object>(p), 2L)) * k));
        Speed = at(D.AsList<object>(v), 0L);
        Slip = at(D.AsList<object>(v), 1L);
        Spin = at(D.AsList<object>(v), 2L);
        _straighten();
    }
}

public partial class RaftBodySnap
{
    public readonly Vector3OfVector3 Radial = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    public readonly Vector3OfVector3 Bow = new Vector3OfVector3(default(Vector3OfVector3.CtorZero));
    public double Radius = 0.0;
    public double Pitch = 0.0;
    public double Roll = 0.0;

    public void Copy(RaftBodySnap o)
    {
        Radial.SetFrom(o.Radial);
        Bow.SetFrom(o.Bow);
        Radius = o.Radius;
        Pitch = o.Pitch;
        Roll = o.Roll;
    }
}
