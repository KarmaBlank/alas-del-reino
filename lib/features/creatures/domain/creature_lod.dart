import 'dart:math' as math;

/// Presupuesto de dibujo y simulación de las criaturas (`criaturas.md`
/// §4.8 y §10, y `presupuesto_fps` de la sesión principal):
///
/// - ≤ 30 draws en la escena (cada criatura cuesta 1, o 2 si brilla).
/// - Sombra solo a < 40 u y en las 8 más cercanas.
/// - Nada en el reflejo del agua (lo pone la presentación con la capa).
/// - Lógica ≤ 0,8 ms: el cuerpo se simula a 60/30/15 Hz según la
///   distancia y lejos se congela (no se ve).
///
/// Dart puro: se prueba sin motor.
abstract final class CreatureLod {
  /// Tope de llamadas de dibujo en la escena.
  static const maxDraws = 30;

  /// Se dibuja hasta aquí (más lejos se desvanece y no cuesta nada).
  static const drawRadius = 110.0;

  /// Sombra: a menos de esta distancia y como mucho [maxShadows].
  static const shadowOn = 38.0, shadowOff = 42.0;
  static const maxShadows = 8;

  /// Frecuencia del cuerpo (Hz) según la distancia a la cámara; 0: quieto.
  static double bodyHz(double distance) {
    if (distance < 30) return 60;
    if (distance < 70) return 30;
    if (distance < drawRadius + 10) return 15;
    return 0;
  }

  /// Tope por rango de cercanía: solo las 8 más cercanas a 60 Hz y las
  /// 20 más cercanas a 30 Hz; el resto a 15 Hz como mucho. Así el peor caso
  /// (48 activas pegadas al jugador) cuesta ≤ 17 pasos de cuerpo por
  /// cuadro (≈ 0,4 ms) y no 48: solo se simulan las que se dibujan (≤ 30).
  static const fullRateCount = 8, halfRateCount = 20;

  /// Pasos de cuerpo por cuadro (a 60 FPS) de una selección ya hecha.
  static double stepsPerFrame(Iterable<LodCandidate> items) {
    var s = 0.0;
    for (final c in items) {
      s += c.hz / 60;
    }
    return s;
  }

  /// Frecuencia del cerebro (Hz): lejos piensa poco (sigue la confianza y
  /// el Códice, pero su cuerpo está quieto).
  static double brainHz(double distance) => distance < drawRadius ? 10 : 1;

  /// Elige qué se dibuja y qué hace sombra en este cuadro.
  ///
  /// Las que ya se ven siguen contando hasta terminar de desvanecerse, así
  /// que el total nunca pasa de [maxDraws] ni algo aparece o desaparece de
  /// golpe. Si una nueva está más cerca que la más lejana que se ve, esa
  /// lejana empieza a irse para dejarle lugar.
  static void select(List<LodCandidate> items) {
    items.sort((a, b) {
      if (a.priority != b.priority) return a.priority ? -1 : 1;
      return a.distance.compareTo(b.distance);
    });
    var used = 0;
    for (final c in items) {
      if (c.shownNow) used += c.cost;
    }
    // Las que se ven: siguen si están dentro del radio.
    LodCandidate? farthestShown;
    for (final c in items) {
      if (!c.shownNow) continue;
      c.draw = c.priority || c.distance < drawRadius;
      if (c.draw &&
          !c.priority &&
          (farthestShown == null || c.distance > farthestShown.distance)) {
        farthestShown = c;
      }
    }
    // Las nuevas entran si caben; si no caben y están más cerca que la
    // más lejana visible, esa se va (libera lugar en medio segundo).
    for (final c in items) {
      if (c.shownNow) continue;
      final wanted = c.priority || c.distance < drawRadius;
      if (!wanted) {
        c.draw = false;
        continue;
      }
      // Se guardan 2 para la compañera, que entra siempre.
      if (c.priority || used + c.cost <= maxDraws - 2) {
        c.draw = true;
        used += c.cost;
      } else {
        c.draw = false;
        final far = farthestShown;
        if (far != null && far.draw && far.distance > c.distance + 5) {
          far.draw = false;
          farthestShown = null;
        }
      }
    }
    // Frecuencia del cuerpo por distancia y por rango (la compañera, 60).
    var rank = 0;
    for (final c in items) {
      if (c.priority) {
        c.hz = 60;
        continue;
      }
      // Lo que no se ve (ni se está desvaneciendo) no necesita cuerpo.
      var hz = c.draw || c.shownNow ? bodyHz(c.distance) : 0.0;
      if (hz > 0) {
        if (rank >= halfRateCount) {
          hz = math.min(hz, 15);
        } else if (rank >= fullRateCount) {
          hz = math.min(hz, 30);
        }
        rank++;
      }
      c.hz = hz;
    }
    // Sombras: las más cercanas que se dibujan, con histéresis.
    var shadows = 0;
    for (final c in items) {
      final limit = c.shadow ? shadowOff : shadowOn;
      final on = c.draw && c.distance < limit && shadows < maxShadows;
      c.shadow = on;
      if (on) shadows++;
    }
  }
}

/// Una criatura vista por [CreatureLod.select].
class LodCandidate {
  LodCandidate({
    this.distance = 0,
    this.cost = 1,
    this.shownNow = false,
    this.priority = false,
    this.shadow = false,
  });

  /// Distancia a la cámara.
  double distance;

  /// Llamadas de dibujo (1, o 2 si tiene partes que brillan).
  int cost;

  /// Si ya se ve (aunque sea desvaneciéndose): ya está gastando.
  bool shownNow;

  /// La compañera: siempre primero.
  bool priority;

  /// Salida: debe verse (entrar o seguir), si hace sombra y a cuántos Hz
  /// se simula su cuerpo (0: quieto).
  bool draw = false;
  bool shadow;
  double hz = 0;
}

/// Reloj de paso fijo de un cuerpo (§4.8, `fisica-paso-fijo`): junta el
/// tiempo del cuadro y dice cuántos pasos dar. Arranca desfasado por la
/// semilla, así las lejanas (15–30 Hz) no dan el paso todas en el mismo
/// cuadro (sin picos en el p95).
class StepClock {
  StepClock(int seed) : acc = (seed & 1023) / 1024 / 15;

  /// Tiempo juntado (s) desde el último paso.
  double acc;

  /// Entre el último paso y el próximo (0–1), para interpolar.
  double alpha = 1;

  /// Suma [dt] a [hz] Hz (0: quieto). Devuelve los pasos a dar (≤ 4:
  /// nunca la espiral de la muerte).
  int advance(double dt, double hz) {
    if (hz <= 0) {
      acc = 0;
      alpha = 1;
      return 0;
    }
    final step = 1 / hz;
    acc += dt;
    var n = 0;
    while (acc >= step && n < 4) {
      acc -= step;
      n++;
    }
    if (acc > step) acc = 0;
    alpha = acc / step;
    return n;
  }
}
