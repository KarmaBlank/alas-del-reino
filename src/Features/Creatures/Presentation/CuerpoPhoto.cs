#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

using System.Linq;

/// <summary>
/// `--foto-doma-cuerpo &lt;carpeta&gt;` (`criaturas.md` §17.10.7): en un llano, una
/// montable que quiere la comida y te ofrece el lomo, otra que no la quiere y una
/// chica que baja la cabeza. Lo medido va a `medidas.txt`.
/// </summary>
public class CuerpoPhoto
{
    public static string Dir;
    double _t;
    int _step = -1;
    string _key, _held;
    CreatureBody _b;
    Vector3 _spot, _dir;
    double _stood;
    Vector3 _head, _turn;
    int _shake;

    public static void Start()
    {
        var run = new CuerpoPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    static void Log(string s) => System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n");

    bool Tick(double dt)
    {
        var c = CreatureController.Live;
        if (c is null || !c.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var g = c.Game;
        var r = g.LocalState.Rider;
        if (_step < 0)
        {
            if (_t < 5) return true;
            var flat = new DomaClaraPhoto(Dir)._flatSpot(g.FlightWorld, r.Position);
            if (flat is null) { Log("sin llano"); System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); return false; }
            (_spot, _dir) = flat.Value;
            c.InHand = () => _held;
            _step = 0; _t = 0;
        }
        var up = _spot.Normalized();
        r.Position = up * (g.FlightWorld.SurfaceRadius(up) + 0.3);
        r.Forward = _dir; r.Speed = 0; r.Mode = MotionMode.Grounded;
        var side = up.Cross(_dir).Normalized();
        var look = _b is null ? _spot + _dir * 4 : (_b.Center + _spot) * 0.5 + up * 0.2 + _dir * 0.9;
        var span = _b is null ? 5 : System.Math.Max(1.2, _b.Center.DistanceTo(_spot));
        var eye = look + side * (0.9 + 0.55 * span) + up * (0.35 + 0.1 * span);
        g.PhotoCam = (eye, look);
        g.FollowOverride(eye, (look - eye).Normalized(), 1.0);
        void Shot(string name)
        {
            Log($"{name} [{c._live[_key]?.Brain.State.EnumName} se agacha {_b.Kneel:F0}/{_b._kneel:F2} baja {_b.Bow:F0}/{_b._bow:F2} de pie {_b._standHeight:F2}..{_b._standMin:F2}]: a {_b.Center.DistanceTo(_spot):F1} u, lomo a {Height():F2}, oreja {_b._earBack[0]:F2}, mira hacia ti {_b._lookDir.Dot((_spot - _b.HeadPosition).Normalized()):F2}, de costado {System.Math.Abs(_b.Forward.Dot((_spot - _b.Center).Normalized())):F2}");
            System.IO.File.WriteAllText($"{Dir}/estado.txt", name);
            _step++; _t = 0;
        }
        void Shot2(string name) { System.IO.File.WriteAllText($"{Dir}/estado.txt", name); _step++; _t = 0; }
        void Shake()
        {
            var d = _b._lookDir.Clone();
            if (_head is not null)
            {
                var v = d - _head;
                if (_turn is not null && v.Length > 0.004 && v.Dot(_turn) < 0) _shake++;
                if (v.Length > 0.004) _turn = v;
            }
            _head = d;
        }
        double Height() => _b.Center.Length - g.FlightWorld.SurfaceRadius(_b.Center.Normalized());
        void Spawn(System.Func<SpeciesDef, bool> which, double far)
        {
            if (_key is not null) c.DebugRemoveWild(_key);
            var s = CreatureFamilyLib.CodexSpecies.Where(x => !x.Aquatic && x.Plan == BodyPlan.Quadruped && (x.Active == ActiveTime.Day || x.Active == ActiveTime.Always) && which(x)).OrderByDescending(x => G(x).LegLength / G(x).SpineRadii().Max()).First();
            var at = (_spot + _dir * far).Normalized();
            _key = c.DebugSpawnWild(s, at * g.FlightWorld.SurfaceRadius(at), seed: 1300 + s.Number);
            c.DebugSetTrust(_key, 0);
            _b = c.DebugBody(_key);
            Log($"— {s.Name} ({s.Number}), le gusta {s.Favorite.EnumName}");
            _step++; _t = 0;
        }
        CreatureGenome G(SpeciesDef s) => CreatureGenome.Create(s, 1300 + s.Number);
        bool Rides(SpeciesDef s) => MountTuning.ForGenome(CreatureGenome.Create(s, 1300 + s.Number)) is not null && s.Mount == MountKind.Land;
        switch (_step)
        {
            case 0: Spawn(s => Rides(s) && !TameDiet.IsRare(s) && TameDiet.Taste(s, "baya") == Taste.Loved && s.Ears != EarStyle.None && G(s).Size > 1.1, 7); break;
            case 1: if (_t > 3) { _stood = Height(); Shot("1_nada"); } break;
            case 2: _held = "baya"; if (_t > 5) Shot("2_la_quiere"); break;
            case 3: Log($"come: {c.OfferFood(Food.Berries, "baya")}"); _step++; _t = 0; break;
            case 4: if (_t > 0.28) Shot("3a_va"); break;
            case 5: if (_t > 0.62) Shot("3b_mastica"); break;
            case 6: if (_t > 1.35) Shot("3c_se_llenan"); break;
            case 7: if (_t > 0.8) Shot("3d_contenta"); break;
            case 8: _held = null; c.DebugSetTrust(_key, 70); if (_t > 6) { Shot("4_ofrece_el_lomo"); Log($"  el lomo bajó de {_stood:F2} a {Height():F2}"); } break;
            case 9: if (_t > 1.2) Spawn(s => BodyTalk.MoodFor(s, "baya") == FoodMood.Refuses && s.Ears != EarStyle.None && G(s).Size > 0.6, 4); break;
            case 10: _held = "baya"; if (_t > 3) Shot("5_no_la_quiere"); break;
            case 11: if (_t > 1.2) { _held = null; Spawn(s => !Rides(s) && s.Mount != MountKind.Air && !TameDiet.IsRare(s) && s.Ears != EarStyle.None && G(s).Size > 0.5, 2.5); } break;
            case 12: c.DebugSetTrust(_key, 70); if (_t > 6) Shot("6_baja_la_cabeza"); break;
            case 13:
                // Con el grupo lleno, mantén H: se une y se queda a tu lado.
                for (int i = 0; i < 4; i++) c.Party.Add(new Companion(genome: G(CreatureFamilyLib.CodexSpecies[i]), name: $"Relleno {i}"));
                c.SetBondHeld(true); _shake = 0; _head = null; _step++; _t = 0; break;
            case 14: Shake(); if (_t > 1.0) { Log($"  la cabeza cambió de sentido {_shake} veces en 1 s"); Shot("7_recibe_tu_mano"); } break;
            case 15: if (_t > 2.0) { c.SetBondHeld(false); Log($"  tuya: {c.Party.Out?.Name}, en el grupo {c.Party.Party.Length}, establo {c.Party.Stable.Length}, sigue aquí {ReferenceEquals(c._companion?.Body, _b)}, se ve {c._companion?.Fade:F2}"); Shot2("8_es_tuya"); _shake = 0; _head = null; } break;
            case 16: Shake(); if (_t > 3) { Log($"  a {_b.Center.DistanceTo(_spot):F1} u, se ve {c._companion?.Fade:F2}, cambios de sentido {_shake} en 3 s"); Shot2("9_a_tu_lado"); } break;
            case 17: if (_t > 1.5) { System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); return false; } break;
        }
        return true;
    }
}
