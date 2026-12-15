import 'package:alas_del_reino/features/farm/domain/craft_crew.dart';
import 'package:alas_del_reino/features/farm/domain/craft_trips.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const fire = {FarmJob.smelt};
  late CraftCrew crew;
  late List<Map<String, Object?>> sent;
  late List<StationJob> open;

  setUp(() {
    sent = [];
    open = [
      const StationJob(
          station: 9,
          kind: CraftStation.kiln,
          label: 'Lingote de hierro',
          keep: 20,
          have: 12),
    ];
    crew = CraftCrew()
      ..jobs = ((b) => b == 1 ? open : const [])
      ..request = sent.add
      ..chests = ((b) => b == 1 ? [4, 5] : const []);
  });

  // Las criaturas de esta prueba son de fuego: su llama va con el pedido
  // (`progresion_y_automatizacion.md` §4.5).
  Map<String, Object?> att(String who, bool on) =>
      CraftTrips.attend(9, who, on, fire: who.startsWith('c:'));

  test('cofre → estación (atiende) → producto al cofre donde quedó', () {
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), 4);
    expect(sent, isEmpty);
    expect(crew.arrive('c:1'), isTrue);
    expect(sent, [att('c:1', true)]);
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), 9);
    expect(crew.tripOf('c:1')!.label, 'Lila · Lingote de hierro · 12/20');
    crew.done(9, 5);
    expect(sent.last, att('c:1', false));
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), 5);
    expect(crew.arrive('c:1'), isTrue);
    expect(crew.tripOf('c:1'), isNull);
  });

  test('sin estación que sepa usar, o sin cola, hace lo de la huerta', () {
    expect(crew.target('c:2', 'Bo', 2, 1, {FarmJob.weave}, mine: true),
        isNull);
    expect(crew.target('c:2', 'Bo', 2, 3, fire, mine: true), isNull);
    expect(crew.arrive('c:2'), isFalse);
  });

  test('vuelve a mirar la cola cada 2 s, no cada cuadro', () {
    open = [];
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), isNull);
    open = [
      const StationJob(station: 9, kind: CraftStation.kiln, label: 'L'),
    ];
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), isNull);
    crew.tick(CraftTrips.rethink);
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), 4);
  });

  test('la de otra PC camina igual pero no manda est_atender', () {
    crew.target('h:3', 'Ilse', 3, 1, fire, mine: false);
    crew.arrive('h:3');
    expect(crew.tripOf('h:3')!.leg, CraftLeg.work);
    expect(sent, isEmpty);
  });

  test('si nadie pide su meta en 30 s, suelta la estación', () {
    crew.target('c:1', 'Lila', 1, 1, fire, mine: true);
    crew.arrive('c:1');
    crew.tick(CraftCrew.drop + 1);
    expect(crew.tripOf('c:1'), isNull);
    expect(sent.last, att('c:1', false));
  });

  test('cambiar de tarea suelta el viaje', () {
    crew.target('c:1', 'Lila', 1, 1, fire, mine: true);
    crew.arrive('c:1');
    expect(crew.target('c:1', 'Lila', 1, 1, {FarmJob.water}, mine: true),
        isNull);
    expect(sent.last, att('c:1', false));
  });

  test('sin cofres va directo a la estación y ya atiende', () {
    crew.chests = (_) => const [];
    expect(crew.target('c:1', 'Lila', 1, 1, fire, mine: true), 9);
    expect(sent, [att('c:1', true)]);
  });

  test('las que no pasean atienden sin moverse, y sueltan al irse', () {
    crew.syncRemote([(who: 'c:7', seed: 7, base: 1, jobs: fire)]);
    expect(sent, [att('c:7', true)]);
    expect(crew.remote, {'c:7': 9});
    // Otra vez lo mismo: no repite.
    crew.syncRemote([(who: 'c:7', seed: 7, base: 1, jobs: fire)]);
    expect(sent.length, 1);
    crew.syncRemote(const []);
    expect(sent.last, att('c:7', false));
    expect(crew.remote, isEmpty);
  });

  test('clear suelta todo', () {
    crew.target('c:1', 'Lila', 1, 1, fire, mine: true);
    crew.arrive('c:1');
    crew.syncRemote([(who: 'c:7', seed: 7, base: 1, jobs: fire)]);
    sent.clear();
    crew.clear();
    expect(sent, unorderedEquals([att('c:1', false), att('c:7', false)]));
  });
}
