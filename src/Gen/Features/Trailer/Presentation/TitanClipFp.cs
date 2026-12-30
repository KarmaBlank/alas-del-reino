// Traducido de features/trailer/presentation/titan_clip_fp.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Las tomas en primera persona, las de otros titanes y las de obra
/// (`trailer.md` §6.2.1). La vista la lleva el mouse de verdad
/// ([WorldGame.look]) y el paso, el control de siempre: las manos, el
/// balanceo y la herramienta son los del juego.
/// </summary>
public static class FirstPersonShots
{
    public static readonly DartSet<string> OnFoot = DartSet<string>.Of(new string[] { "mirar", "tala", "obra" });
    extension(TitanClip self)
    {

        /// <summary>Prepara la toma [name]. False: todavía no.</summary>
        public bool _setupNew()
        {
            switch (self.Name)
            {
                case "mirar":
                    if (!self._stillTitan())
                    {
                        return false;
                    }
                    if (!self._groundSpot(TitanClip._tall ? DartList<double>.Unmodifiable(new double[] { 530.0, 560.0, 590.0, 620.0 }) : DartList<double>.Unmodifiable(new double[] { 250.0, 270.0, 290.0 }), TitanClip._tall ? DartList<double>.Unmodifiable(new double[] { -0.6, -0.45, -0.3, 0.3, 0.45, 0.6 }) : DartList<double>.Unmodifiable(new double[] { 0.55, 0.75, 0.95 }), null))
                    {
                        return false;
                    }
                    self._stand(self._spot, self._to);
                    self._hour(self._goldenHour(self._spot.Normalized(), self._to, eye: self._spot, cloudWeight: 1.0, high: 0.6));
                    self._emptyHand();
                    break;
                case "tala":
                    // Los parches de árboles se arman de a poco: cada vez más lejos.
                    var from = self.Game.StartPoint ?? self._r.Position;
                    var near = (self._trees ??= new SceneryTreeSource(self.Game.FlightWorld.Sampler)).Near(from, 150L + 60L * self._wait).Where((ResourceNode n2) =>
                    {
                        if ((n2.Kind != NodeKind.Tree) || (n2.Species != 0))
                        {
                            return false;
                        }
                        var up5 = n2.Base.Normalized();
                        return n2.Height > 2.5 && (!self.Game.FlightWorld.IsWater(up5));
                    }).ToList();
                    if (near.Length < 6 && self._wait < 25L)
                    {
                        return false;
                    }
                    if (near.IsEmpty)
                    {
                        throw new DartStateError("tala: sin pinos cerca.");
                    }
                    // El de suelo más parejo alrededor.
                    double tilt(ResourceNode n2)
                    {
                        var up5 = n2.Base.Normalized();
                        var any = self._any(up5);
                        var side = up5.Cross(any);
                        return D.Build(new DartList<double>(), l1_ =>
                        {
                            foreach (var q in DartList<Vector3>.Of(new Vector3[] { any * 3.0, any * (-3.0), side * 3.0, side * (-3.0) }))
                            {
                                l1_.Add(System.Math.Abs((self._ground((n2.Base + q).Normalized()) - self._ground(up5))));
                            }
                        }).Reduce(System.Math.Max);
                    }
                    near.Sort((ResourceNode a2, ResourceNode b3) => D.Compare(tilt(a2), tilt(b3)));
                    var n = self._tree = ((ResourceNode)(object)near.First);
                    var up = n.Base.Normalized();
                    // Con el sol a la espalda: se ve la muesca.
                    double h = self._hourAt(up, 20.0, 6.0, 11.0);
                    var sun = TitanClip._flat(up, TitanClip._cycle.SunDirection(TitanClip._cycle.SecondsForLocalHour(up, self.Game.WorldTime, h)));
                    self._to = TitanClip._flat(up, -sun);
                    self._spot = n.Base - (self._to * (n.TrunkRadius * n.Scale + 0.42));
                    self._stand(self._spot, self._to);
                    self._hour(h);
                    self.Camp.Select(0L);
                    self.Note($"tala: pino de {D.ToStringAsFixed(n.Height, 1L)} u.");
                    break;
                case "obra":
                    var (at, dir) = self._flatPlace();
                    self._spot = at;
                    self._to = dir;
                    self._stand(at, dir);
                    self._hour(self._goldenHour(at.Normalized(), dir, high: 0.7));
                    var bp = Blueprints.Of("cabana");
                    var inv = self.Camp.Inventory;
                    for (long i = Inventory.HotbarSize; i < inv.Slots.Length; i++)
                    {
                        inv.Slots[i] = null;
                    }
                    Blueprint.CostOf(bp.Pieces).ForEach((string k, long v2) => { inv.Add(k, v2 + 4); });
                    inv.Add(BuildMaterials.Martillo, 1L);
                    long? slot = inv.BringToBar(BuildMaterials.Martillo, swapWith: () => D.L(self.Camp.Selected.Value));
                    if (slot is not null)
                    {
                        self.Camp.Select(slot.Value);
                    }
                    var b2 = BuildingController.Live;
                    // Con el titán del cielo de fondo, si pasa a la vista.
                    var up2 = at.Normalized();
                    foreach ((ColossusKind Kind, ColossusWalker Walker) t in ColossusController.Live.Titans)
                    {
                        if (t.Kind.Realm != TitanRealm.Cielo)
                        {
                            continue;
                        }
                        var v2 = t.Walker.Center - at;
                        double rise = System.Math.Asin(D.Clamp((double)v2.Normalized().Dot(up2), -1.0, 1.0));
                        self.Note($"obra: titán del cielo a {D.Round(v2.Length)} u, alto {D.S(rise)}.");
                        if (v2.Length < 2500L && rise > 0.05 && rise < 0.9)
                        {
                            self._to = TitanClip._flat(up2, v2);
                        }
                    }
                    var why2 = b2.ShotPlan(bp, at, self._to, build: false, front: true);
                    if (why2 is not null)
                    {
                        throw new DartStateError($"obra: {why2}.");
                    }
                    var all = b2.ShotPending();
                    // El piso ya está puesto: la toma empieza por las paredes.
                    foreach ((Vector3 At, double H, long Index, string Type) p in all.Where(((Vector3 At, double H, long Index, string Type) p2) => p2.Type == Pieces.Suelo))
                    {
                        b2.ShotBuild(p.Index);
                    }
                    var mid = all.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, (Vector3 At, double H, long Index, string Type), Vector3>)((Vector3 s, (Vector3 At, double H, long Index, string Type) p) => s + p.At)) / (double)all.Length;
                    // De frente a la puerta, girado hasta 0,5 rad hacia el titán.
                    (Vector3 At, double H, long Index, string Type) door = all.FirstWhere(((Vector3 At, double H, long Index, string Type) p) => p.Type == Pieces.MarcoPuertaTroncos);
                    var front = self._square(up2, mid - door.At, b2);
                    double want = System.Math.Atan2(front.Cross(self._to).Dot(up2), front.Dot(self._to));
                    double a = (System.Math.Abs(want) < 0.15) ? 0.35 : D.Clamp((double)want, -0.5, 0.5);
                    self.Note($"obra: giro {D.ToStringAsFixed(want, 2L)}.");
                    self._to = (front * System.Math.Cos(a)) + (up2.Cross(front) * System.Math.Sin(a));
                    self._spot = mid - (self._to * 2.5);
                    self._spot = self._spot.Normalized() * self._ground(self._spot.Normalized());
                    self._to = TitanClip._flat(up2, mid - self._spot);
                    self._stand(self._spot, self._to);
                    self._aim = mid;
                    self.Note($"obra: {all.Length} piezas.");
                    break;
                case "casa":
                    if (!self._stillTitan())
                    {
                        return false;
                    }
                    if (!self._groundSpot(TitanClip._tall ? DartList<double>.Unmodifiable(new double[] { 800.0, 850.0, 900.0 }) : DartList<double>.Unmodifiable(new double[] { 420.0, 480.0, 540.0 }), TitanClip._tall ? DartList<double>.Unmodifiable(new double[] { -0.6, -0.45, -0.3, 0.3, 0.45, 0.6 }) : DartList<double>.Unmodifiable(new double[] { 0.8, 1.0, 1.15, 1.3 }), null))
                    {
                        return false;
                    }
                    self._stand(self._spot, self._to);
                    self._hour(self._goldenHour(self._spot.Normalized(), self._to, eye: self._spot, high: 0.2, cloudWeight: 3.0));
                    var bp2 = Blueprints.Of("cabana");
                    Blueprint.CostOf(bp2.Pieces).ForEach((string k, long v2) => { self.Camp.Inventory.Add(k, v2 + 4); });
                    var b = BuildingController.Live;
                    var why = b.ShotPlan(bp2, self._spot, self._to, build: true, front: true);
                    if (why is not null)
                    {
                        throw new DartStateError($"casa: {why}.");
                    }
                    self._aim = b.ShotCenter() ?? self._spot;
                    break;
                case "aldea":
                    var world = (VillageController.Live is { } t2_ ? t2_.World : default(VillageWorld));
                    if (world is null)
                    {
                        return false;
                    }
                    double r = self.Game.Config.Radius;
                    var from2 = (self.Game.StartPoint ?? self._r.Position).Normalized();
                    var near2 = D.Build(new DartList<Village>(), l3_ =>
                    {
                        foreach (var v2 in world.Villages)
                        {
                            if (v2.Inhabited && v2.Plans.Where((FolkPlan p) => p.House is not null).Length >= 4)
                            {
                                l3_.Add(v2);
                            }
                        }
                    });
                    near2.Sort((Village a2, Village b3) => D.Compare(b3.Direction.Dot(from2), a2.Direction.Dot(from2)));
                    if (near2.IsEmpty)
                    {
                        throw new DartStateError("aldea: sin pueblo.");
                    }
                    // El pueblo con más gente de los diez más cercanos.
                    var v = near2.Take(10L).Reduce((Village a2, Village b3) => (b3.People.Length > a2.People.Length) ? b3 : a2);
                    var up4 = v.Direction;
                    self._aim = up4 * (r + v.Ground);
                    // Llega volando, con el sol de la tarde al costado.
                    self._hour(self._hourAt(up4, 20.0, 13.0, 19.0));
                    var sun2 = TitanClip._flat(up4, TitanClip._cycle.SunDirection(TitanClip._cycle.SecondsForLocalHour(up4, self.Game.WorldTime, self._hourAt(up4, 20.0, 13.0, 19.0))));
                    // Por el lado con el suelo más bajo, que deja ver la ciudad.
                    double best2 = DartDouble.Infinity;
                    foreach (double turn in DartList<double>.Unmodifiable(new double[] { -1.9, -1.5, 1.5, 1.9 }))
                    {
                        var to = (sun2 * System.Math.Cos(turn)) + (up4.Cross(sun2) * System.Math.Sin(turn));
                        double high = 0.0;
                        for (double d = 10.0; d <= 70L; d += 10L)
                        {
                            high = System.Math.Max(high, self._ground((self._aim - (to * d)).Normalized()));
                        }
                        if (high < best2)
                        {
                            best2 = high;
                            self._to = to;
                        }
                    }
                    self._spot = self._aim - (self._to * 58.0);
                    self.Note($"aldea: {v.KindLabel} {v.Name}, {v.People.Length} personas.");
                    break;
                case "mar":
                    self._pickTitan(TitanRealm.Mar);
                    var w = self._titan;
                    var up3 = w.Center.Normalized();
                    // De costado, por donde hay mar abierto, con el sol a la espalda.
                    double h2 = self._hourAt(up3, 14.0, 6.0, 11.0);
                    var sun3 = TitanClip._flat(up3, TitanClip._cycle.SunDirection(TitanClip._cycle.SecondsForLocalHour(up3, self.Game.WorldTime, h2)));
                    double far = self._seaSpan() * 0.4 + 90L;
                    var fwd = TitanClip._flat(up3, w.Forward);
                    double best = -1e9;
                    for (double a2 = 0.0; a2 < 6.28; a2 += 0.1)
                    {
                        var to = (fwd * System.Math.Cos(a2)) + (up3.Cross(fwd) * System.Math.Sin(a2));
                        long land = 0;
                        for (double u = 0.0; u <= far; u += 20L)
                        {
                            if (!self.Game.FlightWorld.IsWater((w.Center - (to * u)).Normalized()))
                            {
                                land += (u > 60L) ? 3L : 1L;
                            }
                        }
                        double score = (-land) * 0.5 - 1.5 * System.Math.Abs(to.Dot(fwd)) - 0.8 * to.Dot(sun3);
                        if (score > best)
                        {
                            best = score;
                            self._to = to;
                        }
                    }
                    self._spot = w.Center - (self._to * far);
                    self._hour(h2);
                    break;
                case "vuelo":
                    self._pickTitan(TitanRealm.Cielo);
                    self._hour(self._hourAt(self._titan.Center.Normalized(), 22.0, 6.0, 11.0));
                    if (self.Game.Weather is { } t4_) t4_.Force(0.1, self.Game.WorldTime - 60L);
                    break;
            }
            bool fp = FirstPersonShots.OnFoot.Contains(self.Name) || (self.Name == "vuelo");
            var o5_ = self.Game;
            o5_.FootFirstPerson = fp;
            o5_.FirstPersonView = fp;
            if (fp)
            {
                self.Camp.HideHands = () => false;
            }
            return true;
        }

        /// <summary>Cada cuadro de la toma [name]; en t = 0 se queda quieta esperando.</summary>
        public void _applyNew(double t, double dt)
        {
            bool hold = t <= 0L;
            switch (self.Name)
            {
                case "mirar":
                    if (hold)
                    {
                        self._hold(self._spot, self._to);
                    }
                    // Camina mirando el pasto y levanta la vista hasta el titán.
                    self._walk = (hold || t > self.Seconds - 1.2) ? (Vector3)(null) : (Vector3)(self._to * 0.42);
                    var me = self._r.Position;
                    var up = me.Normalized();
                    var w = self._titan;
                    double k = TitanClip._smooth((t - 1.2) / 2.8);
                    var low = self._to - (up * (TitanClip._tall ? 0.55 : 0.28));
                    var high = (w.Center + (w.Forward * (self._kind.ShellL * self._kind.Scale * (TitanClip._tall ? 0.5 : 0.9))) + (up * (self._kind.Height * (TitanClip._tall ? 0.36 : 0.24))) - me).Normalized();
                    var sway = up.Cross(self._to) * (0.03 * System.Math.Sin(t * 0.9));
                    self._see((low.Normalized() * (1L - k)) + (high * k) + sway, hold ? 1.0 : 0.12);
                    break;
                case "tala":
                    var n = self._tree;
                    bool fell = (SceneryRenderer.Current is { } t6_ ? t6_.Cuts.HasTop(n.Id) : default(bool?)) ?? false;
                    if (hold)
                    {
                        self._hold(self._spot, self._to);
                    }
                    var up2 = self._spot.Normalized();
                    if (!fell)
                    {
                        if (t < 0.05)
                        {
                            var eye4 = self.Game.CameraPosition;
                            self._see((n.Base + (up2 * n.HitHeight) - eye4).Normalized(), 1.0);
                        }
                        if (t > 0.35)
                        {
                            self.Camp.Use();
                        }
                        self._fellAt = t;
                    }
                    else
                    {
                        // Sigue la copa que cae.
                        double k3 = TitanClip._smooth((t - self._fellAt - 0.1) / 0.9);
                        (Vector3 Center, double Radius)? top2 = (SceneryRenderer.Current is { } t7_ ? t7_.Cuts.Crown(n.Id) : default((Vector3 Center, double Radius)?));
                        var to2 = self._to + (up2 * (0.42 * k3 * ((top2 is null) ? (double)(0.1) : (double)(1L))));
                        self._see(to2.Normalized(), 0.08);
                    }
                    break;
                case "obra":
                    if (hold)
                    {
                        self._hold(self._spot, self._to);
                    }
                    var b = BuildingController.Live;
                    if (hold)
                    {
                        self._see((self._aim + (self._spot.Normalized() * 0.2) - self.Game.CameraPosition), 1.0);
                        self._built = 0L;
                        return;
                    }
                    // Una pieza cada 0,24 s, con ritmo.
                    var left = b.ShotPending();
                    if (left.IsNotEmpty && t > 0.5 + self._built * 0.24)
                    {
                        var me2 = self._r.Position;
                        // Las paredes, de lejos a cerca; el techo, al final.
                        double order((Vector3 At, double H, long Index, string Type) p3)
                        {
                            return (DartString.StartsWith(p3.Type, "techo") ? 100L : 0L) - p3.At.DistanceTo(me2);
                        }
                        left.Sort(((Vector3 At, double H, long Index, string Type) x, (Vector3 At, double H, long Index, string Type) y) => D.Compare(order(x), order(y)));
                        b.ShotBuild((((Vector3 At, double H, long Index, string Type))(object)left.First).Index);
                        self._aimAtPiece = (((Vector3 At, double H, long Index, string Type))(object)left.First).At;
                        self._built++;
                    }
                    var at2 = self._aimAtPiece ?? self._aim;
                    // Mira hacia la pieza, sin perder la casa entera.
                    var look = (at2 * 0.45) + (self._aim * 0.55);
                    self._see(look + (self._spot.Normalized() * 0.25) - self.Game.CameraPosition, 0.07);
                    break;
                case "aldea":
                    double city = self._aim.Length;
                    var p = self._spot + (self._to * ((TitanClip._tall ? (double)(5L) : (double)(6.5)) * t));
                    var up4 = p.Normalized();
                    var at3 = up4 * (city + 15L - 0.7 * t + 0.4 * System.Math.Sin(t * 0.9));
                    self._fly(at3, TitanClip._flat(up4, self._to), dt, t);
                    var side = up4.Cross(self._to);
                    side.Normalize();
                    Vector3 eye2 = TitanClip._tall ? at3 - (self._to * 8.5) + (up4 * 3.0) + (side * 0.2) : at3 - (self._to * 5.2) + (up4 * 1.9) + (side * 1.6);
                    self.Game.FollowOverride(eye2, D.Also((self._aim + (up4 * 1.5) + (self._to * (TitanClip._tall ? 24.0 : 0.0)) - eye2), o8_ => { o8_.Normalize(); }), 1.0);
                    break;
                case "casa":
                    self._hold(self._spot, self._to);
                    var up5 = self._spot.Normalized();
                    var side2 = up5.Cross(self._to);
                    side2.Normalize();
                    if (TitanClip._tall)
                    {
                        // En altura: el viajero, la cabaña y el titán detrás del techo.
                        var eye4 = self._dry(self._spot - (self._to * (5.4 - 0.12 * t)) + (side2 * self._camSide) + (up5 * 0.95));
                        var to2 = TitanClip._flat(up5, self._aim + (self._to * 3.0) - eye4);
                        self.Game.FollowOverride(eye4, D.Also((to2 + (up5 * 0.2)), o9_ => { o9_.Normalize(); }), 1.0);
                        return;
                    }
                    var eye3 = self._dry(self._aim - (self._to * (4.6 - 0.12 * t)) + (side2 * (self._camSide * (1L - 0.09 * t))) + (up5 * 0.35));
                    self.Game.FollowOverride(eye3, D.Also((self._aim + (self._to * 3.0) + (up5 * (TitanClip._tall ? 1.1 : 0.95)) - eye3), o10_ => { o10_.Normalize(); }), 1.0);
                    break;
                case "mar":
                    var up0 = self._spot.Normalized();
                    var along = TitanClip._flat(up0, self._titan.Forward);
                    // Vuela bajo sobre el agua, en diagonal hacia el titán.
                    var go = TitanClip._flat(up0, (self._to * 0.8) + (along * 0.6));
                    var p2 = self._spot + (go * (12L * t));
                    var up6 = p2.Normalized();
                    var at4 = up6 * (self._sea + 9L + 1.2 * System.Math.Sin(t * 0.8));
                    self._fly(at4, TitanClip._flat(up6, go), dt, t);
                    var to = TitanClip._flat(up6, self._titan.Center - at4);
                    var side3 = up6.Cross(to);
                    side3.Normalize();
                    bool tall = TitanClip._tall;
                    var eye = at4 - (to * (tall ? 12.0 : 8.5)) + (up6 * (tall ? 2.2 : 1.6)) + (side3 * (tall ? -0.4 : 2.2));
                    double top = System.Math.Atan2(self._top() * (tall ? 0.18 : 0.24), (self._titan.Center - at4).Length);
                    self.Game.FollowOverride(eye, D.Also((to + (up6 * System.Math.Tan(top)) + (side3 * (tall ? 0.08 : 0.0))), o11_ => { o11_.Normalize(); }), 1.0);
                    break;
                case "vuelo":
                    var w2 = self._titan;
                    var k2 = self._kind;
                    double s = k2.Scale;
                    var pose = ColossusPose.Of(w2);
                    double u = t / self.Seconds;
                    // Del costado de atrás a la par de la cabeza, un poco más abajo.
                    var at = pose.ToWorld(Vector3.Create(k2.ShellW * s * (0.55 - 0.4 * TitanClip._smooth(u)), k2.TopY * s + 42L - 14L * TitanClip._smooth(u) + 2L * System.Math.Sin(t * 0.7), TitanClip._tall ? (-k2.ShellL) * s * (1L - 0.8 * u) - 300L * (1L - u) : (-k2.ShellL) * s - 120L + 28L * t));
                    var up3 = at.Normalized();
                    self._fly(at, TitanClip._flat(up3, pose.Forward), dt, t);
                    var look2 = w2.Center + (pose.Forward * (k2.ShellL * s * 1.1)) + (up3 * (k2.TopY * s * 0.5)) - at;
                    self._see(look2.Normalized() + (TitanClip._flat(up3, pose.Forward) * 0.15), hold ? 1.0 : 0.1);
                    break;
            }
        }

        /// <summary>La cámara de `casa`, ya con las rocas de alrededor cargadas.</summary>
        public void _pickHouseSide()
        {
            // Por el lado sin rocas ni árboles entre la cámara y la casa.
            var up = self._spot.Normalized();
            var side = up.Cross(self._to);
            side.Normalize();
            long best = D.Shl(1L, 20);
            bool tall = TitanClip._tall;
            foreach (double s in tall ? DartList<double>.Unmodifiable(new double[] { 0.6, -0.6, 0.9, -0.9 }) : DartList<double>.Unmodifiable(new double[] { 1.7, -1.7, 0.9, -0.9, 2.6, -2.6, 3.6, -3.6 }))
            {
                long hits = 0;
                for (long i = 6; i <= 16; i++)
                {
                    Vector3 p = tall ? self._spot + (self._to * (((-5.4) * i) / 16L)) + (side * s) + (up * 0.95) : self._aim + (((self._to * (-4.6)) + (side * s)) * ((double)i / 16)) + (up * 0.35);
                    if (self.Game.FlightWorld.ObstaclePush(p, 0.45) is not null)
                    {
                        hits++;
                    }
                }
                if (hits < best)
                {
                    best = hits;
                    self._camSide = s;
                }
            }
            self.Note($"casa: cámara a {D.S(self._camSide)}, {best} tapados.");
        }

        /// <summary>
        /// Gira la vista hacia [dir] como el mouse; [k]: cuánto de lo que falta
        /// en este cuadro (1: de golpe).
        /// </summary>
        public void _see(Vector3 dir, double k)
        {
            var up = self._r.Position.Normalized();
            var now = self.Game.CameraLook;
            var want = dir.Normalized();
            var a = TitanClip._flat(up, now);
            var b = TitanClip._flat(up, want);
            double yaw = System.Math.Atan2(a.Cross(b).Dot(up), a.Dot(b));
            double rise(Vector3 v)
            {
                return System.Math.Asin(D.Clamp((double)v.Dot(up), -1.0, 1.0));
            }
            self.Game.Look((yaw * k) / FollowCamera.Sensitivity, ((rise(now) - rise(want)) * k) / FollowCamera.Sensitivity);
        }

        /// <summary>[v] al eje más cercano de la obra (sus lados van en su grilla).</summary>
        public Vector3 _square(Vector3 up, Vector3 v, BuildingController b)
        {
            (Vector3, Vector3) axes = b.ShotAxes().Value;
            var f = TitanClip._flat(up, v);
            return DartList<Vector3>.Of(new Vector3[] { axes.Item1, -axes.Item1, axes.Item2, -axes.Item2 }).Reduce((Vector3 a, Vector3 c) => (a.Dot(f) >= c.Dot(f)) ? a : c);
        }

        public void _emptyHand()
        {
            const long last = 7;
            var held = self.Camp.Inventory.Slots[last];
            if (held is not null)
            {
                self.Camp.Inventory.Remove(held.Id, self.Camp.Inventory.Count(held.Id));
            }
            self.Camp.Select(last);
        }

        /// <summary>Cuánto ocupa el titán, de punta a punta, y su cima sobre el mar.</summary>
        public double _seaSpan()
        {
            var k = self._kind;
            return System.Math.Max(k.ShellL * 2L + k.Dims.Neck + k.Dims.Tail, k.ShellW * 2L) * k.Scale;
        }

        public double _top()
        {
            return self._titan.Center.Length + self._kind.TopY * self._kind.Scale - self._sea;
        }

        public Vector3 _any(Vector3 up)
        {
            return TitanClip._flat(up, (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        }
    }
}
