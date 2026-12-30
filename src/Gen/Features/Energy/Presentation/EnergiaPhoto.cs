// Traducido de features/energy/presentation/energia_photo.dart.
#nullable disable
namespace Worldloom.Features.Energy.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// `--foto-energia &lt;carpeta&gt;` (`energia_y_maquinas.md` §12) con `--prueba`:
/// va a la veta de cobre más cercana, arma molino, postes, dos taladros,
/// cofre y horno, ata el hilo con la mano y deja trabajar la línea. Lo
/// medido va a `medidas.txt`.
/// </summary>
public partial class EnergiaPhoto
{
    public static string Dir;
    public static EnergiaPhoto _run;
    public WorldGame Game;
    public double _clock = 0.0;
    public long _frames = 0;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _hold;

    public struct CtorPrivate { }
    public EnergiaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new EnergiaPhoto(default(EnergiaPhoto.CtorPrivate));
        D.Unawaited(run._go());
    }

    public FlightState _me
    {
        get => Game.LocalState.Rider;
    }

    public EnergyController _energy
    {
        get => EnergyController.Live;
    }

    public async Task _go()
    {
        while ((CampController.Live is { } t2_ ? t2_.Game.LoadTimes.ContainsKey("shaders") : default(bool?)) != true)
        {
            await _wait(200L);
        }
        Game = CampController.Live.Game;
        System.Action<double> previous = Game.OnBuildFrame;
        Game.OnBuildFrame = (double dt) =>
        {
            if (previous is { } t3_) t3_(dt);
            _clock += dt;
            _frames++;
            if (_hold is var s4_ && s4_ is { } t5_ && t5_ is var h)
            {
                _aim(h);
            }
            var e = _eye;
            var l = _look;
            if ((e is not null) && (l is not null))
            {
                Game.FollowOverride(e, D.Also((l - e), o6_ => { o6_.Normalize(); }), 1.0);
            }
        };
        await _wait(9000L);
        if (DartPlatform.Environment["WL_RUEDA"] == "1")
        {
            while (_energy.Veins is null)
            {
                await _wait(100L);
            }
            var o7_ = Game;
            o7_.SetHour(10.0);
            o7_.FirstPersonView = true;
            await _wheel(_me.Position.Clone());
            _write("estado.txt", "fin");
            return;
        }
        try
        {
            await _all();
        }
        catch (System.Exception e)
        {
            var s = new DartStackTrace();
            _log($"FALLÓ: {D.S(e)}\n{D.S(s)}");
        }
        _write("estado.txt", "fin");
    }

    public async Task _all()
    {
        var camp = CampController.Live;
        var build = BuildingController.Live;
        var o8_ = Game;
        o8_.SetHour(9.5);
        o8_.FirstPersonView = true;
        if (Game.Weather is { } t9_) t9_.WindBaseOverride = 0.45;
        if (Game.BirdOut)
        {
            Game.StoreBird();
        }
        if ((CreatureController.Live is { } t10_ ? t10_.DebugCompanion : default(CreatureBody)) is not null)
        {
            CreatureController.Live.ToggleCompanion();
        }
        while (_energy.Veins is null)
        {
            await _wait(100L);
        }
        var @field = _energy.Veins;
        var from = _me.Position.Clone();
        LivingVein v = default;
        foreach (var it11_ in @field.CellsNear(from, 2400.0))
        {
            long x = it11_.Item1;
            long y = it11_.Item2;
            long z = it11_.Item3;
            var c2 = @field.At(x, y, z);
            await _wait(1L);
            if ((c2 is null) || (c2.Kind != VeinKind.Cobre))
            {
                continue;
            }
            if ((v is null) || c2.Position.DistanceTo(from) < v.Position.DistanceTo(from))
            {
                v = c2;
            }
        }
        if (v is null)
        {
            _log("Sin veta de cobre.");
            return;
        }
        _log(($"Veta de {v.Kind.Label} a {D.Round(v.Position.DistanceTo(from))} u, " + $"alto {D.ToStringAsFixed(v.Size, 1L)} u."));
        var up = v.Position.Normalized();
        var @out = from - v.Position;
        var o12_ = (@out - (up * @out.Dot(up)));
        o12_.Normalize();
        @out = o12_;
        // De lejos: ¿llama la atención?
        _stand(v.Position + (@out * 300.0), -@out);
        await _game(8.0);
        _cam(v.Position + (@out * 300.0) + (up * 1.2), v.Position + (up * 3.0));
        await _game(1.0);
        await _shot("0_a300");
        _stand(v.Position + (@out * 75.0), -@out);
        await _game(9.0);
        _cam(v.Position + (@out * 75.0) + (up * 1.2), v.Position + (up * 2.0));
        await _game(1.0);
        await _shot("1_lejos");
        _cam(v.Position + (@out * 11.0) + (up * 1.4), v.Position + (up * v.Size * 0.45));
        await _game(1.0);
        await _shot("2_veta");
        if (DartPlatform.Environment["WL_MARTILLO"] == "1")
        {
            _byHammer(v, @out);
            return;
        }
        // La línea: todo en el marco de la base (centro donde estoy parado).
        var stand = v.Position + (@out * (v.Radius + 5L));
        _stand(stand, -@out);
        await _game(1.5);
        var frame = new BaseFrame(_me.Position.Clone(), _me.Position.Normalized());
        (double H, double X, double Z) o = frame.ToLocal(v.Position);
        double len = System.Math.Sqrt(o.X * o.X + o.Z * o.Z);
        double ux = o.X / len;
        double uz = o.Z / len;
        // hacia la veta
        (double, double) at(double ahead, double side)
        {
            return (ux * ahead - uz * side, uz * ahead + ux * side);
        }
        double edge = len - v.Radius;
        var spots = DartList<(string, double, double)>.Of(new (string, double, double)[]
        {
            (Pieces.Molino, -10.0, -4.0),
            (Pieces.PosteHilo, -3.0, 2.0),
            (Pieces.Taladro, edge - 0.7, 0.9),
            (Pieces.Taladro, edge - 0.7, -0.9),
            (Pieces.Cofre, edge - 2.6, 0.0),
            (Pieces.Horno, edge - 3.6, -2.2),
        });
        long? @base = build.PlaceForPhoto(D.Build(new DartList<(string, double, double, double)>(), l13_ =>
        {
            foreach (var it14_ in spots)
            {
                var type = it14_.Item1;
                double a = it14_.Item2;
                double s = it14_.Item3;
                l13_.Add(((System.Func<(string, double, double, double)>)(() =>
                {
                    var (x, z) = at(a, s);
                    return (type, x, z, System.Math.Atan2(-uz, -ux));
                }))());
            }
        }));
        if (@base is null)
        {
            _log("No se pudo armar la obra.");
            return;
        }
        var ids = D.Build(new DartList<long>(), l15_ =>
        {
            foreach (var p in build.State.PiecesOf(@base.Value))
            {
                l15_.Add(p.Id);
            }
        });
        var r16_ = ids;
        long mill = r16_[0];
        long post = r16_[1];
        long drillA = r16_[2];
        long drillB = r16_[3];
        long chest = r16_[4];
        long kiln = r16_[5];
        _log(("Sitios: rueda aquí: " + $"{D.S(_energy.SiteProblem(Pieces.Of(Pieces.RuedaAgua), stand))}; " + "taladro lejos: " + $"{D.S(_energy.SiteProblem(Pieces.Of(Pieces.Taladro), stand - (@out * (-20.0))))}; " + $"taladro junto: {D.S(_energy.SiteProblem(Pieces.Of(Pieces.Taladro), frame.ToWorld(at(edge - 0.6, 0.0).Item1, at(edge - 0.6, 0.0).Item2)))}."));
        camp.Receive(new DartMap<string, long> { { EnergyItems.Hilo, 30L } });
        var o17_ = build.State.Chests[chest];
        o17_.Add("carbon", 20L);
        o17_.Add("madera", 10L);
        await _game(1.0);
        long slot = camp.Inventory.Slots.IndexWhere((ItemStack s) => (s is { } t18_ ? t18_.Id : default(string)) == EnergyItems.Hilo);
        camp.Selected.Value = slot;
        _log($"Hilo en la casilla {slot}; sin atar: {_energy.StatusOf(drillA)}.");
        // Atar con la E de verdad, caminando de una a otra.
        _eye = _look = null;
        long before = camp.Inventory.Count(EnergyItems.Hilo);
        foreach (var it19_ in DartList<long>.Of(new long[] { mill, post, drillA, drillA, drillB }).Indexed)
        {
            long i = it19_.Item1;
            long id = it19_.Item2;
            await _tie(id, frame, first: i == 0);
            if (i == 0)
            {
                // A medio camino con el hilo en la mano.
                var m2 = _foot(mill);
                var p = _foot(post);
                _stand(m2 + ((p - m2) * 0.55), m2 - p);
                await _game(1.0);
                _aim(m2 + (frame.Up * 2.0));
                await _game(0.3);
                await _shot("3_hilo_en_mano");
            }
        }
        await _tie(post, frame);
        await _tie(kiln, frame);
        _log(($"Hilos: {_energy.State.Links.Length} tramos, gasté " + $"{before - camp.Inventory.Count(EnergyItems.Hilo)}."));
        if (DartPlatform.Environment["WL_FORZAR"] != "1")
        {
            if (StationController.Live is { } t20_) t20_.RequestFromHelper(new DartMap<string, object>
            {
                { "k", "est_pedir" },
                { "i", kiln },
                { "r", "lingote_cobre" },
                { "n", 1L },
                { "m", 50L },
            });
        }
        camp.Selected.Value = D.Mod((slot + 1), 8);
        await _game(3.0);
        _report(mill, post, drillA, kiln);
        if (DartPlatform.Environment["WL_FORZAR"] == "1")
        {
            _forced(frame, @out, drillA, kiln, chest, post, slot);
            return;
        }
        var mid = frame.ToWorld(at(1.0, 0.0).Item1, at(1.0, 0.0).Item2);
        var sideways = frame.Up.Cross(@out);
        var o21_ = _energy;
        o21_.WorstUs = 0L;
        o21_.WorstOf.Clear();
        o21_.TotalUs = 0L;
        o21_.Slow = 0L;
        o21_.Frames = 0L;
        _cam(mid + (sideways * 15.0) + (@out * 9.0) + (frame.Up * 5.0), mid + (frame.Up * 1.4));
        await _game(1.0);
        await _shot("4_linea");
        await _fps("La línea entera");
        var d = _foot(drillA);
        _cam(d + (sideways * 1.9) + (@out * 1.6) + (frame.Up * 1.3), d + (frame.Up * 0.7));
        await _game(1.2);
        await _shot("5_taladro");
        await _fps("El taladro de cerca");
        var m = _foot(mill);
        _cam(m + (@out * (-7.0)) + (sideways * 5.0) + (frame.Up * 1.6), m + (frame.Up * 2.7));
        await _game(1.0);
        await _shot("6_molino");
        var c = build.State.Chests[chest];
        string has()
        {
            return ($"mena {c.Count("mena_cobre")}, lingotes " + $"{c.Count("lingote_cobre")}, carbón {c.Count("carbon")}");
        }
        _log($"Cofre a los {D.Round(_clock)} s: {has()}.");
        await _game(35.0);
        _log($"Cofre a los {D.Round(_clock)} s: {has()}.");
        _report(mill, post, drillA, kiln);
        // Poco viento: frena, no corta.
        if (Game.Weather is { } t22_) t22_.WindBaseOverride = 0.0;
        await _game(3.0);
        _log("Sin viento:");
        _report(mill, post, drillA, kiln);
        if (Game.Weather is { } t23_) t23_.WindBaseOverride = 0.45;
        Game.SetHour(22.5);
        _cam(mid + (sideways * 13.0) + (@out * 8.0) + (frame.Up * 3.4), mid + (frame.Up * 1.2));
        await _game(3.0);
        await _shot("7_noche");
        await _fps("De noche");
        long n = System.Math.Max(1L, _energy.Frames);
        _log(($"Costo de la energía: medio {D.Round(((double)_energy.TotalUs / n))} µs, " + $"peor {_energy.WorstUs} µs; {D.S(_energy.WorstOf)}; " + $"{_energy.Slow} de {n} cuadros pasan de 1 ms."));
        // Desarmar el poste: vuelve el hilo.
        long had = camp.Inventory.Count(EnergyItems.Hilo);
        build.State.Pieces.Remove(post);
        await _game(1.0);
        _log(($"Al quitar el poste: {_energy.State.Links.Length} tramos, volvieron " + $"{camp.Inventory.Count(EnergyItems.Hilo) - had} hilos."));
        Game.SetHour(16.0);
        await _wheel(v.Position);
        var again = new EnergyState();
        again.LoadJson(_energy.State.ToJson());
        _log($"Guardar y cargar: {again.Links.Length} tramos.");
    }

    /// <summary>
    /// `WL_FORZAR=1`: el cristal en el taladro y el horno con la E de verdad,
    /// y una línea de postes de hierro (§5.1, §5.2).
    /// </summary>
    public async Task _forced(BaseFrame f, Vector3 @out, long drill, long kiln, long chest, long post, long slot)
    {
        var camp = CampController.Live;
        var build = BuildingController.Live;
        var side = f.Up.Cross(@out);
        var box = build.State.Chests[chest];
        long gems()
        {
            return camp.Inventory.Count("cristal");
        }
        long ore()
        {
            return box.Count("mena_cobre");
        }
        var inv = camp.Inventory;
        long free = inv.Slots.IndexWhere((ItemStack s) => (s is { } t24_ ? t24_.Id : default(string)) == "cristal");
        if (free < 0)
        {
            camp.Receive(new DartMap<string, long> { { "cristal", 3L } });
        }
        await _game(0.3);
        long gem = inv.Slots.IndexWhere((ItemStack s) => (s is { } t25_ ? t25_.Id : default(string)) == "cristal");
        long before = ore();
        await _game(24.0);
        _log(($"Sin forzar, 24 s: +{ore() - before} de mena. " + $"{_energy.StatusOf(drill)}."));
        camp.Selected.Value = gem;
        if (gem >= 8 || ((camp.HeldStack is { } t27_ ? t27_.Id : default(string)) != "cristal"))
        {
            _log($"El cristal quedó en la casilla {gem}: lo cambio de lugar.");
            var a2 = inv.Slots[0];
            inv.Slots[0] = inv.Slots[gem];
            inv.Slots[gem] = a2;
            camp.Selected.Value = 1L;
            await _game(0.2);
            camp.Selected.Value = 0L;
        }
        await _game(0.4);
        long had = gems();
        await _tie(drill, f);
        _log($"Cristales {had} → {gems()}. {_energy.StatusOf(drill)}.");
        await _game(1.0);
        var d = _foot(drill);
        _cam(d + (side * 1.7) + (@out * 1.5) + (f.Up * 1.2), d + (f.Up * 0.9));
        await _game(1.5);
        await _shot("f1_taladro");
        before = ore();
        await _game(24.0);
        _log(($"Forzado y sin pulsos de sobra, 24 s: +{ore() - before}. " + $"{_energy.StatusOf(post)}."));
        // Dos calderas con fuego al poste: ahora alcanza.
        _eye = _look = null;
        _stand(_foot(post) + (side * 5.0), @out);
        await _game(1.2);
        long hot = build.PlaceForPhoto(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
        {
            (Pieces.Caldera, 0.0, 0.0, 0.0),
            (Pieces.Caldera, 1.8, 0.0, 0.0),
        })).Value;
        foreach (var p in build.State.PiecesOf(hot).ToList())
        {
            _energy.DebugLink(p.Id, post);
            _energy.State.Fires[p.Id] = 290.0;
        }
        await _game(1.0);
        before = ore();
        await _game(24.0);
        _log(($"Forzado y alcanza, 24 s: +{ore() - before}. " + $"{_energy.StatusOf(drill)}. {_energy.StatusOf(post)}."));
        if (StationController.Live is { } t28_) t28_.RequestFromHelper(new DartMap<string, object>
        {
            { "k", "est_pedir" },
            { "i", kiln },
            { "r", "lingote_cobre" },
            { "n", 1L },
            { "m", 50L },
        });
        await _game(1.5);
        camp.Selected.Value = 0L;
        await _tie(kiln, f);
        _log(($"{_energy.StatusOf(kiln)}. Velocidad " + $"{D.S(StationController.Live.State.Queues[kiln].Speed)}. " + $"Cristales {gems()}."));
        var k = _foot(kiln);
        _cam(k + (side * (-1.4)) + (@out * 1.9) + (f.Up * 1.1), k + (f.Up * 0.6));
        await _game(1.5);
        await _shot("f2_horno");
        _eye = _look = null;
        await _tie(kiln, f);
        _log($"Sacado del horno: cristales {gems()}; {_energy.StatusOf(kiln)}.");
        // Postes de hierro: dos, a 28 u, y el de madera al lado del primero.
        var from = _me.Position.Clone();
        _stand(from + (side * 14.0), @out);
        await _game(1.5);
        long @base = build.PlaceForPhoto(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
        {
            (Pieces.PosteHierro, 0.0, 0.0, 0.3),
            (Pieces.PosteHilo, 1.6, 0.0, 0.0),
            (Pieces.PosteHierro, 0.0, -28.0, 0.3),
        })).Value;
        var r29_ = D.Build(new DartList<long>(), l30_ =>
        {
            foreach (var p in build.State.PiecesOf(@base))
            {
                l30_.Add(p.Id);
            }
        });
        long a = r29_[0];
        long w = r29_[1];
        long b = r29_[2];
        camp.Receive(new DartMap<string, long> { { EnergyItems.Hilo, 20L } });
        long reel = inv.Slots.IndexWhere((ItemStack s) => (s is { } t31_ ? t31_.Id : default(string)) == EnergyItems.Hilo);
        camp.Selected.Value = reel;
        await _game(0.6);
        var g = build.State.Bases[@base].Frame;
        await _tie(a, g);
        await _tie(b, g);
        await _tie(b, g);
        _log($"{_energy.StatusOf(a)}. {_energy.StatusOf(w)}.");
        var pa = _foot(a);
        var pb = _foot(b);
        var along = (pb - pa).Normalized();
        var off = g.Up.Cross(along);
        _cam(pa - (along * 4.0) + (off * 3.0) + (g.Up * 1.4), pa + (along * 8.0) + (g.Up * 2.0));
        await _game(1.5);
        await _shot("f3_postes");
        _cam(pa - (along * 1.8) + (off * 1.6) + (g.Up * 2.6), pa + (g.Up * 1.8));
        await _game(1.0);
        await _shot("f4_hierro");
        await _fps("Con los postes");
        Game.SetHour(22.5);
        _cam(d + (side * 1.7) + (@out * 1.5) + (f.Up * 1.2), d + (f.Up * 0.9));
        await _game(2.0);
        await _shot("f5_noche");
        await _fps("Taladro forzado de noche");
        long n = System.Math.Max(1L, _energy.Frames);
        _log($"Costo de la energía: medio {D.Round(((double)_energy.TotalUs / n))} µs.");
    }

    /// <summary>Con el martillo de verdad: apuntar, ver el fantasma y clic.</summary>
    public async Task _byHammer(LivingVein v, Vector3 @out)
    {
        var camp = CampController.Live;
        var build = BuildingController.Live;
        var up = v.Position.Normalized();
        // La mochila del jugador de prueba viene llena: sin lugar, lo que se
        // recibe cae al suelo y el martillo dice «Te faltan materiales».
        var inv = camp.Inventory;
        _log(($"Mochila: {inv.Slots.Where((ItemStack s) => s is not null).Length} de " + $"{inv.Size} ocupadas."));
        foreach (var id in D.Build(new DartList<string>(), l32_ =>
        {
            foreach (var s in inv.Slots)
            {
                if ((s is { } t34_ ? t34_.Id : default(string)) is { } t33_) l32_.Add(t33_);
            }
        }))
        {
            inv.Remove(id, inv.Count(id));
        }
        camp.Receive(new DartMap<string, long>
        {
            { BuildMaterials.Martillo, 1L },
            { "carbon_mineral", 10L },
            { "madera", 90L },
            { "piedra", 40L },
            { "tela", 10L },
            { "cuerda", 10L },
            { "lingote_cobre", 20L },
            { "lingote_hierro", 10L },
            { EnergyItems.Hilo, 30L },
        });
        long slot(string id)
        {
            return camp.Inventory.Slots.IndexWhere((ItemStack s) => (s is { } t35_ ? t35_.Id : default(string)) == id);
        }
        camp.Selected.Value = slot(BuildMaterials.Martillo);
        await _game(0.5);
        Vector3 floor(Vector3 p)
        {
            var d2 = p.Normalized();
            return d2 * Game.FlightWorld.SurfaceRadius(d2);
        }
        async Task<long?> put(string type, Vector3 at, Vector3 from, string shot = null)
        {
            var had = build.State.Pieces.Values.Map((PieceRecord p) => p.Id).ToSet();
            var target = floor(at);
            _stand(from, at - from);
            build.DebugPick(type);
            await _game(0.6);
            _hold = target;
            await _game(0.5);
            var why = build.DebugAim;
            if (shot is not null)
            {
                await _shot(shot);
            }
            build.DebugClick();
            await _game(0.5);
            _hold = null;
            var now = build.State.Pieces.Values.Where((PieceRecord p) => !had.Contains(p.Id));
            _log($"  dice: {D.S(((string)(object)build.Hint.Value))}");
            _log(($"Martillo, {Pieces.Of(type).Name}: " + $"{(why ?? "bien")} → {(now.IsEmpty ? "no se puso" : "puesta")}."));
            return now.IsEmpty ? (long?)(null) : (long?)(((PieceRecord)(object)now.First).Id);
        }
        var side = up.Cross(@out);
        var edge = v.Position + (@out * v.Radius);
        await put(Pieces.Taladro, edge + (@out * 6.0), edge + (@out * 8.2));
        await put(Pieces.RuedaAgua, edge + (@out * 6.0), edge + (@out * 8.2));
        long? drill = await put(Pieces.Taladro, edge + (@out * 0.9), edge + (@out * 3.0), shot: "m1_taladro");
        long? chest = await put(Pieces.Cofre, edge + (@out * 2.6) + (side * 1.6), edge + (@out * 4.6) + (side * 1.6));
        long? post = await put(Pieces.PosteHilo, edge + (@out * 5.0) - (side * 1.5), edge + (@out * 7.0) - (side * 1.5), shot: "m2_poste");
        long? mill = await put(Pieces.Molino, edge + (@out * 11.0) - (side * 3.0), edge + (@out * 14.0) - (side * 3.0), shot: "m3_molino");
        long? boiler = await put(Pieces.Caldera, edge + (@out * 6.0) + (side * 1.6), edge + (@out * 8.0) + (side * 1.6), shot: "m3_caldera");
        if ((drill is null) || (chest is null) || (post is null) || (mill is null) || (boiler is null))
        {
            _log("MARTILLO: falta alguna pieza.");
            return;
        }
        camp.Selected.Value = slot(EnergyItems.Hilo);
        var f = build.State.Bases[build.State.Pieces[drill.Value].Base].Frame;
        await _tie(mill.Value, f);
        await _tie(post.Value, f);
        await _tie(drill.Value, f);
        await _game(1.0);
        void all(string when)
        {
            _log($"{when}:");
            foreach (long id in DartList<long>.Of(new long[] { mill.Value, boiler.Value, post.Value, drill.Value }))
            {
                _log($"  {_energy.StatusOf(id)}");
            }
        }
        all("Solo con el molino");
        await _tie(post.Value, f);
        await _tie(boiler.Value, f);
        await _game(1.0);
        all("Con la caldera apagada");
        camp.Selected.Value = slot("carbon_mineral");
        await _game(0.5);
        await _tie(boiler.Value, f);
        await _game(1.0);
        all("Con carbón");
        var b = _foot(boiler.Value);
        var fr = f.Direction(0.0);
        _cam(b + (@out * 2.2) + (side * 1.6) + (up * 1.2), b + (up * 0.6));
        await _game(2.0);
        await _shot("m5_caldera");
        _cam(b + (fr * 0.1) + (fr.Cross(up) * 2.6) + (up * 0.7), b + (up * 0.55));
        await _game(1.0);
        await _shot("m5_boca");
        // Sin molino, la caldera sola mueve el taladro.
        build.State.Pieces.Remove(mill.Value);
        double? fire = _energy.State.Fires.Get(boiler.Value);
        await _game(14.0);
        all("Sin molino, 14 s después");
        _log($"Fuego: {D.S(fire)} → {D.S(_energy.State.Fires.Get(boiler.Value))} s.");
        Game.SetHour(22.5);
        await _game(1.0);
        await _shot("m6_noche");
        await _fps("Caldera de noche");
        Game.SetHour(9.5);
        _log(($"MARTILLO: cofre con {build.State.Chests[chest.Value].Count(v.Kind.Item)}" + " de mena."));
        var d = _foot(drill.Value);
        _cam(d + (@out * 7.0) + (side * 6.0) + (up * 3.0), d + up);
        await _game(1.0);
        await _shot("m4_todo");
    }

    /// <summary>Una rueda en el río más cercano a [near].</summary>
    public async Task _wheel(Vector3 near)
    {
        var up = near.Normalized();
        var e1 = up.Cross(Vector3.Create(0.3, 1.0, 0.2));
        e1.Normalize();
        var e2 = up.Cross(e1);
        var wheel = Pieces.Of(Pieces.RuedaAgua);
        for (double r = 60.0; r < 500L; r += 6L)
        {
            for (long k = 0; k < 24; k++)
            {
                double a = (k * System.Math.PI) / 12L;
                var d = (near + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * r)).Normalized();
                double sea = Game.FlightWorld.Sampler.Config.Radius;
                var p = d * Game.FlightWorld.SurfaceRadius(d);
                if (System.Math.Abs((p.Length - sea)) > 0.4 || (!Game.FlightWorld.IsWater(d)))
                {
                    continue;
                }
                if (_energy.SiteProblem(wheel, p) is not null)
                {
                    continue;
                }
                _stand(p, e1);
                _me.Position.SetFrom(p);
                await _game(0.3);
                var build = BuildingController.Live;
                long? @base = build.PlaceForPhoto(DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
                {
                    (Pieces.RuedaAgua, 0.0, 0.0, 0.7),
                }), onWater: true);
                if (@base is null)
                {
                    _log("No se pudo poner la rueda.");
                    return;
                }
                long id = ((PieceRecord)(object)build.State.PiecesOf(@base.Value).First).Id;
                var at = _foot(id);
                _stand(at + (e1 * 8.0), -e1);
                _cam(at + (e1 * 4.0) + (e2 * 3.0) + (d * 1.6), at + (d * 0.5));
                await _game(4.0);
                _log($"Rueda a {D.Round(r)} u: {_energy.StatusOf(id)}.");
                await _shot("8_rueda");
                _cam(at + (e1 * 9.0) + (e2 * 6.0) + (d * 3.0), at + (d * 0.5));
                await _game(1.0);
                await _shot("9_rueda_lejos");
                return;
            }
            await _wait(1L);
        }
        _log("Sin río cerca.");
    }

    public async Task _tie(long id, BaseFrame f, bool first = false)
    {
        var p = _foot(id);
        var side = f.Direction(1.1 + id * 0.7);
        // De un lado donde no estorbe la roca.
        var v = _energy.Veins.Touching(p, 4.0);
        var off = side;
        if (v is not null)
        {
            var away = p - v.Position;
            var o36_ = (away - (f.Up * away.Dot(f.Up)));
            o36_.Normalize();
            off = o36_;
        }
        _stand(p + (off * 1.5), -off);
        await _game(0.8);
        _aim(p + (f.Up * 0.5));
        await _game(0.4);
        var camp = CampController.Live;
        var label = camp.DebugFocusLabel;
        camp.InteractDown();
        camp.InteractUp();
        await _game(0.3);
        _log(($"E en {_name(id)}: «{D.S(label)}» → {_energy.State.Links.Length} tramos, " + $"punta en {((_energy.Carrying is null) ? "nada" : _name(_energy.Carrying.Value))}."));
    }

    public string _name(long id)
    {
        return (BuildingController.Live.State.Pieces[id] is { } t37_ ? t37_.Def.Name : default(string)) ?? $"{id}";
    }

    public void _report(long mill, long post, long drill, long kiln)
    {
        foreach (long id in DartList<long>.Of(new long[] { mill, post, drill, kiln }))
        {
            _log($"  {_energy.StatusOf(id)}");
        }
    }

    public Vector3 _foot(long id)
    {
        var s = BuildingController.Live.State;
        var p = s.Pieces[id];
        return s.Bases[p.Base].Frame.ToWorld(p.X, p.Z, p.H);
    }

    public void _cam(Vector3 eye, Vector3 look)
    {
        var d = eye.Normalized();
        double low = Game.FlightWorld.SurfaceRadius(d) + 0.6;
        _eye = (eye.Length < low) ? d * low : eye;
        _look = look;
    }

    public void _stand(Vector3 near, Vector3 heading)
    {
        Game.FollowOverride(null, null, 0.0);
        _eye = _look = null;
        var d = near.Normalized();
        var flat = heading - (d * heading.Dot(d));
        var o38_ = _me;
        o38_.Position.SetFrom(d * (Game.FlightWorld.SurfaceRadius(d) + 0.12));
        o38_.Forward = flat.Normalized();
        o38_.Speed = 0.0;
        o38_.Climb = 0.0;
        o38_.Mode = MotionMode.Grounded;
    }

    public void _aim(Vector3 target)
    {
        var eye = Game.CameraPosition;
        var up = eye.Normalized();
        var to = target - eye;
        var flat = to - (up * to.Dot(up));
        var h = Game.CameraHeading;
        if (flat.Length2 < 1e-8 || h.Length2 < 1e-8)
        {
            return;
        }
        var want = flat.Normalized();
        double yaw = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        double pitch = -System.Math.Atan2(to.Dot(up), flat.Length);
        Game.Look(yaw / FollowCamera.Sensitivity, (pitch - Game.LookPitch) / FollowCamera.Sensitivity);
    }

    public async Task _fps(string what)
    {
        var sw = new DartStopwatch();
        sw.Start();
        long f0 = _frames;
        await _wait(4000L);
        _log($"{what}: {D.ToStringAsFixed((((double)(_frames - f0) / sw.ElapsedMilliseconds) * 1000L), 1L)} FPS.");
    }

    public Task _wait(long ms)
    {
        return DartFuture.Delayed(new DartDuration(milliseconds: ms));
    }

    public async Task _game(double s)
    {
        double to = _clock + s;
        while (_clock < to)
        {
            await _wait(4L);
        }
    }

    public async Task _shot(string name)
    {
        _write("estado.txt", name);
        await _wait(1100L);
    }

    public void _write(string file, string text)
    {
        new DartFile($"{D.S(Dir)}/{file}").WriteAsStringSync(text);
    }

    public void _log(string s)
    {
        new DartFile($"{D.S(Dir)}/medidas.txt").WriteAsStringSync($"{s}\n", mode: DartFileMode.Append);
    }
}
