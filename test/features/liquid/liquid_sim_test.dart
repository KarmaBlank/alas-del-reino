import 'package:alas_del_reino/features/digging/domain/voxel_grid.dart';
import 'package:alas_del_reino/features/liquid/domain/liquid_sim.dart';
import 'package:flutter_test/flutter_test.dart';

import 'toy_terrain.dart';


int total(LiquidSim s) {
  var t = 0;
  for (final ch in s.chunks.toList()) {
    for (final c in s.cellsIn(ch)) {
      t += s.storedAt(c);
    }
  }
  return t;
}

void main() {
  test('un balde en un hoyo picado se queda (se conserva)', () {
    final t = ToyTerrain();
    for (var i = 0; i < 3; i++) {
      for (var j = 0; j < 3; j++) {
        t.dug.add(cell(i, j, 0));
      }
    }
    final s = LiquidSim(t);
    expect(s.pour(cell(1, 1, 0), 512), 512);
    s.runTicks(200);
    expect(total(s), 512);
    expect(s.settled, isTrue);
    // El hoyo (9 celdas) quedó parejo: 512 / 9 ≈ 57 cada una.
    for (var i = 0; i < 3; i++) {
      for (var j = 0; j < 3; j++) {
        expect(s.levelAt(cell(i, j, 0)), inInclusiveRange(55, 58));
      }
    }
  });

  test('en el suelo natural sin picar se escurre y se seca', () {
    final s = LiquidSim(ToyTerrain());
    s.pour(cell(0, 0, 1), 64);
    s.runTicks(300);
    expect(total(s), 0);
  });

  test('sobre piedra no se escurre: queda una película que se seca', () {
    final t = ToyTerrain()..stone = true;
    final s = LiquidSim(t);
    s.pour(cell(0, 0, 1), 32);
    s.runTicks(300);
    // Se reparte hasta que nadie supera [spreadFrom]; lo fino se seca.
    expect(total(s), lessThan(32));
    expect(s.settled, isTrue);
  });

  test('un canal desde el lago se llena hasta su nivel', () {
    final t = ToyTerrain();
    // El lago: columna i = −1 con fondo en −4 y agua hasta la capa 0.
    for (var j = -2; j <= 2; j++) {
      t.wet[col(-1, j)] = (-4, 0);
    }
    // Canal de 12 celdas en la capa 0.
    for (var i = 0; i < 12; i++) {
      t.dug.add(cell(i, 0, 0));
    }
    final s = LiquidSim(t);
    s.wake(cell(0, 0, 0)); // el pico despierta lo de al lado
    s.runTicks(400);
    for (var i = 0; i < 12; i++) {
      expect(s.levelAt(cell(i, 0, 0)), greaterThan(LiquidSim.full - 4),
          reason: 'celda $i');
    }
  });

  test('cae por el borde: cascada hasta el suelo de abajo', () {
    final t = ToyTerrain()..stone = true;
    // Un pilar de piedra puesto de 6 de alto con un hoyo arriba.
    for (var l = 1; l <= 6; l++) {
      t.placed.add(cell(0, 0, l));
    }
    t.placed.remove(cell(0, 0, 6));
    final s = LiquidSim(t);
    s.pour(cell(0, 0, 6), 64 * 5);
    var sawFall = false;
    for (var k = 0; k < 200; k++) {
      s.runTicks(1);
      for (var l = 2; l <= 5; l++) {
        for (var q = 0; q < 4; q++) {
          final side = LiquidSim.sideOf(cell(0, 0, l), q)!;
          if (s.falling(side)) sawFall = true;
        }
      }
    }
    expect(sawFall, isTrue);
    // Lo que cayó está en el suelo (capa 1), al lado del pilar.
    var low = 0;
    for (var i = -3; i <= 3; i++) {
      for (var j = -3; j <= 3; j++) {
        low += s.storedAt(cell(i, j, 1));
      }
    }
    expect(low, greaterThan(0));
  });

  test('corriente: un canal del lago al mar corre hacia el mar', () {
    final t = ToyTerrain()..stone = true;
    for (var j = -1; j <= 1; j++) {
      t.wet[col(-1, j)] = (-4, 0); // lago
    }
    // El canal baja a un pozo que da al mar (fuente baja, desagüe).
    for (var i = 0; i < 8; i++) {
      t.dug.add(cell(i, 0, 0));
    }
    t.wet[col(8, 0)] = (-6, -2);
    final s = LiquidSim(t);
    s.wake(cell(0, 0, 0));
    s.runTicks(120);
    final v = s.currentOf(cell(4, 0, 0), 12500);
    // +i en la cara 0 (x = 1) apunta hacia −z… basta con que no sea cero y
    // vaya del lado del mar: comparar con la dirección de la columna 8.
    final from = VoxelGrid.columnDirection(col(4, 0));
    final to = VoxelGrid.columnDirection(col(8, 0));
    expect(v.length, greaterThan(0.05));
    expect(v.dot(to - from), greaterThan(0));
  });

  test('determinista: mismo resultado con cuadros de distinto largo', () {
    LiquidSim make() {
      final t = ToyTerrain();
      for (var i = 0; i < 6; i++) {
        for (var j = 0; j < 4; j++) {
          t.dug.add(cell(i, j, 0));
          t.dug.add(cell(i, j, -1));
        }
      }
      final s = LiquidSim(t);
      s.pour(cell(0, 0, 0), 700);
      return s;
    }

    final a = make(), b = make();
    // a: un paso por vez, repartido en cuadros de 7 celdas.
    for (var t = 0; t < 40; t++) {
      a.update(1 / LiquidSim.hz + 1e-6, budget: 7);
      while (a.busy || a.ticksDue > 0) {
        a.update(0, budget: 7);
      }
    }
    // b: los mismos 40 pasos de una.
    b.runTicks(40);
    expect(a.ticks, 40);
    expect(a.toJson(), b.toJson());
  });

  test('guardar, cargar y reemplazar un trozo', () {
    final t = ToyTerrain();
    t.dug.add(cell(0, 0, 0));
    final s = LiquidSim(t)..pour(cell(0, 0, 0), 64);
    final j = s.toJson();
    final r = LiquidSim(t)..loadJson(j);
    expect(r.toJson(), j);
    expect(r.levelAt(cell(0, 0, 0)), 64);
    final ch = LiquidSim.chunkOf(cell(0, 0, 0));
    final other = LiquidSim(t)..applyChunk(ch, s.chunkCells(ch));
    expect(other.levelAt(cell(0, 0, 0)), 64);
    other.applyChunk(ch, const []);
    expect(other.levelAt(cell(0, 0, 0)), 0);
  });

  test('el balde saca de las celdas y del lago no se acaba', () {
    final t = ToyTerrain();
    for (var i = 0; i < 3; i++) {
      t.dug.add(cell(i, 0, 0));
    }
    t.wet[col(-5, 0)] = (-3, 0);
    final s = LiquidSim(t)..pour(cell(0, 0, 0), 150);
    expect(s.take(cell(1, 0, 0), 100), 100);
    expect(total(s), 50);
    expect(s.take(cell(-5, 0, -1), 512), 512);
  });

  test('el aviso del balde sabe cuánto alcanza sin sacarlo (§12.4)', () {
    final t = ToyTerrain();
    for (var i = 0; i < 3; i++) {
      t.dug.add(cell(i, 0, 0));
    }
    t.wet[col(-5, 0)] = (-3, 0);
    final s = LiquidSim(t)..pour(cell(0, 0, 0), 150);
    expect(s.reachable(cell(1, 0, 0), 512), 150);
    expect(s.reachable(cell(1, 0, 0), 100), 100);
    expect(total(s), 150, reason: 'mirar no saca agua');
    expect(s.reachable(cell(-5, 0, -1), 512), 512, reason: 'el lago');
    expect(s.reachable(cell(9, 0, 0), 512), 0);
  });

  test('un cubito puesto sobre el agua la empuja arriba', () {
    final t = ToyTerrain();
    t.dug.add(cell(0, 0, 0));
    final s = LiquidSim(t)..pour(cell(0, 0, 0), 64);
    t.placed.add(cell(0, 0, 0));
    s.wake(cell(0, 0, 0));
    s.runTicks(1);
    expect(s.storedAt(cell(0, 0, 0)), 0);
    expect(s.storedAt(cell(0, 0, 1)), greaterThan(0));
  });
}
