import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/planet/domain/sea_waves.dart';
import 'package:alas_del_reino/features/raft/domain/raft_body.dart';
import 'package:alas_del_reino/features/raft/domain/raft_rules.dart';
import 'package:alas_del_reino/features/raft/domain/raft_wind.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as v32;
import 'package:vector_math/vector_math_64.dart';

/// `balsa_y_viento.md` §9.
const _r = 12500.0;

var _id = 0;
PieceRecord _at(String type, double x, double z, {double h = 0}) =>
    PieceRecord(
      id: ++_id,
      base: 1,
      type: type,
      x: x,
      z: z,
      h: h,
      yaw: 0,
      author: '',
      born: 0,
    );

List<PieceRecord> _raft(int w, int d) => [
  for (var i = 0; i < w; i++)
    for (var j = 0; j < d; j++)
      _at(Pieces.balsaTroncos, (i + 0.5) * 0.7, (j + 0.5) * 0.7),
];

RaftBody _body({double Function(Vector3)? water, double Function(Vector3)? floor}) =>
    RaftBody(
      pivot: Vector3(0, _r, 0),
      bow: Vector3(0, 0, 1),
      water: water ?? (_) => _r,
      floor: floor ?? (_) => _r - 30,
    );

void main() {
  final oar = _at(Pieces.espadilla, 1.05, 0.1);
  final full = [..._raft(3, 4), oar, _at(Pieces.mastilVela, 1.05, 1.4)];
  final l = RaftRules.layout(full)!;

  test('la proa queda del lado contrario a la espadilla', () {
    expect((l.bowX, l.bowZ), (0, 1));
    expect(l.halfLength, closeTo(1.4, 1e-9));
    expect(l.halfWidth, closeTo(1.05, 1e-9));
    expect(l.sails, 1);
  });

  test('flota a la altura del agua según la carga', () {
    final b = _body();
    b.advance(0.25, l, const RaftDrive());
    for (var i = 0; i < 40; i++) {
      b.advance(0.25, l, const RaftDrive());
    }
    expect(b.radius, closeTo(_r + RaftBody.freeboard(l.load), 1e-3));
  });

  test('sigue las olas de mar abierto y da igual a 30 que a 60 FPS', () {
    for (final storm in [0.0, 1.0]) {
      RaftBody run(int fps, void Function(RaftBody, double)? see) {
        var t = 0.0;
        final sea = SeaWaves.calm()..storm = storm;
        double water(Vector3 d) =>
            _r +
            sea.surface(v32.Vector3(d.x * _r, d.y * _r, d.z * _r), t, open: 1);
        final b = _body(water: water);
        for (var i = 0; i < 20 * 60; i++) {
          t += 1 / 60;
          // A 30 FPS el agua también avanza por pasos de 1/60 aquí.
          if (fps == 60 || i.isOdd) {
            b.advance(1 / fps, l, const RaftDrive(row: 1));
          }
          if (i > 180) see?.call(b, water(b.radial));
        }
        return b;
      }

      var worst = 0.0;
      final a = run(60, (b, w) {
        worst = math.max(
          worst,
          (b.radius - RaftBody.freeboard(l.load) - w).abs(),
        );
      });
      final c = run(30, null);
      // ignore: avoid_print
      print('tormenta $storm: se aparta ${worst.toStringAsFixed(3)} u');
      expect(worst, lessThan(storm > 0 ? 0.35 : 0.2));
      expect((a.radial - c.radial).length * _r, lessThan(0.1));
    }
  });

  test('rema hasta 2,6 u/s y se frena sola', () {
    final b = _body();
    for (var i = 0; i < 100; i++) {
      b.advance(0.2, l, const RaftDrive(row: 1));
    }
    expect(b.speed, inInclusiveRange(2.2, 2.6));
    for (var i = 0; i < 150; i++) {
      b.advance(0.2, l, const RaftDrive());
    }
    expect(b.speed, lessThan(0.1));
  });

  test('dobla a la derecha, y sin espadilla no dobla', () {
    final b = _body();
    for (var i = 0; i < 10; i++) {
      b.advance(0.1, l, const RaftDrive(turn: 1));
    }
    expect(b.bow.x, lessThan(-0.1)); // derecha de +z con arriba +y
    final loose = RaftRules.layout(_raft(3, 4))!;
    final c = _body();
    c.advance(0.25, loose, const RaftDrive(turn: 1, row: 1));
    expect(c.spin, 0);
    expect(c.speed, 0);
  });

  test('la vela empuja de atrás y de costado, nunca contra el viento', () {
    expect(RaftWind.efficiency(-1), 0);
    expect(RaftWind.efficiency(math.cos(math.pi * 0.8)), 0);
    expect(RaftWind.efficiency(0), 1);
    expect(RaftWind.efficiency(1), 1);
    expect(RaftWind.speed(0.3, 1), inInclusiveRange(2.6, 3.4));
    expect(RaftWind.speed(1, 1), 7);
    double go(Vector3 to) {
      final b = _body();
      for (var i = 0; i < 100; i++) {
        b.advance(0.2, l, RaftDrive(hoisted: true, wind: 0.3, windTo: to));
      }
      return b.speed;
    }

    expect(go(Vector3(0, 0, 1)), greaterThan(2.3));
    expect(go(Vector3(0, 0, -1)), closeTo(0, 1e-9));
  });

  test('encalla en la orilla y sale remando hacia atrás', () {
    // El fondo sube hacia +z: a 10 u toca.
    final b = _body(floor: (d) => _r - 1 + math.max(0, d.z * _r) * 0.1);
    for (var i = 0; i < 100; i++) {
      b.advance(0.2, l, const RaftDrive(row: 1));
    }
    expect(b.radial.z * _r, lessThan(9));
    expect(b.speed.abs(), lessThan(0.4));
    final stuck = b.radial.z;
    for (var i = 0; i < 30; i++) {
      b.advance(0.2, l, const RaftDrive(row: -1));
    }
    expect((stuck - b.radial.z) * _r, greaterThan(3));
  });

  test('con poca agua y fondo parejo, una ola no la traba', () {
    // Hondura media 0,2 (menos que el calado): roza todo el tiempo.
    final b = _body(
      floor: (_) => _r - 0.2,
      water: (d) => _r + 0.08 * math.sin(d.z * _r * 2),
    );
    for (var i = 0; i < 50; i++) {
      b.advance(0.2, l, const RaftDrive(row: 1));
    }
    expect(b.radial.z * _r, greaterThan(12));
  });

  test('el marco va y vuelve', () {
    final b = _body()
      ..pitch = 0.1
      ..roll = -0.05;
    b.advance(1 / 60, l, const RaftDrive(row: 1));
    final f = b.frame(l);
    final c = _body()..setFrame(l, f.center, f.up, f.east);
    final g = c.frame(l);
    expect((f.center - g.center).length, lessThan(1e-3));
    expect((f.up - g.up).length, lessThan(1e-3));
    expect((f.east - g.east).length, lessThan(1e-3));
  });

  group('armarla', () {
    final logs = _raft(3, 1);
    PieceDef def(String t) => Pieces.of(t)!;
    test('los troncos van pegados y lo demás encima', () {
      expect(
        RaftRules.placeProblem(logs, def(Pieces.balsaTroncos), 2.45, 0.35),
        isNull,
      );
      expect(
        RaftRules.placeProblem(logs, def(Pieces.balsaTroncos), 3.85, 0.35),
        RaftRules.apart,
      );
      expect(RaftRules.placeProblem(logs, def(Pieces.cofre), 1, 0.3), isNull);
      expect(
        RaftRules.placeProblem(logs, def(Pieces.cofre), 1, 2),
        RaftRules.offDeck,
      );
    });
    test('no pasa del tope de peso', () {
      final heavy = [
        ..._raft(1, 1),
        for (var i = 0; i < 6; i++) _at(Pieces.pared, 0.3, 0.3),
      ];
      expect(
        RaftRules.placeProblem(heavy, def(Pieces.pared), 0.3, 0.3),
        RaftRules.tooHeavy,
      );
      expect(RaftRules.layout(heavy)!.load, 1);
    });
    test('no se parte ni deja cosas en el aire', () {
      expect(RaftRules.removeProblem(logs, logs[1]), RaftRules.splits);
      expect(RaftRules.removeProblem(logs, logs[2]), isNull);
      final chest = _at(Pieces.cofre, 1.7, 0.3);
      expect(
        RaftRules.removeProblem([...logs, chest], logs[2]),
        RaftRules.holds,
      );
    });
  });
}
