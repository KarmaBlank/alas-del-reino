import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/farm/domain/craft_trips.dart';
import 'package:alas_del_reino/features/farm/domain/farm_hands.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('quién sabe usar cada estación (§9.7)', () {
    test('criaturas por elemento y tamaño', () {
      Set<CraftStation> st(List<CreatureElement> e, double size) =>
          HelperJobs.stations(HelperJobs.of(
              elements: e,
              mount: MountKind.none,
              aquatic: false,
              size: size));
      expect(st([CreatureElement.fire], 0.3), {CraftStation.kiln});
      // Grande: además leña (`progresion_y_automatizacion.md` §4.5).
      expect(st([CreatureElement.fire], 0.9),
          {
            CraftStation.kiln,
            CraftStation.anvil,
            CraftStation.woodpile,
            CraftStation.haul,
          });
      expect(st([CreatureElement.plant], 0.3),
          {CraftStation.bench, CraftStation.loom});
      expect(st([CreatureElement.wind], 0.3),
          {CraftStation.loom, CraftStation.haul});
      expect(st([CreatureElement.stone], 0.3),
          {CraftStation.anvil, CraftStation.woodpile});
      expect(st([CreatureElement.water], 0.3), isEmpty);
    });

    test('gente por oficio; sin oficio es de campo', () {
      expect(HelperJobs.stations(HelperJobs.trade(HandTrade.herreria)),
          {CraftStation.kiln, CraftStation.anvil});
      expect(HelperJobs.stations(HelperJobs.trade(HandTrade.campo)),
          {CraftStation.woodpile, CraftStation.haul});
      final h = FarmHand(
          id: 1, name: 'Ilse', tint: 0, base: 2, from: 'v', who: 'a',
          trade: HandTrade.tejido);
      final back = FarmHand.fromJson(h.toJson())!;
      expect(back.trade, HandTrade.tejido);
      expect(back.skills, {FarmJob.weave});
      final old = FarmHand.fromJson({'i': 3, 'n': 'Bo'})!;
      expect(old.trade, HandTrade.campo);
      expect(HelperJobs.cycle(back.skills),
          [HelperTask.all, 'weave', HelperTask.rest]);
      expect(HelperJobs.label('smelt'), 'Fundir');
    });
  });

  group('un viaje de fabricar', () {
    StationJob job(int id, CraftStation k,
            {Set<String> at = const {}, bool missing = false}) =>
        StationJob(
            station: id, kind: k, label: 'L$id', attending: at, missing: missing);

    test('elige una estación que sabe usar, sin materiales no va', () {
      final jobs = [
        job(1, CraftStation.loom),
        job(2, CraftStation.kiln, missing: true),
        job(3, CraftStation.kiln),
      ];
      expect(CraftTrips.pick(jobs, {CraftStation.kiln}, 'c:1', 0)?.station, 3);
      expect(CraftTrips.pick(jobs, {CraftStation.anvil}, 'c:1', 0), isNull);
    });

    test('primero la que nadie atiende; tope 2 ayudantes; sigue en la suya',
        () {
      final jobs = [
        job(1, CraftStation.kiln, at: {'c:9'}),
        job(2, CraftStation.kiln),
      ];
      expect(CraftTrips.pick(jobs, {CraftStation.kiln}, 'h:1', 0)?.station, 2);
      final full = [job(1, CraftStation.kiln, at: {'c:9', 'h:4', 'yo'})];
      expect(CraftTrips.pick(full, {CraftStation.kiln}, 'h:1', 0), isNull);
      expect(CraftTrips.pick(full, {CraftStation.kiln}, 'h:4', 0)?.station, 1);
      // Un viajero atendiendo no ocupa el lugar de una ayudante.
      final one = [job(1, CraftStation.kiln, at: {'yo', 'c:9'})];
      expect(CraftTrips.pick(one, {CraftStation.kiln}, 'h:1', 0)?.station, 1);
    });

    test('a igualdad, la semilla reparte', () {
      final jobs = [job(1, CraftStation.kiln), job(2, CraftStation.kiln)];
      final got = {
        for (var s = 0; s < 2; s++)
          CraftTrips.pick(jobs, {CraftStation.kiln}, 'c:$s', s)!.station,
      };
      expect(got, {1, 2});
    });

    test('cofre, estación, producto al cofre', () {
      final t = CraftTrip(
          helper: 'c:7',
          base: 2,
          station: 9,
          kind: CraftStation.anvil,
          label: 'Clavos',
          chest: 5);
      expect(t.carrying, isFalse);
      expect(t.attending, isFalse);
      expect(CraftTrips.arrive(t), isFalse);
      expect(t.leg, CraftLeg.work);
      expect(t.attending, isTrue);
      expect(t.carrying, isTrue);
      expect(CraftTrips.arrive(t, dt: 5), isFalse);
      CraftTrips.done(t, 11);
      expect(t.leg, CraftLeg.deliver);
      expect(t.chest, 11);
      expect(t.attending, isFalse);
      expect(CraftTrips.arrive(t), isTrue);
    });

    test('se cansa del turno y vuelve a empezar', () {
      final t = CraftTrip(
          helper: 'c:7', base: 2, station: 9, kind: CraftStation.kiln, label: '')
        ..leg = CraftLeg.work;
      expect(CraftTrips.arrive(t, dt: CraftTrips.shift - 1), isFalse);
      expect(CraftTrips.arrive(t, dt: 1), isTrue);
      // Sin cofre adónde dejar, sigue.
      final u = CraftTrip(
          helper: 'c:7', base: 2, station: 9, kind: CraftStation.kiln, label: '')
        ..leg = CraftLeg.work;
      CraftTrips.done(u, null);
      expect(u.leg, CraftLeg.work);
    });

    test('se guarda y se lee igual (coop)', () {
      final t = CraftTrip(
          helper: 'h:3',
          base: 2,
          station: 9,
          kind: CraftStation.loom,
          label: 'Tela',
          chest: 5)
        ..leg = CraftLeg.work
        ..worked = 2.5;
      expect(CraftTrip.fromJson(t.toJson())!.toJson(), t.toJson());
    });

    test('pedido para atender y el cartelito', () {
      expect(CraftTrips.attend(9, 'c:7', true),
          {'k': 'est_atender', 'i': 9, 'w': 'c:7', 'on': true});
      expect(CraftTrips.label('Lila', 'Clavos'), 'Lila · Clavos');
      expect(CraftTrips.label('Ilse', 'Lingote de hierro', keep: 20, have: 12),
          'Ilse · Lingote de hierro · 12/20');
      expect(CraftTrips.label('Ilse', 'Lingote', keep: 20, have: 25),
          'Ilse · Lingote · 20/20');
    });
  });
}
