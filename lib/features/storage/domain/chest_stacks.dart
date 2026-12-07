/// Un cofre colocado, con lo que hace falta para apilar
/// (`inventario.md` §7): posición en la base, altura de su base y giro.
typedef PlacedChest = ({int id, double x, double z, double h, double yaw});

/// Dónde queda un cofre nuevo apilado sobre otro.
typedef StackSnap = ({double x, double z, double h, double yaw, int below});

/// Apilar cofres (`inventario.md` §7). Dart puro: la construcción lo
/// llama al colocar y la UI al abrir una pila.
abstract final class ChestStacks {
  /// Hasta cuántos de alto.
  static const maxHeight = 4;

  /// Dos cofres están en la misma columna si sus centros están a menos
  /// de esto (× el radio del cofre).
  static const sameColumn = 0.6;

  /// Agarre: apuntar a menos de esto (× el radio) de una columna apila.
  static const grab = 1.4;

  /// Las columnas de [chests]: cada una de abajo arriba. Las columnas
  /// salen en el orden del primer cofre de cada una en [chests].
  static List<List<PlacedChest>> columns(
    List<PlacedChest> chests, {
    required double radius,
  }) {
    final cols = <List<PlacedChest>>[];
    final lim = radius * sameColumn;
    for (final c in chests) {
      List<PlacedChest>? home;
      for (final col in cols) {
        final b = col.first;
        if ((b.x - c.x).abs() < lim && (b.z - c.z).abs() < lim) {
          home = col;
          break;
        }
      }
      if (home == null) {
        cols.add([c]);
      } else {
        home.add(c);
      }
    }
    for (final col in cols) {
      col.sort((a, b) {
        final d = a.h.compareTo(b.h);
        return d != 0 ? d : a.id.compareTo(b.id);
      });
    }
    return cols;
  }

  /// La columna donde está el cofre [id] (de abajo arriba), o solo él.
  static List<PlacedChest> columnOf(
    int id,
    List<PlacedChest> chests, {
    required double radius,
  }) {
    for (final col in columns(chests, radius: radius)) {
      if (col.any((c) => c.id == id)) return col;
    }
    return const [];
  }

  /// Si colocar un cofre apuntando a ([x], [z]) lo apila: misma posición
  /// y giro que la columna más cercana, sobre su tapa. null si no hay
  /// columna a mano o ya está llena ([maxHeight]).
  static StackSnap? snap(
    List<PlacedChest> chests,
    double x,
    double z, {
    required double radius,
    required double height,
  }) {
    StackSnap? best;
    var bestD = double.infinity;
    for (final col in columns(chests, radius: radius)) {
      if (col.length >= maxHeight) continue;
      final top = col.last;
      final dx = top.x - x, dz = top.z - z;
      final d = dx * dx + dz * dz;
      final lim = radius * grab;
      if (d > lim * lim || d >= bestD) continue;
      bestD = d;
      best = (
        x: top.x,
        z: top.z,
        h: top.h + height,
        yaw: top.yaw,
        below: top.id,
      );
    }
    return best;
  }

  /// Si [id] tiene otro cofre encima (no se desarma: «Saca primero el de
  /// arriba»).
  static bool hasAbove(
    int id,
    List<PlacedChest> chests, {
    required double radius,
  }) {
    final col = columnOf(id, chests, radius: radius);
    return col.isNotEmpty && col.last.id != id;
  }
}
