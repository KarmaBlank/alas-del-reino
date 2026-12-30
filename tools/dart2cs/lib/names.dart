/// Nombres: de Dart (camelCase) a C# (PascalCase), sin choques.
library;

import 'package:analyzer/dart/element/element.dart';

const _keywords = {
  'abstract','as','base','bool','break','byte','case','catch','char','checked',
  'class','const','continue','decimal','default','delegate','do','double','else',
  'enum','event','explicit','extern','false','finally','fixed','float','for',
  'foreach','goto','if','implicit','in','int','interface','internal','is','lock',
  'long','namespace','new','null','object','operator','out','override','params',
  'private','protected','public','readonly','ref','return','sbyte','sealed',
  'short','sizeof','stackalloc','static','string','struct','switch','this',
  'throw','true','try','typeof','uint','ulong','unchecked','unsafe','ushort',
  'using','virtual','void','volatile','while','field',
};

String safe(String n) => _keywords.contains(n) ? '@$n' : n;

String pascal(String n) {
  if (n.isEmpty) return n;
  if (n.startsWith('_')) return n.length > 1 ? n : '_0';
  return n[0].toUpperCase() + n.substring(1);
}

String snakeToPascal(String n) => n
    .split(RegExp(r'[_\-.]'))
    .where((p) => p.isNotEmpty)
    .map((p) => p[0].toUpperCase() + p.substring(1))
    .join();

/// El Dart de base (`dart:ui` no: es la pantalla, y se escribe a mano).
bool coreLib(LibraryElement? l) => l != null && l.isInSdk && l.uri.toString() != 'dart:ui';

/// Lo de fuera que está escrito a mano en C#, y en qué espacio de nombres.
const known = {
  'package:flutter_scene/': 'Worldloom.Motor',
  'dart:ui': 'Worldloom.Interfaz',
  'package:flutter/': 'Worldloom.Interfaz',
  'package:material_ui/': 'Worldloom.Interfaz',
  'package:listen/': 'Worldloom.Interfaz',
  'package:characters/': 'Worldloom.Interfaz',
  'package:gamepads': 'Worldloom.Interfaz',
  'package:flutter_webrtc/': 'Worldloom.Interfaz',
  'package:webrtc_interface/': 'Worldloom.Interfaz',
};

String? knownSpace(LibraryElement? l) {
  if (l == null) return null;
  final u = l.uri.toString();
  for (final e in known.entries) {
    if (u.startsWith(e.key)) return e.value;
  }
  return null;
}

/// Dos nombres iguales en bibliotecas distintas: uno cambia.
const renamed = {
  'package:material_ui/src/material.dart#Material': 'MaterialSheet',
  'package:flutter/src/painting/gradient.dart#Gradient': 'PaintGradient',
};

/// Clases abstractas de Flutter que en C# son interfaces.
const handIfaces = {'Listenable', 'ValueListenable', 'TickerProvider'};

/// Nombres únicos de tipos para todo el programa.
class Names {
  final Map<Element, String> types = {};
  final Map<LibraryElement, String> libs = {};
  final Map<Element, String> spaces = {};
  final Set<String> _used = {
    'Task', 'IEnumerable', 'Func', 'Action', 'System', 'Godot', 'D',
    'Worldloom', 'Console', 'Object', 'String', 'Math', 'Exception',
  };

  /// Un tipo de fuera: guarda su nombre tal cual.
  void addKnown(Element e) {
    if (types.containsKey(e)) return;
    final l = e.library!;
    final n = renamed['${l.uri}#${e.name}'] ?? pascal(e.name ?? 'Anon');
    _used.add(n);
    types[e] = n;
    spaces[e] = knownSpace(l)!;
  }

  /// Las funciones sueltas de una biblioteca de fuera.
  void addKnownLib(LibraryElement l) {
    if (libs.containsKey(l)) return;
    var f = l.uri.pathSegments.last.replaceAll('.dart', '');
    if ('${l.uri}' == 'package:flutter_scene/src/geometry/primitives.dart') f = 'primitive_arrays';
    final n = '${snakeToPascal(f)}Lib';
    _used.add(n);
    libs[l] = n;
    spaces[l] = knownSpace(l)!;
  }

  void add(Element e, String space, String file) {
    var n = e.name ?? 'Anon';
    final private = n.startsWith('_');
    if (private) n = pascal(n.substring(1));
    if (_used.contains(n)) n = private ? '${snakeToPascal(file)}$n' : '${n}Of${snakeToPascal(file)}';
    while (_used.contains(n)) {
      n = '${n}2';
    }
    _used.add(n);
    types[e] = n;
    spaces[e] = space;
  }

  void addLib(LibraryElement l, String space, String file) {
    var n = '${snakeToPascal(file)}Lib';
    // Las formas del motor: se llaman igual desde los dos lados.
    if (snakeToPascal(file) == 'PrimitiveArrays') _used.remove(n);
    while (_used.contains(n)) {
      n = '${n}2';
    }
    _used.add(n);
    libs[l] = n;
    spaces[l] = space;
  }

  /// Un miembro no puede llamarse como su clase ni como Object.
  String member(Element e) {
    final n = e.lookupName?.replaceAll('=', '') ?? e.name ?? '';
    var p = pascal(n);
    final owner = e.enclosingElement;
    if (owner?.name == 'Icons') p = snakeToPascal(n);
    if (owner != null && types[owner] == p) p = '${p}Value';
    if (owner is LibraryElement && _used.contains(p)) p = '${p}Of';
    if (const {'D', 'System', 'Worldloom', 'Task'}.contains(p)) p = '${p}_';
    if (const {'Equals', 'GetType', 'ToString', 'GetHashCode', 'Finalize', 'MemberwiseClone', 'ReferenceEquals'}.contains(p) &&
        n != 'toString') {
      p = '${p}_';
    }
    return p;
  }
}
