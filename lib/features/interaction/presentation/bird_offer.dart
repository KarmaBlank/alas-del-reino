import '../../mount/domain/ride.dart';
import '../../world/presentation/world_game.dart';
import '../domain/interact_target.dart';

/// El ave como objetivo único de la E (`recursos.md` §5.1): solo si es el
/// objetivo bajo el punto de mira, la E la monta (a ≤ [Ride.mountGap] de
/// su cuerpo y esperando) o la llama (`mount.md` §15.7).
/// Salvaje, la E le da las bayas con [feed] (`mount.md` §16);
/// descansando, no está.
Iterable<InteractOffer> birdOffers(
  WorldGame game, {
  bool Function()? feed,
}) sync* {
  final r = game.localState;
  if (r.mounted || r.mounting) return;
  final bird = r.bird;
  final size = bird.genome.size;
  if (r.status == BirdStatus.resting) return;
  if (r.status == BirdStatus.wild) {
    if (feed == null) return;
    yield InteractOffer(
      key: 'ave',
      point: bird.body.position.clone(),
      radius: 0.45 * size,
      reach: Ride.tameReach + bird.genome.groundOffset,
      label: 'E  Dar ${Ride.tameBerries} bayas',
      name: 'Ave salvaje',
      act: feed,
    );
    return;
  }
  // El juego ya publica «se puede montar» (`mount.md` §5) cada cuadro.
  final canMount = game.marks.value.mountPrompt != null;
  yield InteractOffer(
    key: 'ave',
    point: bird.body.position.clone(),
    // Más o menos la silueta del ave posada (para el cono y el contorno).
    radius: 0.45 * size,
    // Llamarla sirve a cualquier distancia: siempre al alcance.
    reach: double.infinity,
    // Tímida (`mount.md` §15): recoger y accionar le ganan, salvo que la
    // mires de frente estando a su alcance de montar.
    shyNear: Ride.mountReach(bird.genome) + bird.genome.groundOffset,
    label: canMount ? 'E  Montar' : 'E  Llamar al ave',
    name: 'Ave',
    // Es el objetivo bajo el punto de mira: la E va a ella (montarla al
    // lado, llamarla de lejos; `mount.md` §15.7).
    act: () {
      game.interact(aimed: true);
      return true;
    },
  );
}
