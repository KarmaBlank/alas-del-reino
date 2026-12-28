import 'dart:io';

import 'package:flutter_scene/scene.dart';

import '../../planet/presentation/planet_renderer.dart';
import '../../villages/presentation/folk_towns.dart';

/// `ALAS_RAMAS=a,b,c` con `--medir` (`rendimiento.md` §4.9): cuánto cuesta
/// dibujar cada rama de la escena (`rama` o `rama/hijo`). Esconde una por turno, [window] s, entre
/// turnos con todo a la vista, y compara cada uno con sus dos vecinos: el
/// vuelo cambia de lugar, así que comparar promedios de toda la corrida no
/// serviría.
class BranchCost {
  BranchCost._(this.names);

  static final BranchCost? instance = () {
    final v = Platform.environment['ALAS_RAMAS'];
    if (v == null || v.isEmpty) return null;
    return BranchCost._(v.split(','));
  }();

  final List<String> names;

  /// Lo que dura un turno y lo que se salta al empezarlo (s): el render que
  /// se lee es el del cuadro anterior.
  static const window = 1.0, settle = 0.2;

  final bool _once = SceneDepthReuse.enabled;

  int _turn = -1;
  final List<({String? name, List<double> render, List<double> draws})>
      _turns = [];
  final List<Node> _hidden = [];

  /// Un cuadro a la hora [clock]: [render] ms y [draws] del anterior.
  void frame(Scene scene, double clock, double render, double draws) {
    final turn = (clock / window).floor();
    if (turn != _turn) {
      _turn = turn;
      for (final n in _hidden) {
        n.visible = true;
      }
      _hidden.clear();
      TerrainRenderer.groupFar = true;
      InstanceRange.enabled = true;
      FolkTowns.joinFar = true;
      Occlusion.enabled = true;
      SceneDepthReuse.enabled = _once;
      final name = turn.isOdd ? names[(turn ~/ 2) % names.length] : null;
      _turns.add((name: name, render: [], draws: []));
      if (name == 'terreno-junto') {
        // No esconde nada: dibuja el terreno lejano suelto (§9.10). Lo que
        // «se ahorra» sale negativo: es lo que el grupo ahorra.
        TerrainRenderer.groupFar = false;
      } else if (name == 'aldea-junta') {
        FolkTowns.joinFar = false;
      } else if (name == 'tapado') {
        // Dibuja también lo tapado (§10.11). Negativo: lo que ahorra.
        Occlusion.enabled = false;
      } else if (name == 'una') {
        // La profundidad sale del color (§10.10). Positivo: lo que ahorra.
        SceneDepthReuse.enabled = !_once;
      } else if (name == 'niveles') {
        // Tampoco esconde: manda a dibujar los niveles que el shader pinta
        // en cero (§10.8). Negativo: lo que ahorra saltárselos.
        InstanceRange.enabled = false;
      } else if (name != null) {
        final [top, ...rest] = name.split('/');
        for (final n in scene.root.children) {
          if (n.name != top) continue;
          for (final t in rest.isEmpty
              ? [n]
              : n.children.where((c) => c.name == rest.first)) {
            if (!t.visible) continue;
            t.visible = false;
            _hidden.add(t);
          }
        }
      }
    }
    if (clock - turn * window < settle) return;
    _turns.last.render.add(render);
    _turns.last.draws.add(draws);
  }

  static double _median(List<double> v) {
    final s = [...v]..sort();
    return s[s.length ~/ 2];
  }

  /// Por rama: ms de render y draws que se ahorran al esconderla (la
  /// mediana de los turnos) y en cuántos turnos se midió.
  Map<String, Map<String, num>> toJson() {
    final ms = <String, List<double>>{}, draws = <String, List<double>>{};
    for (var i = 1; i + 1 < _turns.length; i++) {
      final t = _turns[i], a = _turns[i - 1], b = _turns[i + 1];
      if (t.name == null) continue;
      if ([t, a, b].any((x) => x.render.length < 5)) continue;
      double saved(List<double> x, List<double> y, List<double> z) =>
          (_median(y) + _median(z)) / 2 - _median(x);
      (ms[t.name!] ??= []).add(saved(t.render, a.render, b.render));
      (draws[t.name!] ??= []).add(saved(t.draws, a.draws, b.draws));
    }
    return {
      for (final n in ms.keys)
        n: {
          'ms': (_median(ms[n]!) * 100).round() / 100,
          'draws': _median(draws[n]!).round(),
          'turnos': ms[n]!.length,
        },
    };
  }
}
