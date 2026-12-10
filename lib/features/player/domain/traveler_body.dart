import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// El tamaño dibujado del viajero (`primera_persona.md` §2): el modelo se
/// agranda × [scale] desde los pies; la física (centro a [feetBelowCenter]
/// de los pies, radio, velocidades) no cambia. Lo que sale del tamaño del
/// viajero (ojos, pecho, alcance, golpe) se pregunta aquí. Dart puro.
abstract final class TravelerBody {
  /// Cuánto más grande se dibuja que el modelo original (~0,27 u).
  static const scale = 1.8;

  /// Del centro del cuerpo físico a los pies (`FlightTuning.groundOffset`).
  static const feetBelowCenter = 0.12;

  /// Ojos sobre el centro en el modelo original (`FlightTuning.eyeHeight`).
  static const baseEyeHeight = 0.125;

  /// Cuánto sube la raíz del modelo para que los pies no se hundan. Montado
  /// ([seated] 1) no sube: la pelvis queda en la montura.
  static double rootLift(double seated) =>
      feetBelowCenter * (scale - 1) * (1 - seated.clamp(0.0, 1.0));

  /// Ojos sobre el centro del cuerpo físico (a pie: ~0,32 u; ~0,44 u del
  /// suelo).
  static double eyeAboveCenter({
    double eyeHeight = baseEyeHeight,
    double seated = 0,
  }) =>
      rootLift(seated) + eyeHeight * scale;

  /// El pecho sobre el centro (desde donde se mide el alcance de la E).
  static double get chestAboveCenter => rootLift(0) + 0.08 * scale;

  /// Alcance de la E desde el pecho hasta el borde de lo que tomas
  /// (`recursos.md` §5.1; 0,35 en el modelo original).
  static const reach = 0.55;

  /// Altura del tajo del hacha sobre el suelo: la cintura
  /// (`primera_persona.md` §5.1).
  static const chopHeight = 0.2;

  /// Dónde pega el hacha, relativo al centro: adelante y arriba.
  static const strikeForward = 0.22, strikeUp = 0.08;

  /// Tamaño de lo que se sigue con la cámara de 3.ª persona a pie.
  static const cameraSize = scale;

  // ── Montado en una criatura (`criaturas.md` §7.3.1) ──────────────────

  /// Cuánto baja la pelvis dibujada bajo el centro al ir montado (el
  /// modelo baja 0,035 y la cadera cuelga 0,012 × [scale]).
  static const ridePelvisDrop = 0.035 + 0.012 * scale;

  /// Del lomo al centro del jinete: la pelvis queda apoyada, sin hundirse
  /// (más 1 cm de montura).
  static const saddleGap = ridePelvisDrop + 0.01;

  /// Muslo dibujado (u) y media separación de las caderas.
  static const thigh = 0.054 * scale, hipHalf = 0.019 * scale;

  /// Piernas a horcajadas sobre un lomo de radio [girth] (u): abrir,
  /// adelante (−) y rodilla, en radianes. Lomo angosto (el ave): agachado
  /// con los muslos adelante. Lomo ancho: los muslos se abren por encima
  /// del costado y las piernas cuelgan, sin atravesarlo.
  static ({double spread, double swing, double knee}) rideLegs(double girth) {
    // Se abren del todo cuando el lomo pasa del 70 % del muslo.
    final w = ((girth - hipHalf) / (thigh * 0.7)).clamp(0.0, 1.0);
    double mix(double a, double b) => a + (b - a) * w;
    return (
      spread: mix(0.45, 1.35),
      swing: mix(-1.5, -0.35),
      knee: mix(2.2, 1.3),
    );
  }

  // ── Pierna a horcajadas por geometría (`criaturas.md` §7.3.7) ────────

  /// La caña dibujada hasta la planta (u) y los radios de muslo y caña.
  static const shin = 0.056 * scale,
      thighRadius = 0.014 * scale,
      shinRadius = 0.012 * scale;

  /// La articulación de la cadera sobre lo alto del lomo (u): la pelvis
  /// se apoya [saddleGap] arriba y la cadera cuelga [ridePelvisDrop].
  static const hipAboveBack = saddleGap - ridePelvisDrop;

  /// Cuánto va el muslo hacia adelante (fracción del largo): las rodillas
  /// un poco por delante de la cadera, como en una silla.
  static const thighForward = 0.3;

  /// Cuánto va la caña hacia atrás (fracción del largo): el pie cuelga
  /// apenas detrás de la rodilla.
  static const shinBack = 0.12;

  /// Lo que la pierna puede apoyarse en la piel (× su radio): pelaje y
  /// montura ceden un poco.
  static const skinGive = 0.4;

  /// La pierna derecha a horcajadas sobre el corte del cuerpo bajo la
  /// silla: [section] son círculos (afuera, altura, radio) en u, medidos
  /// desde lo alto del lomo en el medio (el lomo y, si quedan cerca, los
  /// hombros de la montura). El muslo baja por el flanco lo más que puede
  /// sin entrar; la caña cuelga lo más vertical que puede sin entrar.
  /// Devuelve las direcciones del muslo y de la caña en el modelo (x a la
  /// derecha, y arriba, z adelante), la rotación de la cadera y el doblez
  /// de la rodilla (que gira en x local) para ponerlas así. La izquierda
  /// es el espejo ([mirror]).
  static RideLeg rideLeg(List<(double, double, double)> section) {
    final hipX = hipHalf, hipY = hipAboveBack;
    final fz = thigh * thighForward;
    final d = math.sqrt(thigh * thigh - fz * fz);
    // Cuánto le falta a un punto para quedar fuera de todo (− = adentro).
    double clear(double x, double y, double r) {
      var worst = double.infinity;
      for (final (cx, cy, cr) in section) {
        final dx = x - cx, dy = y - cy;
        worst = math.min(worst, math.sqrt(dx * dx + dy * dy) - cr - r);
      }
      return worst;
    }

    // Muslo: el ángulo bajo la horizontal (de −8° a 100°), el más
    // colgado que queda afuera; si ninguno, el que menos entra. Se mira
    // de la mitad a la rodilla: junto a la cadera va sobre el lomo.
    double thighClear(double a) {
      var worst = double.infinity;
      for (final t in const [0.6, 0.8, 1.0]) {
        worst = math.min(
          worst,
          clear(hipX + d * math.cos(a) * t, hipY - d * math.sin(a) * t,
              thighRadius * (1 - skinGive)),
        );
      }
      return worst;
    }

    const lowest = -8 * math.pi / 180;
    var alpha = lowest, best = -double.infinity, bestA = alpha;
    for (var a = lowest; a <= 100 * math.pi / 180; a += math.pi / 90) {
      final c = thighClear(a);
      if (c >= 0) alpha = a;
      if (c > best) {
        best = c;
        bestA = a;
      }
    }
    if (thighClear(alpha) < 0) alpha = bestA;
    final kx = hipX + d * math.cos(alpha), ky = hipY - d * math.sin(alpha);

    // Caña: abierta afuera desde la vertical (0° a 80°), la más vertical
    // que queda afuera.
    final sb = shin * shinBack;
    final sd = math.sqrt(shin * shin - sb * sb);
    double shinClear(double b) {
      var worst = double.infinity;
      for (final t in const [0.35, 0.7, 1.0]) {
        worst = math.min(
          worst,
          clear(kx + sd * math.sin(b) * t, ky - sd * math.cos(b) * t,
              shinRadius * (1 - skinGive)),
        );
      }
      return worst;
    }

    var beta = -1.0, bestC = -double.infinity, bestB = 0.0;
    for (var b = 0.0; b <= 80 * math.pi / 180; b += math.pi / 90) {
      final c = shinClear(b);
      if (c >= 0) {
        beta = b;
        break;
      }
      if (c > bestC) {
        bestC = c;
        bestB = b;
      }
    }
    if (beta < 0) beta = bestB;

    final t = Vector3(kx - hipX, ky - hipY, fz)..normalize();
    final sh = Vector3(sd * math.sin(beta), -sd * math.cos(beta), -sb)
      ..normalize();
    return RideLeg.fromDirections(t, sh);
  }

  /// Hasta dónde llega la rodilla hacia el costado (u) con [rideLegs].
  static double kneeOut(double girth) {
    final l = rideLegs(girth);
    // Muslo: baja (−y), gira adelante [swing] (x) y se abre [spread] (z).
    final down = math.cos(l.swing);
    return hipHalf + thigh * down * math.sin(l.spread);
  }
}

/// Una pierna a horcajadas (`criaturas.md` §7.3.7): hacia dónde van el
/// muslo y la caña en el modelo, la rotación de la cadera y el doblez de
/// la rodilla (en x local) que las ponen así.
class RideLeg {
  RideLeg._(this.thigh, this.shin, this.hip, this.knee);

  /// Desde las direcciones del muslo [t] y de la caña [s] (unitarias).
  /// En reposo la pierna cuelga en −y y la rodilla, girando +k en x,
  /// lleva la caña hacia −z: la cadera manda −y a [t] y −z a la parte
  /// de [s] perpendicular a [t].
  factory RideLeg.fromDirections(Vector3 t, Vector3 s) {
    final c = s.dot(t).clamp(-1.0, 1.0);
    var p = s - t * c;
    if (p.length2 < 1e-10) {
      // Pierna recta: la rodilla mira adelante (la caña iría atrás).
      p = Vector3(0, 0, -1) - t * (-t.z);
    }
    p.normalize();
    final x = t.cross(p)..normalize();
    final m = Matrix3.columns(x, -t, -p);
    return RideLeg._(t.clone(), s.clone(), Quaternion.fromRotation(m),
        math.acos(c));
  }

  final Vector3 thigh, shin;
  final Quaternion hip;
  final double knee;

  /// La pierna del otro lado (espejo en x).
  RideLeg get mirror => RideLeg.fromDirections(
        Vector3(-thigh.x, thigh.y, thigh.z),
        Vector3(-shin.x, shin.y, shin.z),
      );
}
