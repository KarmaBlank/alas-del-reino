import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/raft/domain/raft_rules.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La balsa en la obra (`balsa_y_viento.md` §2): nace, crece y se va.
void main() {
  late BuildState state;
  late BuildAuthority host;

  List<Map<String, Object?>> ask(Map<String, Object?> r) {
    final out = host.handle({...r, 'j': '1'}, 0);
    out.forEach(state.apply);
    return out;
  }

  Map<String, Object?> put(String id, double x, double z, {double h = 0}) => {
        'k': 'construir',
        'o': id,
        'x': x,
        'z': z,
        'h': h,
        'g': 0.0,
        'inv': Pieces.of(id)!.cost,
        'cofres': <String, Object?>{},
      };

  final fb = {
    'c': [0.0, 12500.0, 0.0],
    'u': [0.0, 1.0, 0.0],
    'balsa': true,
  };

  setUp(() {
    state = BuildState()..supportGround = (_) => (x, z) => 0;
    host = BuildAuthority(state);
  });

  test('el primer tronco funda la balsa; otra pieza no puede', () {
    expect(ask({...put(Pieces.pared, 0, 0), 'fb': fb}), isEmpty);
    expect(
        ask({
          ...put(Pieces.balsaTroncos, 0.35, 0.35),
          'fb': {...fb}..remove('balsa'),
        }),
        isEmpty);
    expect(ask({...put(Pieces.balsaTroncos, 0.35, 0.35), 'fb': fb}), isNotEmpty);
    final b = state.bases.values.single;
    expect(RaftRules.isRaft(b.carrier), isTrue);
    expect(b.frame.afloat, isTrue);
    expect(state.piecesOf(b.id), hasLength(1));
  });

  test('crece pegada, guarda su marco y se va con el último tronco', () {
    ask({...put(Pieces.balsaTroncos, 0.35, 0.35), 'fb': fb});
    final id = state.bases.keys.single;
    expect(ask({...put(Pieces.balsaTroncos, 1.05, 0.35), 'b': id}), isNotEmpty);
    expect(ask({...put(Pieces.balsaTroncos, 3.15, 0.35), 'b': id}), isEmpty);
    expect(ask({...put(Pieces.espadilla, 0.2, 0.35, h: 0.07), 'b': id}),
        isNotEmpty);
    state.bases[id]!.frame
        .moveTo(Vector3(12500, 0, 0), Vector3(1, 0, 0), Vector3(0, 0, 1));

    final back = BuildState()..loadJson(state.toJson());
    final b = back.bases[id]!;
    expect(b.frame.afloat, isTrue);
    expect(b.center.x, closeTo(12500, 1e-2));
    expect(b.frame.east.z, closeTo(1, 1e-3));
    expect(back.piecesOf(id), hasLength(3));

    for (final p in state.piecesOf(id).toList().reversed) {
      expect(state.removalProblem(p.id), isNull, reason: p.type);
      ask({'k': 'desarmar', 'i': p.id});
    }
    expect(state.bases, isEmpty);
  });

  test('en tierra no van las piezas de balsa', () {
    ask({
      ...put(Pieces.suelo, 0.35, 0.35),
      'fb': {...fb}..remove('balsa'),
    });
    final id = state.bases.keys.single;
    expect(state.placementProblem(id, Pieces.balsaTroncos, 1.05, 0.35, 0),
        RaftRules.needsWater);
    expect(state.placementProblem(id, Pieces.mastilVela, 0.35, 0.35, 0),
        isNotNull);
  });
}
