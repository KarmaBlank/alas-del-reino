import '../../flight/domain/grapple.dart';

/// Lo que se gana al despertar un santuario.
enum ThreadGain { glide, hook, glideUp, hookUp, life, travel }

/// Los hilos del telar (`santuarios_y_mazmorras.md` §3): los poderes del
/// viajero salen de **cuántos santuarios despertó**, sin importar cuáles.
/// Así no hay nada nuevo que guardar y los mundos de antes ya los traen.
class ThreadPowers {
  const ThreadPowers(this.shrines);

  final int shrines;

  /// El orden: planear, el gancho y, de ahí, una mejora por santuario.
  /// Después de estos, cada uno da vida.
  static const order = [
    ThreadGain.glide,
    ThreadGain.hook,
    ThreadGain.glideUp,
    ThreadGain.hookUp,
    ThreadGain.glideUp,
    ThreadGain.hookUp,
    ThreadGain.hookUp,
  ];

  /// Vida de más por cada santuario después de [order].
  static const lifeStep = 10.0;

  /// Cuántos dan vida. Con el planeta entero (~850) la vida no tenía tope.
  static const lifeShrines = 5;

  /// Con cuántos santuarios ya tienes todo tu poder: los demás son puntos
  /// de viaje (§2.1).
  static final needed = order.length + lifeShrines;

  /// Lo que da el santuario número [n] (desde 1).
  static ThreadGain gainOf(int n) => n <= order.length
      ? order[n - 1]
      : n <= needed
      ? ThreadGain.life
      : ThreadGain.travel;

  /// Lo que se dice al despertar el número [n].
  static ({String title, String detail}) wordsOf(int n) => n == needed
      ? (
          title: 'Alcanzaste tu máximo poder',
          detail:
              '+${lifeStep.round()} de vida. Desde ahora cada santuario es un '
              'punto de viaje rápido gratis (Y)',
        )
      : words(gainOf(n));

  int _count(ThreadGain a, ThreadGain b) => [
    for (final g in order.take(shrines))
      if (g == a || g == b) g,
  ].length;

  /// Niveles, 0 (todavía no) en adelante.
  int get glide => _count(ThreadGain.glide, ThreadGain.glideUp);
  int get hook => _count(ThreadGain.hook, ThreadGain.hookUp);

  GlideLevel? get glideLevel => FootGlide.level(glide);
  HookLevel? get hookLevel => GrappleTuning.level(hook);

  double get bonusLife =>
      lifeStep * (shrines - order.length).clamp(0, lifeShrines);

  /// Todo lo que hay, para `--prueba`.
  static final full = ThreadPowers(order.length);

  /// Qué dice el juego al ganarlo: título y las teclas (o qué cambia).
  static ({String title, String detail}) words(ThreadGain g) => switch (g) {
    ThreadGain.glide => (
      title: 'Hilo de Viento: ahora planeas',
      detail: 'En el aire, mantén Espacio. Suéltalo para dejarte caer',
    ),
    ThreadGain.hook => (
      title: 'Hilo de Amarre: ahora tienes un gancho',
      detail:
          'Mantén Z mirando una roca, un árbol o tu criatura. '
          'Suéltalo para salir volando',
    ),
    ThreadGain.glideUp => (
      title: 'Tu tela creció',
      detail: 'Bajas más lento y avanzas más rápido al planear',
    ),
    ThreadGain.hookUp => (
      title: 'Tu gancho creció',
      detail: 'Llega más lejos y te jala más rápido',
    ),
    ThreadGain.life => (
      title: 'Eres más fuerte',
      detail: '+${lifeStep.round()} de vida',
    ),
    ThreadGain.travel => (
      title: 'Nuevo punto de viaje rápido',
      detail: 'Llega gratis desde otro santuario o una fogata, con Y',
    ),
  };
}
