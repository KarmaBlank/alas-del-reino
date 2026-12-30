// Traducido de features/fishing/domain/fish_school.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>Un pez de un cardumen (`pesca_y_cocina.md` §5.1).</summary>
public partial class SchoolFish
{
    public readonly long Id;
    public readonly Vector3 Position;
    public readonly Vector3 Velocity;
    /// <summary>Reloj propio de la ondulación.</summary>
    public double Phase = 0.0;
    /// <summary>Aparecer o irse (0–1).</summary>
    public double Fade = 0.0;

    public SchoolFish(long id, Vector3 position, Vector3 velocity)
    {
        this.Id = id;
        this.Position = position;
        this.Velocity = velocity;
    }
}

/// <summary>
/// Un cardumen: peces de una especie alrededor de su casa, con boids
/// simples (separación, alineación, cohesión, volver a casa y huir del
/// nadador rápido). Sin física del mundo: se mantiene entre el fondo y la
/// superficie que le dice quien lo mueve.
/// </summary>
public partial class FishSchool
{
    public const double HomeRadius = 4.0;
    public const double Cruise = 0.6;
    public const double FleeSpeed = 3.0;
    public const double ScareDist = 1.5;
    public const double ScareSpeed = 2.5;
    /// <summary>
    /// Alcance de la mano buceando (`pesca_y_cocina.md` §5.2): radio
    /// alrededor de un punto [handAhead] delante de los ojos y el cono de
    /// la mirada (coseno de 50°).
    /// </summary>
    public const double HandReach = 0.5;
    /// <summary>
    /// Alcance de la mano buceando (`pesca_y_cocina.md` §5.2): radio
    /// alrededor de un punto [handAhead] delante de los ojos y el cono de
    /// la mirada (coseno de 50°).
    /// </summary>
    public const double HandAhead = 0.25;
    public static readonly double HandCone = System.Math.Cos((50L * System.Math.PI) / 180L);
    public readonly FishDef Def;
    /// <summary>Casa (en el agua, a media hondura).</summary>
    public readonly Vector3 Home;
    public readonly DartList<SchoolFish> Fish;
    /// <summary>Largo de cada pez (u).</summary>
    public readonly double Length;
    /// <summary>Hondura donde nadan: entre [floor] y [surface] (radios).</summary>
    public double Floor = 0.0;
    /// <summary>Hondura donde nadan: entre [floor] y [surface] (radios).</summary>
    public double Surface = 0.0;
    /// <summary>Se dispersó (el nadador fue rápido cerca): segundos que quedan.</summary>
    public double Scared = 0.0;
    public readonly Vector3 _sep = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _ali = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _coh = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _acc = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));

    public FishSchool(FishDef def, Vector3 home, DartList<SchoolFish> fish, double length)
    {
        this.Def = def;
        this.Home = home;
        this.Fish = fish;
        this.Length = length;
    }

    /// <summary>Un paso de [dt] con el nadador en [swimmer] yendo a [swimmerSpeed].</summary>
    public void Step(double dt, Vector3 swimmer, double swimmerSpeed)
    {
        if (Scared > 0L)
        {
            Scared -= dt;
        }
        long n = Fish.Length;
        for (long i = 0; i < n; i++)
        {
            var f = Fish[i];
            f.Fade = System.Math.Min(1.0, f.Fade + (dt / 0.8));
            _sep.SetZero();
            _ali.SetZero();
            _coh.SetZero();
            long near = 0;
            for (long j = 0; j < n; j++)
            {
                if (i == j)
                {
                    continue;
                }
                var o = Fish[j];
                double d2 = f.Position.DistanceToSquared(o.Position);
                if (d2 > 1.0)
                {
                    continue;
                }
                near++;
                _ali.Add(o.Velocity);
                _coh.Add(o.Position);
                if (d2 < Length * Length * 9L && d2 > 1e-12)
                {
                    var o1_ = _tmp;
                    o1_.SetFrom(f.Position);
                    o1_.Sub(o.Position);
                    o1_.Scale(1L / d2);
                    _sep.Add(_tmp);
                }
            }
            _acc.SetZero();
            if (near > 0)
            {
                _ali.Scale((double)1 / near);
                _acc.AddScaled(D.Also(_ali, o2_ => { o2_.Sub(f.Velocity); }), 0.8);
                _coh.Scale((double)1 / near);
                _acc.AddScaled(D.Also(_coh, o3_ => { o3_.Sub(f.Position); }), 0.6);
                _acc.AddScaled(_sep, Length * 0.6);
            }
            // Volver a casa (más fuerte cuanto más lejos).
            var o4_ = _tmp;
            o4_.SetFrom(Home);
            o4_.Sub(f.Position);
            double dHome = _tmp.Length;
            if (dHome > 1e-6)
            {
                _acc.AddScaled(_tmp, 0.15 + System.Math.Max((double)0L, dHome - HomeRadius) * 0.8);
            }
            // Huir del nadador rápido.
            var o5_ = _tmp;
            o5_.SetFrom(f.Position);
            o5_.Sub(swimmer);
            double dSw = _tmp.Length;
            bool fast = swimmerSpeed > ScareSpeed;
            if (dSw < ScareDist && fast)
            {
                Scared = 3.0;
            }
            if (dSw < ((Scared > 0L) ? ScareDist * 2.5 : ScareDist * 0.4) && dSw > 1e-6)
            {
                _acc.AddScaled(_tmp, 6L / dSw);
            }
            // Entre el fondo y la superficie.
            double r = f.Position.Length;
            if (r > 0L)
            {
                var o6_ = _tmp;
                o6_.SetFrom(f.Position);
                o6_.Scale(1L / r);
                if (r < Floor + Length * 2L)
                {
                    _acc.AddScaled(_tmp, 3.0);
                }
                if (r > Surface - Length * 2L)
                {
                    _acc.AddScaled(_tmp, -3.0);
                }
            }
            f.Velocity.AddScaled(_acc, dt);
            double top = (Scared > 0L) ? FleeSpeed : Cruise;
            double sp = f.Velocity.Length;
            if (sp > top)
            {
                f.Velocity.Scale(top / sp);
            }
            if (sp < Cruise * 0.3 && sp > 1e-9)
            {
                f.Velocity.Scale((Cruise * 0.3) / sp);
            }
            f.Position.AddScaled(f.Velocity, dt);
            if (!(double.IsFinite(f.Position.X) && double.IsFinite(f.Position.Y) && double.IsFinite(f.Position.Z) && double.IsFinite(f.Velocity.X) && double.IsFinite(f.Velocity.Y) && double.IsFinite(f.Velocity.Z)))
            {
                // Red de seguridad: nunca dejar un pez sin número.
                f.Position.SetFrom(Home);
                f.Velocity.SetZero();
            }
            f.Phase += dt * (1L + f.Velocity.Length * 2L);
        }
    }

    /// <summary>
    /// El pez más cercano a [p] a ≤ [reach] u, si el nadador va despacio y
    /// el cardumen no está disperso (§5.2).
    /// </summary>
    public SchoolFish Grabbable(Vector3 p, double swimmerSpeed, double reach = 0.3)
    {
        if (swimmerSpeed > ScareSpeed || Scared > 0L)
        {
            return null;
        }
        SchoolFish best = default;
        double bd = reach * reach;
        foreach (var f in Fish)
        {
            double d = f.Position.DistanceToSquared(p);
            if (d <= bd)
            {
                bd = d;
                best = f;
            }
        }
        return best;
    }

    /// <summary>
    /// El pez a mano: el más cercano a ≤ [handReach] del punto [handAhead]
    /// delante de [eye] en la dirección [look] (unitaria), dentro del cono
    /// de la mirada y ya visible (fundido ≥ 0,5). Null si no hay o si el
    /// cardumen está disperso. No mira la rapidez: eso lo decide quien
    /// agarra (§5.2).
    /// </summary>
    public SchoolFish InReach(Vector3 eye, Vector3 look)
    {
        if (Scared > 0L)
        {
            return null;
        }
        var hand = eye + (look * HandAhead);
        SchoolFish best = default;
        double bd = HandReach * HandReach;
        foreach (var f in Fish)
        {
            if (f.Fade < 0.5)
            {
                continue;
            }
            double d = f.Position.DistanceToSquared(hand);
            if (d > bd)
            {
                continue;
            }
            var o7_ = _tmp;
            o7_.SetFrom(f.Position);
            o7_.Sub(eye);
            double len = _tmp.Length;
            if (len > 1e-6 && (_tmp.Dot(look) / len) < HandCone)
            {
                continue;
            }
            bd = d;
            best = f;
        }
        return best;
    }

    /// <summary>Largo de un pez en u (a 1,5× de lo real, para que se vea).</summary>
    public static double LengthOf(long cm)
    {
        return cm * 0.0018;
    }
}
