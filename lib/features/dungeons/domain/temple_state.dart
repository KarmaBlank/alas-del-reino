import 'temple_plan.dart';

/// Qué se resolvió de un templo (`mazmorras.md` §2, §4). Puro; los mismos
/// eventos en cualquier orden dan lo mismo (coop).
class TempleState {
  TempleState({this.cleared = false});

  /// Ya se había resuelto antes: todo abierto y sin guardia.
  bool cleared;
  bool guardsDown = false;
  bool opened = false;
  final Set<int> fires = {};

  bool get firesLit => fires.length >= TemplePlan.braziers.length;

  /// Prende el brasero [i]; true si recién ahora.
  bool light(int i) =>
      i >= 0 && i < TemplePlan.braziers.length && fires.add(i);

  /// Si la losa del fondo de [r] ya bajó.
  bool open(TempleRoom r) =>
      cleared ||
      switch (r) {
        TempleRoom.guardia => guardsDown,
        TempleRoom.fuego => firesLit,
        TempleRoom.tesoro => opened,
        _ => true,
      };
}
