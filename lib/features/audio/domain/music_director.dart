/// Qué tema suena según lo que pasa en el juego (`audio.md` §8.8.3,
/// §8.8.4). Dart puro: lo prueba `flutter test`.
library;

import 'music/pieces/day.dart';
import 'music/pieces/flight.dart';
import 'music/pieces/forest.dart';
import 'music/pieces/night.dart';
import 'music/pieces/shrine.dart';
import 'music/score.dart';

/// Los temas de la música. La pelea no tiene: allí solo suenan los
/// efectos (§8.8.4).
enum MusicTheme {
  day,
  night,
  flight,
  forest,
  shrine;

  /// La pieza propia de cada tema.
  Piece Function() get piece => switch (this) {
        MusicTheme.day => dayPiece,
        MusicTheme.night => nightPiece,
        MusicTheme.flight => flightPiece,
        MusicTheme.forest => forestPiece,
        MusicTheme.shrine => shrinePiece,
      };
}

/// Todas las piezas por nombre de tema (lo que arma el mezclador).
Map<String, Piece Function()> get musicThemes => {
      for (final t in MusicTheme.values) t.name: t.piece,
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

/// Un cambio de tema (null: silencio) con sus fundidos (s).
typedef MusicChange = ({MusicTheme? theme, double fadeIn, double fadeOut});

/// Elige el tema con prioridad e histéresis (`audio.md` §8.4, §8.8).
class MusicDirector {
  /// Alto desde el que el vuelo es «alto».
  static const highFlight = 45.0;

  /// Distancia a un santuario para su tema.
  static const shrineRadius = 60.0;

  /// Luz del día por debajo de la cual es de noche.
  static const nightBelow = 0.25;

  /// Segundos que un tema nuevo tiene que seguir elegido.
  static const hold = 2.0;

  /// Al empezar una pelea la música se apaga en este tiempo (s).
  static const fightFadeOut = 1.5;

  /// Al volver de la pelea el tema sube en este tiempo (s).
  static const afterFightFadeIn = 4.0;

  MusicTheme? _current;
  bool _started = false;
  bool _silencedByFight = false;
  MusicTheme? _pending;
  double _pendingFor = 0;

  /// El tema que suena (null: silencio).
  MusicTheme? get current => _current;

  /// El tema que corresponde a [c] (sin histéresis); null en la pelea.
  static MusicTheme? pick(MusicContext c) {
    if (c.fighting) return null;
    if (c.nearShrine) return MusicTheme.shrine;
    if (c.flying && c.heightAboveGround > highFlight) return MusicTheme.flight;
    if (c.forest) return MusicTheme.forest;
    if (c.daylight < nightBelow) return MusicTheme.night;
    return MusicTheme.day;
  }

  /// Pasaron [dt] s y el juego está así: el cambio a hacer, o null.
  MusicChange? update(MusicContext c, double dt) {
    final want = pick(c);
    if (_started && want == _current) {
      _pending = null;
      return null;
    }
    // La pelea apaga al instante; lo demás tiene que sostenerse.
    if (want == null) {
      final was = _started;
      _started = true;
      _current = null;
      _pending = null;
      _silencedByFight = true;
      return was ? (theme: null, fadeIn: 0, fadeOut: fightFadeOut) : null;
    }
    if (_started) {
      if (_pending != want) {
        _pending = want;
        _pendingFor = 0;
      }
      _pendingFor += dt;
      if (_pendingFor < hold) return null;
    }
    final afterFight = _silencedByFight;
    _started = true;
    _silencedByFight = false;
    _current = want;
    _pending = null;
    return (
      theme: want,
      fadeIn: afterFight ? afterFightFadeIn : 3,
      fadeOut: 3,
    );
  }
}
