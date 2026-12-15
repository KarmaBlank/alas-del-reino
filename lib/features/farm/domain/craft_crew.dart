import 'craft_trips.dart';
import 'helper_jobs.dart';

/// Las ayudantes que fabrican (`granja.md` §9.7), sin motor gráfico: qué
/// viaje lleva cada una, adónde va (una pieza: cofre o estación) y cuándo
/// atiende. La vista pone las posiciones y dibuja.
class CraftCrew {
  /// Las estaciones de una base con trabajo (`estaciones.md` §4.1).
  Iterable<StationJob> Function(int base)? jobs;

  /// Manda un pedido a las estaciones (`est_atender`).
  void Function(Map<String, Object?> req)? request;

  /// Los cofres de una base, del más viejo al más nuevo.
  List<int> Function(int base) chests = (_) => const [];

  final Map<String, CraftTrip> _trips = {};

  /// Las de esta PC (mandan `est_atender`).
  final Set<String> _mine = {};

  /// Cuándo pidió meta por última vez cada una, cuándo llegó y cuándo
  /// vuelve a mirar la cola.
  final Map<String, double> _seen = {}, _since = {}, _think = {};

  /// Las criaturas de fuego (su llama calienta el horno).
  final Set<String> _fire = {};

  static bool _isFire(String who, Set<FarmJob> jobs) =>
      who.startsWith('c:') && jobs.contains(FarmJob.smelt);

  /// Las que atienden sin pasear: quién → estación.
  final Map<String, int> _remote = {};

  double _t = 0;

  /// Sin pedir meta en tanto (s), el viaje se suelta.
  static const drop = 30.0;

  CraftTrip? tripOf(String who) => _trips[who];

  Iterable<CraftTrip> get trips => _trips.values;

  /// Quién atiende sin pasear y en qué estación.
  Map<String, int> get remote => Map.unmodifiable(_remote);

  /// La pieza adonde va [who] (de nombre [name], semilla [seed]) en
  /// [base] con [jobs]: el cofre o la estación. null: no tiene trabajo de
  /// estación (que haga la huerta o pasee). [mine]: esta PC la hace
  /// trabajar.
  int? target(String who, String name, int seed, int base, Set<FarmJob> jobs,
      {required bool mine}) {
    _seen[who] = _t;
    _isFire(who, jobs) ? _fire.add(who) : _fire.remove(who);
    final knows = HelperJobs.stations(jobs);
    var t = _trips[who];
    if (t != null && (t.base != base || !knows.contains(t.kind))) {
      end(who);
      t = null;
    }
    if (t == null) {
      if (knows.isEmpty) return null;
      if ((_think[who] ?? -1) > _t) return null;
      _think[who] = _t + CraftTrips.rethink;
      final open = this.jobs?.call(base);
      if (open == null) return null;
      final job = CraftTrips.pick(open, knows, who, seed);
      if (job == null) return null;
      // La leñera no pide materiales y el acarreo empieza en su cofre: van
      // directo.
      final cs = job.kind == CraftStation.woodpile ||
              job.kind == CraftStation.haul
          ? const <int>[]
          : chests(base);
      t = CraftTrip(
        helper: who,
        base: base,
        station: job.station,
        kind: job.kind,
        label: '',
        chest: cs.isEmpty ? null : cs.first,
      );
      if (t.chest == null) t.leg = CraftLeg.work;
      _trips[who] = t;
      if (mine) _mine.add(who);
      final was = _remote.remove(who);
      if (was != null && mine) {
        request?.call(CraftTrips.attend(was, who, false));
      }
      // Sin cofre va directo a la estación: ya atiende al llegar.
      if (t.leg == CraftLeg.work) _attend(t, true);
    }
    _relabel(t, name);
    return switch (t.leg) {
      CraftLeg.fetch || CraftLeg.deliver => t.chest,
      CraftLeg.work => t.station,
    };
  }

  /// [who] llegó a la meta: avanza su viaje (y manda `est_atender`).
  /// true si iba de viaje de estación.
  bool arrive(String who) {
    final t = _trips[who];
    if (t == null) return false;
    final was = t.leg;
    final dt = _t - (_since[who] ?? _t);
    _since[who] = _t;
    final over = CraftTrips.arrive(t, dt: was == CraftLeg.work ? dt : 0);
    if (was == CraftLeg.fetch && t.leg == CraftLeg.work) _attend(t, true);
    if (over) end(who);
    return true;
  }

  /// La estación [station] terminó una unidad y la dejó en [chest]
  /// (`est_hecho`): la que la atendía lleva el bulto ahí.
  void done(int station, int? chest) {
    for (final t in _trips.values) {
      if (t.station != station || t.leg != CraftLeg.work) continue;
      if (chest == null) return;
      _attend(t, false);
      CraftTrips.done(t, chest);
      return;
    }
  }

  /// Las de esta PC que no pasean: atienden sin moverse (§9.7). Las que
  /// no están en [helpers] dejan de atender.
  void syncRemote(
      Iterable<({String who, int seed, int base, Set<FarmJob> jobs})>
          helpers) {
    final keep = <String>{};
    for (final h in helpers) {
      if (_trips.containsKey(h.who)) continue;
      keep.add(h.who);
      final at = _remote[h.who];
      final open = jobs?.call(h.base);
      if (open == null) continue;
      final job =
          CraftTrips.pick(open, HelperJobs.stations(h.jobs), h.who, h.seed);
      if (job?.station == at) continue;
      if (at != null) request?.call(CraftTrips.attend(at, h.who, false));
      if (job == null) {
        _remote.remove(h.who);
      } else {
        _remote[h.who] = job.station;
        request?.call(CraftTrips.attend(job.station, h.who, true,
            fire: _isFire(h.who, h.jobs)));
      }
    }
    for (final w in _remote.keys.toList()) {
      if (keep.contains(w)) continue;
      request?.call(CraftTrips.attend(_remote.remove(w)!, w, false));
    }
  }

  /// Avanza el reloj; suelta los viajes que nadie pidió en [drop] s.
  void tick(double dt) {
    _t += dt;
    for (final w in _trips.keys.toList()) {
      if (_t - (_seen[w] ?? _t) > drop) end(w);
    }
  }

  /// Termina el viaje de [who] (deja de atender si atendía).
  void end(String who) {
    final t = _trips.remove(who);
    if (t != null && t.leg == CraftLeg.work) _attend(t, false);
    _mine.remove(who);
    _since.remove(who);
  }

  /// Suelta todo (al cambiar de mundo).
  void clear() {
    for (final w in _trips.keys.toList()) {
      end(w);
    }
    syncRemote(const []);
  }

  void _attend(CraftTrip t, bool on) {
    if (!_mine.contains(t.helper)) return;
    request?.call(CraftTrips.attend(t.station, t.helper, on,
        fire: _fire.contains(t.helper)));
  }

  void _relabel(CraftTrip t, String name) {
    for (final j in jobs?.call(t.base) ?? const <StationJob>[]) {
      if (j.station != t.station) continue;
      t.label = CraftTrips.label(name, j.label, keep: j.keep, have: j.have);
      return;
    }
    if (t.label.isEmpty) t.label = name;
  }
}
