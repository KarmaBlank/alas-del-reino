import 'package:vector_math/vector_math.dart';

import 'body/verlet_chain.dart';
import 'creature_family.dart';

/// Lo que las criaturas necesitan saber del mundo (`criaturas.md` §4.7).
/// Como `FlightWorld`: el cuerpo y el cerebro no conocen el ruido ni las
/// mallas. El planeta la implementa con un adaptador en `world/data/`.
abstract interface class CreatureWorld {
  /// El punto del suelo bajo [p] (el fondo, si hay agua).
  Vector3 groundPoint(Vector3 p);

  /// Suelo local bajo [p] (punto, normal, curvatura hasta [reach] u y
  /// altura del agua). El cuerpo lo refresca solo (§4.7.1).
  LocalGround localGround(Vector3 p, {double reach = 0.6});

  /// Hábitat en [p] (null: ninguna criatura vive ahí).
  Habitat? habitatAt(Vector3 p);
}
