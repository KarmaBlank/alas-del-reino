#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>V en el aire (`criaturas.md` §7.1.1): la que vuela viene, y si se monta te atrapa.</summary>
public partial class CreatureController
{
    /// <summary>La que viene a atraparte: cuánto lleva y cuánto tarda (s).</summary>
    (CreatureControllerLive Who, double T, double Time)? _airCall;

    double _airHeight()
    {
        var p = Game.LocalState.Rider.Position;
        return p.Length - Game.FlightWorld.SurfaceRadius(p.Normalized());
    }

    /// <summary>Estás en el aire de verdad, no en un salto.</summary>
    bool _upInAir() => _medium() == SummonMedium.Air && _airHeight() > AirCatch.Low;

    void _callInAir(long i)
    {
        var comp = Party.Party[i];
        bool carries = comp.Genome.Rideable && MountTuning.Flies(comp.Species);
        if (!carries && !CompanionFlight.Flies(comp.Species))
        {
            _say($"{comp.Name} no puede venir aquí", detail: "En el aire solo vienen las que vuelan");
            return;
        }
        Party.Choose(i, Terrain.ShallowWater);
        _sayGoodbye();
        var r = Game.LocalState.Rider;
        double height = _airHeight();
        var l = _takeBack(comp.Genome.Seed, comp.Species, comp.Genome.Growth);
        if (l is null)
        {
            l = _makeLive("compañera", comp.Genome, r.Position + _airPath(comp.Genome, 0, height), reduced: false, heading: Parting.Flat(r.Forward, r.Up));
            l.Body.Airborne = true;
        }
        l.Brain.State = BrainStateOfCreatureBrain.Follow;
        _companion = l;
        _airCall = carries ? (l, 0, AirCatch.Time(height, -r.Velocity.Dot(r.Up))) : null;
        _saveNow();
    }

    /// <summary>Silbar cayendo con la que vuela ya afuera: también viene y te atrapa.</summary>
    bool _catchMe(CreatureControllerLive l)
    {
        if (_riding || !_upInAir() || !l.Genome.Rideable || !MountTuning.Flies(l.Genome.Species)) return false;
        var r = Game.LocalState.Rider;
        if (_airCall is null) _airCall = (l, 0, AirCatch.Time(_airHeight(), -r.Velocity.Dot(r.Up)));
        return true;
    }

    Vector3 _airPath(CreatureGenome g, double k, double height)
    {
        var r = Game.LocalState.Rider;
        var up = r.Up;
        var ahead = Parting.Flat(r.Forward, up);
        var (back, side, down) = AirCatch.At(k, g.Size, height);
        return ahead * -back + up.Cross(ahead) * side - up * down;
    }

    /// <summary>Un paso de la que viene. Devuelve si la llevó.</summary>
    bool _airCallStep(CreatureControllerLive l, double dt)
    {
        if (_airCall is not { } call || !ReferenceEquals(call.Who, l)) return false;
        var r = Game.LocalState.Rider;
        // Tocaste suelo o agua, te subiste a otra o se fue: sigue contigo como siempre.
        if (_riding || Game.BirdBusy || l.Leaving || !ReferenceEquals(l, _companion) || r.IsGrounded || r.InWater)
        {
            _airCall = null;
            return false;
        }
        double t = call.T + dt, height = _airHeight();
        var b = l.Body;
        var saddle = r.Position - r.Up * b.SaddleRise(TravelerBody.SaddleGap);
        if (t >= call.Time)
        {
            _airCall = null;
            b.Teleport(b.Center + (saddle - b.SaddleSpine));
            if (Game.HookLine is not null) Game.HookOff();
            _mount(l);
            Game.TakeWing();
            return true;
        }
        _airCall = (l, t, call.Time);
        b.Airborne = true;
        b.FlapDrive = 1.0;
        b.Gliding = false;
        var gap = saddle + _airPath(l.Genome, t / call.Time, height) - b.SaddleSpine;
        // El camino manda: lo que el cuerpo no alcanza a seguir se corre, sin dejarla atrás.
        if (gap.Length > 1.5) b.Teleport(b.Center + gap);
        var next = _airPath(l.Genome, (t + 0.05) / call.Time, height) - _airPath(l.Genome, t / call.Time, height);
        b.DesiredVelocity.SetFrom(r.Velocity + next * 20.0 + gap * 6.0);
        b.FaceTarget = b.Center + Parting.Flat(r.Forward, r.Up) * 10.0;
        b.LookTarget = r.Position.Clone();
        b.Gesture = BodyGesture.Stand;
        return true;
    }
}
