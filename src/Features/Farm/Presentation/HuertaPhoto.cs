#nullable disable
using System.Threading.Tasks;
namespace Worldloom.Features.Farm.Presentation;

/// <summary>
/// `--foto-huerta &lt;carpeta&gt;` con `--prueba` (`granja.md` §4.8): la huerta de una aldea y la del
/// pueblo del titán, de día y de noche; cosechar, vaciarla y sembrar lo propio. Va a `medidas.txt`.
/// </summary>
public sealed class HuertaPhoto
{
    public static string Dir;
    WorldGame _g;
    double _clock;
    System.Func<(Vector3 Eye, Vector3 Look)> _view;

    public static void Start() => D.Unawaited(new HuertaPhoto().Go());
    static void Log(string t) { System.Console.WriteLine($"HUERTA {t}"); System.IO.File.AppendAllText($"{Dir}/medidas.txt", t + "\n"); }
    async Task Wait(double s) { double until = _clock + s; while (_clock < until) await Task.Delay(8); }
    async Task Shot(string name, double wait = 1)
    {
        await Wait(wait);
        Worldloom.Features.Digging.Presentation.GrutaPhoto.Save($"{Dir}/{name}.png");
        await Wait(0.25);
    }

    async Task Go()
    {
        while (CampController.Live?.Game.LoadTimes.ContainsKey("shaders") != true || VillageController.Live?.World is null || ColossusController.Live is null) await Task.Delay(200);
        _g = CampController.Live.Game;
        var before = _g.OnBuildFrame;
        _g.OnBuildFrame = dt => { before?.Invoke(dt); _clock += dt; if (_view?.Invoke() is var (e, l)) _g.FollowOverride(e, (l - e).Normalized(), 1.0); };
        await Wait(4);
        try { await All(); } catch (System.Exception e) { Log($"FALLÓ: {e}"); }
        System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin");
        System.Environment.Exit(0);
    }

    static int Ripe(NeighborField f, double now) => System.Linq.Enumerable.Count(f.Cells.Keys, k => f.G.At(k, now).Ripe(now));

    async Task All()
    {
        if (_g.LocalState.Mounted) { _g.RestBird(); await Wait(1); }
        if (_g.BirdOut) _g.StoreBird();
        var camp = CampController.Live; var vc = VillageController.Live; var farm = FarmController.Live;
        var me = _g.LocalState.Rider.Position.Normalized();
        Village at = null; double near = 1e9;
        foreach (var v in vc.World.Villages)
            if (v.Inhabited && v.Buildings.Any(b => b.Kind == BuildingKind.Garden) && v.Direction.DistanceTo(me) is var d && d < near) (at, near) = (v, d);
        var bed = System.Linq.Enumerable.First(at.Buildings, b => b.Kind == BuildingKind.Garden);
        var up = at.At(bed.U, bed.V, _g.Config.Radius);
        var out1 = (up - at.Direction * up.Dot(at.Direction)).Normalized();
        _g.SetHour(10);
        void Put(Vector3 p) { var d = p.Normalized(); var r = _g.LocalState.Rider; r.Position.SetFrom(d * (_g.FlightWorld.FloorRadius(d) + 0.12)); r.Speed = 0; r.Mode = MotionMode.Grounded; }
        Put(up * _g.Config.Radius + out1 * 2.6);
        NeighborField f = null;
        for (int i = 0; i < 60 && f is null; i++) { await Wait(0.3); f = System.Linq.Enumerable.FirstOrDefault(farm.Fields, x => x.Of?.Id == at.Id && x.Center.DistanceTo(up * x.Center.Length) < 2); }
        if (f is null) { Log("la huerta de la aldea no apareció"); return; }
        Log($"{at.Name}: {f.G.Wide} x {f.G.Deep}, {f.Cells.Count} celdas, maduras {Ripe(f, farm._age)}");
        _view = () => (f.Center + up * 1.5 + out1 * 2.4, f.Center);
        await Wait(4); await Shot("1_aldea");
        _view = null; Put(f.Center + out1 * 1.5); await Wait(0.5);
        foreach (var o in farm._offers()) if (o.Key is string s && s.StartsWith("vecinos")) Log($"aviso: {o.Label}");
        string who = at.People[0].Id; long heart = vc._progress.FriendOf(who);
        int had = System.Linq.Enumerable.Count(camp.Inventory.Slots, x => x is not null), taken = 0; long key = -1;
        foreach (long k in System.Linq.Enumerable.ToArray(f.Cells.Keys)) if (f.G.At(k, farm._age).Ripe(farm._age)) { farm.HarvestField(f, k); key = k; taken++; }
        Log($"cosechadas {taken}, quedan maduras {Ripe(f, farm._age)}; casillas de mochila {had} -> {System.Linq.Enumerable.Count(camp.Inventory.Slots, x => x is not null)}; amistad {heart} -> {vc._progress.FriendOf(who)}; dicen «{vc.Speech.Value?.Line}»");
        if (key >= 0) { farm._noteField(f.G.Id, key, farm._age - 5000, Plants.All[1].Id, tell: false); Log($"sembrada la mía: {f.G.At(key, farm._age).Plant}, madura {f.G.At(key, farm._age).Ripe(farm._age)}, mía {f.G.Mine(key)}"); }
        _view = () => (f.Center + up * 1.5 + out1 * 2.4, f.Center);
        await Shot("2_cosechada", 1.5);
        _g.SetHour(23.5); await Shot("2b_aldea_noche", 3); _g.SetHour(10);

        var tc = ColossusController.Live;
        global::Worldloom.Features.Colossi.Presentation.Live t = null;
        for (int i = 0; i < 60 && t is null; i++) { foreach (var l in tc._live) if (l.Kind.HasTown) t = l; await Wait(0.3); }
        if (t is null) { Log("sin titán con pueblo"); return; }
        _view = null;
        var b0 = ColossusYard.Beds[0];
        for (int i = 0; i < 60 && !tc.StandOnDeck(t.Walker, b0.X + 0.4, b0.Z + 1.6); i++) await Wait(0.3);
        NeighborField tf = null;
        for (int i = 0; i < 80 && tf is null; i++) { await Wait(0.3); tf = System.Linq.Enumerable.FirstOrDefault(farm.Fields, x => x.Carrier is not null); }
        if (tf is null) { Log($"la huerta del titán no apareció: claro {t.Yard is not null}, pueblo {t.Town is not null}, a {t.Walker.Center.DistanceTo(_g.CameraPosition):F0} u, lomo a {t.Yard?.Root.LocalTransform.GetTranslation().DistanceTo(_g.CameraPosition):F0} u"); return; }
        Log($"titán: {tf.Cells.Count} celdas, maduras {Ripe(tf, farm._age)}, pueblo {tf.Of.Name}");
        Vector3 W(double x, double y, double z) => tf.World(Vector3.Create(tf.Center.X + x, tf.Center.Y + y, tf.Center.Z + z));
        _view = () => (W(-1.8, 1.9, -2.6), W(1, 0, 1.2));
        await Wait(4); await Shot("3_titan_dia");
        _g.SetHour(23.5); await Shot("4_titan_noche", 3);
        _g.SetHour(10); _view = null; tc.StandOnDeck(t.Walker, b0.X, b0.Z - 1.2); await Wait(1.5);
        var rider = Vector3.Create(0, 0, 0); rider.SetFrom(_g.LocalState.Rider.Position);
        Log($"a {tf.World(tf.Center).DistanceTo(rider):F2} u de la del titán");
        foreach (var o in farm._offers()) if (o.Key is string s && s.StartsWith("vecinos")) Log($"aviso en el titán: {o.Label}");
        _g.FirstPersonView = true; await Shot("5_titan_primera");
        Log("fin");
    }
}
