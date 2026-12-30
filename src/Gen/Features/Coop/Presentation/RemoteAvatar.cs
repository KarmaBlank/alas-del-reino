// Traducido de features/coop/presentation/remote_avatar.dart.
#nullable disable
namespace Worldloom.Features.Coop.Presentation;


/// <summary>
/// Otro jugador dibujado (`coop.md` §6): el mismo viajero y la misma ave
/// que los nuestros, animados desde su estado.
///
/// Nada aparece de golpe: al entrar crece de 0 a 1 en [fadeTime] y al
/// irse se encoge; más allá de [farDistance] también se encoge (el
/// material no tiene transparencia, así que el fundido es de tamaño).
/// </summary>
public partial class RemoteAvatar
{
    public const double FadeTime = 0.5;
    public const double FarDistance = 2000.0;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly TravelerModel _traveler = new TravelerModel();
    public BirdModel _bird;
    public long _seed;
    // Marcos que encogen o agrandan cada modelo alrededor de su posición.
    public readonly Node _travelerFrame = new Node(name: "remoto-viajero");
    public readonly Node _birdFrame = new Node(name: "remoto-ave");
    public FlightState _rider;
    public double _appear = 0.0;
    public bool Leaving = false;
    public double _birdShown = 1.0;
    public readonly Vector3 _lastRider = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _lastBird = new Vector3(default(Vector3.CtorZero));

    public RemoteAvatar(global::Worldloom.Motor.Scene scene, RemotePlayer player)
    {
        this.Scene = scene;
        this._seed = player.BirdSeed;
        _travelerFrame.Add(_traveler.Root);
        _bird = new BirdModel(player.Genome);
        _birdFrame.Add(_bird.Root);
        var o1_ = Scene;
        o1_.Add(_travelerFrame);
        o1_.Add(_birdFrame);
    }

    /// <summary>
    /// Su viajero y su estado, si se le ve entero (la tela del planeo,
    /// `santuarios_y_mazmorras.md` §3.1).
    /// </summary>
    public (FlightState, TravelerModel)? Figure
    {
        get => (_appear > 0.999 && (!Leaving) && (_rider is not null)) ? ((FlightState, TravelerModel)?)((_rider, _traveler)) : ((FlightState, TravelerModel)?)(null);
    }

    /// <summary>Ya se encogió del todo tras [leaving]: se puede quitar.</summary>
    public bool Gone
    {
        get => Leaving && _appear <= 0L;
    }

    public void Update(RemotePlayer p, Vector3 camera, double dt)
    {
        if (p.BirdSeed != _seed)
        {
            // Cambió de ave: se rehace el modelo (pasa pocas veces).
            _seed = p.BirdSeed;
            _birdFrame.Remove(_bird.Root);
            _bird = new BirdModel(p.Genome);
            _birdFrame.Add(_bird.Root);
        }
        var s = p.View;
        bool far = s.Active.Position.DistanceTo(camera) > FarDistance;
        double want = ((!p.HasState) || Leaving || far) ? 0.0 : 1.0;
        double step = dt / FadeTime;
        _appear = (want > _appear) ? D.Clamp((double)(_appear + step), 0.0, want) : D.Clamp((double)(_appear - step), want, 1.0);
        double k = _appear * _appear * (3L - 2L * _appear);
        bool visible = k > 0.001;
        _travelerFrame.Visible = visible;
        _birdFrame.Visible = visible;
        if ((!visible) || (!p.HasState))
        {
            return;
        }
        bool riding = s.Mounted || s.Mounting;
        _rider = s.Rider;
        _traveler.SetGear(GearLook.Of(p.Armor, p.Trinket));
        _traveler.Update(s.Rider, dt, riding: riding, birdSpeed: System.Math.Abs(s.Bird.Body.Speed));
        // Despidió a su ave: se funde a lo lejos, y vuelve igual.
        double birdStep = dt / Ride.FadeTail;
        _birdShown = D.Clamp(_birdShown + ((s.Status == BirdStatus.Resting) ? -birdStep : birdStep), 0.0, 1.0);
        _bird.Shown = _birdShown;
        _bird.Root.Visible = _birdShown > 0.0;
        _bird.Update(s.Bird, dt);
        _lastRider.SetFrom(s.Rider.Position);
        _lastBird.SetFrom(s.Bird.Body.Position);
        _travelerFrame.LocalTransform = _scaleAround(s.Rider.Position, k);
        _birdFrame.LocalTransform = _scaleAround(s.Bird.Body.Position, k);
    }

    /// <summary>Sin datos del jugador (se fue): se encoge donde quedó.</summary>
    public void Shrink(double dt)
    {
        Leaving = true;
        _appear = D.Clamp((double)(_appear - (dt / FadeTime)), 0.0, 1.0);
        bool visible = _appear > 0.001;
        _travelerFrame.Visible = visible;
        _birdFrame.Visible = visible;
        if (!visible)
        {
            return;
        }
        double k = _appear * _appear * (3L - 2L * _appear);
        _travelerFrame.LocalTransform = _scaleAround(_lastRider, k);
        _birdFrame.LocalTransform = _scaleAround(_lastBird, k);
    }

    /// <summary>
    /// Escala [k] alrededor de [p] (los modelos ya vienen en coordenadas del
    /// mundo): T(p)·S(k)·T(−p).
    /// </summary>
    public static Matrix4 _scaleAround(Vector3 p, double k)
    {
        var m = Matrix4.Identity();
        if (k >= 0.999)
        {
            return m;
        }
        var t = p * (1L - k);
        return Matrix4.Create(k, 0.0, 0.0, 0.0, 0.0, k, 0.0, 0.0, 0.0, 0.0, k, 0.0, t.X, t.Y, t.Z, 1.0);
    }

    public void Dispose()
    {
        var o2_ = Scene;
        o2_.Remove(_travelerFrame);
        o2_.Remove(_birdFrame);
    }
}
