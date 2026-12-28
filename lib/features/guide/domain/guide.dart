import 'combat_course.dart';
import 'first_tips.dart';

/// Lo que el inicio necesita saber del juego para ver si cumpliste un
/// paso (`guia.md` §2). Lo arma la presentación; aquí no se toca el mundo.
class GuideSnapshot {
  const GuideSnapshot({
    this.walked = 0,
    this.items = 0,
    this.bagOpened = false,
    this.settled = false,
  });

  /// Unidades caminadas a pie.
  final double walked;

  /// Cuántos objetos llevas y si ya abriste la mochila.
  final int items;
  final bool bagOpened;

  /// Ya hizo una herramienta o una fogata: sabe recoger y fabricar.
  final bool settled;
}

/// Un paso del inicio: qué hacer, con qué teclas y cuándo se da por
/// hecho. [id] es lo que se guarda (el orden puede cambiar).
class GuideStep {
  const GuideStep(this.id, this.title, this.body, this.keys, this.done);

  final String id, title, body, keys;
  final bool Function(GuideSnapshot s) done;
}

/// Los dos pasos rápidos de `guia.md` §2 (dueño, 2026-12-28). Lo demás
/// lo dicen los avisos de primera vez (`first_tips.dart`).
final List<GuideStep> guideSteps = [
  GuideStep(
    'camina',
    'Camina y mira',
    'Da unos pasos por el mundo. Ojo: las caídas altas lastiman.',
    'WASD caminar · Shift correr · Espacio saltar · clic: mirar con el mouse',
    (s) => s.walked >= 15,
  ),
  GuideStep(
    'recoge',
    'Recoge y abre tu mochila',
    'Junta ramas, piedras y hierba del suelo. Cada cosa nueva te enseña '
        'qué puedes hacer con ella: míralo en la mochila.',
    'E recoger · mantén E arrancar hierba · Tab mochila y recetas',
    (s) => (s.items >= 3 && s.bagOpened) || s.settled,
  ),
];

/// El avance por los pasos. [index] == número de pasos: guía terminada.
class Guide {
  Guide({
    this.index = 0,
    this.hidden = false,
    List<GuideStep>? steps,
    CombatCourse? course,
    FirstTips? tips,
  }) : steps = steps ?? guideSteps,
       course = course ?? CombatCourse(),
       tips = tips ?? FirstTips();

  final List<GuideStep> steps;
  int index;
  bool hidden;

  /// El circuito de combate (`tutorial_combate.md`): no es un paso, sale
  /// al acercarte al claro (`guia.md` §2.2).
  final CombatCourse course;

  /// Los avisos de primera vez (`guia.md` §2.1).
  final FirstTips tips;

  /// Estás en el claro de práctica (lo dice [PracticeController]).
  bool nearClearing = false;

  /// Se está en el circuito ahora.
  bool get inCourse => nearClearing && course.active;

  /// A cuánto del armero aparece el circuito (u) y a cuánto se esconde:
  /// antes de elegir arma y después (los muñecos y la línea de tiro).
  static const courseNear = 9.0, courseFar = 14.0, courseFarArmed = 35.0;

  /// Entra o sale del claro con histéresis; [distance] al armero (null:
  /// sin claro o montado). Devuelve si cambió.
  bool approach(double? distance) {
    final limit = !nearClearing
        ? courseNear
        : course.style == null
        ? courseFar
        : courseFarArmed;
    final near = distance != null && distance < limit;
    if (near == nearClearing) return false;
    nearClearing = near;
    return true;
  }

  bool get finished => index >= steps.length;
  GuideStep? get current => finished ? null : steps[index];

  /// Avanza por todos los pasos que ya están hechos. Devuelve si cambió
  /// el paso.
  bool update(GuideSnapshot s) {
    final from = index;
    while (!finished && steps[index].done(s)) {
      index++;
    }
    return index != from;
  }

  /// Se guarda el **id** del paso (el orden cambió el 2026-12-07).
  Map<String, Object?> toJson() => {
    'paso': index,
    'id': current?.id ?? fin,
    'oculta': hidden,
    'combate': course.toJson(),
    'avisos': tips.seen.toList(),
  };

  /// Id guardado cuando la guía terminó.
  static const fin = 'fin';

  /// Cuántos pasos tenía la guía antes de guardar ids (2026-12-06).
  static const legacyLength = 9;

  static Guide fromJson(Map<String, Object?> j) {
    final hidden = j['oculta'] == true;
    final id = j['id'];
    final int index;
    if (id is String) {
      if (id == fin) {
        index = guideSteps.length;
      } else {
        // Los 13 pasos de antes del 2026-12-28 (`guia.md` §2): el circuito
        // iba segundo; los que ya no existen venían al final.
        final i = guideSteps.indexWhere(
          (s) => s.id == (id == 'combate' ? 'recoge' : id),
        );
        index = i < 0 ? guideSteps.length : i;
      }
    } else {
      // Guardado viejo (solo el número, con el orden de antes): si la había
      // terminado sigue terminada; si no, vuelve al principio y [update]
      // salta sola lo que ya está hecho.
      final old = (j['paso'] as num?)?.toInt() ?? 0;
      index = old >= legacyLength ? guideSteps.length : 0;
    }
    // Sin `combate`: si aún no pasó del principio, el circuito entero; si
    // no, es un guardado viejo (`tutorial_combate.md` §5).
    final c = j['combate'];
    final seen = j['avisos'];
    return Guide(
      index: index,
      hidden: hidden,
      course: CombatCourse.fromJson(
        c is Map<String, Object?> ? c : null,
        fresh: index <= 1,
      ),
      // Sin `avisos`: lo que ya tiene cuenta como visto.
      tips: FirstTips(
        seen: seen is List ? {...seen.whereType<String>()} : null,
        prime: seen is! List,
      ),
    );
  }
}
