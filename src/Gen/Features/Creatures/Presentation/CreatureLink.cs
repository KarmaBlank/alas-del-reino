// Traducido de features/creatures/presentation/creature_link.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Cómo mueve el combate a una criatura en la pelea (`combate.md` §6):
/// a dónde ir, a qué mirar y con qué gesto. Mientras hay una, no piensa.
/// </summary>
public partial class CombatDrive
{
    public readonly Vector3 Goal;
    public Vector3 Look;
    /// <summary>A quién encara el cuerpo aunque camine de lado (`combate.md` §4.6.1).</summary>
    public Vector3 Face;
    public BodyGesture Gesture;
    /// <summary>Rapidez máxima (u/s).</summary>
    public double Speed;
    /// <summary>
    /// Se lanza a golpear (`combate.md` §18.8): acelera fuerte y no frena
    /// al acercarse, así llega de verdad en el tiempo del golpe.
    /// </summary>
    public bool Dash = false;

    public CombatDrive(Vector3 goal, Vector3 look = null, BodyGesture gesture = null, double speed = 3.0)
    {
        gesture ??= BodyGesture.Stand;
        this.Goal = goal;
        this.Look = look;
        this.Gesture = gesture;
        this.Speed = speed;
    }
}

/// <summary>La meta de una criatura que manda otra PC (la sala, `combate.md` §10).</summary>
public partial class NetTarget
{
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    public double Heading = 0.0;
    public double Speed = 0.0;
    public double Received = 0.0;
    public long BrainState = 0;
}

/// <summary>
/// El enganche del combate y de la sala con las criaturas (`combate.md`
/// §2, §6, §9 y §10). Solo pide y mueve; las reglas viven en `combat/`.
/// </summary>
public static class CreatureLink
{
    public const string CompanionKey = "compañera";
    /// <summary>La clave de la salvaje de práctica (`combate.md` §4.8).</summary>
    public const string PracticeKey = "practica:0";

    public static (Vector3, Vector3) _basis(Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        return (t, D.Also(up.Cross(t), o1_ => { o1_.Normalize(); }));
    }

    public static double _headingOf(Vector3 up, Vector3 fwd)
    {
        var (t, b) = CreatureLink._basis(up);
        return System.Math.Atan2(fwd.Dot(b), fwd.Dot(t));
    }
    extension(CreatureController self)
    {

        public CreatureControllerLive _find(string key)
        {
            if (key == CreatureLink.CompanionKey)
            {
                return self._companion;
            }
            if (DartString.StartsWith(key, "r:"))
            {
                return self._remoteCompanions[DartInt.TryParse(DartString.Substring(key, 2L)) ?? (-1)];
            }
            return self._live[key];
        }

        /// <summary>El genoma, el centro y la cabeza de una criatura (null si no está).</summary>
        public CreatureGenome GenomeOf(string key)
        {
            return (self._find(key) is { } t2_ ? t2_.Genome : default(CreatureGenome));
        }

        /// <summary>
        /// Hace aparecer la salvaje de práctica en el suelo bajo [at] (la de
        /// tierra que más sale ahí). Reemplaza a la anterior. Devuelve su clave
        /// o null si todavía no hay mundo.
        /// </summary>
        public string SpawnPractice(Vector3 at, bool flier = false)
        {
            var world = self._world;
            if (world is null)
            {
                return null;
            }
            var ground = world.GroundPoint(at);
            // Volando, la voladora de práctica (`combate.md` §18.19), en el aire.
            SpeciesDef species = flier ? SpawnTable.PracticeFlier() : SpawnTable.PracticeSpecies(world.HabitatAt(ground), world.CultureAt(ground));
            if (species is null)
            {
                return null;
            }
            if (self._live.Remove(CreatureLink.PracticeKey) is { } t4_ && t4_.Model is { } t3_) t3_.Dispose();
            long seed = DartDateTime.Now().MicrosecondsSinceEpoch & 0x7fffffff;
            // Tamaño mediano (`combate.md` §18.2): si sale grande, más joven.
            double natural = CreatureGenome.Create(species, seed).Size;
            double growth = (natural > 1.3) ? 1.1 / natural : 1.0;
            self._live[CreatureLink.PracticeKey] = self._makeLive(CreatureLink.PracticeKey, CreatureGenome.Create(species, seed, growth: growth), ground, reduced: false);
            if (flier)
            {
                var o5_ = self._live[CreatureLink.PracticeKey].Body;
                o5_.Teleport(at);
                o5_.Airborne = true;
            }
            return CreatureLink.PracticeKey;
        }

        public Vector3 CenterOf(string key)
        {
            return (self._find(key) is { } t6_ ? t6_.Body.Center : default(Vector3));
        }

        public Vector3 HeadOf(string key)
        {
            return (self._find(key) is { } t7_ ? t7_.Body.HeadPosition : default(Vector3));
        }

        /// <summary>
        /// Radio de la cabeza de [key] (para que no se atraviese, `combate.md`
        /// §18.10).
        /// </summary>
        public double? HeadRadiusOf(string key)
        {
            return (self._find(key) is { } t8_ ? ((double?)t8_.Body.HeadRadius) : default(double?));
        }

        /// <summary>
        /// Las esferas del cuerpo de [key] para el contacto (`combate.md`
        /// §18.12); null si no tiene cuerpo cargado.
        /// </summary>
        public DartList<(JointKind, Vector3, double)> PartsOf(string key)
        {
            return (self._find(key) is { } t9_ ? t9_.Body.HitSpheres() : default(DartList<(JointKind, Vector3, double)>));
        }

        /// <summary>Si está viva en la escena y no se está yendo.</summary>
        public bool Present(string key)
        {
            var l = self._find(key);
            return (l is not null) && (!l.Leaving);
        }

        /// <summary>Rapidez al correr de una criatura (para las nocturnas).</summary>
        public double RunSpeedOf(string key)
        {
            return (self._find(key) is { } t10_ ? ((double?)t10_.Brain.RunSpeed) : default(double?)) ?? 3.0;
        }

        /// <summary>Si [key] puede volar (`combate.md` §18.19).</summary>
        public bool FliesOf(string key)
        {
            var l = self._find(key);
            return (l is not null) && CreatureFlight.CanFly(l.Genome.Species);
        }

        /// <summary>Rapidez en el aire de [key] (u/s; la de correr si no vuela).</summary>
        public double FlySpeedOf(string key)
        {
            var l = self._find(key);
            if (l is null)
            {
                return 3.0;
            }
            return CreatureFlight.CanFly(l.Genome.Species) ? CreatureFlight.Speed(l.Genome.Size) : l.Brain.RunSpeed;
        }

        /// <summary>Si [key] va volando ahora.</summary>
        public bool AirborneOf(string key)
        {
            return (self._find(key) is { } t11_ ? ((bool?)t11_.Body.Airborne) : default(bool?)) ?? false;
        }

        /// <summary>
        /// La territorial con alas más cercana a [me], a menos de [range] u,
        /// que puede salir a perseguirte en el aire (`combate.md` §18.19): ni
        /// la compañera, ni una que ya mueve una pelea, ni una que se va;
        /// [skip], las que ya pelearon hace poco.
        /// </summary>
        public string FlierToChase(Vector3 me, double range, DartSet<string> skip = null)
        {
            string best = default;
            double bestD = range;
            foreach (var l in self._live.Values)
            {
                if (D.Identical(l, self._companion) || l.Leaving || (l.Drive is not null))
                {
                    continue;
                }
                if (l.Fade < 1L || ((skip is { } t12_ ? t12_.Contains(l.Key) : default(bool?)) == true))
                {
                    continue;
                }
                if (l.Genome.Temperament != Temperament.Territorial)
                {
                    continue;
                }
                if (!CreatureFlight.CanFly(l.Genome.Species))
                {
                    continue;
                }
                double d = l.Body.Center.DistanceTo(me);
                if (d < bestD)
                {
                    bestD = d;
                    best = l.Key;
                }
            }
            return best;
        }

        /// <summary>La salvaje que el jugador mira a menos de [range] (desafío, §2).</summary>
        public string AimedWild(Vector3 eye, Vector3 dir, double range)
        {
            string best = default;
            double bestAlong = range;
            foreach (var l in self._live.Values)
            {
                if (l.Leaving || l.Fade < 0.5 || (l.Drive is not null))
                {
                    continue;
                }
                if (self._clock < l.CalmUntil || (l.Brain.State == BrainStateOfCreatureBrain.Sleep))
                {
                    continue;
                }
                var to = l.Body.Center - eye;
                double along = to.Dot(dir);
                if (along <= 0L || along > bestAlong)
                {
                    continue;
                }
                double off = (to - (dir * along)).Length;
                if (off > l.Genome.Size * 0.8 + 1.0)
                {
                    continue;
                }
                best = l.Key;
                bestAlong = along;
            }
            return best;
        }

        /// <summary>
        /// Salvajes despiertas y sin calma a menos de [radius] de [p], que un
        /// golpe puede tocar (`combate.md` §2: dormida o en calma no abre pelea).
        /// </summary>
        public DartList<(CreatureGenome Genome, string Key, Vector3 Position)> WildsNear(Vector3 p, double radius)
        {
            return D.Build(new DartList<(CreatureGenome Genome, string Key, Vector3 Position)>(), l13_ =>
            {
                foreach (var l in self._live.Values)
                {
                    if ((!l.Leaving) && l.Fade >= 0.5 && self._clock >= l.CalmUntil && (l.Brain.State != BrainStateOfCreatureBrain.Sleep) && l.Body.Center.DistanceTo(p) < radius + l.Genome.Size)
                    {
                        l13_.Add((Genome: l.Genome, Key: l.Key, Position: l.Body.Center));
                    }
                }
            });
        }

        /// <summary>Las de su manada a menos de [radius] (entran con ella, §2).</summary>
        public DartList<string> PackOf(string key, double radius)
        {
            var l = self._live[key];
            if ((l is null) || (l.PlanId is null))
            {
                return new DartList<string>();
            }
            return D.Build(new DartList<string>(), l14_ =>
            {
                foreach (var o in self._live.Values)
                {
                    if ((!D.Identical(o, l)) && (o.PlanId == l.PlanId) && (!o.Leaving) && (o.Drive is null) && self._clock >= o.CalmUntil && o.Body.Center.DistanceTo(l.Body.Center) < radius)
                    {
                        l14_.Add(o.Key);
                    }
                }
            });
        }

        /// <summary>La mueve el combate (null: vuelve a su vida).</summary>
        public void Drive(string key, CombatDrive d)
        {
            var l = self._find(key);
            if (l is null)
            {
                return;
            }
            l.Drive = d;
            l.BrainAcc = 0.0;
            if (d is null)
            {
                var o15_ = l.Body;
                o15_.DesiredVelocity.SetZero();
                o15_.FaceTarget = null;
                if (key == CreatureLink.CompanionKey)
                {
                    l.Brain.State = BrainStateOfCreatureBrain.Follow;
                }
            }
        }

        /// <summary>Ventana de calma tras pelear (`criaturas.md` §6).</summary>
        public void Calm(string key, double seconds)
        {
            var l = self._find(key);
            if (l is null)
            {
                return;
            }
            l.CalmUntil = self._clock + seconds;
            l.Brain.State = BrainStateOfCreatureBrain.Calm;
        }

        /// <summary>Tiene con qué pelear: compañera fuera o montado en una.</summary>
        public bool HasFighter
        {
            get => self._riding || ((self._companion is not null) && (!self._companion.Leaving));
        }

        /// <summary>La compañera que está fuera (o montada).</summary>
        public Companion CompanionOut
        {
            get => self.Party.Out;
        }

        /// <summary>
        /// Si no hay ninguna fuera, saca la primera del grupo que pueda estar
        /// aquí (§3.3). Devuelve si hay una fuera.
        /// </summary>
        public bool EnsureCompanion()
        {
            if (self.HasFighter)
            {
                return true;
            }
            var here = self._terrainAt(self.Game.LocalState.Rider.Position);
            for (long i = 0; i < self.Party.Party.Length; i++)
            {
                var c = self.Party.Party[i];
                if (!CompanionParty.CanBeAt(c.Species, here))
                {
                    continue;
                }
                self.Party.OutIndex = i;
                self._spawnCompanion(c, SummonPath.Close);
                return self._companion is not null;
            }
            return false;
        }

        /// <summary>
        /// Cambiar de compañera en la pelea (§4.3): guarda la de fuera y saca la
        /// siguiente del grupo que pueda estar aquí. Null si no hay otra.
        /// </summary>
        public Companion SwitchCompanion()
        {
            long n = self.Party.Party.Length;
            if (n < 2)
            {
                return null;
            }
            var here = self._terrainAt(self.Game.LocalState.Rider.Position);
            long start = self.Party.OutIndex ?? 0;
            for (long k = 1; k < n; k++)
            {
                long i = D.Mod((start + k), n);
                var c = self.Party.Party[i];
                if (!CompanionParty.CanBeAt(c.Species, here))
                {
                    continue;
                }
                if (self._riding)
                {
                    self._dismount();
                }
                self._sayGoodbye();
                self.Party.OutIndex = i;
                self._spawnCompanion(c, SummonPath.Close);
                return (self._companion is null) ? (Companion)(null) : (Companion)(c);
            }
            return null;
        }

        /// <summary>
        /// Nocturnas territoriales despiertas a menos de [radius] (§9) que te
        /// perciben (vista u oído, sin nada que tape: `criaturas.md` §5.2.1) y
        /// te tienen dentro de su territorio.
        /// </summary>
        public DartList<(CreatureGenome Genome, string Key, Vector3 Position)> NightHunters(Vector3 me, double radius)
        {
            double night = CreatureController._nightness(D.R(self.Game.Hour.Value));
            var s = self._sighting();
            return D.Build(new DartList<(CreatureGenome Genome, string Key, Vector3 Position)>(), l16_ =>
            {
                foreach (var l in self._live.Values)
                {
                    if ((!l.Leaving) && (l.Drive is null) && self._clock >= l.CalmUntil && (l.Genome.Species.Active == ActiveTime.Night) && (l.Genome.Temperament == Temperament.Territorial) && l.Body.Center.DistanceTo(me) < radius && l.Brain.InTerritory(me) && CreatureBrain.Perceives(self._seenBy(l, s, night), l.Body.Center, l.Body.Forward, nightness: night))
                    {
                        l16_.Add((Genome: l.Genome, Key: l.Key, Position: l.Body.Center));
                    }
                }
            });
        }

        /// <summary>
        /// Si [p] está dentro del territorio de la criatura [key] (§5.2.1):
        /// fuera, una salvaje deja de seguirte. Sin esa criatura, false.
        /// </summary>
        public bool InTerritory(string key, Vector3 p)
        {
            return (self._find(key) is { } t17_ ? t17_.Brain.InTerritory(p) : default(bool?)) ?? false;
        }

        /// <summary>Criaturas de un duelo (entrenadores, `aldeas_y_liga.md` §8).</summary>
        public string SpawnTemporary(string key, CreatureGenome g, Vector3 at)
        {
            if (self._live[key] is { } t19_ && t19_.Model is { } t18_) t18_.Dispose();
            self._live[key] = self._makeLive(key, g, at, reduced: false);
            return key;
        }

        /// <summary>La viva [key], o null.</summary>
        public CreatureControllerLive LiveOf(string key) => self._find(key);

        /// <summary>El primer suelo bajo [p], también en una cueva.</summary>
        public Vector3 FloorUnder(Vector3 p) => self._world is null ? p * 0.0 : self._world.GroundPoint(p);

        /// <summary>Se va con fundido.</summary>
        public void Dismiss(string key)
        {
            if (self._find(key) is { } t20_) t20_.Leaving = true;
        }

        /// <summary>Hondura del agua en [p] (0 en seco).</summary>
        public double WaterDepthAt(Vector3 p)
        {
            return (self._world is null) ? 0.0 : self._world.LocalGround(p).WaterHeight;
        }

        /// <summary>Guarda el grupo (tras subir de nivel).</summary>
        public void SaveParty()
        {
            self._saveNow();
        }

        /// <summary>Muestra un aviso en el HUD de criaturas.</summary>
        public void Say(string line, string detail = null)
        {
            self._say(line, detail: detail);
        }

        // ── Mover desde fuera (combate y sala) ───────────────────────────────
        public void _applyDrive(CreatureControllerLive l)
        {
            var d = l.Drive;
            var b = l.Body;
            l.BrainAcc = 0.0;
            var to = d.Goal - b.Center;
            var up = b.Center.Normalized();
            // Las de alas despegan si la meta está en el aire y aterrizan al
            // volver al suelo (`combate.md` §18.19); volando no se aplana.
            if (CreatureFlight.CanFly(l.Genome.Species))
            {
                var w = self._world;
                if (w is not null)
                {
                    double alt(Vector3 p)
                    {
                        return p.Length - w.GroundPoint(p).Length;
                    }
                    b.Airborne = CreatureFlight.Airborne(goalAlt: alt(d.Goal), bodyAlt: alt(b.Center), was: b.Airborne);
                }
            }
            if ((!l.Genome.Species.Aquatic) && (!b.Airborne))
            {
                to.Sub(up * to.Dot(up));
            }
            double dist = to.Length;
            // Lanzada: arranca de golpe (la salvaje no la monta nadie).
            if (d.Dash)
            {
                b.AccelScale = CreatureBody.DashAccel;
            }
            else if (b.AccelScale == CreatureBody.DashAccel)
            {
                b.AccelScale = 1.0;
            }
            double speed = System.Math.Min(d.Speed, dist * (d.Dash ? 12L : 3L));
            if (dist < 0.15)
            {
                b.DesiredVelocity.SetZero();
            }
            else
            {
                var o21_ = b.DesiredVelocity;
                o21_.SetFrom(to);
                o21_.Scale(speed / dist);
            }
            b.LookTarget = d.Look;
            b.FaceTarget = d.Face;
            b.Gesture = d.Gesture;
        }

        /// <summary>
        /// Un golpe le llega (`combate.md` §4.6.1): la cabeza retrocede [peak]
        /// × su tamaño hacia [dir] (resorte) y la malla destella ([warm]: rojo
        /// cálido, el fuerte).
        /// </summary>
        public void HitReaction(string key, Vector3 dir, double peak, bool warm = false, Vector3 at = null)
        {
            var l = self._find(key);
            if (l is null)
            {
                return;
            }
            l.Body.Recoil(dir, peak * l.Genome.Size, at: at);
            l.FlashTime = warm ? 0.1 : 0.08;
            l.FlashLeft = l.FlashTime;
            l.FlashWarm = warm;
        }

        public void _applyNet(CreatureControllerLive l, Vector3 me)
        {
            var n = l.Net;
            var b = l.Body;
            if (n.BrainState < BrainStateOfCreatureBrain.Values.Length)
            {
                l.Brain.State = BrainStateOfCreatureBrain.Values[n.BrainState];
            }
            var up = b.Center.Normalized();
            var (t, bi) = CreatureLink._basis(up);
            var dir = (t * System.Math.Cos(n.Heading)) + (bi * System.Math.Sin(n.Heading));
            double ahead = System.Math.Min(0.5, System.Math.Max(0.0, self._clock - n.Received));
            var goal = n.Position + (dir * (n.Speed * ahead));
            var to = goal - b.Center;
            if (!l.Genome.Species.Aquatic)
            {
                to.Sub(up * to.Dot(up));
            }
            double dist = to.Length;
            if (dist > 6L)
            {
                b.Teleport(goal);
                return;
            }
            var v = (dir * n.Speed) + (to * 2.0);
            b.DesiredVelocity.SetFrom(v);
            b.LookTarget = b.HeadPosition + (dir * 4.0);
            b.Gesture = (n.BrainState == BrainStateOfCreatureBrain.Sleep.Index) ? BodyGesture.Sleep : BodyGesture.Stand;
            // Te mira al ganar un corazón, al comer y si la acaricias (§17.10.3).
            if (self._clock < l.LookUntil || self._clock < l.EatUntil || self._clock < l.PetUntil)
            {
                b.LookTarget = me + (up * ((self._clock < l.PetUntil) ? 0.9 : 1.4));
            }
            self._feedPose(l);
        }

        /// <summary>
        /// Anfitrión: el estado de las salvajes cerca de algún jugador.
        /// [far]: también las de 150–400 u (se mandan a 1 Hz).
        /// </summary>
        public DartList<(string Key, long Seed, long Species, WildCreatureState State)> ExportWilds(Vector3 origin, DartList<Vector3> players, bool far)
        {
            DartList<(string Key, long Seed, long Species, WildCreatureState State)> @out = new DartList<(string Key, long Seed, long Species, WildCreatureState State)>();
            foreach (var l in self._live.Values)
            {
                if (l.Leaving)
                {
                    continue;
                }
                double d = DartDouble.Infinity;
                foreach (var p in players)
                {
                    d = System.Math.Min(d, l.Body.Center.DistanceTo(p));
                }
                if (d > 400L || (d > 150L && (!far)))
                {
                    continue;
                }
                var rel = l.Body.Center - origin;
                if (System.Math.Abs(rel.X) > 500L || System.Math.Abs(rel.Y) > 500L || System.Math.Abs(rel.Z) > 500L)
                {
                    continue;
                }
                var up = l.Body.Center.Normalized();
                var v = l.Body.Velocity;
                @out.Add((Key: l.Key, Seed: l.Genome.Seed, Species: l.Genome.Species.Number, State: new WildCreatureState(id: D.Hash(l.Key), x: rel.X, y: rel.Y, z: rel.Z, heading: CreatureLink._headingOf(up, l.Body.Forward), speed: (v - (up * v.Dot(up))).Length, brainState: l.Brain.State.Index, lookTarget: 0L, topTrust: D.Round(l.Trust.Value), flags: (((self._clock < l.CalmUntil) ? WildFlags.Calm : 0L) | ((l.Brain.State == BrainStateOfCreatureBrain.Sleep) ? WildFlags.Asleep : 0L)) | (l.Genome.Rare ? WildFlags.Rare : 0L))));
            }
            return @out;
        }

        /// <summary>Invitado: aplica lo que manda el anfitrión (crea las que faltan).</summary>
        public void ApplyWilds(DartList<double> origin, DartList<(string Key, long Seed, long Species, WildCreatureState State)> list)
        {
            if (self._world is null)
            {
                return;
            }
            var o = Vector3.Create(origin[0], origin[1], origin[2]);
            var me = self.Game.LocalState.Rider.Position;
            foreach ((string Key, long Seed, long Species, WildCreatureState State) w in list)
            {
                var s = w.State;
                var pos = o + Vector3.Create(s.X, s.Y, s.Z);
                var l = self._live[w.Key];
                if (l is null)
                {
                    // Las de junto a otro invitado lejano: no son para ti.
                    if (pos.DistanceTo(me) > WildPopulation.DeactivateRadius)
                    {
                        continue;
                    }
                    var sp = CreatureFamilyLib.SpeciesByNumber(w.Species);
                    if ((sp is null) || self._tamed.Contains(w.Key) || self._remoteCompanions.Values.Any((CreatureControllerLive r) => (r.Genome.Seed == w.Seed) && (r.Genome.Species == sp)))
                    {
                        continue;
                    }
                    if (self.WildRide.Key == w.Key)
                    {
                        continue;
                    }
                    // la estás montando
                    l = self._live[w.Key] = self._makeLive(w.Key, CreatureGenome.Create(sp, w.Seed), pos, reduced: false);
                }
                var n = (l.Net ??= new NetTarget());
                n.Position.SetFrom(pos);
                n.Heading = s.Heading;
                n.Speed = s.Speed;
                n.BrainState = s.BrainState;
                n.Received = self._clock;
                l.Leaving = false;
                if (((s.Flags & WildFlags.Calm) != 0) && self._clock >= l.CalmUntil)
                {
                    l.CalmUntil = self._clock + 30L;
                }
            }
        }

        /// <summary>Las que el anfitrión ya no manda (3 s) se van con fundido.</summary>
        public void _dropStaleNet()
        {
            foreach (var l in self._live.Values)
            {
                if ((l.Net is not null) && self._clock - l.Net.Received > 3L && (l.Drive is null))
                {
                    l.Leaving = true;
                }
                // Las de antes de entrar a la sala: mandan las del anfitrión.
                if ((l.Net is null) && (l.PlanId is not null) && (l.Drive is null))
                {
                    l.Leaving = true;
                }
            }
        }

        /// <summary>Le avisa al anfitrión lo que haces con [l] (si eres invitado).</summary>
        public void _tellTame(CreatureControllerLive l, TameMode mode)
        {
            if (self.MirrorWilds)
            {
                if (self.OnTame is { } t22_) t22_(l.Key, mode, l.Body.Center);
            }
        }

        /// <summary>
        /// Invitado: cada medio segundo repite con cuáles está. Anfitrión: las
        /// prestadas cuyo jinete ya no avisa vuelven.
        /// </summary>
        public void _tameNet(double dt)
        {
            self._tellAcc += dt;
            if (self._tellAcc < 0.5)
            {
                return;
            }
            self._tellAcc = 0.0;
            if (self.MirrorWilds)
            {
                var me = self.Game.LocalState.Rider.Position;
                var held = self.WildRide._pal;
                if (held is not null)
                {
                    self._tellTame(held, TameMode.Ride);
                }
                foreach (var l in self._live.Values)
                {
                    if (l.Leaving || (l.Net is null))
                    {
                        continue;
                    }
                    if (l.Trust.Following)
                    {
                        self._tellTame(l, TameMode.Follow);
                    }
                    else if (self._wooed(l, me))
                    {
                        self._tellTame(l, TameMode.Near);
                    }
                }
                return;
            }
            foreach (var key in self._lent.Keys.ToList())
            {
                if (self._claims.Rider(key, self._clock) is null)
                {
                    self._giveBack(key, null);
                }
            }
        }

        /// <summary>Anfitrión: el aviso de un invitado sobre una salvaje.</summary>
        public void GuestTame(long from, string key, TameMode mode, Vector3 at)
        {
            if (self.MirrorWilds || (self.WildRide.Key == key))
            {
                return;
            }
            if (!self._claims.Apply(from, key, mode, self._clock))
            {
                return;
            }
            var l = self._live[key];
            switch (mode)
            {
                case var c23_ when (c23_ == TameMode.Near || c23_ == TameMode.Follow):
                    break;
                case var c24_ when c24_ == TameMode.Scare:
                    if ((l is not null) && (l.Drive is null))
                    {
                        l.Brain.Trail = null;
                        if (l.Genome.Temperament == Temperament.Shy)
                        {
                            l.Brain.State = BrainStateOfCreatureBrain.Flee;
                        }
                    }
                    break;
                case var c25_ when c25_ == TameMode.Ride:
                    var lent = self._lent[key];
                    if (lent is not null)
                    {
                        if (lent.Net is { } t26_) t26_.Position.SetFrom(at);
                    }
                    else if ((l is not null) && (l.Drive is null))
                    {
                        self._live.Remove(key);
                        if (l.Model is { } t27_) t27_.Root.Visible = false;
                        var o28_ = new NetTarget();
                        o28_.Position.SetFrom(at);
                        l.Net = o28_;
                        self._lent[key] = l;
                    }
                    break;
                case var c29_ when c29_ == TameMode.LetGo:
                    self._giveBack(key, at);
                    break;
                case var c30_ when c30_ == TameMode.Mine:
                    if (self._lent.Remove(key) is { } t32_ && t32_.Model is { } t31_) t31_.Dispose();
                    if (l is { } t33_) t33_.Leaving = true;
                    self._tamed.Add(key);
                    self._saveNow();
                    break;
                default: throw new DartStateError("switch");
            }
        }

        /// <summary>
        /// La prestada [key] vuelve a ser de todos, en [at] (o donde se supo por
        /// última vez).
        /// </summary>
        public void _giveBack(string key, Vector3 at)
        {
            var l = self._lent.Remove(key);
            var world = self._world;
            if ((l is null) || (world is null))
            {
                return;
            }
            var spot = at ?? l.Net.Position;
            l.Net = null;
            l.Leaving = false;
            l.Fade = 0.0;
            l.Brain.State = BrainStateOfCreatureBrain.Graze;
            l.Body.Airborne = false;
            l.Body.StandAt(l.Genome.Species.Aquatic ? spot : world.GroundPoint(spot));
            self._live[key] = l;
        }

        /// <summary>
        /// Al dejar de ser invitado: las salvajes vuelven a su cerebro (o se
        /// van, si eran del anfitrión).
        /// </summary>
        public void EndMirror()
        {
            self.MirrorWilds = false;
            foreach (var l in self._live.Values)
            {
                if (l.Net is not null)
                {
                    l.Leaving = true;
                }
            }
        }

        /// <summary>Mi compañera para la sala (12 bytes).</summary>
        public CompanionSnapshot CompanionSnapshot()
        {
            var c = self._companion;
            var me = self.Game.LocalState.Rider.Position;
            if ((c is null) || c.Leaving)
            {
                return new CompanionSnapshot(species: 0L, seed: 0L, mode: 0L, dx: 0.0, dy: 0.0, dz: 0.0, heading: 0.0);
            }
            var rel = c.Body.Center - me;
            return new CompanionSnapshot(species: c.Genome.Species.Number, seed: c.Genome.Seed, mode: self._riding ? 2L : 1L, dx: rel.X, dy: rel.Y, dz: rel.Z, heading: CreatureLink._headingOf(c.Body.Center.Normalized(), c.Body.Forward), growth: c.Genome.Growth, hatched: c.Genome.RareOdds != CreatureGenomeLib.RareChance);
        }

        /// <summary>La compañera del jugador [id] (en [playerPos]).</summary>
        public void ApplyRemoteCompanion(long id, CompanionSnapshot s, Vector3 playerPos)
        {
            var l = self._remoteCompanions[id];
            if (s.Species == 0)
            {
                // La despidió: aquí también se va con su cuerpo (§7.1.1).
                if (l is not null)
                {
                    self._remoteCompanions.Remove(id);
                    self._part(l, playerPos);
                }
                return;
            }
            var sp = CreatureFamilyLib.SpeciesByNumber(s.Species);
            if (sp is null)
            {
                return;
            }
            var pos = playerPos + Vector3.Create(s.Dx, s.Dy, s.Dz);
            if ((l is null) || (l.Genome.Seed != s.Seed) || (l.Genome.Species != sp) || (l.Genome.Growth != s.Growth))
            {
                if (l is not null)
                {
                    self._remoteCompanions.Remove(id);
                    self._part(l, playerPos);
                }
                // La misma que se iba, o la salvaje que acaba de aceptar: sigue con su
                // cuerpo, sin desaparecer ni salir otra.
                l = self._takeBack(s.Seed, sp, s.Growth) ?? self._takeWild(s, sp, pos) ?? self._makeLive($"r:{id}", CreatureGenome.Create(sp, s.Seed, growth: s.Growth, rareOdds: s.Hatched ? Growth.RareChance : CreatureGenomeLib.RareChance), pos, reduced: false);
                l.Remote = true;
                self._remoteCompanions[id] = l;
            }
            var n = (l.Net ??= new NetTarget());
            n.Position.SetFrom(pos);
            n.Heading = s.Heading;
            n.Speed = 0.0;
            n.BrainState = BrainStateOfCreatureBrain.Follow.Index;
            n.Received = self._clock;
            l.Leaving = false;
        }

        /// <summary>La salvaje que el dueño de [s] acaba de ganarse en [pos] (null: no está).</summary>
        public CreatureControllerLive _takeWild(CompanionSnapshot s, SpeciesDef sp, Vector3 pos)
        {
            foreach (var e in self._live.Entries.ToList())
            {
                var l = e.Value;
                if ((l.Parting is not null) || (l.Genome.Seed != s.Seed) || (l.Genome.Species != sp) || (l.Genome.Growth != s.Growth) || l.Body.Center.DistanceTo(pos) > 12L)
                {
                    continue;
                }
                self._live.Remove(e.Key);
                l.Leaving = false;
                l.CalmUntil = 0.0;
                return l;
            }
            return null;
        }

        /// <summary>El jugador [id] se fue: su compañera también.</summary>
        public void DropRemote(long id)
        {
            if (self._remoteCompanions[id] is { } t37_) t37_.Leaving = true;
        }
    }
}
