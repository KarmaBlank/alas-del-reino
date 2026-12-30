// La vida de los animales silvestres (`fauna_por_planeta.md` §8.6): manada,
// beber, descanso y acecho. Dominio puro y con semilla; barato: nadie mira a
// los vecinos uno por uno.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>Las cuentas de la vida en grupo, sin estado.</summary>
public static class FaunaLife
{
    /// <summary>Cada cuánto cambia el sitio de pasto de un grupo (s).</summary>
    public const double SpotEvery = 50.0;
    /// <summary>Lo más lejos de su casa que va el sitio del grupo (u).</summary>
    public const double SpotReach = 6.0;
    /// <summary>Lo suelto que va cada uno alrededor de su lugar (u).</summary>
    public const double Loose = 1.2;
    /// <summary>Hasta dónde busca agua desde su casa: anillos de 3, 6 y 9 u.</summary>
    public const long ShoreProbes = 24;
    /// <summary>A qué distancia elige presa el zorro (u).</summary>
    public const double PreyRange = 8.0;
    /// <summary>A qué distancia la presa lo nota y huye (u).</summary>
    public const double Pounce = 1.6;
    /// <summary>Lo que dura la carrera (s).</summary>
    public const double ChaseFor = 3.0;

    /// <summary>
    /// El corrimiento del sitio de pasto del grupo [group] a la hora
    /// [age] (s): el mismo para todos los suyos y en todas las PC.
    /// [reach] lo acorta para los que caminan despacio.
    /// </summary>
    public static (double X, double Z) Spot(long group, double age, double reach)
    {
        long slot = (long)System.Math.Floor(age / SpotEvery);
        double a = _unit(group, slot, 1UL) * 2.0 * System.Math.PI;
        double r = reach * System.Math.Sqrt(_unit(group, slot, 2UL));
        return (System.Math.Cos(a) * r, System.Math.Sin(a) * r);
    }

    /// <summary>¿Sirve [b] de presa para el zorro [fox]?</summary>
    public static bool IsPrey(AnimalAgent fox, AnimalAgent b)
    {
        return ((b.Def.Kind == AnimalKind.Rabbit) || (b.Def.Kind == AnimalKind.Pheasant))
            && (!b.Dead) && (!b.Hidden) && (!b.Calm) && (b.State != AnimalState.Flee)
            && b.Position.DistanceToSquared(fox.Position) <= PreyRange * PreyRange;
    }

    /// <summary>Un número en [0, 1) revuelto de tres enteros (splitmix64).</summary>
    static double _unit(long a, long b, ulong salt)
    {
        unchecked
        {
            ulong x = ((ulong)a * 0x9E3779B97F4A7C15UL) ^ ((ulong)b * 0xC2B2AE3D27D4EB4FUL) ^ (salt * 0x165667B19E3779F9UL);
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (x >> 11) * (1.0 / 9007199254740992.0);
        }
    }
}

public partial class AnimalAgent
{
    /// <summary>A quién acecha (solo el zorro).</summary>
    public AnimalAgent Quarry;
    double _drinkIn;
    double _huntIn;
    long _probe;
    readonly Vector3 _shore = new Vector3(default(Vector3.CtorZero));
    bool _hasShore;
    bool _toShore;
    /// <summary>La hora compartida del mundo (s) en este paso.</summary>
    double _age;
    /// <summary>Huye de [_panicFrom] y no de quien juega.</summary>
    bool _panicked;

    /// <summary>El zorro busca presa: despierto, tranquilo y ya es hora.</summary>
    public bool WantsPrey => (Def.Kind == AnimalKind.Fox) && (Quarry is null) && _huntIn <= 0 && ((State == AnimalState.Graze) || (State == AnimalState.Walk));

    void _seedLife()
    {
        // Un sorteo aparte: no corre los de su semilla.
        var r = new DartRandom(Id ^ 0x5EED);
        _drinkIn = 20.0 + 160.0 * r.NextDouble();
        _huntIn = 15.0 + 45.0 * r.NextDouble();
    }

    /// <summary>Le toca acechar a [prey]; null: no había y espera un rato.</summary>
    public void Hunt(AnimalAgent prey)
    {
        if (prey is null)
        {
            _huntIn = 10.0;
            return;
        }
        Quarry = prey;
        _enter(AnimalState.Stalk, 20.0);
    }

    /// <summary>
    /// Los relojes de la vida y el sondeo de la orilla: una consulta de agua
    /// cada vez ([ask], a 5 Hz), hasta 24 en toda su vida.
    /// </summary>
    void _stepLife(double dt, double worldAge, AnimalGround g, bool ask)
    {
        _age = double.IsNaN(worldAge) ? _clock : worldAge;
        _drinkIn -= dt;
        _huntIn -= dt;
        if (ask && _probe < FaunaLife.ShoreProbes && (Def.Kind != AnimalKind.Crab))
        {
            // Primero el anillo de cerca: la orilla que encuentre es la mejor.
            double r = 3.0 * (1 + (_probe / 8));
            _around(Home, System.Math.Cos((_probe % 8) * System.Math.PI / 4) * r, System.Math.Sin((_probe % 8) * System.Math.PI / 4) * r, _shore);
            _probe++;
            _tmp.SetFrom(_shore);
            _tmp.Normalize();
            if (g.IsWater(_tmp))
            {
                _hasShore = true;
                _probe = FaunaLife.ShoreProbes;
            }
        }
    }

    /// <summary>Deja en [out] el punto a ([x], [z]) u de [from], por el suelo.</summary>
    void _around(Vector3 from, double x, double z, Vector3 @out)
    {
        var up = Home.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = up.Cross(t);
        @out.SetFrom(from);
        @out.AddScaled(t, x);
        @out.AddScaled(b, z);
    }

    /// <summary>Lo que le falta hasta [p] por el suelo; deja el rumbo en [_want].</summary>
    double _groundWay(Vector3 p)
    {
        _want.SetFrom(p);
        _want.Sub(Position);
        _want.AddScaled(_up, -_want.Dot(_up));
        return _want.Length;
    }

    /// <summary>Terminó de comer: beber, echarse un rato o ir a otro sitio.</summary>
    void _nextErrand(double night)
    {
        if (_hasShore && _drinkIn <= 0)
        {
            _drinkIn = 90.0 + 90.0 * _rand.NextDouble();
            _goal.SetFrom(_shore);
            _enter(AnimalState.Walk, 6.0 + 1.6 * _groundWay(_goal) / (Def.WalkSpeed * Size));
            _toShore = true;
            return;
        }
        if ((Def.Activity == AnimalActivity.Always) && night > 0.5 && (Def.Kind != AnimalKind.Crab) && _rand.NextDouble() < 0.5)
        {
            _enter(AnimalState.Sleep, 20.0 + 20.0 * _rand.NextDouble());
            return;
        }
        _pickGoal();
        _enter(AnimalState.Walk, 14.0);
    }

    double _grazeTime() => 6.0 + 8.0 * _rand.NextDouble();

    /// <summary>Acecha y corre a su presa; nunca la alcanza (§8.6).</summary>
    void _stepHunt(double dt, bool seen)
    {
        var q = Quarry;
        bool lost = (q is null) || q.Dead || q.Hidden || q.Calm;
        double gap = lost ? 0.0 : Position.DistanceTo(q.Position);
        if (seen)
        {
            _endHunt();
            _enter(AnimalState.Alert, 4.0);
            return;
        }
        if (lost || _stateT <= 0 || gap > FaunaLife.PreyRange * 1.5)
        {
            _endHunt();
            _enter(AnimalState.Back, 30.0);
            return;
        }
        _groundWay(q.Position);
        if (State == AnimalState.Stalk)
        {
            Speed = _ease(Speed, Def.WalkSpeed * Size * 0.8, 3.0, dt);
            _turnToward(_want, 3.0, dt);
            if (gap < FaunaLife.Pounce)
            {
                q.Panic(Position, 0.05);
                _enter(AnimalState.Chase, FaunaLife.ChaseFor);
            }
            return;
        }
        // La presa puede dar la vuelta en un borde: ahí la deja.
        if (gap < 0.7)
        {
            Speed = 0.0;
            _endHunt();
            _enter(AnimalState.Alert, 3.0);
            return;
        }
        q._panicFrom.SetFrom(Position);
        Speed = _ease(Speed, System.Math.Min(Def.FleeSpeed, q.Def.FleeSpeed * 0.75), 3.0, dt);
        _turnToward(_want, 6.0, dt);
    }

    void _endHunt()
    {
        Quarry = null;
        _huntIn = 60.0 + 60.0 * _rand.NextDouble();
    }
}
