// Traducido de features/scenery/presentation/slab_photo.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// `--foto-losa &lt;carpeta&gt;` (`scenery_v2.md` §20.6): busca la losa más
/// grande cerca del inicio y deja al viajero **dentro** de su borde, justo
/// donde el elipsoide de antes no llegaba (la franja de la base). La física
/// debe sacarlo y la cámara no debe quedar dentro: vistas en 1.ª persona
/// mirándola, 3.ª de espaldas a ella (la cámara se acerca) y de frente, y
/// una de afuera (con `--choques` se ve el poliedro). Escribe cada vista
/// en `estado.txt` para la captura y en `medidas.txt` si el viajero y los
/// ojos quedaron fuera de la piedra.
/// </summary>
public partial class SlabPhoto
{
    public static readonly DartList<string> _views = DartList<string>.Unmodifiable(new string[]
    {
        "losa_1p",
        "losa_1p_pegado",
        "losa_3p_espalda",
        "losa_3p_frente",
        "losa_afuera",
    });
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public readonly WorldGame Game;
    public double _clock = 0.0;
    public long _view = -1;
    public double _viewAt = 0.0;
    public double _cycledAt = -9.0;
    public bool _shot = false;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Obstacle _slab;
    public Vector3 _edge;
    public Vector3 _outward;

    public SlabPhoto(WorldGame game)
    {
        this.Game = game;
    }

    public void Tick(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    Game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        if (_view < 0)
        {
            if (_clock < 25L || Game.LocalState.Mounted)
            {
                return;
            }
            if (!_find())
            {
                _write("estado.txt", "fin");
                _write("medidas.txt", "No encontré una losa cerca del inicio.\n");
                _view = _views.Length;
                return;
            }
            _view = 0L;
            _viewAt = _clock;
            return;
        }
        if (_view >= _views.Length)
        {
            return;
        }
        var name = _views[_view];
        double t = _clock - _viewAt;
        bool firstPerson = DartString.Contains(name, "1p");
        // A la vista que toca: acercar del todo entra a 1.ª persona y alejar
        // un paso sale (`FollowCamera.zoom`).
        bool fpNow = Game.FirstPersonAmount > 0.5;
        if ((fpNow != firstPerson) && _clock - _cycledAt > 0.6)
        {
            _cycledAt = _clock;
            Game.Zoom(firstPerson ? -40.0 : 1.0);
        }
        // Al empezar, el viajero va adentro del borde de la losa (lo que antes
        // quedaba fuera del elipsoide); de ahí lo saca la física.
        if (t < 0.4 && (name != "losa_afuera"))
        {
            _place(name);
        }
        // En 1.ª persona la vista no vuelve sola detrás: se gira con el mouse
        // hasta mirar la losa.
        if (firstPerson && t > 0.5 && t < 3L)
        {
            _aimAtSlab();
        }
        if ((name == "losa_afuera") && (_eye is null))
        {
            var up = _edge.Normalized();
            var p = Game.LocalState.Rider.Position;
            _eye = p + (_outward * 1.6) + (up * 0.9);
            _look = p.Clone();
        }
        if ((!_shot) && t > 4.5)
        {
            _shot = true;
            _report(name);
            _write("estado.txt", name);
        }
        else if (t > 6.5)
        {
            _view++;
            _viewAt = _clock;
            _shot = false;
            if (_view >= _views.Length)
            {
                _eye = _look = null;
                Game.FollowOverride(null, null, 0.0);
                _write("estado.txt", "fin");
            }
        }
    }

    /// <summary>La losa más ancha a ≤ 150 u y el punto de su base que más sale.</summary>
    public bool _find()
    {
        var solids = Game.FlightWorld.Obstacles;
        Obstacle best = default;
        solids.ForEachNear(Game.LocalState.Rider.Position, 150.0, (Obstacle o) =>
        {
            if (!o.IsRock)
            {
                return;
            }
            if (!RockVariantsLib.SlabVariants.Contains(RockHull.VariantOf(o.Squash)))
            {
                return;
            }
            if ((best is null) || o.Radius > best.Radius)
            {
                best = o;
            }
        });
        var slab = best;
        long v = (slab is null) ? -1L : RockHull.VariantOf(slab.Squash);
        if ((slab is null) || v >= solids.RockHulls.Length)
        {
            return false;
        }
        float[] planes = solids.RockHulls[v];
        var up = slab.Up;
        var x = RockHull.SideAxis(up, RockHull.YawOf(slab.Squash));
        var z = x.Cross(up);
        double far = 0.0;
        Vector3 dir = default;
        for (long k = 0; k < 32; k++)
        {
            double a = ((double)k / 32) * 2L * System.Math.PI;
            double lx = System.Math.Cos(a);
            double lz = System.Math.Sin(a);
            // Hasta dónde llega la piedra a ras del suelo en esa dirección.
            double reach = DartDouble.Infinity;
            for (long i = 0; i + 3 < planes.Length; i += 4L)
            {
                double along = (double)planes[i] * lx + (double)planes[i + 2] * lz;
                if (along > 1e-6)
                {
                    reach = System.Math.Min(reach, (double)planes[i + 3] / along);
                }
            }
            if (double.IsFinite(reach) && reach > far)
            {
                far = reach;
                dir = (x * lx) + (z * lz);
            }
        }
        if (dir is null)
        {
            return false;
        }
        _slab = slab;
        dir.Normalize();
        _outward = dir;
        // 0,1 u adentro del borde: el elipsoide de antes medía 0,67 del ancho
        // en la base; esto queda en la piedra para cualquier losa ancha.
        _edge = slab.Center + (dir * (far * slab.Radius - 0.1));
        _write("medidas.txt", ($"Losa de {D.ToStringAsFixed(slab.Radius, 2L)} u de ancho; su base llega " + $"a {D.ToStringAsFixed((far * slab.Radius), 2L)} u del centro " + "(el elipsoide de antes, a " + $"{D.ToStringAsFixed((0.67 * slab.Radius), 2L)} u).\n"));
        return true;
    }

    public void _place(string name)
    {
        var edge = _edge;
        var rider = Game.LocalState.Rider;
        var up = edge.Normalized();
        double floor = Game.FlightWorld.FloorRadius(up);
        rider.Position.SetFrom(up * (floor + 0.12));
        // Mirando la losa (1.ª y de frente) o de espaldas a ella.
        var toward = -_outward;
        Vector3 face = (name == "losa_3p_espalda") ? -toward : toward;
        var o3_ = (face - (up * face.Dot(up)));
        o3_.Normalize();
        rider.Forward = o3_;
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public void _aimAtSlab()
    {
        var up = Game.LocalState.Rider.Position.Normalized();
        var h = Game.CameraHeading;
        var want = -_outward;
        want = want - (up * want.Dot(up));
        if (h.Length2 < 1e-8 || want.Length2 < 1e-8)
        {
            return;
        }
        want.Normalize();
        double angle = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        if (System.Math.Abs(angle) > 0.01)
        {
            Game.Look(angle / FollowCamera.Sensitivity, 0.0);
        }
    }

    public void _report(string name)
    {
        var solids = Game.FlightWorld.Obstacles;
        var slab = _slab;
        var body = Game.LocalState.Rider.Position;
        var eye = Game.CameraPosition;
        bool inside(Vector3 p)
        {
            return slab.Push(p, 0.001, solids.RockHulls) is not null;
        }
        double gap = body.DistanceTo(_edge);
        _write("medidas.txt", ($"{name} · viajero {(inside(body) ? "DENTRO" : "fuera")} " + $"(salió {D.ToStringAsFixed(gap, 2L)} u) · ojos " + $"{(inside(eye) ? "DENTRO" : "fuera")} · 1.ª persona " + $"{D.ToStringAsFixed(Game.FirstPersonAmount, 2L)}\n"));
    }

    public void _write(string file, string text)
    {
        var d = SlabPhoto.Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: (file == "estado.txt") ? DartFileMode.Write : DartFileMode.Append);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
