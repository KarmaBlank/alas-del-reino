import 'dart:math' as math;

import 'chopping.dart';

/// Un hachazo a un árbol: por qué lado entró el filo (rad alrededor del
/// eje), a qué altura sobre la base (null: pedido viejo, sin altura) y
/// cuánto daño hizo.
typedef ChopHit = ({double angle, double? height, double damage});

/// Una mordida que se ve en el tronco: el lado y la altura donde entró el
/// filo y la hondura (0..1) que lleva ahí la madera quitada.
typedef ChopBite = ({double angle, double height, double depth});

/// Números de cortar alrededor (`golpes_reales.md` §2).
abstract final class ChopAround {
  /// Sectores alrededor del tronco con su madera quitada.
  static const sectors = 16;
  static const step = 2 * math.pi / sectors;

  /// Grietas abiertas a la vez en un árbol. Con [ChopTuning.newNotchGap]
  /// entre ellas, en lo que alcanza el hacha (0,05–0,5 u) caben 4.
  static const maxCuts = 4;

  /// Un golpe a menos de esto de otro de la misma grieta cae en la misma
  /// mordida (solo la ahonda): lo que no se distingue a la vista.
  static const sameAngle = 4 * math.pi / 180, sameHeight = 0.015;

  /// Cuánto quita un golpe a [d] rad de donde entró el filo: todo en su
  /// sector y algo en los vecinos, hasta nada a 56°.
  static double spread(double d) {
    final a = wrap(d).abs();
    const flat = step / 2, end = step * 2.5;
    if (a <= flat + 1e-9) return 1;
    if (a >= end) return 0;
    return 0.5 * (1 + math.cos((a - flat) / (end - flat) * math.pi));
  }

  /// La hondura (0..1) con [share] del trabajo hecho ahí. Cada golpe saca
  /// la misma madera y la V se ensancha al entrar (su volumen crece con
  /// la hondura a la 2,5): los primeros entran más que los últimos.
  static double depthOf(double share) =>
      share <= 0 ? 0 : math.min(1.0, math.pow(share, 0.4).toDouble());

  static double wrap(double a) {
    final o = a % (2 * math.pi);
    return o > math.pi ? o - 2 * math.pi : o;
  }
}

/// Una grieta: los golpes a menos de [ChopTuning.newNotchGap] del primero.
class ChopCut {
  ChopCut(this.height);

  /// La del primer golpe: por ahí se parte el árbol.
  final double? height;
  final List<ChopHit> hits = [];

  /// Lo que se le quitó a cada sector (en golpes de piedra).
  final List<double> load = List.filled(ChopAround.sectors, 0);

  /// Madera quitada en total: cada golpe quita la suya entre por donde
  /// entre, así que dar la vuelta cuesta lo mismo que pegar de un lado.
  double damage = 0;

  void add(ChopHit h) {
    hits.add(h);
    damage += h.damage;
    for (var i = 0; i < load.length; i++) {
      load[i] += h.damage * ChopAround.spread(i * ChopAround.step - h.angle);
    }
  }

  /// La madera que queda (0..1) de la que sostiene a un árbol que pide
  /// [needed]: en 0 cae.
  double left(int needed) => (1 - damage / needed).clamp(0.0, 1.0);

  /// Hondura (0..1) hacia [angle], entre los dos sectores más cercanos.
  double depthAt(double angle, int needed) {
    final s = (angle % (2 * math.pi)) / ChopAround.step;
    final i = s.floor(), f = s - i;
    final a = load[i % load.length], b = load[(i + 1) % load.length];
    return ChopAround.depthOf((a + (b - a) * f) / needed);
  }

  /// El lado más cortado: la suma de los golpes con su daño; si se
  /// anulan (cortado parejo alrededor), el del último.
  double get side {
    if (hits.isEmpty) return 0;
    var x = 0.0, y = 0.0;
    for (final h in hits) {
      x += math.cos(h.angle) * h.damage;
      y += math.sin(h.angle) * h.damage;
    }
    if (x * x + y * y < 0.0025 * damage * damage) return hits.last.angle;
    return math.atan2(y, x);
  }
}

/// Los golpes de un árbol en pie: varias grietas, cada una con su madera
/// quitada alrededor. Todo sale de la lista de golpes, en orden: la misma
/// en todas las PCs y en lo guardado.
///
/// [damage], [sides] y [height] son los de la grieta del último golpe (lo
/// que cuentan el aviso y los sonidos).
class TreeHits extends HitState {
  TreeHits();

  final List<ChopCut> cuts = [];

  /// Todos los golpes, en el orden en que llegaron.
  final List<ChopHit> hits = [];

  /// La grieta del último golpe.
  ChopCut? get active => _active;
  ChopCut? _active;

  @override
  double get side => _active?.side ?? 0;

  /// La grieta donde cae un golpe a [height]: la más cercana a menos de
  /// [ChopTuning.newNotchGap], o null si abre otra. Sin altura (pedido
  /// viejo), la del último golpe. Con todas las grietas abiertas, la más
  /// cercana.
  ChopCut? cutFor(double? height) {
    if (height == null) return _active;
    ChopCut? best;
    var bestD = double.infinity;
    for (final c in cuts) {
      final d = c.height == null ? 0.0 : (c.height! - height).abs();
      if (d < bestD) {
        bestD = d;
        best = c;
      }
    }
    return bestD <= ChopTuning.newNotchGap ||
            cuts.length >= ChopAround.maxCuts
        ? best
        : null;
  }

  /// Un golpe. Nada de lo cortado se borra por pegar a otra altura; solo
  /// se cierra todo si nadie golpeó en [ChopTuning.notchHeal].
  @override
  void hit(double angle, double amount, double now,
      {bool heals = true, double? height}) {
    if (heals && healed(now)) {
      cuts.clear();
      hits.clear();
      _active = null;
    }
    _add((angle: angle, height: height, damage: amount));
    lastHit = now;
  }

  void _add(ChopHit h) {
    var c = cutFor(h.height);
    if (c == null) cuts.add(c = ChopCut(h.height));
    c.add(h);
    hits.add(h);
    _active = c;
    damage = c.damage;
    height = c.height;
    sides
      ..clear()
      ..addAll([for (final x in c.hits) x.angle]);
  }

  /// Las mordidas de todas las grietas de un árbol que pide [needed]
  /// golpes; las que no tienen altura van a [defaultHeight]. La última es
  /// la del último golpe.
  List<ChopBite> bites(int needed, double defaultHeight) {
    final out = <ChopBite>[];
    for (final c in [...cuts.where((c) => c != _active), ?_active]) {
      final at = <ChopHit>[];
      for (final h in c.hits) {
        final same = at.indexWhere((o) =>
            ChopAround.wrap(o.angle - h.angle).abs() <= ChopAround.sameAngle &&
            ((o.height ?? defaultHeight) - (h.height ?? defaultHeight)).abs() <=
                ChopAround.sameHeight);
        // El último golpe queda al final.
        at.add(same < 0 ? h : at.removeAt(same));
      }
      for (final h in at) {
        out.add((
          angle: h.angle,
          height: h.height ?? c.height ?? defaultHeight,
          depth: c.depthAt(h.angle, needed),
        ));
      }
    }
    return out;
  }

  TreeHits copy() {
    final o = TreeHits()..lastHit = lastHit;
    hits.forEach(o._add);
    return o;
  }

  /// `d`, `l` e `y` son los de siempre (la grieta del último golpe), para
  /// que una versión vieja la siga leyendo; `g`, la lista entera.
  @override
  Map<String, Object> toJson() => {
        ...super.toJson(),
        'g': [
          for (final h in hits) [h.angle, h.damage, ?h.height],
        ],
      };

  static TreeHits fromJson(Map<String, Object?> m) {
    final o = TreeHits();
    final list = m['g'];
    if (list is List) {
      for (final v in list) {
        if (v is! List || v.length < 2) continue;
        final n = [
          for (final x in v)
            if (x is num) x.toDouble(),
        ];
        if (n.length < 2) continue;
        o._add((
          angle: n[0],
          damage: n[1],
          height: n.length > 2 ? n[2] : null,
        ));
      }
    } else {
      // Guardado antes de cortar alrededor: una grieta con su daño total,
      // repartido entre los lados que quedaron anotados.
      final old = HitState.fromJson(m);
      final sides = old.sides.isEmpty ? [0.0] : old.sides;
      if (old.damage > 0) {
        for (final a in sides) {
          o._add((
            angle: a,
            height: old.height,
            damage: old.damage / sides.length,
          ));
        }
        // La suma repartida puede quedar un pelo corta.
        o.damage = o._active!.damage = old.damage;
      }
    }
    o.lastHit = (m['t'] as num?)?.toDouble() ?? 0;
    return o;
  }
}
