#nullable disable
namespace Worldloom.Features.Combat.Domain;

/// <summary>El ritmo con que ataca una salvaje (`combate_v3.md` §7.3).</summary>
public partial class Fighter
{
    /// <summary>Golpes que le quedan en esta cadena, y cuántos lleva.</summary>
    public long ChainLeft, ChainDone;
    /// <summary>Te corta el paso: el ataque que toca se cambia por el que alcanza lejos.</summary>
    public bool Pounce;
    /// <summary>El salto con el que se lanzó la última vez fue de esos.</summary>
    public bool LastPounce;
    /// <summary>Golpes leves seguidos que la encogieron, y hace cuánto fue el último.</summary>
    public long FlinchRow;
    public double SinceFlinch = 99;
    /// <summary>Segundos en que los golpes leves ya no la cortan.</summary>
    public double Braced;

    /// <summary>
    /// A esta distancia (u) ya no se la deja acercarse, por el largo de su cuerpo:
    /// es donde empieza a atacar aunque su golpe llegue menos. Sin esto una
    /// grande se quedaba esperando (`combate_v3.md` §7.3).
    /// </summary>
    public double HeldAt;

    public bool HeavyBody => Size >= 1.4;

    /// <summary>El ataque largo de su especie (embestida o salto), si lo tiene.</summary>
    public WildMove FarMove
    {
        get
        {
            foreach (var m in Pattern) if (m.Dash > 0) return m;
            return null;
        }
    }

    void WriteRhythm(DartMap<string, object> j)
    {
        if (ChainLeft > 0) j["cl"] = ChainLeft;
        if (ChainDone > 0) j["cd"] = ChainDone;
        if (Pounce) j["pc"] = 1L;
        if (LastPounce) j["lp"] = 1L;
        if (Braced > 0) j["bz"] = Braced;
    }

    void ReadRhythm(DartMap<string, object> j)
    {
        ChainLeft = D.WholeOrNull(j["cl"]) ?? 0;
        ChainDone = D.WholeOrNull(j["cd"]) ?? 0;
        Pounce = j["pc"] is not null;
        LastPounce = j["lp"] is not null;
        Braced = D.NumOrNull(j["bz"]) ?? 0.0;
    }
}

public partial class FightPlayer
{
    /// <summary>Está ocupado (tensa el arco, come, carga un hechizo): se le echan encima.</summary>
    public bool Busy;
    /// <summary>Hacia dónde se mueve (u/s, suave) y dónde estaba.</summary>
    public readonly Vector3 Vel = new Vector3(default(Vector3.CtorZero));
    readonly Vector3 _was = new Vector3(default(Vector3.CtorZero));
    bool _seen;

    public void Track(double dt)
    {
        if (dt <= 0) return;
        if (_seen)
        {
            var v = (Pos - _was) / dt;
            // Un teletransporte no es correr.
            if (v.Length > 40) v = v * 0.0;
            double k = 1 - System.Math.Exp(-dt * 8);
            Vel.SetFrom(Vel + (v - Vel) * k);
        }
        _seen = true;
        _was.SetFrom(Pos);
    }
}

public partial class ActionFight
{
    /// <summary>La preparación nunca baja de esto: siempre se ve venir.</summary>
    public const double MinWindup = 0.35;
    /// <summary>El segundo y el tercer golpe de la cadena se preparan más rápido y pegan menos.</summary>
    public const double ChainWindup = 0.75, ChainWeight = 0.75;
    /// <summary>Pega más seguido que antes, así que cada golpe pesa menos: el daño por minuto queda parecido.</summary>
    public const double Often = 0.65;
    /// <summary>En grupo se turnan: lo que espera de más por cada compañera que va por lo mismo (s).</summary>
    public const double TurnWait = 1.6;
    /// <summary>Golpes leves seguidos que la encogen antes de plantarse, y cuánto se planta (s).</summary>
    public const long FlinchMax = 2;
    public const double FlinchForget = 1.2, BraceTime = 1.6;
    /// <summary>Pasado este tramo de la preparación, un golpe leve ya no la corta.</summary>
    public const double Committed = 0.5;
    /// <summary>Qué parte de su carrera lleva mientras prepara la mordida o el zarpazo.</summary>
    public const double RunningWindup = 0.8;

    /// <summary>Cuántos golpes encadena esta vez: la chica 2–3, la pesada 1–2.</summary>
    static long ChainOf(Fighter w)
    {
        long r = D.Mod(w.Attacks * 5 + System.Math.Abs(w.C.Seed), 3);
        return w.HeavyBody ? (r == 0 ? 1 : 2) : (r == 0 ? 2 : 3);
    }

    /// <summary>
    /// Desde dónde arranca a preparar: los golpes cortos, corriendo. Si te alejas
    /// se acerca más antes, para no morder el aire.
    /// </summary>
    double StartRange(Fighter w, string key, Vector3 tp, double range)
    {
        if (w.Technique || w.Move.Dash > 0) return range * 0.95;
        double leaving = PlayerOf(key) is { } p ? p.Vel.Dot((tp - w.Pos).Normalized()) : 0;
        double closing = D.Clamp(w.RunSpeed * RunningWindup - System.Math.Max(0, leaving), -1.0, w.RunSpeed);
        return range * 0.95 + closing * _windupTime(w) * 0.7;
    }

    /// <summary>Si corres y no te alcanza con lo que toca, elige lo que llega lejos.</summary>
    void ChooseMove(Fighter w, string key, Vector3 tp, double dist)
    {
        w.Pounce = false;
        // Nunca dos seguidos: el siguiente es el que toca.
        if (w.LastPounce || w.Technique || w.Move.Dash > 0 || w.FarMove is not { } far) return;
        if (dist < w.MoveRange * 1.4 || dist > far.RangeFor(w.Reach) * 0.95) return;
        if (PlayerOf(key) is not { } p) return;
        // Te alejas, o estás ocupado: es su momento.
        double leaving = p.Vel.Dot((tp - w.Pos).Normalized());
        w.Pounce = p.Busy || leaving > w.RunSpeed * 0.45;
    }

    /// <summary>El paso de lado antes de volver: corto; en grupo, le deja el turno a otra.</summary>
    double WaitOf(Fighter w, string key)
    {
        double wait = PlayerOf(key) is { Busy: true } ? 0.0 : 0.1 + 0.02 * D.Mod(w.Attacks * 7 + w.C.Seed, 10);
        foreach (var o in Wild) if (o != w && !o.Tired && o.Target == key) wait += TurnWait;
        return wait;
    }

    FightPlayer PlayerOf(string key)
    {
        foreach (var p in Players.Values) if (p.Key == key) return p;
        return null;
    }

    /// <summary>
    /// A dónde apunta: a ti y, si corres, un poco adelante. Seguir derecho no
    /// salva; cambiar de rumbo, sí.
    /// </summary>
    Vector3 AimAt(Fighter w, string key, Vector3 tp)
    {
        if (w.Technique || PlayerOf(key) is not { } p) return tp;
        double left = w.State == BrainState.Windup ? System.Math.Max(0, _windupTime(w) - w.Timer) : 0;
        return tp + p.Vel * ((w.Move.Dash > 0 ? DashTime : BiteTime) + left);
    }

    /// <summary>Terminó un golpe: sigue la cadena o descansa.</summary>
    void AfterStrike(Fighter w, string key, Vector3 tp, double dist)
    {
        bool technique = w.Technique;
        w.Timer = 0.0;
        w.ChainLeft--;
        w.ChainDone++;
        w.Pounce = false;
        bool near = dist <= w.MoveRange * 1.8 + w.RunSpeed * 0.3;
        if (technique || w.ChainLeft <= 0 || w.TechniqueNext || !near)
        {
            w.State = BrainState.Recover;
            return;
        }
        w.Technique = false;
        _beginWindup(w, key, tp);
    }

    /// <summary>Al terminar la cadena; más larga, un poco más de aire.</summary>
    static double RecoverOf(Fighter w) =>
        w.LastMove.Recover / w.Rel * (0.75 + 0.15 * System.Math.Min(2, System.Math.Max(0, w.ChainDone - 1))) * (w.HeavyBody ? 1.25 : 1.0);

    /// <summary>
    /// Un golpe leve la encoge, pero no si ya se lanzó, si va por la mitad de su
    /// ataque o si está plantada. Dos seguidos y se planta: responde.
    /// </summary>
    bool Shrugs(Fighter f)
    {
        if (f.Rhythm) return false;
        if (f.Braced > 0 || f.State == BrainState.Strike) return true;
        if (f.State == BrainState.Windup && f.Timer >= _windupTime(f) * Committed) return true;
        f.FlinchRow = f.SinceFlinch < FlinchForget ? f.FlinchRow + 1 : 1;
        f.SinceFlinch = 0;
        if (f.FlinchRow <= FlinchMax) return false;
        f.FlinchRow = 0;
        f.Braced = BraceTime;
        return true;
    }
}
