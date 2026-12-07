import '../../mount/domain/ride.dart';
import '../../world/presentation/world_game.dart';
import '../domain/interact_target.dart';

/// El ave como objetivo único de la E (`recursos.md` §5.1): si es el
/// objetivo, la E la monta (si está al lado y esperando) o la llama.
Iterable<InteractOffer> birdOffers(WorldGame game) sync* {
  final r = game.localState;
  if (r.mounted || r.mounting) return;
  final bird = r.bird;
  final size = bird.genome.size;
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
    act: () {
      game.interact();
      return true;
    },
  );
}
