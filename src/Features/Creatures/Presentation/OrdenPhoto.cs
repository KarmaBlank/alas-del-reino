#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// `--foto-orden &lt;carpeta&gt;` (`combate.md` §7.3): con tu criatura afuera y dos
/// salvajes, «¡a esa!», «¡conmigo!» y que pelee sola. Lo medido, en `medidas.txt`.
/// </summary>
public class OrdenPhoto
{
    public static string Dir;
    double _t;
    int _step = -1;
    string _far;
    Vector3 _spot, _dir;

    public static void Start()
    {
        var run = new OrdenPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    static void Log(string s) => System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n");

    bool Tick(double dt)
    {
        var c = CreatureController.Live;
        var fight = CombatController.Live;
        if (c is null || fight is null || !c.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var g = c.Game;
        var r = g.LocalState.Rider;
        if (_step < 0)
        {
            if (_t < 5) return true;
            var flat = new DomaClaraPhoto(Dir)._flatSpot(g.FlightWorld, r.Position);
            if (flat is null) { Log("sin llano"); System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); return false; }
            (_spot, _dir) = flat.Value;
            _step = 0; _t = 0;
        }
        g.Health.Value = g.Health.Tuning.Max;
        var up = _spot.Normalized();
        var side = up.Cross(_dir).Normalized();
        r.Position = up * (g.FlightWorld.SurfaceRadius(up) + 0.3);
        r.Forward = _dir; r.Speed = 0; r.Mode = MotionMode.Grounded;
        void Look(Vector3 at)
        {
            var eye = r.Position + up * 0.55 - _dir * 1.6;
            g.PhotoCam = (eye, at);
            g.FollowOverride(eye, (at - eye).Normalized(), 1.0);
        }
        Look(_step < 7 && _far is not null && c.CenterOf(_far) is { } at ? at : _spot + up * 1.5 + side * 6 + _dir);
        string Spawn(double ahead, double over, long seed)
        {
            var s = System.Linq.Enumerable.First(CreatureFamilyLib.CodexSpecies, x => x.Plan == BodyPlan.Quadruped && !x.Aquatic && x.Active != ActiveTime.Night);
            var p = (_spot + _dir * ahead + side * over).Normalized();
            return c.DebugSpawnWild(s, p * g.FlightWorld.SurfaceRadius(p), seed: seed);
        }
        void Note(string name)
        {
            var f = fight._mine?.FightValue;
            var me = f?.CreatureOf(fight._me);
            Log($"{name}: pelea {f is not null}, hace {me?.Duty}, blanco {me?.Target}, orden {me?.Ordered}, carga {me?.Charge:F2}, a ti {me?.Pos.DistanceTo(r.Position):F1} u, salvajes {(f is null ? "" : string.Join(" ", System.Linq.Enumerable.Select(f.Wild, w => $"{w.Id}={w.C.Hp:F0}")))}");
            System.IO.File.WriteAllText($"{Dir}/estado.txt", name);
            _step++; _t = 0;
        }
        switch (_step)
        {
            case 0:
                var pal = new Companion(genome: CreatureGenome.Create(System.Linq.Enumerable.First(CreatureFamilyLib.CodexSpecies, x => x.Plan == BodyPlan.Quadruped && x.Mount == MountKind.Land), 77), name: "Trueno", level: 2);
                c.Party.Add(pal); c.EquipCreature(pal);
                _step++; _t = 0; break;
            case 1: if (_t > 1) { if (c.Party.Out is null) c.PressCompanionKey(); _step++; _t = 0; } break;
            case 2: if (_t > 3) { _far = Spawn(8, 0, 1301); _step++; _t = 0; } break;
            case 3: if (_t > 1.5) { Log($"afuera {c.Party.Out?.Name}, miras a {c.WildAimed(14)} ({_far})"); fight.Ability(); _step++; _t = 0; } break;
            case 4: if (_t > 0.8) Note("1_a_esa"); break;
            case 5: if (_t > 3) Note("2_peleando"); break;
            case 6: _step++; _t = 0; break;
            case 7: if (_t > 0.4) { fight.Ability(); _step++; _t = 0; } break;
            case 8: if (_t > 2) Note("3_conmigo"); break;
            case 9: if (_t > 0.6) { fight.Ability(); _step++; _t = 0; } break;
            case 10: if (_t > 6) Note("4_sola"); break;
            case 11: if (_t > 1.2) { System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); return false; } break;
        }
        return true;
    }
}
