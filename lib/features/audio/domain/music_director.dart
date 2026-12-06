/// Qué tema suena según lo que pasa en el juego (`audio.md` §8.2, §8.4).
/// Dart puro: lo prueba `flutter test`.
library;

import 'music/score.dart';
import 'music/tracks/battle_theme.dart';
import 'music/tracks/overworld_theme.dart';
import 'music/tracks/title_theme.dart';
import 'music/tracks/zone10_corazon.dart';
import 'music/tracks/zone1_pradera.dart';
import 'music/tracks/zone2_bosque.dart';

/// Los temas de la música.
enum MusicTheme {
  day,
  night,
  flight,
  forest,
  shrine,
  fight;

  /// La pieza de Ecos de cada tema.
  Song Function() get song => switch (this) {
        MusicTheme.day => overworldTheme,
        MusicTheme.night => titleTheme,
        MusicTheme.flight => zone1Pradera,
        MusicTheme.forest => zone2Bosque,
        MusicTheme.shrine => zone10Corazon,
        MusicTheme.fight => battleTheme,
      };
}

/// Todas las piezas por nombre de tema (lo que arma el mezclador).
Map<String, Song Function()> get musicThemes => {
      for (final t in MusicTheme.values) t.name: t.song,
    };

/// Lo que el director mira del juego.
class MusicContext {
  const MusicContext({
    this.daylight = 1,
    this.flying = false,
    this.heightAboveGround = 0,
    this.forest = false,
    this.nearShrine = false,
    this.fighting = false,
  });

  /// 0 noche cerrada, 1 pleno día.
  final double daylight;
  final bool flying;

  /// Alto del viajero (o su ave) sobre el suelo, en u.
  final double heightAboveGround;

  /// En bosque, bosque frío o pantano.
  final bool forest;

  /// A menos de [MusicDirector.shrineRadius] de un santuario.
  final bool nearShrine;

  /// Hay una pelea mía en curso.
  final bool fighting;
}

/// Un cambio de tema con sus fundidos (s).
typedef MusicChange = ({MusicTheme theme, double fadeIn, double fadeOut});

/// Elige el tema con prioridad e histéresis (`audio.md` §8.2, §8.4).
class MusicDirector {
  /// Alto desde el que el vuelo es «alto».
  static const highFlight = 45.0;

  /// Distancia a un santuario para su tema.
  static const shrineRadius = 60.0;

  /// Luz del día por debajo de la cual es de noche.
  static const nightBelow = 0.25;

  /// Segundos que un tema nuevo tiene que seguir elegido.
  static const hold = 2.0;

  MusicTheme? _current;
  MusicTheme? _pending;
  double _pendingFor = 0;

  MusicTheme? get current => _current;

  /// El tema que corresponde a [c] (sin histéresis).
  static MusicTheme pick(MusicContext c) {
    if (c.fighting) return MusicTheme.fight;
    if (c.nearShrine) return MusicTheme.shrine;
    if (c.flying && c.heightAboveGround > highFlight) return MusicTheme.flight;
    if (c.forest) return MusicTheme.forest;
    if (c.daylight < nightBelow) return MusicTheme.night;
    return MusicTheme.day;
  }

  /// Pasaron [dt] s y el juego está así: el cambio a hacer, o null.
  MusicChange? update(MusicContext c, double dt) {
    final want = pick(c);
    if (want == _current) {
      _pending = null;
      return null;
    }
    // La pelea entra al instante; lo demás tiene que sostenerse.
    if (_current != null && want != MusicTheme.fight) {
      if (_pending != want) {
        _pending = want;
        _pendingFor = 0;
      }
      _pendingFor += dt;
      if (_pendingFor < hold) return null;
    }
    final from = _current;
    _current = want;
    _pending = null;
    return (
      theme: want,
      fadeIn: want == MusicTheme.fight ? 1.2 : 3,
      fadeOut: from == MusicTheme.fight ? 4 : want == MusicTheme.fight ? 1.2 : 3,
    );
  }
}
