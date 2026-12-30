// Traducido de features/trailer/presentation/flight_clip.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Presentation;


/// <summary>
/// `--clip-vuelo` (`trailer.md` §6.1): en vez del tráiler, un vuelo montado
/// en una criatura con alas, para las redes. Baja hasta rozar el lago, sube
/// por encima del bosque y bordea la montaña. Vuela con la física de
/// siempre: el guion solo da las teclas y la cámara.
/// </summary>
public partial class FlightClip
{
    /// <summary>Qué montura: la primera de la lista del Códice con ese nombre.</summary>
    public static string Species = "León alado";
    /// <summary>
    /// Cuánto dura la toma (s) y cuánto vuela antes de grabar, para que
    /// empiece ya en marcha.
    /// </summary>
    public const double Seconds = 25.0;
    /// <summary>
    /// Cuánto dura la toma (s) y cuánto vuela antes de grabar, para que
    /// empiece ya en marcha.
    /// </summary>
    public const double _warmUp = 3.0;
    public readonly WorldGame Game;
    public readonly (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees) View;
    public readonly System.Action<string> Note;
    public double _t = 0.0;
    public double _air = 0.0;
    public double _turn = 0.0;
    public double _pitch = 0.0;
    public double _size = 1.0;
    public double _side = 0.0;
    public double _climbTo = 0.0;
    public bool _summoned = false;
    public readonly Vector3 _heading = new Vector3(default(Vector3.CtorZero));
    /// <summary>El rumbo con el que sale del giro.</summary>
    public readonly Vector3 _exit = new Vector3(default(Vector3.CtorZero));
    public double _low = DartDouble.Infinity;
    public double _top = 0.0;
    public double _fast = 0.0;

    public FlightClip(WorldGame game, (double Distance, Vector3 Look, double Open, Vector3 Peak, double PeakAngle, double PeakDistance, double PeakHeight, double Score, Vector3 Stand, double Trees) view, System.Action<string> note)
    {
        this.Game = game;
        this.View = view;
        this.Note = note;
    }

    public FlightState _r
    {
        get => Game.LocalState.Rider;
    }

    /// <summary>
    /// Antes de grabar: llama a la montura, se sube y sale volando. True
    /// cuando ya lleva [_warmUp] s en el aire.
    /// </summary>
    public bool Prepare(double dt)
    {
        _t += dt;
        var cc = CreatureController.Live;
        if (cc is null)
        {
            return false;
        }
        if (!_summoned)
        {
            WorldGame.HideBird = true;
            _stand();
            var all = D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                l1_.AddAll(PlanetCodex.Active.Species);
                l1_.AddAll(PlanetCodex.Active.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
                l1_.AddAll(CreatureFamilyLib.ClassicSpecies);
            }).Where(MountTuning.Flies);
            var sp = all.FirstWhere((SpeciesDef s) => s.Name == Species, orElse: () => ((SpeciesDef)(object)all.First));
            var g = CreatureGenome.Create(sp, 3L);
            _size = g.Size;
            var party = cc.Party.Party;
            if (party.Length >= CompanionParty.Size)
            {
                party.RemoveLast();
            }
            cc.Party.Add(new Companion(genome: g, name: sp.Name));
            cc.DebugSummon(party.Length - 1);
            _summoned = true;
            Note($"Montura: {sp.Name}, tamaño {D.ToStringAsFixed(g.Size, 2L)}.");
            return false;
        }
        if (!cc.Riding)
        {
            if (_t > 2L)
            {
                cc.DebugMount();
            }
            if (_t > 20L)
            {
                throw new DartStateError("No se pudo montar.");
            }
            return false;
        }
        if (_air == 0)
        {
            // Tras saltar 3 km hasta el lago, el terreno tarda en llegar con todo
            // su detalle; si no se espera, cambia de golpe en plena toma.
            if (!Game.TerrainSettled)
            {
                if (_t > 180L)
                {
                    throw new DartStateError("El terreno no terminó de cargar.");
                }
                return false;
            }
            Note($"Terreno completo a los {D.ToStringAsFixed(_t, 0L)} s.");
            var up = _r.Position.Normalized();
            var o2_ = _r;
            o2_.Position = up * (Game.FlightWorld.SurfaceRadius(up) + 30L);
            o2_.Mode = MotionMode.Airborne;
            o2_.Climb = 0.0;
            o2_.Speed = 9.0;
            _heading.SetFrom(_r.Forward);
        }
        _fly(dt);
        _camera(dt, 0.0);
        return _air >= _warmUp;
    }

    /// <summary>De pie tierra adentro, de cara al lago: de ahí sale volando.</summary>
    public void _stand()
    {
        var up = (View.Stand - (View.Look * 85.0)).Normalized();
        var o3_ = _r;
        o3_.Position = up * (Game.FlightWorld.SurfaceRadius(up) + 0.3);
        o3_.Forward = _flat(up, View.Look);
        o3_.Mode = MotionMode.Grounded;
        o3_.Climb = 0.0;
        o3_.Speed = 0.0;
    }

    /// <summary>Un cuadro de la toma, a [t] s de empezar. True: terminó.</summary>
    public bool Frame(double dt, double t)
    {
        _fly(dt);
        _camera(dt, t);
        double h = _height(_r.Position);
        _low = System.Math.Min(_low, h);
        _top = System.Math.Max(_top, h);
        _fast = System.Math.Max(_fast, _r.Speed);
        if (t >= 8L && t - dt < 8L)
        {
            Note($"A los 8 s: {D.S(_r.Position)}, rumbo {D.S(_heading)}.");
        }
        if (t < Seconds)
        {
            return false;
        }
        var o4_ = Game;
        o4_.DebugAir = null;
        o4_.FollowOverride(null, null, 0.0);
        Note(($"Vuelo: entre {D.ToStringAsFixed(_low, 1L)} y " + $"{D.ToStringAsFixed(_top, 1L)} u sobre el suelo, hasta " + $"{D.ToStringAsFixed(_fast, 1L)} u/s."));
        return true;
    }

    /// <summary>
    /// Hacia qué lado (−1 o 1, de [up] × adelante) hay menos cerros a la
    /// vista: ahí gira.
    /// </summary>
    public double _openSide()
    {
        var p = _r.Position;
        var up = p.Normalized();
        var fwd = _flat(up, _r.Forward);
        var right = up.Cross(fwd);
        right.Normalize();
        double hills(double s2)
        {
            double sum = 0.0;
            for (double a = 0.4; a <= 2.4; a += 0.25)
            {
                var d = (fwd * System.Math.Cos(a)) + (right * (System.Math.Sin(a) * s2));
                foreach (double u in DartList<double>.Unmodifiable(new double[] { 60.0, 120.0, 200.0, 320.0 }))
                {
                    sum += System.Math.Max((double)0L, _ground((p + (d * u)).Normalized()) - p.Length) / u;
                }
            }
            return sum;
        }
        double s = (hills(1.0) <= hills(-1.0)) ? 1.0 : -1.0;
        Note(($"Gira hacia {((s > 0L) ? "un lado" : "el otro")}: cerros " + $"{D.ToStringAsFixed(hills(1.0), 1L)} y {D.ToStringAsFixed(hills(-1.0), 1L)}."));
        return s;
    }

    public double _height(Vector3 p)
    {
        return p.Length - _ground(p.Normalized());
    }

    /// <summary>El suelo o el agua, lo que esté más alto.</summary>
    public double _ground(Vector3 up)
    {
        return System.Math.Max(Game.FlightWorld.SurfaceRadius(up), Game.FlightWorld.SeaRadius);
    }

    public void _fly(double dt)
    {
        _air += dt;
        var w = Game.FlightWorld;
        var p = _r.Position;
        var up = p.Normalized();
        var fwd = _flat(up, _r.Forward);
        // Cuánto lleva recorrido por el eje del lago, desde la orilla.
        double along = (p - View.Stand).Dot(View.Look);
        bool over = along > (-4L) && along < View.Open - 25L;
        // De frente al lago; pasada la mitad, sube girando hacia el lado
        // abierto, con el lago y la montaña alrededor.
        if (along > View.Open * 0.55 && (_side == 0))
        {
            _side = _openSide();
            const double a = 2.007128639793479;
            var right = up.Cross(fwd);
            right.Normalize();
            _exit.SetFrom((fwd * System.Math.Cos(a)) + (right * (System.Math.Sin(a) * _side)));
        }
        Vector3 goal = (_side == 0) ? View.Stand + (View.Look * (View.Open + 60L)) : p + (_exit * 100.0);
        bool high = _side != 0;
        var to = _flat(up, goal - p);
        double angle = System.Math.Atan2(to.Dot(up.Cross(fwd)), to.Dot(fwd));
        // Rozando el agua; sobre tierra, por encima de las copas y de lo más
        // alto que venga.
        if (high)
        {
            _climbTo += 2.6 * dt;
        }
        double want = _ground(up) + ((over && (!high)) ? (double)(3.2) : (double)(17L)) + _climbTo;
        for (double d = 8.0; d <= 64L; d += 8L)
        {
            var q = (p + (fwd * d)).Normalized();
            bool land = !w.IsWater(q);
            want = System.Math.Max(want, _ground(q) + (land ? (double)(15L) : (double)(3.2)) - d * 0.12 + _climbTo);
        }
        double gap = want - p.Length;
        double aim = D.Clamp((double)(gap * 0.14 - _r.Climb * 0.16), -0.8, 0.8);
        double k = 1L - System.Math.Exp((-3L) * dt);
        _turn += (D.Clamp((double)(angle * 1.6), -0.7, 0.7) - _turn) * k;
        _pitch += (aim - _pitch) * k;
        // Aletea para subir; bajando o parejo, planea y da un aletazo de vez
        // en cuando.
        double beat = (gap > 1.5) ? 0.62 : 2.4;
        Game.DebugAir = new FlightInput(turn: _turn, boost: true, pitch: _pitch, action: gap > (-3L) && (D.Mod(_air, beat)) < 0.1);
    }

    /// <summary>
    /// Empieza por delante, a un costado (se le ve la cara), pasa detrás al
    /// llegar al agua y termina de costado. Con un vaivén mínimo, como
    /// llevada a mano.
    /// </summary>
    public void _camera(double dt, double t)
    {
        var p = _r.Position;
        var up = p.Normalized();
        var o5_ = _heading;
        o5_.Add(D.Also((_flat(up, _r.Forward) - _heading), o6_ => { o6_.Scale(1L - System.Math.Exp((-1.8) * dt)); }));
        o5_.SetFrom(_flat(up, _heading));
        double swing = 2.3 * (1L - _smooth((t - 1L) / 8L)) + 1.5 * _side * _smooth((t - 14L) / 10L);
        var right = _heading.Cross(up);
        right.Normalize();
        var back = (_heading * (-System.Math.Cos(swing))) + (right * System.Math.Sin(swing));
        // En vertical, más lejos (que entren las alas) y centrada en ella.
        bool tall = TrailerCapture.Vertical;
        double far = (4.2 + 2.4 * _size) * (tall ? (double)(1.5) : (double)(1L));
        double sway = 0.06 * System.Math.Sin(t * 1.1) + 0.04 * System.Math.Sin(t * 1.9 + 1L);
        var eye = p + (back * far) + (up * ((0.9 + 0.7 * _size) * (tall ? (double)(1.4) : (double)(1L)) + sway)) + (right * (0.08 * System.Math.Sin(t * 0.8 + 2L)));
        var e = eye.Normalized();
        double floor = _ground(e) + 1.1;
        if (eye.Length < floor)
        {
            eye.SetFrom(e * floor);
        }
        var look = (p + (_heading * (tall ? 0.0 : 3.5)) + (up * (tall ? 1.2 : 0.5)) - eye);
        look.Normalize();
        Game.FollowOverride(eye, look, 1.0);
    }

    public static double _smooth(double k)
    {
        double x = D.Clamp((double)k, 0.0, 1.0);
        return x * x * (3L - 2L * x);
    }

    public static Vector3 _flat(Vector3 up, Vector3 v)
    {
        var o7_ = (v - (up * v.Dot(up)));
        o7_.Normalize();
        return o7_;
    }
}
