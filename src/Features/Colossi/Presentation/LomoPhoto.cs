#nullable disable
namespace Worldloom.Features.Colossi.Presentation;

/// <summary>
/// `--foto-lomo &lt;carpeta&gt;` (`colosales.md` §12.6.5): montado en la voladora más
/// alta del planeta, en primera persona y con comida en la mano, sobre el lomo de un
/// titán de tierra que camina: quieta, un salto y otra vez quieta. Cuánto se corren
/// el jinete y la criatura sobre el lomo va a `medidas.txt`.
/// </summary>
public class LomoPhoto
{
    public static string Dir;
    double _said, _t, _clock, _far, _speed, _up;
    int _step;
    Live _titan;
    CreatureGenome _g;
    Vector3 _from, _bodyFrom;

    public static void Start()
    {
        var run = new LomoPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    static void Log(string s) => System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n");

    bool Tick(double dt)
    {
        _clock += dt;
        var cc = CreatureController.Live; var tc = ColossusController.Live; var camp = Camp.Presentation.CampController.Live;
        if (cc is null || tc is null || camp is null || !cc.Game.LoadTimes.ContainsKey("shaders") || _clock < 6) return true;
        var g = cc.Game;
        _t += dt;
        void Next() { _step++; _t = 0; _far = _speed = _up = 0; }
        Vector3 Local(Vector3 p) => _titan.Collider.Pose.ToLocal(p);
        void Mark() { _from = Local(g.LocalState.Rider.Position); _bodyFrom = Local(cc.DebugRidden.Center); }
        void Watch()
        {
            var at = Local(g.LocalState.Rider.Position);
            _far = System.Math.Max(_far, at.DistanceTo(_from));
            _up = System.Math.Max(_up, at.Y - _from.Y);
            _speed = System.Math.Max(_speed, cc.DebugRidden.Speed);
            if (_t >= _said + 0.5 || _t < _said)
            {
                _said = _t;
                var r = g.LocalState.Rider; double? h = _titan.Collider.DeckHeight(at.X, at.Z);
                Log($"   {_t:F1} s · {r.Mode} · viaja a {r.Velocity.Length:F2} u/s (sube {r.Velocity.Dot(r.Position.Normalized()):F2}) · en el lomo {at.X:F1}, {at.Z:F1}, a {(h is null ? double.NaN : at.Y - h.Value):F2} u de él · montura {(cc.DebugRidden.Airborne ? "en el aire" : "en pie")}");
            }
        }
        void Report(string what)
        {
            Vector3 a = Local(g.LocalState.Rider.Position) - _from, b = Local(cc.DebugRidden.Center) - _bodyFrom;
            Log($"{what}: jinete corrido {System.Math.Sqrt(a.X * a.X + a.Z * a.Z):F2} u (lo más, {_far:F2}; subió {_up:F2}), criatura {System.Math.Sqrt(b.X * b.X + b.Z * b.Z):F2} u, rapidez de su cuerpo hasta {_speed:F2} u/s, titán a {_titan.Walker.Speed:F2} u/s");
        }
        switch (_step)
        {
            case 0:
                foreach (var l in tc._live) if (l.Kind.Realm == TitanRealm.Tierra) { _titan = l; break; }
                if (_titan is null) { if (_t > 25) { Log($"sin titán de tierra entre {tc._live.Length}"); return false; } return true; }
                if (!tc.StandOnDeck(_titan.Walker, 0, 0)) return true;
                double best = 0;
                foreach (var s in PlanetCodex.Active.Species)
                {
                    if (!MountTuning.Flies(s)) continue;
                    var q = CreatureGenome.Create(s, 3L);
                    if (MountTuning.SaddleHeight(q) > best) { best = MountTuning.SaddleHeight(q); _g = q; }
                }
                if (_g is null) { Log("ninguna vuela"); return false; }
                Log($"{_g.Species.Name}: tamaño {_g.Size:F2}, silla a {best:F2} u; titán {_titan.Kind.Label}");
                Next(); break;
            case 1:
                if (_t < 4) return true;
                if (cc.Party.Party.Length >= CompanionParty.Size) cc.Party.Party.RemoveLast();
                cc.Party.Add(new Companion(genome: _g, name: "Prueba"));
                camp.Inventory.Add("baya", 9L);
                for (long i = 0; i < 9; i++) if (camp.Inventory.Slots[i]?.Id == "baya") camp.Select(i);
                cc.DebugSummon(cc.Party.Party.Length - 1);
                Next(); break;
            case 2:
                if (_t < 2) return true;
                cc.DebugMount();
                if (!cc.Riding) { if (_t > 10) { Log("no se pudo montar"); return false; } return true; }
                Next(); break;
            case 3: if (_t > 3) { Mark(); Next(); } break;
            case 4: Watch(); if (_t > 12) { Report("quieta 12 s"); Next(); Mark(); } break;
            case 5: g.DebugJump = _t < 0.12; Watch(); if (_t > 6) { Report("un salto"); Next(); Mark(); } break;
            case 6: Watch(); if (_t > 6) { Report("quieta después"); Log("fin"); return false; } break;
        }
        return true;
    }
}
