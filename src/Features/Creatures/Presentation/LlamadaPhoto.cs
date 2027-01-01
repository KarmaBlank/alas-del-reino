#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// `--foto-llamada &lt;carpeta&gt;` (`criaturas.md` §7.1.1): llamar con un techo enorme encima (un
/// titán del cielo), en el aire a una que no vuela y en el aire a una que vuela.
/// </summary>
public class LlamadaPhoto
{
    public static string Dir;
    double _t;
    int _step = -1;
    Vector3 _spot, _dir;
    Companion _deer, _griffin;

    public static void Start()
    {
        var run = new LlamadaPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    static void Write(string s) => System.IO.File.WriteAllText($"{Dir}/estado.txt", s);

    bool Tick(double dt)
    {
        var c = CreatureController.Live;
        if (c is null || !c.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var g = c.Game;
        var r = g.LocalState.Rider;
        var world = (PlanetFlightWorld)g.FlightWorld;
        if (_step < 0)
        {
            if (_t < 5) return true;
            var flat = new DomaClaraPhoto(Dir)._flatSpot(world, r.Position);
            if (flat is null) { Write("fin"); return false; }
            (_spot, _dir) = flat.Value;
            _step = 0; _t = 0;
        }
        g.Health.Value = g.Health.Tuning.Max;
        var up = _spot.Normalized();
        double ground = world.SurfaceRadius(up);
        void Note(string name)
        {
            var b = c._companion?.Body;
            double away = b is null ? -1 : b.SaddleSpine.DistanceTo(r.Position);
            System.IO.File.AppendAllText($"{Dir}/medidas.txt", $"{name}: afuera {c.Party.Out?.Name ?? "nadie"}, montado {c._riding}, modo {r.Mode}, alto {r.Position.Length - world.SurfaceRadius(r.Position.Normalized()):F1}, rapidez {r.Velocity.Length:F1}, silla a {away:F2}, aire {b?.Airborne}\n");
            Write(name);
            _step++; _t = 0;
        }
        void Hold(double height) { r.Position = up * (ground + height); r.Forward = _dir; r.Speed = 0; r.Mode = height > 1 ? MotionMode.Falling : MotionMode.Grounded; }
        Companion Make(long number, string name)
        {
            var pal = new Companion(genome: CreatureGenome.Create(System.Linq.Enumerable.First(CreatureFamilyLib.CodexSpecies, x => x.Number == number), 77), name: name, level: 2);
            c.Party.Add(pal);
            return pal;
        }
        switch (_step)
        {
            case 0:
                (_deer, _griffin) = (Make(21, "Cedro"), Make(70, "Grifo"));
                world.Decks["prueba"] = _ => ground + 45;
                Hold(0.3); c.EquipCreature(_deer); _step++; break;
            case 1: Hold(0.3); if (_t > 2) { if (c._companion is null) c.PressCompanionKey(); _step++; _t = 0; } break;
            case 2: if (_t > 2.5) { Note("1_titan_encima"); world.Decks.Remove("prueba"); c.PressCompanionKey(); } break;
            case 3: if (_t > 2) { Hold(60); c.PressCompanionKey(); _step++; _t = 0; } break;
            case 4: if (_t > 0.6) { Note("2_en_el_aire_la_que_no_vuela"); c.EquipCreature(_griffin); } break;
            case 5: Hold(60); if (_t > 0.5) { c.PressCompanionKey(); _step++; _t = 0; } break;
            case 6: if (_t > 0.3) Note("3_viene"); break;
            case 7: if (_t > 0.35) Note("4_llega"); break;
            case 8: if (_t > 0.4) Note("5_montado"); break;
            case 9: if (_t > 2.5) Note("6_volando"); break;
            case 10: if (_t > 1) { Write("fin"); return false; } break;
        }
        return true;
    }
}
