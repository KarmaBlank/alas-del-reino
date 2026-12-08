import 'dart:io';
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import 'impostor_baker.dart';
import 'plant_generator.dart';

/// Versión del horneado (`impostor_baker.dart`). Súbela si cambia cómo se
/// pinta una vista (rasterizador, recorte, relleno de huecos, formato):
/// un cambio de las mallas ya cambia la huella sola.
const impostorBakerVersion = 1;

/// Caché en disco de los impostores (`scenery_v2.md` §5 y §19): hornear
/// cuesta ~1 s en cada carga; leerlo, unos pocos ms. La clave es una
/// huella de las mallas de cerca de los árboles (forma, color y recorte)
/// más el tamaño de vista y [impostorBakerVersion]: si cambia el árbol,
/// cambia el archivo, nunca se ve un impostor viejo.
///
/// Sin disco (o con un archivo roto) hornea igual, sin avisar.
ImpostorAtlas bakeImpostorsCached(List<PlantVariant> trees,
    {int frame = 64, Directory? dir}) {
  final file = _file(dir, impostorFingerprint(trees, frame));
  try {
    if (file != null && file.existsSync()) {
      final atlas = decodeImpostorAtlas(file.readAsBytesSync());
      if (atlas != null) return atlas;
    }
  } catch (_) {
    // Caché rota: se vuelve a hornear.
  }
  final atlas = bakeImpostors(trees, frame: frame);
  try {
    file?.parent.createSync(recursive: true);
    // Primero a un temporal: dos cargas a la vez nunca dejan uno a medias.
    final tmp = File('${file!.path}.$pid.tmp')
      ..writeAsBytesSync(encodeImpostorAtlas(atlas));
    tmp.renameSync(file.path);
  } catch (_) {
    // Sin caché no pasa nada.
  }
  return atlas;
}

File? _file(Directory? dir, int hash) {
  try {
    final base = dir?.path ?? '${Directory.systemTemp.path}'
        '${Platform.pathSeparator}alas_impostores';
    return File('$base${Platform.pathSeparator}'
        'i${hash.toRadixString(16)}_v$impostorBakerVersion.bin');
  } catch (_) {
    return null;
  }
}

/// Huella (FNV-1a de 64 bits, recortada a 53 para la web) de lo que
/// define cada impostor: posiciones, normales, colores y uv de la malla de
/// cerca de cada árbol, en orden, más el tamaño de vista.
int impostorFingerprint(List<PlantVariant> trees, int frame) {
  var h = 0xcbf29ce484222325;
  const prime = 0x100000001b3;
  void eat(int x) {
    h ^= x & 0xffffffff;
    h = (h * prime) & 0x7fffffffffffffff;
  }

  eat(frame);
  eat(trees.length);
  for (final t in trees) {
    final m = t.lod0;
    for (final list in [m.positions, m.normals, m.colors, m.uvs]) {
      eat(list.length);
      final bits = Uint32List.view(list.buffer, list.offsetInBytes, list.length);
      for (final b in bits) {
        eat(b);
      }
    }
    eat(m.indices.length);
  }
  return h & 0x1fffffffffffff;
}

const _magic = 0x494d5031; // «IMP1»

/// El atlas en bytes: cabecera, cuadros y las dos imágenes.
Uint8List encodeImpostorAtlas(ImpostorAtlas a) {
  final head = ByteData(20 + a.tiles.length * 24);
  head
    ..setUint32(0, _magic)
    ..setUint32(4, a.width)
    ..setUint32(8, a.height)
    ..setUint32(12, a.frame)
    ..setUint32(16, a.tiles.length);
  var o = 20;
  for (final t in a.tiles) {
    head
      ..setInt32(o, t.x)
      ..setInt32(o + 4, t.y)
      ..setFloat32(o + 8, t.center.x)
      ..setFloat32(o + 12, t.center.y)
      ..setFloat32(o + 16, t.center.z)
      ..setFloat32(o + 20, t.radius);
    o += 24;
  }
  return (BytesBuilder(copy: false)
        ..add(head.buffer.asUint8List())
        ..add(a.color)
        ..add(a.normal))
      .takeBytes();
}

/// Lo contrario de [encodeImpostorAtlas]; null si no cuadra.
ImpostorAtlas? decodeImpostorAtlas(Uint8List bytes) {
  if (bytes.length < 20) return null;
  final d = ByteData.sublistView(bytes);
  if (d.getUint32(0) != _magic) return null;
  final w = d.getUint32(4), h = d.getUint32(8), frame = d.getUint32(12);
  final n = d.getUint32(16);
  final image = w * h * 4;
  final start = 20 + n * 24;
  if (bytes.length != start + 2 * image) return null;
  final tiles = <({int x, int y, Vector3 center, double radius})>[];
  var o = 20;
  for (var k = 0; k < n; k++) {
    tiles.add((
      x: d.getInt32(o),
      y: d.getInt32(o + 4),
      center: Vector3(d.getFloat32(o + 8), d.getFloat32(o + 12),
          d.getFloat32(o + 16)),
      radius: d.getFloat32(o + 20),
    ));
    o += 24;
  }
  return ImpostorAtlas(
    w,
    h,
    frame,
    Uint8List.fromList(bytes.sublist(start, start + image)),
    Uint8List.fromList(bytes.sublist(start + image)),
    tiles,
  );
}
