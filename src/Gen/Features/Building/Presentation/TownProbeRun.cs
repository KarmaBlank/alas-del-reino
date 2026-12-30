// Traducido de features/building/presentation/town_probe_run.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Lo que lleva `--prueba-casas` de una casa a la otra.</summary>
public partial class TownNotes
{
    public long Plan = -1;
    public long Shot = 0;
    public long Rounds = 0;
    public double Fps = 0.0;
    public double Worst = 0.0;
    public long N = 0;
    public Vector3 Home;
    public readonly DartList<string> Lines = new DartList<string>();
}

/// <summary>
/// `--prueba-casas &lt;carpeta&gt;` (`aldeas_y_liga.md` §17.6): arma cada casa de
/// [TownHouses] en el terreno de verdad, con las reglas y los materiales
/// del jugador, y la mira de 3/4 por los dos lados. Cada vista se anuncia
/// en `estado.txt`; lo que se construyó y los FPS van a `casas.txt`.
/// </summary>
public static class TownProbe
{
    extension(ObraProbeRun self)
    {

        public void _townTick()
        {
            double t = self._clock - self._at;
            switch (self._phase)
            {
                case 0:
                    if (self._clock < 20L || self.C.Game.LocalState.Mounted || (self.C.Game.LocalState.Rider.Mode != MotionMode.Grounded))
                    {
                        return;
                    }
                    self._town.Home = self.C._pos.Clone();
                    self.C.Game.Zoom(0.0);
                    self._townNext();
                    break;
                case 1:
                    // El suelo de alrededor ya cargó: a proyectar.
                    if (t < 2L)
                    {
                        return;
                    }
                    self._townPlace();
                    break;
                case 2:
                    // Por tandas: la mochila no lleva todo lo de una posada.
                    if (t < 0.2)
                    {
                        return;
                    }
                    self._townBuild();
                    break;
                case 3:
                    if (t > 1.5 && t <= 3.5)
                    {
                        self._town.Fps += D.R(self.C.Game.Fps.Value);
                        self._town.N++;
                        self._town.Worst = System.Math.Max(self._town.Worst, D.R(self.C.Game.WorstFrameMs.Value));
                    }
                    var name = $"{TownHouses.All[self._town.Plan].Id}_{self._town.Shot}";
                    if ((!self._shot) && t > 3.5)
                    {
                        self._shot = true;
                        self._townSay(($"  {name}: {D.ToStringAsFixed((self._town.Fps / System.Math.Max((double)1L, (double)self._town.N)), 0L)}" + $" FPS, peor cuadro {D.ToStringAsFixed(self._town.Worst, 1L)} ms"));
                        self._write("estado.txt", name);
                    }
                    else if (t > 5L)
                    {
                        if (self._town.Shot < 1)
                        {
                            self._townLook(1L);
                        }
                        else
                        {
                            self._townNext();
                        }
                    }
                    break;
            }
        }

        public void _townNext()
        {
            self._town.Plan++;
            if (self._town.Plan >= TownHouses.All.Length)
            {
                self._eye = self._look = null;
                self.C.Game.FollowOverride(null, null, 0.0);
                self._write("estado.txt", "fin");
                self._phase = 9L;
                return;
            }
            self._emptyHand();
            self._put(self._townSpot(0L));
            self._phase = 1L;
            self._at = self._clock;
        }

        /// <summary>
        /// Un lugar en el suelo para la casa actual: cada una en su rumbo, a
        /// 26 u del inicio, y [k] prueba los de alrededor.
        /// </summary>
        public Vector3 _townSpot(long k)
        {
            var home = self._town.Home;
            var f = new BaseFrame(home, home.Normalized());
            double a = (self._town.Plan * 2 * System.Math.PI) / TownHouses.All.Length;
            double x = System.Math.Cos(a) * 26L;
            double z = System.Math.Sin(a) * 26L;
            double b = (k * System.Math.PI) / 4L;
            double r = (k == 0) ? 0.0 : ((k <= 8) ? 9.0 : 18.0);
            var d = f.ToWorld(x + System.Math.Cos(b) * r, z + System.Math.Sin(b) * r, 0.0).Normalized();
            return d * self.C.Game.FlightWorld.FloorRadius(d);
        }

        public void _townPlace()
        {
            var bp = TownHouses.All[self._town.Plan];
            var o1_ = self._before;
            o1_.Clear();
            o1_.AddAll(D.Build(new DartList<long>(), l2_ =>
            {
                foreach (var p in self.C._state.Pieces.Values)
                {
                    l2_.Add(p.Id);
                }
            }));
            string why = default;
            for (long k = 0; k <= 16; k++)
            {
                why = self.C._hammer.BuildPlanAhead(bp, search: true, from: self._townSpot(k), build: false);
                if (why is null)
                {
                    break;
                }
            }
            if (why is not null)
            {
                self._townSay($"FALLA {bp.Name}: {why}");
                self._townNext();
                return;
            }
            self._town.Rounds = 0L;
            self._phase = 2L;
            self._at = self._clock;
        }

        public void _townBuild()
        {
            var bp = TownHouses.All[self._town.Plan];
            var sc = self.C._state.Scaffolds.GetN(self.C._hammer.TestScaffold);
            if ((sc is not null) && sc.Pending.IsNotEmpty && self._town.Rounds < 30)
            {
                self._town.Rounds++;
                self._townStock(sc);
                self.C._hammer.BuildAll(only: sc);
                self._at = self._clock;
                return;
            }
            long? @base = self.C._hammer.TestBase;
            var made = D.Build(new DartList<PieceRecord>(), l3_ =>
            {
                foreach (var p in self.C._state.Pieces.Values)
                {
                    if ((!self._before.Contains(p.Id)) && (p.Base == @base))
                    {
                        l3_.Add(p);
                    }
                }
            });
            BuildSupport sup = (@base is null) ? (BuildSupport)(null) : (BuildSupport)(self.C._state.SupportOf(@base.Value));
            long loose = made.Where((PieceRecord p) => !((sup is { } t4_ ? t4_.Supported(p.Id) : default(bool?)) ?? true)).Length;
            var left = (sc is { } t5_ ? t5_.Pending.Values.Map((System.Func<(double H, string Type, double X, double Yaw, double Z), string>)(((double H, string Type, double X, double Yaw, double Z) p) => p.Type)).ToList() : default(DartList<string>)) ?? new DartList<string>();
            self._townSay(($"{(((loose == 0) && left.IsEmpty) ? "BIEN" : "FALLA")} {bp.Name}: " + $"{made.Length} piezas ({bp.Pieces.Length} del plano), {loose} sin " + $"apoyo, {left.Length} sin construir {left.Take(8L).Join(", ")}"));
            if (made.IsEmpty)
            {
                self._townNext();
                return;
            }
            self._kitMade = D.Build(new DartList<long>(), l6_ =>
            {
                foreach (var p in made)
                {
                    l6_.Add(p.Id);
                }
            });
            self._townLook(0L);
        }

        /// <summary>
        /// Materiales para lo que falta de [sc]: vacía la mochila y pone, de
        /// cada cosa, lo que entre.
        /// </summary>
        public void _townStock(ScaffoldOfBlueprints sc)
        {
            var inv = self.C.Inventory;
            for (long i = 0; i < inv.Slots.Length; i++)
            {
                inv.Slots[i] = null;
            }
            var need = new DartMap<string, long>();
            var order = sc.Pending.Values.ToList();
            order.Sort(((double H, string Type, double X, double Yaw, double Z) a, (double H, string Type, double X, double Yaw, double Z) b) => D.Compare(a.H, b.H));
            foreach ((double H, string Type, double X, double Yaw, double Z) p in order.Take(40L))
            {
                foreach (var e in Pieces.Of(p.Type).Cost.Entries)
                {
                    need[((string)(object)e.Key)] = (need.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
                }
            }
            need.ForEach((a0, a1) => inv.Add(a0, a1));
        }

        /// <summary>De 3/4 desde el frente (−z del plano), a un lado y al otro.</summary>
        public void _townLook(long shot)
        {
            var made = D.Build(new DartList<PieceRecord>(), l7_ =>
            {
                foreach (long id in self._kitMade)
                {
                    if (self.C._state.Pieces[id] is { } t8_) l7_.Add(t8_);
                }
            });
            var f = self.C._state.Bases[((PieceRecord)(object)made.First).Base].Frame;
            double x0 = DartDouble.Infinity;
            double z0 = DartDouble.Infinity;
            double lo = DartDouble.Infinity;
            double x1 = -DartDouble.Infinity;
            double z1 = -DartDouble.Infinity;
            double hi = -DartDouble.Infinity;
            foreach (var p in made)
            {
                x0 = System.Math.Min(x0, p.X);
                x1 = System.Math.Max(x1, p.X);
                z0 = System.Math.Min(z0, p.Z);
                z1 = System.Math.Max(z1, p.Z);
                if (p.Def.IsPath || (p.Type == Pieces.CimientoPiedra))
                {
                    continue;
                }
                lo = System.Math.Min(lo, p.H);
                hi = System.Math.Max(hi, p.H + p.Def.Height);
            }
            double cx = (x0 + x1) / 2L;
            double cz = (z0 + z1) / 2L;
            double tall = hi - lo;
            // Hacia dónde mira el frente: el de una puerta, según hacia dónde abre
            // (el yaw π del plano da al −z).
            var door = ((PieceRecord)(object)made.Where((PieceRecord p) => p.Def.Use == PieceUse.Door).FirstOrNull);
            double yaw = (door is { } t9_ ? ((double?)t9_.Yaw) : default(double?)) ?? System.Math.PI;
            double front = System.Math.Atan2(System.Math.Cos(yaw), -System.Math.Sin(yaw));
            double span = System.Math.Max(System.Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)), tall);
            self._v3Aim(f, cx, cz, lo + tall * 0.42, span * 0.62 + 1.4, tall * 0.7, front + ((shot == 0) ? 0.62 : -0.62), turns: DartList<double>.Unmodifiable(new double[] { 0.0, 0.2, -0.2, 0.4, -0.4 }));
            var o10_ = self._town;
            o10_.Shot = shot;
            o10_.Fps = 0.0;
            o10_.Worst = 0.0;
            o10_.N = 0L;
            self._shot = false;
            self._phase = 3L;
            self._at = self._clock;
        }

        public void _townSay(string line)
        {
            self._town.Lines.Add(line);
            self._write("casas.txt", $"{self._town.Lines.Join("\n")}\n");
        }
    }
}
