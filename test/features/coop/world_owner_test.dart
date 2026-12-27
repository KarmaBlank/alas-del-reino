import 'package:alas_del_reino/features/coop/domain/world_owner.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  late WorldGate gate;
  late WorldOwner owner;
  late List<String> disk;
  late String world;

  void save() {
    if (owner.mine) disk.add(world);
  }

  setUp(() {
    gate = WorldGate();
    disk = [];
    world = 'mío';
    owner = WorldOwner(gate, save);
  });

  test('misma semilla: guarda lo propio al entrar y nunca lo del amigo', () {
    gate.enterAsGuest(42);
    expect(disk, ['mío']);
    world = 'del amigo';
    save(); // en la sala
    save(); // ya afuera, jugando solo ahí
    expect(disk, ['mío']);
  });

  test('otra semilla: el mundo de la sala tampoco se escribe', () {
    gate.enterAsGuest(7);
    owner.loaded(7);
    world = 'del amigo';
    save();
    expect(disk, ['mío']);
    // Al cargar uno propio vuelve a guardar.
    owner.loaded(42);
    world = 'mío, más tarde';
    save();
    expect(disk, ['mío', 'mío, más tarde']);
  });

  test('si no se llega a entrar, se sigue guardando', () {
    gate
      ..enterAsGuest(7)
      ..cancel();
    save();
    expect(disk, ['mío', 'mío']);
  });

  test('fallar al entrar a otra sala no hace propio el mundo de un amigo', () {
    gate.enterAsGuest(7);
    owner.loaded(7);
    world = 'del amigo';
    gate
      ..enterAsGuest(9)
      ..cancel();
    save();
    expect(disk, ['mío']);
    expect(gate.isGuestWorld(7), isTrue);
  });
}
