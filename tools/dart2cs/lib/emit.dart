/// Traduce un archivo Dart ya resuelto a C#.
library;

import 'package:analyzer/dart/analysis/results.dart';
import 'package:analyzer/dart/ast/ast.dart';
import 'package:analyzer/dart/ast/token.dart';
import 'package:analyzer/dart/ast/visitor.dart';
import 'package:analyzer/dart/element/element.dart';
import 'package:analyzer/dart/element/nullability_suffix.dart';
import 'package:analyzer/dart/element/type.dart';

import 'names.dart';

/// Lo que se sabe de todo el programa antes de escribir.
class World {
  final Names names = Names();

  /// Miembros que alguien redefine (llevan `virtual`).
  final Set<Element> overridden = {};

  /// Clases que se escriben como `interface`.
  final Set<InterfaceElement> asInterface = {};

  /// Clases que redefinen `==`.
  final Set<InterfaceElement> equals = {};
  final Set<InterfaceElement> extended = {}, implemented = {};
  final Map<String, int> todo = {};

  /// Los nombres de carpeta (en C#, espacios de nombres).
  final Set<String> folders = {};
}

class _Local {
  _Local(this.e, this.name, this.from, this.to);
  final Element e;
  String name;
  final int from, to;
}

class Emitter {
  Emitter(this.w, this.unit, this.space);
  final World w;
  final ResolvedUnitResult unit;
  final String space;
  final StringBuffer out = StringBuffer();
  int _ind = 0, _tmp = 0;
  InterfaceElement? _cls;
  InstanceElement? _ext;
  final Map<Element, String> _locals = {};
  final List<List<String>> _guards = [];
  final List<Set<Element>> _loopCaptured = [];
  bool _lhs = false;

  Names get n => w.names;

  // ── Escritura ──────────────────────────────────────────────────────
  void line(String s) {
    if (s.isEmpty) {
      out.writeln();
      return;
    }
    for (final l in s.split('\n')) {
      out.writeln(l.isEmpty ? '' : '${'    ' * _ind}$l');
    }
  }

  void open([String s = '']) {
    if (s.isNotEmpty) line(s);
    line('{');
    _ind++;
  }

  void close([String s = '}']) {
    _ind--;
    line(s);
  }

  String todo(String what, AstNode node) {
    w.todo[what] = (w.todo[what] ?? 0) + 1;
    return 'D.Todo("$what")';
  }

  String tmp([String b = 't']) => '$b${++_tmp}_';

  void comments(AstNode node, {bool doc = false}) {
    if (doc && node is AnnotatedNode && node.documentationComment != null) {
      final ls = [
        for (final t in node.documentationComment!.tokens)
          for (final l in t.lexeme.split('\n'))
            l
                .replaceFirst(RegExp(r'^\s*(///|/\*\*|\*/|\*) ?'), '')
                .replaceAll('*/', '')
                .replaceAll('&', '&amp;')
                .replaceAll('<', '&lt;')
                .replaceAll('>', '&gt;'),
      ];
      if (ls.length == 1) {
        line('/// <summary>${ls.first}</summary>');
      } else {
        line('/// <summary>');
        for (final l in ls) {
          line('/// $l'.trimRight());
        }
        line('/// </summary>');
      }
      return;
    }
    Token? c = node.beginToken.precedingComments;
    while (c != null) {
      final s = c.lexeme;
      if (!s.startsWith('// ignore')) {
        line(s.startsWith('///') ? '//${s.substring(3)}' : s);
      }
      c = c.next;
    }
  }

  // ── Tipos ──────────────────────────────────────────────────────────
  static bool isCore(Element? e) => coreLib(e?.library);
  static const typedArrays = {
    'Float64List': 'double', 'Float32List': 'float', 'Int32List': 'int',
    'Uint32List': 'uint', 'Int64List': 'long', 'Uint64List': 'ulong',
    'Int16List': 'short', 'Uint16List': 'ushort', 'Int8List': 'sbyte',
    'Uint8List': 'byte', 'Uint8ClampedList': 'byte',
  };

  String? arrayOf(DartType? t) =>
      t is InterfaceType && isCore(t.element) ? typedArrays[t.element.name] : null;

  bool isNullable(DartType t) =>
      t.nullabilitySuffix == NullabilitySuffix.question;

  bool isValue(DartType? t) {
    if (t == null) return false;
    if (t is RecordType) return true;
    if (t is InterfaceType && isCore(t.element)) {
      return const {'int', 'double', 'num', 'bool'}.contains(t.element.name);
    }
    return false;
  }

  bool isInt(DartType? t) => t != null && t.isDartCoreInt;
  bool isDouble(DartType? t) =>
      t != null && (t.isDartCoreDouble || t.isDartCoreNum);
  bool isNum(DartType? t) => isInt(t) || isDouble(t);
  bool isStr(DartType? t) => t != null && t.isDartCoreString;
  bool isDyn(DartType? t) =>
      t == null || t is DynamicType || t is InvalidType || t.isDartCoreObject;

  String type(DartType? t, {bool ret = false}) {
    if (t == null) return 'object';
    final q = isNullable(t) && isValue(t) ? '?' : '';
    if (t is VoidType) return 'void';
    if (t is DynamicType || t is InvalidType) return 'object';
    if (t is NeverType) return ret ? 'void' : 'object';
    if (t is TypeParameterType) return safe(t.element.name!);
    if (t is RecordType) return '${record(t)}$q';
    if (t is FunctionType) return func(t);
    if (t is InterfaceType) {
      final e = t.element;
      // Un aviso de cualquier cosa: en C# los genéricos no se mezclan.
      if (e.name == 'ValueNotifier' && isDyn(t.typeArguments.first)) return 'global::Worldloom.Interfaz.ChangeNotifier';
      final a = [for (final x in t.typeArguments) typeArg(x)];
      final args = a.isEmpty ? '' : '<${a.join(', ')}>';
      if (isCore(e)) {
        final arr = typedArrays[e.name];
        if (arr != null) return '$arr[]';
        if (e.name == 'TypedData' || e.name == '_TypedIntList') return 'System.Array';
        if (e.name == 'StreamSubscription') return 'DartStreamSubscription';
        if (e.name == 'Iterator') return 'IEnumerator$args';
        if (e.name == 'ByteBuffer') return 'DartBuffer';
        switch (e.name) {
          case 'int':
            return 'long$q';
          case 'double' || 'num':
            return 'double$q';
          case 'bool':
            return 'bool$q';
          case 'String':
            return 'string';
          case 'Object' || 'Null':
            return 'object';
          case 'Function':
            return 'System.Delegate';
          case 'Type':
            return 'System.Type';
          case 'Iterable':
            return 'IEnumerable$args';
          case 'Exception':
            return 'System.Exception';
          case 'Future' || 'FutureOr':
            return t.typeArguments.single is VoidType ||
                    t.typeArguments.single.isDartCoreNull
                ? 'Task'
                : 'Task$args';
          case 'Enum':
            return 'DartEnum';
        }
        return '${dartName(e.name!)}$args';
      }
      return '${typeName(e)}$args';
    }
    return 'object';
  }

  static String dartName(String n) =>
      n.startsWith('_') ? n : (n.startsWith('Dart') ? n : 'Dart$n');

  String typeArg(DartType t) => t is VoidType ? 'object' : type(t);

  String typeName(Element e) {
    final s = n.types[e];
    if (s == null) return pascal(e.name ?? 'Anon');
    if (w.folders.contains(s) && n.spaces[e] != space) _aliases.add('$s = global::${n.spaces[e]}.$s');
    // Un miembro de la clase con el nombre del tipo lo taparía.
    final c = _cls;
    if (c != null && !identical(c, e) && _memberNames(c).contains(s)) {
      return 'global::${n.spaces[e]}.$s';
    }
    return s;
  }

  final Map<InterfaceElement, Set<String>> _names = {};
  Set<String> _memberNames(InterfaceElement c) => _names[c] ??= {
        for (final i in [c, for (final s in c.allSupertypes) s.element])
          if (!isCore(i)) ...[
            for (final m in i.methods) n.member(m),
            for (final m in i.getters) n.member(m),
            for (final m in i.fields) n.member(m),
          ],
      };

  List<RecordTypeNamedField> sortedNamed(RecordType t) =>
      [...t.namedFields]..sort((a, b) => a.name.compareTo(b.name));

  String record(RecordType t) {
    final fs = [
      for (final f in t.positionalFields) typeArg(f.type),
      for (final f in sortedNamed(t)) '${typeArg(f.type)} ${pascal(f.name)}',
    ];
    if (fs.isEmpty) return 'System.ValueTuple';
    if (fs.length == 1) return 'System.ValueTuple<${fs.single.split(' ').first}>';
    return '(${fs.join(', ')})';
  }

  List<FormalParameterElement> order(List<FormalParameterElement> ps) => [
        for (final p in ps) if (p.isRequiredPositional) p,
        for (final p in ps) if (p.isRequiredNamed) p,
        for (final p in ps) if (p.isOptionalPositional) p,
        for (final p in ps) if (p.isOptionalNamed) p,
      ];

  /// En los tipos de función los nombrados van por orden alfabético.
  List<FormalParameterElement> funcOrder(FunctionType t) => [
        for (final p in t.formalParameters) if (p.isPositional) p,
        ...([for (final p in t.formalParameters) if (p.isNamed) p]
          ..sort((a, b) => a.name!.compareTo(b.name!))),
      ];

  String func(FunctionType t) {
    final ps = [for (final p in funcOrder(t)) typeArg(p.type)];
    final r = t.returnType;
    if (r is VoidType || r is NeverType) {
      return ps.isEmpty ? 'System.Action' : 'System.Action<${ps.join(', ')}>';
    }
    return 'System.Func<${[...ps, typeArg(r)].join(', ')}>';
  }

  String typeParams(TypeParameterList? l) => l == null
      ? ''
      : '<${[for (final p in l.typeParameters) safe(p.name.lexeme)].join(', ')}>';

  String constraints(TypeParameterList? l) {
    if (l == null) return '';
    final s = StringBuffer();
    for (final p in l.typeParameters) {
      final b = p.bound?.type;
      if (b != null && !isDyn(b) && !isValue(b)) {
        s.write(' where ${safe(p.name.lexeme)} : ${type(b)}');
      }
    }
    return s.toString();
  }

  // ── Locales con nombre único ───────────────────────────────────────
  void collect(AstNode root, {Set<String> taken = const {}}) {
    final found = <_Local>[];
    root.accept(_LocalFinder(found));
    found.sort((a, b) => a.from != b.from ? a.from - b.from : a.to - b.to);
    final done = <_Local>[];
    for (final l in found) {
      var name = safe(l.name), k = 2;
      bool clash(String s) =>
          taken.contains(s) ||
          done.any((d) => d.name == s && d.from < l.to && l.from < d.to);
      while (clash(name)) {
        name = '${l.name}$k';
        k++;
      }
      l.name = name;
      done.add(l);
      _locals[l.e] = name;
    }
  }

  String local(Element e) => _locals[e] ?? safe(e.name ?? '_');

  // ── Archivo ────────────────────────────────────────────────────────
  String run() {
    final lib = unit.libraryElement;
    line('// Traducido de ${unit.path.replaceAll('\\', '/').split(RegExp(r'/lib/|/(?=test/)')).last}.');
    line('#nullable disable');
    line('namespace $space;');
    final mark = out.length;
    line('');
    final top = <CompilationUnitMember>[];
    for (final d in unit.unit.declarations) {
      switch (d) {
        case ClassDeclaration():
          classDecl(d);
        case EnumDeclaration():
          enumDecl(d);
        case MixinDeclaration():
          line('// ${todo('mixin', d)}');
        case ExtensionDeclaration():
          extensionDecl(d);
        case TypeAlias():
          break;
        default:
          top.add(d);
      }
    }
    if (top.isNotEmpty) {
      open('public static partial class ${n.libs[lib]}');
      final vars = <VariableDeclaration>[];
      for (final d in top) {
        if (d is TopLevelVariableDeclaration) {
          for (final v in d.variables.variables) {
            vars.add(v);
          }
        }
      }
      for (final v in _sorted(vars)) {
        comments(v.parent!.parent!, doc: true);
        fieldVar(v, isStatic: true);
      }
      for (final d in top) {
        if (d is FunctionDeclaration) {
          line('');
          comments(d, doc: true);
          function(d);
        }
      }
      close();
    }
    // Un tipo que se llama como una carpeta: el alias gana a la carpeta.
    if (_aliases.isEmpty) return out.toString();
    final all = out.toString();
    return '${all.substring(0, mark)}${[for (final a in _aliases.toList()..sort()) 'using $a;\n'].join()}${all.substring(mark)}';
  }

  final Set<String> _aliases = {};

  /// Las funciones fijas que conviven con [v] (su clase o su archivo).
  final Map<AstNode, Map<Element, AstNode>> _peersOf = {};
  Map<Element, AstNode> _peers(VariableDeclaration v) {
    final home = v.thisOrAncestorOfType<CompilationUnit>()!;
    return _peersOf[home] ??= {
      for (final d in home.declarations) ...{
        if (d is FunctionDeclaration && d.declaredFragment != null) d.declaredFragment!.element: d.functionExpression,
        if (d is ClassDeclaration)
          for (final m in d.body.members)
            if (m is MethodDeclaration && m.isStatic && m.declaredFragment != null) m.declaredFragment!.element: m.body,
      },
    };
  }

  /// Los estáticos en el orden en que se necesitan.
  List<VariableDeclaration> _sorted(List<VariableDeclaration> vs) {
    final by = {for (final v in vs) v.declaredFragment!.element: v};
    final outL = <VariableDeclaration>[], seen = <VariableDeclaration>{};
    void visit(VariableDeclaration v) {
      if (!seen.add(v)) return;
      // También lo que usan las funciones de la misma clase que llama.
      final went = <AstNode>{};
      void look(AstNode? n) => n?.accept(_Refs((e) {
            final p = e is PropertyAccessorElement ? e.variable : e;
            final d = by[p];
            if (d != null) visit(d);
            final f = vs.isEmpty ? null : _peers(vs.first)[e.baseElement];
            if (f != null && went.add(f)) look(f);
          }));
      look(v.initializer);
      outL.add(v);
    }

    vs.forEach(visit);
    return outL;
  }

  void function(FunctionDeclaration d) {
    _locals.clear();
    collect(d.functionExpression);
    final e = d.declaredFragment!.element;
    if (d.isGetter) {
      accessor(e as GetterElement, d.functionExpression.body, 'public static');
      return;
    }
    if (d.isSetter) {
      line('public static void Set${pascal(d.name.lexeme)}${params(d.functionExpression.parameters!)}');
      body(d.functionExpression.body, null, e.returnType);
      return;
    }
    signature(
      'public static${asyncMod(d.functionExpression.body)} ${type(e.returnType, ret: true)} ${n.member(e)}',
      d.functionExpression.typeParameters,
      d.functionExpression.parameters!,
      d.functionExpression.body,
      e.returnType,
    );
  }

  String asyncMod(FunctionBody b) => b.isAsynchronous ? ' async' : '';

  /// Los parámetros con valor por defecto que no es constante de C#.
  Map<Element, String> _defaults = {};

  String params(FormalParameterList l, {bool explicitDefaults = true}) {
    _defaults = {};
    final els = [
      for (final p in l.parameters) p.declaredFragment!.element,
    ];
    final ps = [
      for (final p in order(els))
        param(p, l.parameters[els.indexOf(p)]),
    ];
    return '(${ps.join(', ')})';
  }

  String param(FormalParameterElement p, FormalParameter node) {
    final t = p.type;
    var ts = type(t);
    final name = local(p);
    if (p.isRequired) return '$ts $name';
    DartType? superDef;
    var def = node.defaultClause?.value;
    String? code;
    if (def != null) {
      code = constant(def, t);
    } else if (p is SuperFormalParameterElement &&
        p.superConstructorParameter?.hasDefaultValue == true) {
      superDef = p.superConstructorParameter!.type;
      final c = p.superConstructorParameter!.constantInitializer;
      code = c == null ? null : constant(c, superDef);
      def = c;
    }
    if (def == null) return '$ts $name = ${isValue(t) || t is TypeParameterType ? 'default' : 'null'}';
    if (code != null) return '$ts $name = $code';
    // No cabe como constante: entra vacío y se completa adentro.
    if (isValue(t) && !isNullable(t)) {
      final from = '${name}OrDefault';
      _defaults[p] = '$ts $name = $from ?? ${expr(def, to: t)};';
      _argNames[p] = from;
      return '$ts? $from = null';
    }
    _defaults[p] = '$name ??= ${expr(def, to: t)};';
    return '$ts $name = null';
  }

  static final Map<Element, String> _argNames = {};

  String argName(FormalParameterElement p) {
    final b = p.baseElement;
    if (_argNames.containsKey(b)) return _argNames[b]!;
    // Aún no se escribió: decide igual que [param].
    if (b.isOptional && isValue(b.type) && !isNullable(b.type)) {
      final c = b.constantInitializer;
      if (c != null && constant(c, b.type) == null) {
        return '${safe(b.name!)}OrDefault';
      }
    }
    return safe(b.name!);
  }

  /// Un valor que C# acepta como constante (o null).
  String? constant(Expression e, DartType t) {
    if (e is NullLiteral) return 'null';
    if (!(isValue(t) || isStr(t)) || t is RecordType) return null;
    if (e is SimpleStringLiteral) return str(e.value);
    if (e is BooleanLiteral) return '${e.value}';
    final v = constNum(e);
    if (v == null) return null;
    return isDouble(t) ? dbl(v.toDouble()) : (v is int ? '$v' : null);
  }

  num? constNum(Expression e) {
    if (e is IntegerLiteral) return e.value;
    if (e is DoubleLiteral) return e.value;
    if (e is ParenthesizedExpression) return constNum(e.expression);
    if (e is PrefixExpression && e.operator.lexeme == '-') {
      final v = constNum(e.operand);
      return v == null ? null : -v;
    }
    if (e is BinaryExpression) {
      final a = constNum(e.leftOperand), b = constNum(e.rightOperand);
      if (a == null || b == null) return null;
      switch (e.operator.lexeme) {
        case '+': return a + b;
        case '-': return a - b;
        case '*': return a * b;
        case '/': return a / b;
        case '<<': return a is int && b is int ? a << b : null;
      }
      return null;
    }
    Element? el;
    if (e is Identifier) el = e.element;
    if (e is PropertyAccess) el = e.propertyName.element;
    if (el is PropertyAccessorElement) el = el.variable;
    if (el is VariableElement && el.isConst) {
      final v = el.computeConstantValue();
      return v?.toDoubleValue() ?? v?.toIntValue();
    }
    return null;
  }

  void signature(String head, TypeParameterList? tp, FormalParameterList ps,
      FunctionBody b, DartType ret, {bool iface = false, bool noWhere = false}) {
    final p = params(ps);
    line('$head${typeParams(tp)}$p${noWhere ? '' : constraints(tp)}${b is EmptyFunctionBody ? ';' : ''}');
    if (b is! EmptyFunctionBody) body(b, null, ret);
  }

  /// El cuerpo entre llaves; [pre] son líneas al empezar.
  void body(FunctionBody b, List<String>? pre, DartType ret) {
    final defs = _defaults.values.toList();
    _defaults = {};
    final oldRet = _ret, oldAsync = _async, oldGen = _gen;
    _async = b.isAsynchronous;
    _gen = b.isGenerator;
    _ret = b.isAsynchronous ? _futureArg(ret) : ret;
    open();
    for (final d in defs) {
      line(d);
    }
    pre?.forEach(line);
    if (b is ExpressionFunctionBody) {
      returnExpr(b.expression);
    } else if (b is BlockFunctionBody) {
      for (final s in b.block.statements) {
        stmt(s);
      }
      _tail(b.block);
    }
    close();
    _ret = oldRet;
    _async = oldAsync;
    _gen = oldGen;
  }

  void _tail(Block b) {
    Token? c = b.rightBracket.precedingComments;
    while (c != null) {
      line(c.lexeme);
      c = c.next;
    }
  }

  DartType? _ret;
  bool _async = false, _gen = false;

  DartType _futureArg(DartType t) =>
      t is InterfaceType && t.typeArguments.isNotEmpty ? t.typeArguments.first : t;

  bool get _voidRet =>
      _ret == null || _ret is VoidType || _ret is NeverType || _ret!.isDartCoreNull;

  void returnExpr(Expression e) {
    if (e is ThrowExpression) {
      line('throw ${thrown(e.expression)};');
    } else if (_voidRet) {
      exprStmt(e);
    } else if (_async && e.staticType is InterfaceType && (e.staticType as InterfaceType).isDartAsyncFuture) {
      line('return await ${expr(e)};');
    } else if (e is CascadeExpression) {
      final v = cascadeInto(e);
      line('return $v;');
    } else if (_hash) {
      line('return D.Hc(${expr(e)});');
    } else {
      line('return ${expr(e, to: _ret)};');
    }
  }

  // ── Clases ─────────────────────────────────────────────────────────
  Iterable<InterfaceType> _bases(InterfaceElement e) =>
      [...e.interfaces, ...e.mixins];

  void classDecl(ClassDeclaration d) {
    final e = d.declaredFragment!.element;
    _cls = e;
    _names.clear();
    line('');
    comments(d, doc: true);
    final iface = w.asInterface.contains(e);
    final bases = <String>[];
    final sup = e.supertype;
    final ticker = e.mixins.any((m) => m.element.name == 'SingleTickerProviderStateMixin');
    if (sup != null && !sup.isDartCoreObject) {
      bases.add(ticker ? type(sup).replaceFirst('State<', 'TickerState<') : type(sup));
    }
    for (final i in _bases(e)) {
      if (i.element.name == 'SingleTickerProviderStateMixin') continue;
      if (!isCore(i.element) && n.types[i.element] == null) continue;
      bases.add(type(i));
    }
    // Las clases (una) van antes que las interfaces.
    final static = d.abstractKeyword != null && d.finalKeyword != null &&
        e.constructors.every((c) => c.isOriginImplicitDefault) &&
        e.fields.every((f) => f.isStatic) && e.methods.every((m) => m.isStatic);
    final kind = iface
        ? 'interface'
        : static
            ? 'static partial class'
            : '${e.isAbstract || e.isSealed ? 'abstract ' : ''}partial class';
    open('public $kind ${n.types[e]}${typeParams(d.namePart.typeParameters)}'
        '${bases.isEmpty ? '' : ' : ${bases.join(', ')}'}${constraints(d.namePart.typeParameters)}');
    members(e, d.body.members, iface: iface);
    if (!iface) _narrowed(e);
    if (w.equals.contains(e)) _eqOps(n.types[e]! + typeParams(d.namePart.typeParameters));
    close();
    _cls = null;
  }

  /// Lo que la clase da con un tipo más fino que el de su interfaz: C# pide
  /// decirlo aparte.
  void _narrowed(InterfaceElement e) {
    for (final i in _bases(e)) {
      if (!w.asInterface.contains(i.element) || n.types[i.element] == null) continue;
      for (final g in i.element.getters) {
        if (g.isStatic) continue;
        final mine = e.thisType.lookUpGetter(g.name!, e.library);
        if (mine == null) continue;
        final want = type(i.lookUpGetter(g.name!, i.element.library)?.returnType ?? g.returnType);
        if (type(mine.returnType) == want) continue;
        line('$want ${type(i)}.${n.member(g)} => ${n.member(g)};');
      }
    }
  }

  void _eqOps(String t) {
    line('');
    line('public static bool operator ==($t a, $t b) => D.Eq(a, b);');
    line('public static bool operator !=($t a, $t b) => !D.Eq(a, b);');
  }

  void members(InstanceElement e, List<ClassMember> ms, {bool iface = false}) {
    final statics = <VariableDeclaration>[], fields = <VariableDeclaration>[];
    for (final m in ms) {
      if (m is FieldDeclaration) {
        (m.isStatic ? statics : fields).addAll(m.fields.variables);
      }
    }
    for (final v in [..._sorted(statics), ...fields]) {
      comments(v.parent!.parent!, doc: true);
      fieldVar(v, isStatic: (v.parent!.parent! as FieldDeclaration).isStatic, iface: iface);
    }
    var any = false;
    if (e is InterfaceElement && !iface) {
      final generative = [
        for (final m in ms)
          if (m is ConstructorDeclaration && m.factoryKeyword == null) m,
      ];
      for (final c in generative) {
        constructor(e, c, fields);
        any = true;
      }
      if (!any && e is ClassElement) _implicitCtor(e);
      for (final m in ms) {
        if (m is ConstructorDeclaration && m.factoryKeyword != null) factory(e, m);
      }
    }
    final setters = <String, MethodDeclaration>{};
    for (final m in ms) {
      if (m is MethodDeclaration && m.isSetter) setters[m.name.lexeme] = m;
    }
    final index = <MethodDeclaration>[];
    for (final m in ms) {
      if (m is! MethodDeclaration) continue;
      if (m.isOperator && m.name.lexeme.startsWith('[]')) {
        index.add(m);
        continue;
      }
      if (m.isSetter && ms.any((g) => g is MethodDeclaration && g.isGetter && g.name.lexeme == m.name.lexeme)) continue;
      line('');
      comments(m, doc: true);
      method(m, m.isGetter ? setters[m.name.lexeme] : null, iface: iface);
    }
    if (index.isNotEmpty) indexer(index);
  }

  void _implicitCtor(ClassElement e) {
    // El `super` con nombre no existe sin constructor propio: nada que hacer.
  }

  String modifiers(ExecutableElement m, {bool iface = false}) {
    if (iface) return '';
    if (m.isStatic) return 'public static';
    final c = _cls;
    var over = false, viaIface = true;
    if (c != null) {
      final name = Name.forElement(m)!;
      for (final o in c.getOverridden(name) ?? const <ExecutableElement>[]) {
        final oe = o.baseElement.enclosingElement;
        if (oe is InterfaceElement && !isCore(oe) && !w.asInterface.contains(oe) && !handIfaces.contains(n.types[oe])) {
          over = true;
          viaIface = false;
        }
      }
    }
    if (over && !viaIface) {
      return m.isAbstract ? 'public abstract override' : 'public override';
    }
    if (m.isAbstract) return 'public abstract';
    final v = w.overridden.contains(m.baseElement) ||
        (m is GetterElement && w.overridden.contains(m.variable));
    return 'public${v ? ' virtual' : ''}';
  }

  void method(MethodDeclaration m, MethodDeclaration? setter, {bool iface = false}) {
    _locals.clear();
    collect(m);
    final e = m.declaredFragment!.element;
    if (m.isGetter) {
      final ge = e as GetterElement;
      accessor(ge, m.body, modifiers(ge, iface: iface), setter: setter, iface: iface);
      return;
    }
    if (m.isSetter) {
      final p = m.parameters!.parameters.single.declaredFragment!.element;
      line('${modifiers(e, iface: iface)} ${type(p.type)} ${n.member(e)}');
      open();
      line('set');
      _locals[p] = '@value';
      if (m.body is EmptyFunctionBody) {
        out.writeln(';');
      } else {
        body(m.body, null, VoidTypeMark.of(unit));
      }
      close();
      return;
    }
    if (m.isOperator) {
      operatorDecl(m);
      return;
    }
    var head = modifiers(e, iface: iface);
    var name = n.member(e);
    if (m.name.lexeme == 'toString' && m.parameters!.parameters.isEmpty) {
      head = 'public override';
      name = 'ToString';
    }
    if (m.name.lexeme == 'compareTo') name = 'CompareTo';
    if (m.name.lexeme == 'shouldRepaint') {
      // El parámetro puede ser más fino que el de la base.
      final p = m.parameters!.parameters.single.declaredFragment!.element;
      line('public override bool ShouldRepaint(CustomPainter old_)');
      final own = '${type(p.type)} ${safe(p.name ?? '_')} = (${type(p.type)})old_;';
      body(m.body, [if (p.name != null && p.name != '_') own], e.returnType);
      return;
    }
    signature(
      '${head.isEmpty ? '' : '$head'}${asyncMod(m.body)} ${type(e.returnType, ret: true)} $name'.trimLeft(),
      m.typeParameters, m.parameters!, m.body, e.returnType,
      noWhere: head.contains('override'),
    );
  }

  void accessor(GetterElement e, FunctionBody b, String mod, {MethodDeclaration? setter, bool iface = false}) {
    if (e.name == 'hashCode') {
      line('public override int GetHashCode()');
      _hash = true;
      body(b, null, e.returnType);
      _hash = false;
      return;
    }
    final head = '$mod ${type(e.returnType)} ${n.member(e)}'.trimLeft();
    if (b is EmptyFunctionBody) {
      line('$head { get; ${setter != null || (iface && e.variable.setter != null) ? 'set; ' : ''}}');
      return;
    }
    open(head);
    if (b is ExpressionFunctionBody && b.expression is! ThrowExpression && b.expression is! CascadeExpression) {
      final old = _ret;
      _ret = e.returnType;
      line('get => ${expr(b.expression, to: e.returnType)};');
      _ret = old;
    } else {
      line('get');
      body(b, null, e.returnType);
    }
    if (setter != null) {
      collect(setter);
      final p = setter.parameters!.parameters.single.declaredFragment!.element;
      _locals[p] = '@value';
      if (setter.body is EmptyFunctionBody) {
        line('set;');
      } else {
        line('set');
        body(setter.body, null, VoidTypeMark.of(unit));
      }
    }
    close();
  }

  bool _hash = false;

  void indexer(List<MethodDeclaration> ms) {
    final get = ms.where((m) => m.name.lexeme == '[]').firstOrNull;
    final set = ms.where((m) => m.name.lexeme == '[]=').firstOrNull;
    _locals.clear();
    if (get != null) collect(get);
    if (set != null) collect(set);
    final any = (get ?? set)!;
    final e = any.declaredFragment!.element;
    final p = any.parameters!.parameters.first.declaredFragment!.element;
    final rt = get != null ? e.returnType : e.formalParameters.last.type;
    line('');
    comments(any, doc: true);
    open('${modifiers(e)} ${type(rt)} this[${type(p.type)} ${local(p)}]');
    if (get != null) {
      line(get.body is EmptyFunctionBody ? 'get;' : 'get');
      if (get.body is! EmptyFunctionBody) body(get.body, null, rt);
    }
    if (set != null) {
      final a = set.parameters!.parameters;
      _locals[a.first.declaredFragment!.element] = local(p);
      _locals[a.last.declaredFragment!.element] = '@value';
      line(set.body is EmptyFunctionBody ? 'set;' : 'set');
      if (set.body is! EmptyFunctionBody) body(set.body, null, VoidTypeMark.of(unit));
    }
    close();
  }

  void operatorDecl(MethodDeclaration m) {
    final e = m.declaredFragment!.element;
    final op = m.name.lexeme;
    final me = type(_cls!.thisType);
    final p = m.parameters!.parameters.firstOrNull?.declaredFragment!.element;
    if (op == '==') {
      line('public override bool Equals(object ${local(p!)})');
      body(m.body, null, e.returnType);
      return;
    }
    // El operador es estático en C#: llama a un método de la instancia.
    const nm = {'+': 'Add', '-': 'Subtract', '*': 'Multiply', '/': 'Divide', '~/': 'DivideInt',
      '%': 'Modulo', '<': 'Less', '>': 'Greater', '<=': 'LessEq', '>=': 'GreaterEq', '&': 'And', '|': 'Or', '^': 'Xor'};
    final name = p == null ? 'OpNegate' : 'Op${nm[op] ?? 'X'}';
    final rt = type(e.returnType);
    if (op != '~/') {
      line(p == null
          ? 'public static $rt operator -($me a) => a.$name();'
          : 'public static $rt operator $op($me a, ${type(p.type)} b) => a.$name(b);');
    }
    signature('public $rt $name', null, m.parameters!, m.body, e.returnType);
  }

  /// Un campo o variable de archivo.
  void fieldVar(VariableDeclaration v, {required bool isStatic, bool iface = false}) {
    final e = v.declaredFragment!.element as PropertyInducingElement;
    final list = v.parent! as VariableDeclarationList;
    final t = e.type, ts = type(t), name = n.member(e);
    final init = v.initializer;
    _locals.clear();
    if (init != null) collect(init);
    if (iface && !isStatic) {
      line('$ts $name { get; ${e.setter != null ? 'set; ' : ''}}');
      return;
    }
    if (list.isConst || (isStatic && list.isFinal && init != null)) {
      final c = init == null ? null : constant(init, t);
      if (c != null && c != 'null' && !isNullable(t)) {
        line('public const $ts $name = $c;');
        return;
      }
    }
    if (isStatic) {
      if (list.isLate && init != null) {
        _lazy(ts, name, init, t, 'public static', 'static ');
        return;
      }
      final ro = list.isConst || list.isFinal && !list.isLate ? ' readonly' : '';
      line('public static$ro $ts $name${init == null ? '' : ' = ${expr(init, to: t)}'};');
      return;
    }
    // Si redefine o lo redefinen, es una propiedad.
    final g = e.getter;
    final mod = g == null ? 'public' : modifiers(g);
    final prop = mod != 'public' || _implementsIface(e);
    if (list.isLate && init != null) {
      _lazy(ts, name, init, t, mod, '');
      return;
    }
    final i = init == null ? '' : ' = ${expr(init, to: t)}';
    if (e is FieldElement && e.isAbstract) {
      line('public abstract $ts $name { get; ${e.setter != null ? 'set; ' : ''}}');
    } else if (prop) {
      final over = mod.contains('override');
      final baseSet = over && _baseHasSetter(e);
      if (over && !baseSet) {
        // La base solo tiene lectura: el valor vive en un campo aparte.
        line('public $ts ${name}Field$i;');
        line('$mod $ts $name => ${name}Field;');
        _fieldBacked.add(e);
      } else {
        line('$mod $ts $name { get; set; }$i${i.isEmpty ? '' : ';'}');
      }
    } else {
      final ro = list.isFinal && !list.isLate ? ' readonly' : '';
      line('public$ro $ts $name$i;');
    }
  }

  static final Set<Element> _fieldBacked = {};

  bool _baseHasSetter(PropertyInducingElement e) {
    final c = _cls!;
    final nm = Name.forElement(e.getter!)!;
    for (final o in c.getOverridden(nm) ?? const <ExecutableElement>[]) {
      final oe = o.baseElement.enclosingElement;
      if (oe is InterfaceElement && !w.asInterface.contains(oe)) {
        final v = (o.baseElement as GetterElement).variable;
        if (v.isOriginDeclaration) return true; // un campo: { get; set; }
        return v.setter != null;
      }
    }
    return false;
  }

  bool _implementsIface(PropertyInducingElement e) {
    final c = _cls;
    if (c == null || e.getter == null) return false;
    return (c.getOverridden(Name.forElement(e.getter!)!) ?? const []).isNotEmpty;
  }

  void _lazy(String ts, String name, Expression init, DartType t, String mod, String st) {
    final b = '${name}Late';
    line('private $st$ts $b;');
    line('private ${st}bool ${b}Set;');
    open('$mod $ts $name');
    open('get');
    line('if (!${b}Set) { $b = ${expr(init, to: t)}; ${b}Set = true; }');
    line('return $b;');
    close();
    if (!mod.contains('override')) line('set { $b = value; ${b}Set = true; }');
    close();
  }

  String ctorTag(ConstructorElement c) {
    final b = c.baseElement;
    final nm = b.name;
    if (nm == null || nm == 'new' || nm.isEmpty) return '';
    return 'Ctor${pascal(nm.replaceFirst('_', '')) == '' ? 'Private' : pascal(nm.replaceFirst('_', ''))}';
  }

  void constructor(InterfaceElement e, ConstructorDeclaration c, List<VariableDeclaration> fields) {
    _locals.clear();
    collect(c);
    line('');
    comments(c, doc: true);
    final ce = c.declaredFragment!.element;
    final tag = ctorTag(ce);
    if (tag.isNotEmpty) line('public struct $tag { }');
    var ps = params(c.parameters);
    final extra = [
      if (_cls is EnumElement) 'string enumName, long enumIndex',
      if (tag.isNotEmpty) '$tag _',
    ].join(', ');
    if (extra.isNotEmpty) ps = ps == '()' ? '($extra)' : '($extra, ${ps.substring(1)}';
    final defs = {..._defaults};
    _defaults = {};
    final pre = <String>[];
    final cls = n.types[e]!;
    String baseCall = '';
    final superNamed = <String>[], superPos = <String>[];
    for (final p in c.parameters.parameters) {
      final pe = p.declaredFragment!.element;
      if (pe is FieldFormalParameterElement) {
        final f = pe.field;
        if (f != null) pre.add('this.${fieldTarget(f)} = ${local(pe)};');
      } else if (pe is SuperFormalParameterElement) {
        final sp = pe.superConstructorParameter;
        if (sp == null) continue;
        // El padre se llama antes que el cuerpo: el valor de siempre va aquí.
        final v = defs.containsKey(pe) ? '${local(pe)} ?? ${defs[pe]!.split('= ').last.replaceAll(';', '')}' : local(pe);
        if (pe.isNamed) {
          superNamed.add('${argName(sp)}: $v');
        } else {
          superPos.add(v);
        }
      }
    }
    Expression? _;
    SuperConstructorInvocation? sup;
    RedirectingConstructorInvocation? red;
    final inits = <String>[];
    for (final i in c.initializers) {
      switch (i) {
        case ConstructorFieldInitializer():
          final f = i.fieldElement!;
          inits.add('this.${fieldTarget(f)} = ${expr(i.expression, to: f.type)};');
        case SuperConstructorInvocation():
          sup = i;
        case RedirectingConstructorInvocation():
          red = i;
        case AssertInitializer():
          break;
      }
    }
    if (red != null) {
      final t = ctorTag(red.element!);
      final a = [
        if (_cls is EnumElement) 'enumName, enumIndex',
        if (t.isNotEmpty) 'default($t)',
        ...args(red.argumentList),
      ];
      baseCall = ' : this(${a.join(', ')})';
    } else {
      final se = sup?.element ?? ce.superConstructor;
      final t = se == null || isCore(se.enclosingElement) ? '' : ctorTag(se);
      final a = [
        if (_cls is EnumElement) 'enumName, enumIndex',
        if (t.isNotEmpty) 'default(${type(se!.returnType)}.$t)',
        ...superPos,
        if (sup != null) ...args(sup.argumentList),
        ...superNamed,
      ];
      if (a.isNotEmpty) baseCall = ' : base(${a.join(', ')})';
    }
    line('public $cls$ps$baseCall');
    _defaults = red != null ? {} : defs;
    body(c.body is EmptyFunctionBody ? c.body : c.body, [...pre, ...inits], VoidTypeMark.of(unit));
  }

  String fieldTarget(FieldElement f) =>
      _fieldBacked.contains(f.baseElement) ? '${n.member(f.baseElement)}Field' : n.member(f.baseElement);

  void factory(InterfaceElement e, ConstructorDeclaration c) {
    _locals.clear();
    collect(c);
    line('');
    comments(c, doc: true);
    final ce = c.declaredFragment!.element;
    final head = 'public static ${type(e.thisType)} ${factoryName(ce)}';
    final to = c.redirectedConstructor;
    if (to != null) {
      line('$head${params(c.parameters)} => ${newOf(to.element!, type(to.type.type), [
            for (final p in c.parameters.parameters)
              p.isNamed ? '${safe(p.name!.lexeme)}: ${safe(p.name!.lexeme)}' : safe(p.name!.lexeme),
          ])};');
      return;
    }
    signature(head, null, c.parameters, c.body, e.thisType);
  }

  String factoryName(ConstructorElement c) {
    final nm = c.name;
    if (nm == null || nm == 'new' || nm.isEmpty) return 'Create';
    final p = pascal(nm);
    final o = c.enclosingElement;
    return o.methods.any((m) => n.member(m) == p) || o.fields.any((f) => n.member(f) == p) || n.types[o] == p
        ? 'Create$p' : p;
  }

  void enumDecl(EnumDeclaration d) {
    final e = d.declaredFragment!.element;
    _cls = e;
    _names.clear();
    line('');
    comments(d, doc: true);
    final t = n.types[e]!;
    final bases = ['DartEnum', for (final i in _bases(e)) type(i)];
    open('public sealed partial class $t : ${bases.join(', ')}');
    var i = 0;
    for (final c in d.body.constants) {
      _locals.clear();
      comments(c, doc: true);
      final ce = c.constructorElement;
      final tag = ce == null ? '' : ctorTag(ce);
      final a = [
        '"${c.name.lexeme}"', '$i',
        if (tag.isNotEmpty) 'default($tag)',
        if (c.arguments != null) ...args(c.arguments!.argumentList),
      ];
      line('public static readonly $t ${n.member(c.declaredFragment!.element)} = new(${a.join(', ')});');
      i++;
    }
    line('');
    line('public static readonly DartList<$t> Values = DartList<$t>.Unmodifiable(new $t[] { ${[for (final c in d.body.constants) n.member(c.declaredFragment!.element)].join(', ')} });');
    if (!d.body.members.any((m) => m is ConstructorDeclaration && m.factoryKeyword == null)) {
      line('');
      line('private $t(string enumName, long enumIndex) : base(enumName, enumIndex) { }');
    }
    members(e, d.body.members);
    close();
    _cls = null;
  }

  void extensionDecl(ExtensionDeclaration d) {
    final e = d.declaredFragment!.element;
    line('');
    comments(d, doc: true);
    open('public static class ${n.types[e]}');
    final on = e.extendedType;
    final inst = <MethodDeclaration>[];
    for (final m in d.body.members) {
      if (m is FieldDeclaration) {
        for (final v in m.fields.variables) {
          comments(m, doc: true);
          fieldVar(v, isStatic: true);
        }
      }
      if (m is! MethodDeclaration) continue;
      if (m.isStatic) {
        line('');
        comments(m, doc: true);
        method(m, null);
      } else {
        inst.add(m);
      }
    }
    if (inst.isNotEmpty) {
      open('extension${typeParams(d.typeParameters)}(${type(on)} self)');
      _ext = e;
      for (final m in inst) {
        line('');
        comments(m, doc: true);
        method(m, null);
      }
      _ext = null;
      close();
    }
    close();
  }

  // ── Sentencias ─────────────────────────────────────────────────────
  void block(Statement s) {
    open();
    if (s is Block) {
      for (final x in s.statements) {
        stmt(x);
      }
      _tail(s);
    } else {
      stmt(s);
    }
    close();
  }

  void stmt(Statement s) {
    comments(s);
    switch (s) {
      case Block():
        block(s);
      case EmptyStatement():
        break;
      case ExpressionStatement():
        exprStmt(s.expression);
      case VariableDeclarationStatement():
        varDecl(s.variables);
      case PatternVariableDeclarationStatement():
        patternDecl(s.declaration.pattern, s.declaration.expression);
      case FunctionDeclarationStatement():
        localFunction(s.functionDeclaration);
      case ReturnStatement():
        final e = s.expression;
        if (_gen) {
          line('yield break;');
        } else if (e == null) {
          line('return;');
        } else if (_voidRet) {
          if (e is! NullLiteral) returnExpr(e);
          line('return;');
        } else {
          returnExpr(e);
        }
      case YieldStatement():
        if (s.star != null) {
          line('foreach (var y_ in ${expr(s.expression)}) yield return y_;');
        } else {
          line('yield return ${expr(s.expression)};');
        }
      case IfStatement():
        ifStmt(s);
      case WhileStatement():
        line('while (${expr(s.condition)})');
        loopBody(s.body);
      case DoStatement():
        line('do');
        loopBody(s.body);
        line('while (${expr(s.condition)});');
      case ForStatement():
        forStmt(s);
      case SwitchStatement():
        switchStmt(s);
      case BreakStatement():
        line(s.label != null ? 'goto ${s.label!.name}Break;' : 'break;');
      case ContinueStatement():
        line(s.label != null ? 'goto ${s.label!.name}Continue;' : 'continue;');
      case LabeledStatement():
        _label = s.labels.first.name.lexeme;
        stmt(s.statement);
        line('${s.labels.first.name.lexeme}Break: ;');
      case TryStatement():
        tryStmt(s);
      case AssertStatement():
        break;
      default:
        line('${todo(s.runtimeType.toString(), s)};');
    }
  }

  String? _label;

  void loopBody(Statement s, {List<String> pre = const []}) {
    final l = _label;
    _label = null;
    open();
    pre.forEach(line);
    if (s is Block) {
      for (final x in s.statements) {
        stmt(x);
      }
      _tail(s);
    } else {
      stmt(s);
    }
    if (l != null) line('${l}Continue: ;');
    close();
  }

  void ifStmt(IfStatement s, {String pre = ''}) {
    final c = s.caseClause;
    var cond = c == null ? expr(s.expression) : caseCond(s.expression, c.guardedPattern);
    line('${pre}if ($cond)');
    block(s.thenStatement);
    final e = s.elseStatement;
    if (e is IfStatement) {
      ifStmt(e, pre: 'else ');
    } else if (e != null) {
      line('else');
      block(e);
    }
  }

  String caseCond(Expression subject, GuardedPattern g) {
    final v = tmp('s');
    final p = pat(g.pattern, v, subject.staticType!);
    final conds = [
      '${paren(subject)} is var $v',
      if (p != 'true') p,
      if (g.whenClause != null) paren(g.whenClause!.expression),
    ];
    return conds.join(' && ');
  }

  bool explicitType(DartType t, Expression? init) =>
      isValue(t) || t is FunctionType || init == null || init is NullLiteral ||
      type(init.staticType) != type(t) || init is ListLiteral && init.elements.isEmpty ||
      arrayOf(t) != null || init is SwitchExpression || init is ConditionalExpression || init is ThrowExpression;

  void varDecl(VariableDeclarationList l) {
    for (final v in l.variables) {
      final e = v.declaredFragment!.element as VariableElement;
      final t = e.type, i = v.initializer, name = local(e);
      if (i is CascadeExpression) {
        cascadeInto(i, name: name, t: t);
        continue;
      }
      if (l.isLate && i != null) {
        // Perezosa: se calcula la primera vez que se usa.
        final f = '${name}Late';
        line('var $f = new System.Lazy<${type(t)}>(() => ${expr(i, to: t)}, false);');
        _locals[e] = '$f.Value';
        continue;
      }
      if (l.isConst) {
        final c = i == null ? null : constant(i, t);
        if (c != null) {
          line('const ${type(t)} $name = $c;');
          continue;
        }
      }
      final ts = explicitType(t, i) ? type(t) : 'var';
      line('$ts $name = ${i == null ? 'default' : expr(i, to: t)};');
    }
  }

  void localFunction(FunctionDeclaration d) {
    final e = d.declaredFragment!.element;
    final old = _defaults;
    final b = d.functionExpression.body;
    signature(
      '${asyncMod(b).trim()} ${type(e.returnType, ret: true)} ${local(e)}'.trim(),
      d.functionExpression.typeParameters, d.functionExpression.parameters!, b, e.returnType);
    _defaults = old;
  }

  bool _simplePat(DartPattern p) => p is DeclaredVariablePattern || p is WildcardPattern || p is AssignedVariablePattern;

  void patternDecl(DartPattern p, Expression e) {
    while (p is ParenthesizedPattern) {
      p = p.pattern;
    }
    if (p is RecordPattern && p.fields.length > 1 && p.fields.every((f) => f.name == null && _simplePat(f.pattern))) {
      final vs = [
        for (final f in p.fields)
          f.pattern is DeclaredVariablePattern
              ? local((f.pattern as DeclaredVariablePattern).declaredFragment!.element) : '_',
      ];
      if (vs.every((v) => v == '_')) {
        line('_ = ${expr(e)};');
      } else {
        line('var (${vs.join(', ')}) = ${expr(e)};');
      }
      return;
    }
    final v = tmp('r');
    line('var $v = ${expr(e)};');
    bindings(p, v, e.staticType!).forEach(line);
  }

  /// Las variables de un patrón que siempre encaja.
  List<String> bindings(DartPattern p, String v, DartType t) {
    switch (p) {
      case ParenthesizedPattern():
        return bindings(p.pattern, v, t);
      case WildcardPattern():
        return const [];
      case DeclaredVariablePattern():
        final e = p.declaredFragment!.element;
        return ['${isValue(e.type) ? type(e.type) : 'var'} ${local(e)} = $v;'];
      case AssignedVariablePattern():
        return ['${local(p.element!)} = $v;'];
      case NullAssertPattern():
        return bindings(p.pattern, isValue(t) ? '$v.Value' : v, t);
      case CastPattern():
        return bindings(p.pattern, '((${type(p.type.type)})$v)', p.type.type!);
      case RecordPattern():
        return [
          for (final (i, f) in p.fields.indexed)
            ...bindings(f.pattern, recField(p, i, v, t as RecordType).$1, recField(p, i, v, t).$2),
        ];
      case ObjectPattern():
        return [
          for (final f in p.fields)
            ...bindings(f.pattern, member(v, p.type.type!, f.element!), fieldType(f.element!, p.type.type!)),
        ];
      case ListPattern():
        return [
          for (final (i, x) in p.elements.indexed)
            if (x is DartPattern)
              ...bindings(x, '$v[$i]', (p.requiredType as InterfaceType).typeArguments.first)
            else if (x is RestPatternElement && x.pattern != null)
              ...bindings(x.pattern!, '$v.Sublist($i)', p.requiredType!),
        ];
      default:
        return ['${todo('bind ${p.runtimeType}', p)};'];
    }
  }

  (String, DartType) recField(RecordPattern p, int i, String v, RecordType t) {
    final f = p.fields[i];
    if (f.name == null) {
      var k = 0;
      for (var j = 0; j < i; j++) {
        if (p.fields[j].name == null) k++;
      }
      return ('$v.Item${k + 1}', t.positionalFields[k].type);
    }
    final nm = f.effectiveName!;
    if (t.positionalFields.length + t.namedFields.length == 1) return ('$v.Item1', t.namedFields.first.type);
    return ('$v.${pascal(nm)}', t.namedFields.firstWhere((x) => x.name == nm).type);
  }

  DartType fieldType(Element e, DartType on) =>
      e is GetterElement ? e.returnType : (e as VariableElement).type;

  /// La condición de un patrón sobre el valor [v] (y ata sus variables).
  String pat(DartPattern p, String v, DartType t) {
    String join(Iterable<String> c) {
      final l = c.where((x) => x != 'true').toList();
      return l.isEmpty ? 'true' : l.join(' && ');
    }

    switch (p) {
      case ParenthesizedPattern():
        return pat(p.pattern, v, t);
      case WildcardPattern():
        final ty = p.type?.type;
        return ty == null || type(ty) == type(t) ? 'true' : '$v is ${type(ty)}';
      case DeclaredVariablePattern():
        final e = p.declaredFragment!.element;
        final ty = p.type?.type;
        if (ty == null || type(ty) == type(t)) return '$v is var ${local(e)}';
        if (ty.isDartCoreNum && isDyn(t)) return 'D.NumIf($v) is { } ${local(e)}';
        return _anyOf(ty, t, v, local(e)) ?? '$v is ${type(ty)} ${local(e)}';
      case ConstantPattern():
        final c = p.expression;
        if (c is NullLiteral) return '$v is null';
        if (isDyn(t) || isNullable(t) && isValue(t)) {
          if (constantLike(c)) return '$v is ${expr(c)}';
          return 'D.Eq($v, ${expr(c)})';
        }
        return eq(v, t, expr(c), c.staticType!);
      case NullCheckPattern():
        final x = tmp();
        return join(['$v is { } $x', pat(p.pattern, x, _nonNull(t))]);
      case NullAssertPattern():
        return pat(p.pattern, isValue(t) ? '$v.Value' : v, _nonNull(t));
      case CastPattern():
        return pat(p.pattern, '((${type(p.type.type)})$v)', p.type.type!);
      case LogicalAndPattern():
        return join([pat(p.leftOperand, v, t), pat(p.rightOperand, v, t)]);
      case LogicalOrPattern():
        return '(${pat(p.leftOperand, v, t)} || ${pat(p.rightOperand, v, t)})';
      case RelationalPattern():
        final op = p.operator.lexeme;
        if (op == '==') return eq(v, t, expr(p.operand), p.operand.staticType!);
        if (op == '!=') return '!(${eq(v, t, expr(p.operand), p.operand.staticType!)})';
        return '$v $op ${paren(p.operand)}';
      case RecordPattern():
        if (t is! RecordType) {
          // Llega sin tipo: el registro lo dicen sus propios campos.
          final ts = [for (final f in p.fields) _patType(f.pattern)];
          final x = tmp();
          return join([
            '$v is System.ValueTuple<${ts.map(typeArg).join(', ')}> $x',
            for (final (i, f) in p.fields.indexed) pat(f.pattern, '$x.Item${i + 1}', ts[i]),
          ]);
        }
        final rt = t;
        var x = v;
        final pre = <String>[];
        if (isNullable(t)) {
          x = tmp();
          pre.add('$v is { } $x');
        }
        return join([
          ...pre,
          for (var i = 0; i < p.fields.length; i++)
            pat(p.fields[i].pattern, recField(p, i, x, rt).$1, recField(p, i, x, rt).$2),
        ]);
      case ObjectPattern():
        final ty = p.type.type!;
        final x = tmp();
        final same = type(ty) == type(t);
        return join([
          same && isValue(ty) ? '$v is var $x' : _anyOf(ty, t, v, x) ?? '$v is ${type(ty)}${p.fields.isEmpty ? '' : ' $x'}',
          for (final f in p.fields)
            pat(f.pattern, member(x, ty, f.element!), fieldType(f.element!, ty)),
        ]);
      case ListPattern():
        final x = tmp();
        final rt = p.requiredType!;
        final el = (rt as InterfaceType).typeArguments.first;
        final rest = p.elements.any((e) => e is RestPatternElement);
        return join([
          isDyn(el) && isDyn(t) ? 'D.ListIf($v) is { } $x' : '$v is ${type(rt)} $x',
          '$x.Length ${rest ? '>=' : '=='} ${p.elements.length - (rest ? 1 : 0)}',
          for (final (i, e) in p.elements.indexed)
            if (e is DartPattern) pat(e, '$x[$i]', el),
        ]);
      case MapPattern():
        final x = tmp();
        final rt = p.requiredType! as InterfaceType;
        return join([
          isDyn(rt.typeArguments.last) && isDyn(t) ? 'D.MapIf<${rt.typeArguments.map(typeArg).join(', ')}>($v) is { } $x' : '$v is ${type(rt)} $x',
          for (final e in p.elements)
            if (e is MapPatternEntry) ...[
              '$x.ContainsKey(${expr(e.key)})',
              pat(e.value, '$x[${expr(e.key)}]', rt.typeArguments.last),
            ],
        ]);
      default:
        return todo('pat ${p.runtimeType}', p);
    }
  }

  /// `List`, `Map` o `Iterable` de cualquier cosa sobre un valor sin tipo: en
  /// Dart entran los de cualquier tipo; en C#, solo el exacto.
  String? _anyOf(DartType ty, DartType t, String v, String x) {
    if (!isDyn(t) || ty is! InterfaceType || !isCore(ty.element) || ty.typeArguments.isEmpty || !isDyn(ty.typeArguments.last)) return null;
    return switch (ty.element.name) {
      'List' => 'D.ListIf($v) is { } $x',
      'Iterable' => 'D.IterIf($v) is { } $x',
      'Map' => 'D.MapIf<${ty.typeArguments.map(typeArg).join(', ')}>($v) is { } $x',
      _ => null,
    };
  }

  DartType _patType(DartPattern p) => switch (p) {
        DeclaredVariablePattern() => p.declaredFragment!.element.type,
        WildcardPattern() => p.type?.type ?? unit.typeProvider.dynamicType,
        ObjectPattern() => p.type.type!,
        ParenthesizedPattern() => _patType(p.pattern),
        ConstantPattern() => p.expression.staticType!,
        _ => unit.typeProvider.dynamicType,
      };

  DartType _nonNull(DartType t) => unit.typeSystem.promoteToNonNull(t);

  bool constantLike(Expression e) =>
      e is SimpleStringLiteral || e is IntegerLiteral || e is BooleanLiteral || e is DoubleLiteral ||
      e is NullLiteral;

  void forStmt(ForStatement s) {
    final p = s.forLoopParts;
    if (p is ForEachParts) {
      final it = p.iterable;
      final aw = s.awaitKeyword != null ? 'await ' : '';
      final src = expr(it);
      if (p is ForEachPartsWithDeclaration) {
        final e = p.loopVariable.declaredFragment!.element;
        final arr = arrayOf(it.staticType);
        final assigned = _assignedIn(s.body, e);
        final nm = local(e);
        final ts = isValue(e.type) || arr != null ? type(e.type) : 'var';
        if (assigned) {
          line('${aw}foreach (var ${nm}Item in $src)');
          loopBody(s.body, pre: ['$ts $nm = ${nm}Item;']);
        } else {
          line('${aw}foreach ($ts $nm in $src)');
          loopBody(s.body);
        }
      } else if (p is ForEachPartsWithPattern) {
        final v = tmp('it');
        final et = _iterArg(it.staticType!);
        line('${aw}foreach (var $v in $src)');
        loopBody(s.body, pre: bindings(p.pattern, v, et));
      } else if (p is ForEachPartsWithIdentifier) {
        final v = tmp('it');
        line('${aw}foreach (var $v in $src)');
        loopBody(s.body, pre: ['${expr(p.identifier)} = $v;']);
      }
      return;
    }
    p as ForParts;
    var init = '';
    final pre = <String>[];
    if (p is ForPartsWithDeclarations) {
      final vs = p.variables.variables;
      final ts = {for (final v in vs) type((v.declaredFragment!.element as VariableElement).type)};
      String one(VariableDeclaration v) {
        final e = v.declaredFragment!.element as VariableElement;
        final captured = _capturedIn(s.body, e);
        if (captured && vs.length == 1) {
          final nm = local(e);
          _locals[e] = '${nm}Loop';
          final r = '${nm}Loop = ${v.initializer == null ? 'default' : expr(v.initializer!, to: e.type)}';
          pre.add(nm);
          return r;
        }
        return '${local(e)} = ${v.initializer == null ? 'default' : expr(v.initializer!, to: e.type)}';
      }

      if (ts.length == 1) {
        init = '${ts.single} ${vs.map(one).join(', ')}';
      } else {
        open();
        for (final v in vs) {
          line('${type((v.declaredFragment!.element as VariableElement).type)} ${one(v)};');
        }
      }
      final cond = p.condition == null ? '' : expr(p.condition!);
      final up = p.updaters.map(update).join(', ');
      line('for ($init; $cond; $up)');
      if (pre.isNotEmpty) {
        final e = vs.single.declaredFragment!.element as VariableElement;
        final nm = pre.single;
        _locals[e] = nm;
        loopBody(s.body, pre: ['${type(e.type)} $nm = ${nm}Loop;']);
      } else {
        loopBody(s.body);
      }
      if (ts.length != 1) close();
      return;
    }
    if (p is ForPartsWithExpression && p.initialization != null) init = update(p.initialization!);
    line('for ($init; ${p.condition == null ? '' : expr(p.condition!)}; ${p.updaters.map(update).join(', ')})');
    loopBody(s.body);
  }

  DartType _iterArg(DartType t) {
    if (t is InterfaceType) {
      if (t.isDartCoreIterable) return t.typeArguments.first;
      for (final s in t.allSupertypes) {
        if (s.isDartCoreIterable) return s.typeArguments.first;
      }
    }
    return t;
  }

  String update(Expression e) {
    final s = statementExpr(e);
    return s ?? '_ = ${expr(e)}';
  }

  bool _assignedIn(AstNode body, Element e) {
    var r = false;
    body.accept(_Writes((x) => r = r || x == e));
    return r;
  }

  bool _capturedIn(AstNode body, Element e) {
    var r = false;
    body.accept(_Captures((x) => r = r || x == e));
    return r;
  }

  void switchStmt(SwitchStatement s) {
    final st = s.expression.staticType!;
    line('switch (${expr(s.expression)})');
    open();
    for (final m in s.members) {
      switch (m) {
        case SwitchPatternCase():
          final g = m.guardedPattern;
          final p0 = g.pattern;
          if (p0 is ConstantPattern && constantLike(p0.expression) && g.whenClause == null && !isDouble(st)) {
            line('case ${_constCase(p0.expression)}:');
          } else {
            final x = tmp('c');
            final c = [
              pat(p0, x, st),
              if (g.whenClause != null) paren(g.whenClause!.expression),
            ].where((c) => c != 'true').join(' && ');
            line(c.isEmpty ? 'case var $x:' : 'case var $x when $c:');
          }
        case SwitchDefault():
          line('default:');
        default:
          line('case ${expr((m as SwitchCase).expression)}:');
      }
      if (m.statements.isEmpty && m != s.members.last) continue;
      _ind++;
      for (final x in m.statements) {
        stmt(x);
      }
      if (m.statements.isEmpty || !_ends(m.statements.last)) line('break;');
      _ind--;
    }
    final el = _nonNull(st).element;
    if (!s.members.any((m) => m is SwitchDefault) &&
        (el is EnumElement || el is ClassElement && el.isSealed || st.isDartCoreBool)) {
      line('default: throw new DartStateError("switch");');
    }
    close();
  }

  String _constCase(Expression e) => e is NullLiteral ? 'null' : e is IntegerLiteral ? '${e.value}' : expr(e);

  bool _ends(Statement s) =>
      s is BreakStatement || s is ReturnStatement && true || s is ContinueStatement ||
      s is ExpressionStatement && (s.expression is ThrowExpression || s.expression is RethrowExpression) ||
      s is Block && s.statements.isNotEmpty && _ends(s.statements.last) ||
      s is IfStatement && s.elseStatement != null && _ends(s.thenStatement) && _ends(s.elseStatement!);

  void tryStmt(TryStatement s) {
    line('try');
    block(s.body);
    for (final c in s.catchClauses) {
      final t = c.exceptionType?.type;
      final p = c.exceptionParameter;
      final nm = p == null ? '' : ' ${local(p.declaredFragment!.element)}';
      final ts = t == null || t.isDartCoreObject ? 'System.Exception' : type(t);
      line('catch ($ts$nm)');
      final st = c.stackTraceParameter;
      open();
      if (st != null) line('var ${local(st.declaredFragment!.element)} = new DartStackTrace();');
      for (final x in c.body.statements) {
        stmt(x);
      }
      close();
    }
    if (s.finallyBlock != null) {
      line('finally');
      block(s.finallyBlock!);
    }
  }

  void exprStmt(Expression e) {
    if (e is ParenthesizedExpression) return exprStmt(e.expression);
    if (e is ThrowExpression) return line('throw ${thrown(e.expression)};');
    if (e is RethrowExpression) return line('throw;');
    if (e is CascadeExpression) {
      cascadeInto(e);
      return;
    }
    if (e is ConditionalExpression) {
      line('if (${expr(e.condition)})');
      open();
      exprStmt(e.thenExpression);
      close();
      line('else');
      open();
      exprStmt(e.elseExpression);
      close();
      return;
    }
    if (e is SwitchExpression && (e.staticType is VoidType)) {
      line('switch (${expr(e.expression)})');
      open();
      for (final c in e.cases) {
        final x = tmp('c');
        final cond = [
          pat(c.guardedPattern.pattern, x, e.expression.staticType!),
          if (c.guardedPattern.whenClause != null) paren(c.guardedPattern.whenClause!.expression),
        ].where((c) => c != 'true').join(' && ');
        line(cond.isEmpty ? 'case var $x:' : 'case var $x when $cond:');
        _ind++;
        exprStmt(c.expression);
        if (c.expression is! ThrowExpression) line('break;');
        _ind--;
      }
      close();
      return;
    }
    if (e is AssignmentExpression && e.rightHandSide is CascadeExpression && e.operator.lexeme == '=') {
      final v = cascadeInto(e.rightHandSide as CascadeExpression);
      line('${lhs(e.leftHandSide)} = $v;');
      return;
    }
    final gs = <String>[];
    _guards.add(gs);
    final s = statementExpr(e);
    _guards.removeLast();
    if (gs.isNotEmpty) {
      line('if (${gs.join(' && ')}) ${s ?? '_ = ${expr(e)}'};');
      return;
    }
    line(e is NullLiteral ? ';' : '${s ?? '_ = ${expr(e)}'};');
  }

  /// La expresión si C# la acepta suelta (llamada, asignación, `new`).
  String? statementExpr(Expression e) {
    if (e is AssignmentExpression) return assign(e, stmt: true);
    if (e is PostfixExpression && e.operator.lexeme != '!') return incr(e.operand, e.operator.lexeme, false);
    if (e is PrefixExpression && (e.operator.lexeme == '++' || e.operator.lexeme == '--')) return incr(e.operand, e.operator.lexeme, true);
    if (e is MethodInvocation || e is FunctionExpressionInvocation || e is InstanceCreationExpression || e is AwaitExpression) {
      final s = _inChain(e);
      return e.staticType is VoidType || s.endsWith(')') && !s.startsWith('(') || e is AwaitExpression ? s : '_ = $s';
    }
    return null;
  }

  String cascadeInto(CascadeExpression c, {String? name, DartType? t}) {
    final target = c.target;
    var v = name ?? '';
    if (name != null) {
      line('${t != null && explicitType(t, target) ? type(t) : 'var'} $name = ${expr(target, to: t)};');
    } else if (target is SimpleIdentifier && target.element is LocalVariableElement && !c.isNullAware) {
      v = expr(target);
    } else {
      v = tmp('o');
      line('var $v = ${expr(target)};');
    }
    if (c.isNullAware) {
      line('if ($v != null)');
      open();
    }
    _cascade.add(isNullable(target.staticType!) && c.isNullAware && isValue(target.staticType) ? '$v.Value' : v);
    for (final s in c.cascadeSections) {
      comments(s);
      exprStmt(s);
    }
    _cascade.removeLast();
    if (c.isNullAware) close();
    return v;
  }

  final List<String> _cascade = [];

  // ── Expresiones ────────────────────────────────────────────────────
  String paren(Expression e) {
    final s = expr(e);
    if (e is BinaryExpression || e is ConditionalExpression || e is IsExpression || e is AsExpression ||
        e is FunctionExpression || e is AssignmentExpression || e is SwitchExpression || e is AwaitExpression ||
        e is PrefixExpression || e is CascadeExpression || e is ThrowExpression) {
      return s.startsWith('(') && _wrapped(s) ? s : '($s)';
    }
    return s;
  }

  bool _wrapped(String s) {
    var d = 0;
    for (var i = 0; i < s.length; i++) {
      if (s[i] == '(') d++;
      if (s[i] == ')') {
        d--;
        if (d == 0) return i == s.length - 1;
      }
    }
    return false;
  }

  /// [e] en C#, llevado al tipo [to] si hace falta.
  String expr(Expression e, {DartType? to}) {
    final old = _want;
    _want = to != null && !isDyn(to) && to is! VoidType && to is! TypeParameterType ? to : null;
    if (e is ParenthesizedExpression) _want = old ?? _want;
    var s = _chainRoot(e) ? _chain(e) : _expr(e);
    _want = old;
    final f = e.staticType;
    if (to == null || f == null) return s;
    return coerce(s, e, f, to);
  }

  DartType? _want;

  String coerce(String s, Expression e, DartType f, DartType to) {
    while (e is ParenthesizedExpression) {
      e = e.expression;
    }
    if (isDyn(to) || to is VoidType || to is TypeParameterType) return s;
    if (f is DynamicType && !isDyn(to)) return 'D.As<${type(to)}>($s)';
    if (e is FunctionExpression || e is NullLiteral) return s;
    if (e is ConstructorReference && to is FunctionType) {
      final c = e.constructorName.element!;
      final ps = funcOrder(to);
      return '((${[for (var i = 0; i < ps.length; i++) 'a$i'].join(', ')}) => ${newOf(c, type((f as FunctionType).returnType), [
            for (final (i, p) in ps.indexed) p.isNamed ? '${safe(p.name!)}: a$i' : 'a$i',
          ])})';
    }
    if (_isCoreTear(e)) return s;
    if (to is FunctionType && f is FunctionType) {
      if (func(to) != func(f) && _isTearOff(e)) {
        // `f().x`: lo de la izquierda se calcula una sola vez.
        final on = e is PropertyAccess ? e.target : null;
        if (on is InstanceCreationExpression || on is MethodInvocation) {
          final o = expr(on!);
          if (s.startsWith('$o.')) return 'D.Let<${type(on.staticType)}, ${func(to)}>($o, o_ => ${_wrapFn('o_${s.substring(o.length)}', f, to)})';
        }
        return _wrapFn(s, f, to);
      }
      if (func(to) != func(f)) return _wrapFn('(${s})', f, to);
      return s;
    }
    if (to is InterfaceType && f is InterfaceType && isCore(to.element) && isCore(f.element) &&
        to.typeArguments.isNotEmpty && type(to) != type(f)) {
      if (const {'List', 'Map', 'Set'}.contains(to.element.name) && f.element.name == to.element.name) {
        return '$s.Cast<${to.typeArguments.map(typeArg).join(', ')}>()';
      }
      final arr = arrayOf(f);
      if (arr != null && arr != 'double' && arr != 'long' && arrayOf(to) == null) return 'D.Wide($s)';
      if (to.element.name == 'Iterable' && isValue(to.typeArguments.first) && arr == null) {
        final a = _iterArg(f);
        if (type(a) != type(to.typeArguments.first)) return 'D.CastAll<${typeArg(to.typeArguments.first)}>($s)';
      }
    }
    return s;
  }

  bool _isCoreTear(Expression e) {
    final el = e is Identifier ? e.element : e is PropertyAccess ? e.propertyName.element : null;
    return el is MethodElement && isCore(el) && !el.isStatic;
  }

  bool _isTearOff(Expression e) {
    if (e is FunctionReference) return true;
    final el = e is Identifier ? e.element : e is PropertyAccess ? e.propertyName.element : null;
    return el is MethodElement || el is TopLevelFunctionElement || el is LocalFunctionElement;
  }

  String _wrapFn(String s, FunctionType f, FunctionType to) {
    final ps = funcOrder(to), fs = funcOrder(f);
    final names = [for (var i = 0; i < ps.length; i++) 'a$i'];
    final args = <String>[];
    for (final (i, p) in ps.indexed) {
      if (p.isNamed) {
        final k = fs.indexWhere((x) => x.name == p.name);
        if (k >= 0) args.add(_plainFn(s) ? '${safe(p.name!)}: ${names[i]}' : names[i]);
      } else {
        args.add(names[i]);
      }
    }
    return '(${names.join(', ')}) => $s(${args.join(', ')})';
  }

  bool _plainFn(String s) => !s.startsWith('(');

  // Cadenas con `?.`: se corta toda la cadena, como en Dart.
  bool _selector(AstNode? p, Expression e) =>
      p is MethodInvocation && p.target == e || p is PropertyAccess && p.target == e ||
      p is IndexExpression && p.target == e || p is FunctionExpressionInvocation && p.function == e ||
      p is AssignmentExpression && p.leftHandSide == e || p is PostfixExpression && p.operand == e && p.operator.lexeme != '!' ||
      p is PostfixExpression && p.operand == e;

  bool _chainRoot(Expression e) {
    if (_selector(e.parent, e)) return false;
    return _hasGuard(e);
  }

  bool _hasGuard(Expression? e) => switch (e) {
        MethodInvocation() => e.isNullAware && !e.isCascaded || _hasGuard(e.target),
        PropertyAccess() => e.isNullAware && !e.isCascaded || _hasGuard(e.target),
        IndexExpression() => e.question != null && !e.isCascaded || _hasGuard(e.target),
        FunctionExpressionInvocation() => _hasGuard(e.function),
        AssignmentExpression() => _hasGuard(e.leftHandSide),
        PostfixExpression() => _hasGuard(e.operand),
        _ => false,
      };

  String _inChain(Expression e) => _expr(e);

  String _chain(Expression e) {
    final gs = <String>[];
    _guards.add(gs);
    final s = _expr(e);
    _guards.removeLast();
    if (gs.isEmpty) return s;
    final t = e.staticType!;
    final ts = type(t);
    return '(${gs.join(' && ')} ? $s : default($ts))';
  }

  String guard(Expression target) {
    final v = tmp();
    final s = expr1(target);
    final g = '$s is { } $v';
    if (_guards.isEmpty) return s;
    _guards.last.add(g);
    return v;
  }

  /// Un objetivo de la cadena (sin abrir otra).
  String expr1(Expression e) {
    if (_hasGuard(e)) return _expr(e);
    // Lo que no es parte de la cadena no hereda sus cortes.
    return paren(e);
  }

  String _expr(Expression e) {
    switch (e) {
      case ParenthesizedExpression():
        final i = expr(e.expression);
        return _wrapped(i) && i.startsWith('(') ? i : '($i)';
      case IntegerLiteral():
        if (isDouble(e.staticType)) return dbl(e.value!.toDouble());
        final lx = e.literal.lexeme.replaceAll('_', '');
        final hex = lx.toLowerCase().startsWith('0x');
        final x = hex && e.value! < 0 ? 'unchecked((long)$lx)' : hex ? lx : '${e.value}';
        return hex && e.value! < 0 ? x : _bare(e) ? x : '${x}L';
      case DoubleLiteral():
        return dbl(e.value, e.literal.lexeme);
      case BooleanLiteral():
        return '${e.value}';
      case NullLiteral():
        final t = e.staticType;
        return t == null ? 'null' : 'null';
      case SimpleStringLiteral():
        return str(e.value);
      case AdjacentStrings():
        return '(${e.strings.map(expr).join(' + ')})';
      case StringInterpolation():
        return interp(e);
      case SimpleIdentifier():
        return ident(e);
      case PrefixedIdentifier():
        return prefixed(e);
      case PropertyAccess():
        return propAccess(e);
      case MethodInvocation():
        return invoke(e);
      case FunctionExpressionInvocation():
        var f = e.function;
        while (f is ParenthesizedExpression) {
          f = f.expression;
        }
        final ft = f.staticType;
        final fn = f is FunctionExpression ? '((${type(ft)})(${expr(f)}))' : expr1(f);
        if (ft is! FunctionType) return '$fn.Call(${args(e.argumentList).join(', ')})';
        return '$fn(${argsFor(ft, e.argumentList).join(', ')})';
      case InstanceCreationExpression():
        return create(e);
      case IndexExpression():
        return index(e);
      case BinaryExpression():
        return binary(e);
      case PrefixExpression():
        return prefix(e);
      case PostfixExpression():
        if (e.operator.lexeme == '!') {
          final t = e.operand.staticType!;
          final s = expr1(e.operand);
          return isValue(t) && isNullable(t) ? '$s.Value' : s;
        }
        return incr(e.operand, e.operator.lexeme, false);
      case AssignmentExpression():
        final s = assign(e);
        return s;
      case ConditionalExpression():
        final t = _want is RecordType && e.staticType is RecordType ? _want! : e.staticType!;
        final a = expr(e.thenExpression, to: t), b = expr(e.elseExpression, to: t);
        final need = type(e.thenExpression.staticType) != type(t) || type(e.elseExpression.staticType) != type(t) ||
            t is FunctionType;
        final c = need && type(t) != 'object' ? '(${type(t)})' : need ? '(object)' : '';
        String side(Expression x, String s) => c.isEmpty || x is ThrowExpression ? s : '$c(${s})';
        return '${paren(e.condition)} ? ${side(e.thenExpression, a)} : ${need ? side(e.elseExpression, b) : b}';
      case IsExpression():
        final t = e.type.type!;
        final x = isNum(t) && t.isDartCoreNum ? 'D.IsNum(${expr(e.expression)})'
            : t is InterfaceType && isCore(t.element) && t.typeArguments.isNotEmpty && const {'List','Map','Set','Iterable'}.contains(t.element.name)
                ? 'D.Is${t.element.name}(${expr(e.expression)})'
                : '${paren(e.expression)} is ${type(_nonNull(t))}';
        return e.notOperator != null ? '!($x)' : x;
      case AsExpression():
        return asExpr(e);
      case FunctionExpression():
        return lambda(e);
      case ListLiteral():
        return listLit(e);
      case SetOrMapLiteral():
        return e.isMap ? mapLit(e) : setLit(e);
      case RecordLiteral():
        return recordLit(e);
      case ThisExpression():
        return _ext != null ? 'self' : 'this';
      case SuperExpression():
        return 'base';
      case CascadeExpression():
        return cascadeExpr(e);
      case SwitchExpression():
        return switchExpr(e);
      case ThrowExpression():
        return 'throw ${thrown(e.expression)}';
      case AwaitExpression():
        return 'await ${paren(e.expression)}';
      case FunctionReference():
        return expr(e.function);
      case ConstructorReference():
        final c = e.constructorName.element!;
        final ps = [for (var i = 0; i < c.formalParameters.length; i++) 'a$i'];
        final rt = (e.staticType as FunctionType).returnType;
        return '((${ps.join(', ')}) => ${newOf(c, type(rt), ps)})';
      case ImplicitCallReference():
        return '${expr1(e.expression)}.Call';
      case DotShorthandPropertyAccess():
        return staticRef(e.propertyName.element!);
      case DotShorthandInvocation():
        final el = e.memberName.element as ExecutableElement;
        return '${staticRef(el)}(${args(e.argumentList).join(', ')})';
      case DotShorthandConstructorInvocation():
        final c = e.constructorName.element as ConstructorElement;
        return newOf(c, type(e.staticType), args(e.argumentList));
      case PatternAssignment():
        final p = e.pattern;
        if (p is RecordPattern && p.fields.every((f) => f.name == null && f.pattern is AssignedVariablePattern)) {
          return '(${[for (final f in p.fields) local((f.pattern as AssignedVariablePattern).element!)].join(', ')}) = ${expr(e.expression)}';
        }
        return todo('PatternAssignment', e);
      case TypeLiteral():
        return 'typeof(${type(e.type.type)})';
      case RethrowExpression():
        return 'throw';
      default:
        return todo(e.runtimeType.toString(), e);
    }
  }

  String dbl(double v, [String? lex]) {
    if (v.isNaN) return 'double.NaN';
    if (v.isInfinite) return v > 0 ? 'double.PositiveInfinity' : 'double.NegativeInfinity';
    if (lex != null && !lex.contains('_')) return lex.startsWith('.') ? '0$lex' : lex;
    final s = v.toString();
    return s.contains(RegExp('[.e]')) ? s : '$s.0';
  }

  /// Si el entero puede ir sin la L (el otro lado ya es long).
  bool _bare(IntegerLiteral e) {
    AstNode n0 = e;
    while (n0.parent is PrefixExpression || n0.parent is ParenthesizedExpression) {
      n0 = n0.parent!;
    }
    final p = n0.parent;
    if (e.value!.abs() > 0x7fffffff) return false;
    if (p is IndexExpression) return p.index == n0 && (p.realTarget.staticType?.isDartCoreList ?? false) || arrayOf(p.realTarget.staticType) != null;
    if (p is VariableDeclaration) {
      final v = p.declaredFragment!.element as VariableElement;
      return isInt(v.type);
    }
    if (p is BinaryExpression) {
      if (const {'<<', '>>', '>>>', '==', '!='}.contains(p.operator.lexeme)) {
        return !(p.leftOperand == n0 && p.operator.lexeme.length > 1 && p.operator.lexeme[0] != '=' && p.operator.lexeme[0] != '!');
      }
      final o = p.leftOperand == n0 ? p.rightOperand : p.leftOperand;
      return !_hasOnlyInts(o) && isInt(o.staticType);
    }
    if (p is AssignmentExpression) return isInt(p.leftHandSide.staticType) && isInt(p.writeType) && p.operator.lexeme != '~/=' && p.operator.lexeme != '%=';
    if (p is ReturnStatement || p is ExpressionFunctionBody) return isInt(_ret);
    return false;
  }

  bool _hasOnlyInts(Expression e) => switch (e) {
        IntegerLiteral() => true,
        ParenthesizedExpression() => _hasOnlyInts(e.expression),
        PrefixExpression() => _hasOnlyInts(e.operand),
        BinaryExpression() => _hasOnlyInts(e.leftOperand) && _hasOnlyInts(e.rightOperand),
        _ => false,
      };

  String esc(String s) {
    final b = StringBuffer();
    for (final c in s.codeUnits) {
      b.write(switch (c) {
        0x22 => r'\"', 0x5c => r'\\', 0x0a => r'\n', 0x0d => r'\r', 0x09 => r'\t', 0 => r'\0',
        _ when c < 32 || c == 0x7f || c >= 0xd800 && c < 0xe000 || c == 0x2028 || c == 0x2029 || c == 0xfeff =>
          '\\u${c.toRadixString(16).padLeft(4, '0')}',
        _ => String.fromCharCode(c),
      });
    }
    return b.toString();
  }

  String str(String s) => '"${esc(s)}"';

  String interp(StringInterpolation e) {
    final b = StringBuffer(r'$"');
    for (final x in e.elements) {
      if (x is InterpolationString) {
        b.write(esc(x.value).replaceAll('{', '{{').replaceAll('}', '}}'));
      } else if (x is InterpolationExpression) {
        final t = x.expression.staticType;
        final s = expr(x.expression);
        final plain = isStr(t) && !isNullable(t!) || isInt(t) && !isNullable(t!);
        b.write(plain ? '{${s.contains(RegExp('[:?]')) ? '($s)' : s}}' : '{D.S($s)}');
      }
    }
    b.write('"');
    return b.toString();
  }

  String thrown(Expression e) {
    final t = e.staticType;
    if (isStr(t) || t is! InterfaceType) return 'new DartError(D.S(${expr(e)}))';
    return expr(e);
  }

  static bool isTest(LibraryElement l) =>
      const {'flutter_test', 'matcher', 'test_api', 'test'}.contains(l.uri.pathSegments.first);

  String staticRef(Element e) {
    final b = e is ExecutableElement ? e.baseElement : e;
    var v = b is PropertyAccessorElement ? b.variable : b;
    final o = v.enclosingElement;
    if (isCore(v)) {
      if (o is LibraryElement || o is! InterfaceElement) return coreTop(v.name!);
      if (v.name == 'bytesPerElement') {
        return const {'double': '8L', 'long': '8L', 'float': '4L', 'int': '4L', 'uint': '4L', 'short': '2L', 'ushort': '2L', 'byte': '1L'}[typedArrays[o.name]]!;
      }
      return '${type(o.thisType).split('<').first.replaceAll('[]', '')}.${pascal(v.name!)}'
          .replaceFirst(RegExp(r'^object\.'), 'DartObject.').replaceFirst(RegExp(r'^Task\.'), 'DartFuture.')
          .replaceFirst(RegExp(r'^IEnumerable\.'), 'DartIterable.')
          .replaceFirst(RegExp(r'^double\.'), 'DartDouble.').replaceFirst(RegExp(r'^long\.'), 'DartInt.')
          .replaceFirst(RegExp(r'^string\.'), 'DartString.');
    }
    if (o is LibraryElement && n.libs[o] == null && knownSpace(o) != null) n.addKnownLib(o);
    if (o is LibraryElement) return '${n.libs[o] ?? (isTest(o) ? 'Comprobar' : 'Missing')}.${n.member(v)}';
    if (o is InstanceElement) return '${typeName(o)}.${n.member(v)}';
    return n.member(v);
  }

  static String coreTop(String s) => switch (s) {
        'pi' => 'System.Math.PI',
        'e' => 'System.Math.E',
        'sqrt' => 'System.Math.Sqrt',
        'sin' => 'System.Math.Sin',
        'cos' => 'System.Math.Cos',
        'tan' => 'System.Math.Tan',
        'asin' => 'System.Math.Asin',
        'acos' => 'System.Math.Acos',
        'atan' => 'System.Math.Atan',
        'atan2' => 'System.Math.Atan2',
        'exp' => 'System.Math.Exp',
        'log' => 'System.Math.Log',
        'min' => 'System.Math.Min',
        'max' => 'System.Math.Max',
        _ => 'D.${pascal(s)}',
      };

  /// Quita la nulabilidad o convierte si Dart ya sabe el tipo.
  String promote(String s, Expression e, DartType? declared) {
    final st = e.staticType;
    if (_lhs || declared == null || st == null || declared is FunctionType) return s;
    if (declared is TypeParameterType) {
      if (st != null && type(st) == 'long') return 'D.L($s)';
      if (st != null && type(st) == 'double') return 'D.R($s)';
      return st is TypeParameterType ? s : isValue(st) || st is InterfaceType && !isDyn(st) ? '((${type(st)})(object)$s)' : s;
    }
    final a = type(declared), b = type(st);
    if (a == b || b == 'object') return s;
    if ('$b?' == a) return '$s.Value';
    if (st.isDartCoreNull || st is NeverType) return s;
    if (_hasTypeParam(declared)) return s;
    if (isDyn(declared) || declared is InterfaceType && st is InterfaceType && !(isCore(st.element) && const {'List','Map','Set'}.contains(st.element.name) && isCore(declared.element) && declared.element.name == st.element.name)) {
      if (isNum(st) && st.isDartCoreNum) return 'D.Num($s)';
      if (st is InterfaceType && isCore(st.element) && isDyn(declared)) {
        final a = st.typeArguments.map(typeArg).join(', ');
        if (st.isDartCoreList) return 'D.AsList<$a>($s)';
        if (st.isDartCoreMap) return 'D.AsMap<$a>($s)';
      }
      return '((${type(st)})$s)';
    }
    return s;
  }

  bool _hasTypeParam(DartType t) => switch (t) {
        TypeParameterType() => true,
        InterfaceType() => t.typeArguments.any(_hasTypeParam),
        RecordType() => [...t.positionalFields, ...t.namedFields].any((f) => _hasTypeParam(f.type)),
        FunctionType() => true,
        _ => false,
      };

  /// En una escritura compuesta, el elemento está en la asignación.
  Element? elOf(SimpleIdentifier e) {
    if (e.element != null) return e.element;
    AstNode n0 = e;
    while (n0.parent is PropertyAccess && (n0.parent as PropertyAccess).propertyName == n0 ||
        n0.parent is PrefixedIdentifier && (n0.parent as PrefixedIdentifier).identifier == n0 ||
        n0.parent is ParenthesizedExpression) {
      n0 = n0.parent!;
    }
    final p = n0.parent;
    if (p is AssignmentExpression && p.leftHandSide != n0) return null;
    return p is CompoundAssignmentExpression ? p.writeElement ?? p.readElement : null;
  }

  String ident(SimpleIdentifier e) {
    final el = elOf(e);
    if (el == null) return safe(e.name);
    if (el is MethodElement && isCore(el) && !el.isStatic) return _coreTear(_ext != null ? 'self' : 'this', _ext != null ? (_ext as ExtensionElement).extendedType : _cls!.thisType, el);
    if (el is FormalParameterElement || el is LocalVariableElement || el is LocalFunctionElement) {
      final s = local(el);
      return el is VariableElement ? promote(s, e, el.type) : s;
    }
    if (el is InterfaceElement) return 'typeof(${typeName(el)})';
    if (el is ExecutableElement || el is VariableElement) {
      final b = el is ExecutableElement ? el.baseElement : el;
      final o = b.enclosingElement;
      final declared = b is GetterElement ? b.returnType : b is SetterElement ? null : b is VariableElement ? b.type : null;
      if (o is LibraryElement || b is ExecutableElement && b.isStatic || b is FieldElement && b.isStatic) {
        final own = o is InterfaceElement && identical(o, _cls);
        return promote(own ? n.member(b is PropertyAccessorElement ? b.variable : b) : staticRef(el), e, declared);
      }
      if (_ext != null && o is! LibraryElement) {
        return promote(member('self', _ext is ExtensionElement ? (_ext as ExtensionElement).extendedType : _ext!.thisType, el), e, declared);
      }
      if (isCore(b)) return promote(member('this', _cls!.thisType, el), e, declared);
      final f = b is PropertyAccessorElement ? b.variable : b;
      if (_lhs && f is FieldElement && _fieldBacked.contains(f)) return '${n.member(f)}Field';
      if (o is ExtensionElement) return promote('this.${n.member(f)}', e, declared);
      return promote(n.member(b is PropertyAccessorElement ? b.variable : b), e, declared);
    }
    return safe(e.name);
  }

  static const _coreValueGetters = {'isNaN', 'isInfinite', 'isFinite', 'isNegative', 'sign', 'isEven', 'isOdd', 'bitLength'};

  /// `target.miembro` según el tipo de [on].
  String member(String target, DartType on, Element el) {
    final b = el is ExecutableElement ? el.baseElement : el;
    final name = b.displayName;
    if (name == 'hashCode') return 'D.Hash($target)';
    if (name == 'name' && on.element is EnumElement && isCore(b)) return '$target.EnumName';
    if (on is RecordType && on.positionalFields.length + on.namedFields.length == 1) return '$target.Item1';
    if (on is RecordType) return '$target.${name.startsWith(r'$') ? 'Item${name.substring(1)}' : pascal(name)}';
    if (name == 'hashCode') return 'D.Hash($target)';
    if (name == 'runtimeType') return '$target.GetType()';
    if (isCore(b)) {
      if (isNum(on)) {
        return switch (name) {
          'isNaN' => 'double.IsNaN($target)',
          'isInfinite' => 'double.IsInfinity($target)',
          'isFinite' => 'double.IsFinite($target)',
          _ => 'D.${pascal(name)}($target)',
        };
      }
      if (isStr(on)) return 'DartString.${pascal(name)}($target)';
      if (arrayOf(on) != null && name == 'length') return '$target.Length';
      if (_orNull.contains(name) && on is InterfaceType && _plainValue(_iterArg(on))) return '$target.${pascal(name)}V()';
      if (on is FunctionType && name == 'call') return target;
      return '$target.${pascal(name)}';
    }
    if (b.enclosingElement is ExtensionElement) {
      return '$target.${n.member(b is PropertyAccessorElement ? b.variable : b)}';
    }
    return '$target.${n.member(b is PropertyAccessorElement ? b.variable : b)}';
  }

  String prefixed(PrefixedIdentifier e) {
    final p = e.prefix.element, el = elOf(e.identifier);
    if (p is PrefixElement || p is InterfaceElement || p is ExtensionElement || p is TypeAliasElement) {
      if (el is InterfaceElement) return 'typeof(${typeName(el)})';
      if (el == null) return todo('sin elemento', e);
      return promote(staticRef(el), e, el is GetterElement ? el.baseElement.returnType : null);
    }
    final t = e.prefix.staticType!;
    final old = _lhs;
    _lhs = false;
    final target = ident(e.prefix);
    _lhs = old;
    if (el == null) return _noElement(target, t, e.identifier.name, e);
    if (el is MethodElement && isCore(el)) return _coreTear(target, t, el);
    return promote(member(target, t, el), e, el is GetterElement ? el.baseElement.returnType : null);
  }

  /// Un método de Dart sin llamar (`palabras.contains`).
  String _coreTear(String t, DartType on, MethodElement el) {
    final k = el.formalParameters.where((p) => p.isRequiredPositional).length;
    final a = [for (var i = 0; i < k; i++) 'a$i'];
    final nm = pascal(el.name!);
    final call = isStr(on) ? 'DartString.$nm(${[t, ...a].join(', ')})'
        : isNum(on) ? 'D.$nm(${[t, ...a].join(', ')})' : '$t.$nm(${a.join(', ')})';
    return '((${a.join(', ')}) => $call)';
  }

  String _noElement(String target, DartType t, String name, AstNode e) {
    if (t is RecordType && t.positionalFields.length + t.namedFields.length == 1) return '$target.Item1';
    if (t is RecordType) return '$target.${name.startsWith(r'$') ? 'Item${name.substring(1)}' : pascal(name)}';
    if (t is FunctionType && name == 'call') return target;
    return todo('sin elemento $name', e);
  }

  String propAccess(PropertyAccess e) {
    final el = elOf(e.propertyName);
    final target = e.target;
    String t;
    DartType ty;
    if (e.isCascaded && target == null) {
      t = _cascade.last;
      ty = e.realTarget.staticType!;
    } else {
      if (target is Identifier && (target.element is InterfaceElement || target.element is ExtensionElement) || target is TypeLiteral) {
        return promote(staticRef(el!), e, el is GetterElement ? el.baseElement.returnType : null);
      }
      final old = _lhs;
      _lhs = false;
      t = e.isNullAware ? guard(target!) : expr1(target!);
      _lhs = old;
      ty = target.staticType ?? e.staticType!;
    }
    if (e.isNullAware) ty = _nonNull(ty);
    if (el == null) return _noElement(t, ty, e.propertyName.name, e);
    // `Random(2).nextDouble`: el azar se crea una sola vez, no en cada llamada.
    if (el is MethodElement && isCore(el) && (target is InstanceCreationExpression || target is MethodInvocation)) {
      return 'D.Let<${type(ty)}, ${func(e.staticType as FunctionType)}>($t, o_ => ${_coreTear('o_', ty, el)})';
    }
    if (el is MethodElement && isCore(el)) return _coreTear(t, ty, el);
    return promote(member(t, ty, el), e, el is GetterElement ? el.baseElement.returnType : null);
  }

  // ── Llamadas ───────────────────────────────────────────────────────
  List<String> args(ArgumentList l, {bool collection = false}) {
    final pos = <String>[], named = <String>[];
    for (final a in l.arguments) {
      final p = a.correspondingParameter;
      var to = p?.type;
      if (p != null && isCore(p.baseElement)) {
        // Los métodos de Dart reciben los arreglos tal cual.
        if (!collection && arrayOf(a.argumentExpression.staticType) != null) to = null;
        if (to is InterfaceType && to.typeArguments.any(isDyn)) to = null;
      }
      final x = expr(a.argumentExpression, to: to);
      if (a is NamedArgument) {
        named.add('${p == null ? safe(a.name.lexeme) : argName(p)}: $x');
      } else {
        // Un opcional de posición tras nombrados requeridos.
        pos.add(x);
      }
    }
    return [...pos, ...named];
  }

  List<String> argsFor(FunctionType t, ArgumentList l) {
    final by = <String, String>{}, pos = <String>[];
    for (final a in l.arguments) {
      final x = expr(a.argumentExpression, to: a.correspondingParameter?.type);
      if (a is NamedArgument) {
        by[a.name.lexeme] = x;
      } else {
        pos.add(x);
      }
    }
    final r = <String>[];
    for (final (i, p) in funcOrder(t).indexed) {
      if (p.isPositional) {
        r.add(i < pos.length ? pos[i] : 'default');
      } else {
        r.add(by[p.name] ?? 'default');
      }
    }
    return r;
  }

  String _typeArgs(MethodInvocation e, ExecutableElement? el) {
    final a = e.typeArgumentTypes;
    if (a == null || a.isEmpty || el == null) return '';
    // `medir<void>(...)`: en C# es otra función, la que recibe un Action.
    if (a.any((x) => x is VoidType || x.isDartCoreNull) && knownSpace(el.library) == null) return '';
    return '<${a.map(typeArg).join(', ')}>';
  }

  String invoke(MethodInvocation e) {
    final el = e.methodName.element;
    final name = e.methodName.name;
    final target = e.target;
    // Variable con una función.
    if (el is VariableElement || el is PropertyAccessorElement) {
      final ft = e.staticInvokeType as FunctionType;
      final f = target == null && !e.isCascaded ? ident(e.methodName)
          : member(e.isCascaded ? _cascade.last : e.isNullAware ? guard(target!) : expr1(target!), (target ?? e.realTarget!).staticType!, el!);
      return '$f(${argsFor(ft, e.argumentList).join(', ')})';
    }
    final ex = el is ExecutableElement ? el.baseElement : null;
    if (ex is LocalFunctionElement) return '${local(ex)}${_typeArgs(e, ex)}(${args(e.argumentList).join(', ')})';
    if (ex != null && (ex.isStatic || ex.enclosingElement is LibraryElement)) {
      final own = identical(ex.enclosingElement, _cls);
      if (isCore(ex)) return coreStatic(ex, e);
      return '${own ? n.member(ex) : staticRef(ex)}${_typeArgs(e, ex)}(${args(e.argumentList).join(', ')})';
    }
    String t;
    DartType ty;
    if (e.isCascaded && target == null) {
      t = _cascade.last;
      ty = _nonNull(e.realTarget!.staticType!);
    } else if (target == null) {
      if (_ext != null) {
        t = 'self';
        ty = (_ext as ExtensionElement).extendedType;
      } else {
        t = 'this';
        ty = _cls!.thisType;
      }
    } else {
      ty = target.staticType!;
      t = e.isNullAware ? guard(target) : expr1(target);
      if (e.isNullAware) ty = _nonNull(ty);
    }
    if (ty is FunctionType && name == 'call') return '$t(${argsFor(ty, e.argumentList).join(', ')})';
    if (ex == null) return ty is DynamicType ? todo('dinamico $name', e) : todo('metodo $name', e);
    if (name == 'toString') return isDyn(ty) || isValue(ty) || isStr(ty) || isNullable(ty) || isCore(ex.enclosingElement) && !(ty is InterfaceType && !isCore(ty.element)) ? 'D.S($t)' : '$t.ToString()';
    if (isCore(ex) && ex.enclosingElement is! ExtensionElement) return coreCall(e, t, ty, ex);
    if (isCore(ex)) return '$t.${pascal(name)}(${args(e.argumentList).join(', ')})';
    final m = n.member(ex);
    // Lo de una extensión se llama siempre sobre algo.
    final head = target == null && !e.isCascaded && _ext == null && ex.enclosingElement is! ExtensionElement ? m : '$t.$m';
    return '$head${_typeArgs(e, ex)}(${args(e.argumentList).join(', ')})';
  }

  String coreStatic(ExecutableElement ex, MethodInvocation e) {
    final o = ex.enclosingElement;
    final a = args(e.argumentList);
    if (o is LibraryElement) {
      final t = e.staticType;
      final f = coreTop(ex.name!);
      if ((ex.name == 'min' || ex.name == 'max') && t != null && !isInt(t)) {
        // Mismo tipo a los dos lados.
        return '$f(${e.argumentList.arguments.map((x) => isInt(x.argumentExpression.staticType) ? '(double)${paren(x.argumentExpression)}' : expr(x.argumentExpression)).join(', ')})';
      }
      return '$f(${a.join(', ')})';
    }
    return '${staticRef(ex)}(${a.join(', ')})';
  }

  /// Métodos de los tipos de Dart.
  String coreCall(MethodInvocation e, String t, DartType ty, ExecutableElement ex) {
    final name = ex.name!;
    final a = args(e.argumentList, collection: arrayOf(ty) == null && ty is InterfaceType &&
        const {'List', 'Set', 'Iterable', 'Queue', 'ListQueue'}.contains(ty.element.name));
    if (isNum(ty)) {
      final i = isInt(ty);
      switch (name) {
        case 'toDouble':
          return i ? '(double)$t' : t;
        case 'toInt' || 'truncate':
          return i ? t : 'D.ToInt($t)';
        case 'abs':
          return 'System.Math.Abs($t)';
        case 'floorToDouble':
          return 'System.Math.Floor((double)$t)';
        case 'ceilToDouble':
          return 'System.Math.Ceiling((double)$t)';
        case 'roundToDouble':
          return 'D.RoundToDouble($t)';
        case 'truncateToDouble':
          return 'System.Math.Truncate((double)$t)';
        case 'clamp':
          final r = e.staticType!;
          if (i && isInt(r)) return 'D.Clamp($t, ${a.join(', ')})';
          return 'D.Clamp((double)$t, ${a.join(', ')})';
        case 'compareTo':
          return 'D.Compare($t, ${a.single})';
        case 'floor' || 'ceil' || 'round':
          if (i) return t;
      }
      return 'D.${pascal(name)}(${[t, ...a].join(', ')})';
    }
    if (isStr(ty)) {
      if (name == 'compareTo') return 'string.CompareOrdinal($t, ${a.single})';
      return 'DartString.${pascal(name)}(${[t, ...a].join(', ')})';
    }
    if (isDyn(ty) || ty is TypeParameterType) {
      if (name == 'compareTo') return 'D.Compare($t, ${a.single})';
      return '$t.${pascal(name)}(${a.join(', ')})';
    }
    // Las funciones que dan otro tipo: el resultado, ya convertido.
    final narrow = arrayOf(ty);
    if (narrow != null && narrow != 'double' && narrow != 'long' &&
        !const {'sublist', 'setAll', 'setRange', 'fillRange', 'sort', 'indexOf'}.contains(name)) {
      t = 'D.Wide($t)';
    }
    final ta = e.typeArgumentTypes;
    final generic = ta != null && ta.isNotEmpty && !const {'then', 'whenComplete', 'catchError', 'timeout'}.contains(name);
    var g = '';
    if (generic) {
      if (name == 'cast' || name == 'whereType') {
        final el = _iterArg(ty);
        final isMap = ty.isDartCoreMap;
        g = isMap || ty.isDartCoreList || ty.isDartCoreSet ? '<${ta.map(typeArg).join(', ')}>' : '<${typeArg(el)}, ${ta.map(typeArg).join(', ')}>';
        if (name == 'whereType' && ta.first.isDartCoreNum) return 'D.WhereNum($t)';
        if (name == 'whereType') return 'D.WhereType<${typeArg(ta.first)}>($t)';
      }
      for (final x in e.argumentList.arguments) {
        final f = x.argumentExpression;
        if (f is FunctionExpression) {
          final want = x.correspondingParameter?.type;
          if (want is FunctionType && f.staticType is FunctionType) {
            final k = e.argumentList.arguments.indexOf(x);
            if (type((f.staticType as FunctionType).returnType) != type(want.returnType) || want.returnType is InterfaceType && !isValue(want.returnType)) {
              a[k] = '(${type(want)})(${a[k]})';
            }
          }
        }
      }
    }
    if (name == '[]') return '$t[${a.single}]';
    if ((name == 'firstKey' || name == 'lastKey') && _plainValue((ty as InterfaceType).typeArguments.first)) return '$t.${pascal(name)}V()';
    if (name == 'remove' && _mapOfValue(ty)) return '$t.RemoveOrNull(${a.single})';
    if (_orNull.contains(name) && _plainValue(_iterArg(ty))) return '$t.${pascal(name)}V(${a.join(', ')})';
    return '$t.${pascal(name)}$g(${a.join(', ')})';
  }

  String create(InstanceCreationExpression e) {
    final c = e.constructorName.element!;
    final t = e.staticType!;
    return newOf(c, type(_nonNull(t)), args(e.argumentList), t: t);
  }

  String newOf(ConstructorElement c, String ts, List<String> a, {DartType? t}) {
    final b = c.baseElement;
    final o = b.enclosingElement;
    final nm = b.name == 'new' ? '' : (b.name ?? '');
    if (isCore(o)) {
      final arr = typedArrays[o.name];
      if (arr != null) {
        if (nm.isEmpty) return 'new $arr[${a.single}]';
        return 'DartTyped.${o.name}${pascal(nm)}(${a.join(', ')})';
      }
      if (ts == 'System.Exception') return 'new DartException(${a.join(', ')})';
      if (ts.startsWith('Task')) return 'DartFuture.${nm.isEmpty ? 'Create' : pascal(nm)}${ts.substring(4)}(${a.join(', ')})';
      if (ts.startsWith('IEnumerable')) return 'DartIterable.${nm.isEmpty ? 'Create' : pascal(nm)}${ts.substring(11)}(${a.join(', ')})';
      if (nm.isEmpty) return 'new $ts(${a.join(', ')})';
      return '${ts == 'string' ? 'DartString' : ts}.${pascal(nm)}(${a.join(', ')})';
    }
    if (knownSpace(o.library) != null) {
      // Lo escrito a mano: sin nombre es un constructor de siempre.
      if (nm.isEmpty) return 'new $ts(${a.join(', ')})';
      if (o.name == 'MeshGeometry') return '$ts.${pascal(nm)}(${a.join(', ')})';
    }
    if (b.isFactory) return '$ts.${factoryName(b)}(${a.join(', ')})';
    final tag = ctorTag(b);
    return 'new $ts(${[if (tag.isNotEmpty) 'default($ts.$tag)', ...a].join(', ')})';
  }

  /// Un mapa cuyo valor en C# no puede ser null.
  bool _mapOfValue(DartType t) {
    if (t is! InterfaceType) return false;
    final m = t.isDartCoreMap || t.element.name == 'Expando' && isCore(t.element)
        ? t
        : t.allSupertypes.where((s) => s.isDartCoreMap).firstOrNull;
    return m != null && _plainValue(m.typeArguments.last);
  }

  DartType? _mapKey(DartType t) {
    if (t is! InterfaceType) return null;
    final m = t.isDartCoreMap ? t : t.allSupertypes.where((s) => s.isDartCoreMap).firstOrNull;
    return m?.typeArguments.first;
  }

  bool _plainValue(DartType t) => isValue(t) && !isNullable(t);

  /// Miembros de Dart que dan `T?`: con números hay una versión aparte.
  static const _orNull = {'firstOrNull', 'lastOrNull', 'singleOrNull', 'elementAtOrNull', 'lookup'};

  String index(IndexExpression e) {
    final target = e.target;
    String t;
    DartType ty;
    final old = _lhs;
    _lhs = false;
    if (e.isCascaded && target == null) {
      t = _cascade.last;
      ty = e.realTarget.staticType!;
    } else {
      t = e.question != null ? guard(target!) : expr1(target!);
      ty = target.staticType!;
    }
    final kt = _mapKey(ty);
    var i = expr(e.index, to: kt);
    if (kt != null && !isDyn(kt) && e.index.staticType is! DynamicType && isDyn(e.index.staticType)) i = 'D.As<${type(kt)}>($i)';
    _lhs = old;
    if (kt != null && !_lhs && _plainValue(kt) && isNullable(e.index.staticType!) && isValue(e.index.staticType)) {
      return _mapOfValue(ty) ? '$t.GetNV($i)' : '$t.GetN($i)';
    }
    if (isStr(ty)) return 'DartString.At($t, $i)';
    if (!_lhs && _mapOfValue(ty)) return '$t.Get($i)';
    final arr = arrayOf(_nonNull(ty));
    final s = '$t[$i]';
    if (_lhs || arr == null || arr == 'double' || arr == 'long') return s;
    return arr == 'float' ? '(double)$s' : '(long)$s';
  }

  String lhs(Expression e) {
    _lhs = true;
    final s = _expr(e);
    _lhs = false;
    return s;
  }

  String assign(AssignmentExpression e, {bool stmt = false}) {
    final l = e.leftHandSide, op = e.operator.lexeme;
    final arr = l is IndexExpression ? arrayOf(l.realTarget.staticType == null ? null : _nonNull(l.realTarget.staticType!)) : null;
    final wt = e.writeType, rt = e.readType;
    final cast = arr != null && arr != 'double' && arr != 'long' ? '($arr)' : '';
    if (op == '=') {
      final target = lhs(l);
      final v = expr(e.rightHandSide, to: wt);
      return '$target = ${cast.isEmpty ? v : '$cast($v)'}';
    }
    final target = lhs(l);
    if (op == '??=') {
      if (l is IndexExpression && _mapOfValue(_nonNull(l.realTarget.staticType!))) {
        final i = target.lastIndexOf('[');
        final m = target.substring(0, i), k = expr(l.index);
        return '${target.substring(0, target.length - k.length - 2) == m ? m : target.substring(0, target.length - k.length - 2)}.PutIfAbsent($k, () => ${expr(e.rightHandSide)})';
      }
      final v = expr(e.rightHandSide, to: wt);
      return stmt ? '$target ??= $v' : '($target ??= $v)';
    }
    final o = op.substring(0, op.length - 1);
    final r = e.rightHandSide;
    final simple = const {'+', '-', '*', '&', '|', '^'}.contains(o) || o == '/' && isDouble(rt);
    if (cast.isEmpty && simple && !(wt is InterfaceType && !isNum(wt) && !isStr(wt) && !(wt.isDartCoreBool))) {
      return '$target $op ${o == '+' && isStr(rt) ? expr(r) : expr(r)}';
    }
    final read = cast.isEmpty ? target : '${arr == 'float' ? '(double)' : '(long)'}$target';
    final v = arith(o, read, rt!, paren(r), r.staticType!);
    return '$target = ${cast.isEmpty ? v : '$cast($v)'}';
  }

  String incr(Expression x, String op, bool pre) {
    final t = lhs(x);
    final arr = x is IndexExpression ? arrayOf(x.realTarget.staticType) : null;
    // ignore: unused_local_variable
    final _ = arr;
    return pre ? '$op$t' : '$t$op';
  }

  String arith(String op, String a, DartType ta, String b, DartType tb) {
    if (isNum(ta) && isNum(tb)) {
      final ints = isInt(ta) && isInt(tb);
      switch (op) {
        case '/':
          return ints ? '(double)$a / $b' : '$a / $b';
        case '~/':
          return ints ? 'D.DivInt($a, $b)' : 'D.ToInt((double)$a / $b)';
        case '%':
          return 'D.Mod($a, $b)';
        case '<<':
          return 'D.Shl($a, $b)';
        case '>>':
          return 'D.Shr($a, $b)';
        case '>>>':
          return 'D.Ushr($a, $b)';
      }
    }
    if (op == '~/') return '$a.OpDivideInt($b)';
    return '$a $op $b';
  }

  String eq(String a, DartType ta, String b, DartType tb) {
    if (a == 'null' || b == 'null') return a == 'null' ? '$b is null' : '$a is null';
    if (isNum(ta) && isNum(tb) || isStr(ta) && isStr(tb) || ta.isDartCoreBool && tb.isDartCoreBool) return '$a == $b';
    if (ta is InterfaceType && tb is InterfaceType && !isCore(ta.element) && !isCore(tb.element)) {
      bool has(InterfaceType t) => w.equals.contains(t.element) || t.allSupertypes.any((s) => w.equals.contains(s.element));
      if (!has(ta) && !has(tb) && !w.asInterface.contains(ta.element) && !w.extended.contains(ta.element)) return '$a == $b';
    }
    return 'D.Eq($a, $b)';
  }

  String binary(BinaryExpression e) {
    final op = e.operator.lexeme, l = e.leftOperand, r = e.rightOperand;
    final tl = l.staticType!, tr = r.staticType!;
    if (op == '==' || op == '!=') {
      if (l is NullLiteral || r is NullLiteral) {
        final x = paren(l is NullLiteral ? r : l);
        return op == '==' ? '$x is null' : '$x is not null';
      }
      final s = eq(paren(l), tl, paren(r), tr);
      if (op == '==') return s;
      return s.startsWith('D.Eq') ? '!$s' : '${paren(l)} != ${paren(r)}';
    }
    String side(Expression x) {
      if (x is BinaryExpression) {
        final p = x.operator.lexeme;
        // Asociativo a la izquierda y misma familia: sin paréntesis.
        if (x == l && const {'+', '-'}.contains(p) && const {'+', '-'}.contains(op) ||
            x == l && p == '*' && op == '*' ||
            const {'*'}.contains(p) && const {'+', '-'}.contains(op) && isNum(x.staticType) ||
            p == op && (p == '&&' || p == '||') ||
            op == '&&' && const {'<', '>', '<=', '>='}.contains(p) || op == '||' && const {'<', '>', '<=', '>=', '&&'}.contains(p) ||
            const {'<', '>', '<=', '>='}.contains(op) && const {'+', '-', '*'}.contains(p) && isNum(x.staticType)) {
          return expr(x);
        }
      }
      return paren(x);
    }

    if (op == '??') {
      var x = r;
      while (x is ParenthesizedExpression) {
        x = x.expression;
      }
      if (x is ThrowExpression) return '${paren(l)} ?? ${expr(x)}';
      final et = e.staticType!;
      final own = type(_nonNull(tl)), all = type(_nonNull(et));
      final mixed = own != all && (all == 'object' || own != type(_nonNull(tr)) && !isValue(et));
      var rs = expr(r, to: et);
      if (RegExp(r'^\(?\([^()]*\) =>').hasMatch(rs)) rs = '(${type(_nonNull(et))})($rs)';
      return '${mixed ? '($all)' : ''}${paren(l)} ?? ${rs == expr(r) ? paren(r) : rs}';
    }
    if (op == '&&' || op == '||') return '${side(l)} $op ${side(r)}';
    if (isStr(tl) && op == '*') return 'DartString.Repeat(${paren(l)}, ${expr(r)})';
    if (isNum(tl) && isNum(tr)) return arith(op, side(l), tl, side(r), tr);
    if (isCore(e.element) && tl is InterfaceType && !isStr(tl) && !isNum(tl) && !tl.isDartCoreBool) {
      return '${paren(l)} $op ${paren(r)}';
    }
    return arith(op, side(l), tl, side(r), tr);
  }

  String prefix(PrefixExpression e) {
    final op = e.operator.lexeme;
    if (op == '++' || op == '--') return '($op${lhs(e.operand)})';
    final x = e.operand;
    if (op == '-' && x is IntegerLiteral) return '-${expr(x)}';
    return '$op${paren(x)}';
  }

  String asExpr(AsExpression e) {
    final t = e.type.type!;
    final s = expr(e.expression);
    if (type(e.expression.staticType) == type(t)) return s;
    if (t.isDartCoreNum) return isNullable(t) ? 'D.NumOrNull($s)' : 'D.Num($s)';
    if (t is InterfaceType && isCore(t.element)) {
      final a = t.typeArguments.map(typeArg).join(', ');
      switch (t.element.name) {
        case 'List':
          return 'D.AsList<$a>($s)';
        case 'Map':
          return 'D.AsMap<$a>($s)';
        case 'double':
          return isNullable(t) ? 'D.NumOrNull($s)' : 'D.Num($s)';
        case 'int':
          return isNullable(t) ? 'D.IntOrNull($s)' : 'D.Int($s)';
      }
    }
    if (isValue(e.expression.staticType) && !isValue(t)) return '(${type(t)})(object)(${s})';
    return '(${type(t)})${paren(e.expression)}';
  }

  String lambda(FunctionExpression e) {
    final ft = e.staticType as FunctionType;
    final ps = e.parameters?.parameters ?? const [];
    final els = [for (final p in ps) p.declaredFragment!.element];
    final sorted = [
      for (final p in els) if (p.isPositional) p,
      ...([for (final p in els) if (p.isNamed) p]..sort((a, b) => a.name!.compareTo(b.name!))),
    ];
    var un = 0;
    final head = '(${[
      for (final p in sorted)
        '${typeArg(p.type)} ${(p.name ?? '_').replaceAll('_', '').isEmpty ? '_${++un}' : local(p)}',
    ].join(', ')})';
    final b = e.body;
    final as = b.isAsynchronous ? 'async ' : '';
    final ctx = _lambdaRet(e) ?? ft.returnType;
    // Los cortes `?.` de afuera no entran.
    final g = [..._guards];
    _guards.clear();
    final oldDef = _defaults;
    _defaults = {};
    String r;
    if (b is ExpressionFunctionBody && !b.isAsynchronous && b.expression is! CascadeExpression &&
        b.expression is! ThrowExpression && !(ctx is VoidType)) {
      final old = _ret;
      _ret = ctx;
      r = '$head => ${expr(b.expression, to: ctx)}';
      _ret = old;
    } else {
      final saved = out.toString();
      final ind = _ind;
      out.clear();
      _ind = 0;
      body(b, null, b.isAsynchronous ? ft.returnType : ctx);
      final text = out.toString().trimRight();
      out
        ..clear()
        ..write(saved);
      _ind = ind;
      final ls = text.split('\n');
      r = '$as$head =>\n${ls.join('\n')}';
      // Corto: en una línea.
      if (ls.length == 3 && ls[1].length < 90) r = '$as$head => { ${ls[1].trim()} }';
    }
    _guards.addAll(g);
    _defaults = oldDef;
    return r;
  }

  /// Lo que se espera que devuelva la función según dónde va.
  DartType? _lambdaRet(FunctionExpression e) {
    AstNode x = e;
    while (x.parent is ParenthesizedExpression) {
      x = x.parent!;
    }
    final p = x.parent;
    DartType? t;
    if (p is ArgumentList) {
      t = (x as Expression).correspondingParameter?.type;
    } else if (p is NamedArgument) {
      t = p.correspondingParameter?.type;
    } else if (p is VariableDeclaration) {
      t = (p.declaredFragment!.element as VariableElement).type;
    } else if (p is AssignmentExpression) {
      t = p.writeType;
    }
    if (t is FunctionType && t.returnType is DynamicType) return null;
    return t is FunctionType && !_hasFree(t.returnType) && !t.returnType.isDartAsyncFutureOr ? t.returnType : null;
  }

  bool _hasFree(DartType t) => t is TypeParameterType;

  bool _plainElems(Iterable<CollectionElement> es) => es.every((x) => x is Expression);

  void _addAll(Iterable<CollectionElement> es, String v, void Function(CollectionElement) one) {
    for (final x in es) {
      element(x, v, one);
    }
  }

  void element(CollectionElement x, String v, void Function(CollectionElement) one) {
    switch (x) {
      case IfElement():
        final c = x.caseClause;
        line('if (${c == null ? expr(x.expression) : caseCond(x.expression, c.guardedPattern)})');
        open();
        element(x.thenElement, v, one);
        close();
        if (x.elseElement != null) {
          line('else');
          open();
          element(x.elseElement!, v, one);
          close();
        }
      case ForElement():
        final p = x.forLoopParts;
        if (p is ForEachPartsWithDeclaration) {
          final e = p.loopVariable.declaredFragment!.element;
          line('foreach (${isValue(e.type) ? type(e.type) : 'var'} ${local(e)} in ${expr(p.iterable)})');
          open();
        } else if (p is ForEachPartsWithPattern) {
          final t = tmp('it');
          line('foreach (var $t in ${expr(p.iterable)})');
          open();
          bindings(p.pattern, t, _iterArg(p.iterable.staticType!)).forEach(line);
        } else if (p is ForPartsWithDeclarations) {
          final vs = p.variables.variables;
          final cap = vs.length == 1 && _capturedIn(x.body, vs.single.declaredFragment!.element);
          final e = vs.first.declaredFragment!.element as VariableElement;
          final nm = local(e);
          if (cap) _locals[e] = '${nm}Loop';
          line('for (${type(e.type)} ${[
            for (final d in vs)
              '${local(d.declaredFragment!.element)} = ${d.initializer == null ? 'default' : expr(d.initializer!, to: (d.declaredFragment!.element as VariableElement).type)}',
          ].join(', ')}; ${p.condition == null ? '' : expr(p.condition!)}; ${p.updaters.map(update).join(', ')})');
          open();
          if (cap) {
            _locals[e] = nm;
            line('${type(e.type)} $nm = ${nm}Loop;');
          }
        } else {
          open('// ${todo('for en lista', x)}');
        }
        element(x.body, v, one);
        close();
      case SpreadElement():
        final arr = arrayOf(x.expression.staticType);
        final src = arr == null || arr == 'double' || arr == 'long' ? expr(x.expression) : 'D.Wide(${expr(x.expression)})';
        final more = x.isNullAware ? tmp('s') : src;
        line('${x.isNullAware ? 'if ($src is { } $more) ' : ''}$v.AddAll($more);');
      case NullAwareElement():
        final t = tmp();
        line('if (${paren(x.value)} is { } $t) $v.Add($t);');
      default:
        one(x);
    }
  }

  String _build(String ts, Iterable<CollectionElement> es, void Function(String v, CollectionElement x) one) {
    final g = [..._guards];
    _guards.clear();
    final saved = out.toString();
    final ind = _ind;
    out.clear();
    _ind = 1;
    final v = tmp('l');
    _addAll(es, v, (x) => one(v, x));
    final text = out.toString();
    out
      ..clear()
      ..write(saved);
    _ind = ind;
    _guards.addAll(g);
    if (text.contains(RegExp(r'\bawait '))) return '(await D.BuildAsync(new $ts(), async $v =>\n{\n$text}))';
    return 'D.Build(new $ts(), $v =>\n{\n$text})';
  }

  String listLit(ListLiteral e) {
    final t = (e.staticType as InterfaceType).typeArguments.first;
    final ts = typeArg(t);
    if (e.elements.isEmpty) return 'new DartList<$ts>()';
    if (_plainElems(e.elements)) {
      final xs = [for (final x in e.elements) expr(x as Expression, to: t)];
      final f = e.isConst ? 'DartList<$ts>.Unmodifiable' : 'DartList<$ts>.Of';
      final one = '$f(new $ts[] { ${xs.join(', ')} })';
      if (one.length < 110 && !one.contains('\n')) return one;
      return '$f(new $ts[]\n{\n${xs.map((x) => '    ${x.replaceAll('\n', '\n    ')},\n').join()}})';
    }
    return _build('DartList<$ts>', e.elements, (v, x) => line('$v.Add(${expr(x as Expression, to: t)});'));
  }

  String setLit(SetOrMapLiteral e) {
    final t = (e.staticType as InterfaceType).typeArguments.first;
    final ts = typeArg(t);
    if (e.elements.isEmpty) return 'new DartSet<$ts>()';
    if (_plainElems(e.elements)) {
      return 'DartSet<$ts>.Of(new $ts[] { ${[for (final x in e.elements) expr(x as Expression, to: t)].join(', ')} })';
    }
    return _build('DartSet<$ts>', e.elements, (v, x) => line('$v.Add(${expr(x as Expression, to: t)});'));
  }

  String mapLit(SetOrMapLiteral e) {
    final a = (e.staticType as InterfaceType).typeArguments;
    final ts = 'DartMap<${typeArg(a[0])}, ${typeArg(a[1])}>';
    if (e.elements.isEmpty) return 'new $ts()';
    if (e.elements.every((x) => x is MapLiteralEntry && x.keyQuestion == null && x.valueQuestion == null)) {
      final xs = [
        for (final x in e.elements)
          '{ ${expr((x as MapLiteralEntry).key, to: a[0])}, ${expr(x.value, to: a[1])} }',
      ];
      final one = 'new $ts { ${xs.join(', ')} }';
      if (one.length < 110 && !one.contains('\n')) return one;
      return 'new $ts\n{\n${xs.map((x) => '    ${x.replaceAll('\n', '\n    ')},\n').join()}}';
    }
    return _build(ts, e.elements, (v, x) {
      if (x is! MapLiteralEntry) return line(todo('mapa ${x.runtimeType}', x));
      if (x.valueQuestion != null) {
        final t = tmp();
        line('if (${paren(x.value)} is { } $t) $v[${expr(x.key)}] = $t;');
      } else if (x.keyQuestion != null) {
        final t = tmp();
        line('if (${paren(x.key)} is { } $t) $v[$t] = ${expr(x.value, to: a[1])};');
      } else {
        line('$v[${expr(x.key)}] = ${expr(x.value, to: a[1])};');
      }
    });
  }

  String recordLit(RecordLiteral e) {
    final t = e.staticType as RecordType;
    AstNode x = e;
    DartType? ctx;
    final p = x.parent;
    if (p is VariableDeclaration) ctx = (p.declaredFragment!.element as VariableElement).type;
    if (_want is RecordType) ctx = _want;
    final want = ctx is RecordType ? ctx : t;
    final pos = <String>[], named = <(String, String)>[];
    // Lo escrito, en su orden: nombre (null si va por posición), valor, tipo.
    final written = <(String?, String, DartType)>[];
    var i = 0;
    for (final f in e.fields) {
      if (f is RecordLiteralNamedField) {
        final ft = want.namedFields.firstWhere((y) => y.name == f.name.lexeme).type;
        final v = _typed(f.fieldExpression, ft);
        named.add((f.name.lexeme, v));
        written.add((f.name.lexeme, v, ft));
      } else {
        final ft = want.positionalFields[i++].type;
        final v = _typed(f.fieldExpression, ft);
        pos.add(v);
        written.add((null, v, ft));
      }
    }
    // Dart calcula los campos como están escritos y aquí van por orden
    // alfabético: si dos cambian algo (el azar), se calculan antes.
    final calls = [
      for (final f in e.fields)
        if (_acts(f is RecordLiteralNamedField ? f.fieldExpression : f as Expression)) f is RecordLiteralNamedField ? f.name.lexeme : null,
    ];
    final sorted = [for (final c in calls) if (c == null) c, ...[for (final c in calls) if (c != null) c]..sort()];
    if (calls.length > 1 && [for (var k = 0; k < calls.length; k++) calls[k] == sorted[k]].contains(false)) {
      String at(int k) => 'r_.Item${k + 1}';
      final byName = [
        for (final (k, w) in written.indexed) if (w.$1 == null) at(k),
        ...([for (final (k, w) in written.indexed) if (w.$1 != null) (w.$1!, at(k))]
              ..sort((x, y) => x.$1.compareTo(y.$1)))
            .map((x) => '${pascal(x.$1)}: ${x.$2}'),
      ];
      return 'D.Let<(${written.map((w) => typeArg(w.$3)).join(', ')}), ${record(want)}>((${written.map((w) => w.$2).join(', ')}), static r_ => (${byName.join(', ')}))';
    }
    named.sort((a, b) => a.$1.compareTo(b.$1));
    final all = [...pos, for (final n0 in named) '${pascal(n0.$1)}: ${n0.$2}'];
    if (all.length == 1) return 'System.ValueTuple.Create(${pos.isEmpty ? named.single.$2 : pos.single})';
    return '(${all.join(', ')})';
  }

  /// Si calcular [x] puede cambiar algo (y entonces importa cuándo).
  bool _acts(Expression x) {
    final v = _Acts(this);
    x.accept(v);
    return v.found;
  }

  String _typed(Expression x, DartType t) {
    final s = expr(x, to: t);
    if (x is NullLiteral && t.isDartCoreNull) return '(object)null';
    if (x is NullLiteral || x is FunctionExpression) return '(${type(t)})(${s})';
    return s;
  }

  String cascadeExpr(CascadeExpression e) {
    final v = tmp('o');
    final g = [..._guards];
    _guards.clear();
    final saved = out.toString();
    final ind = _ind;
    out.clear();
    _ind = 1;
    _cascade.add(v);
    for (final s in e.cascadeSections) {
      exprStmt(s);
    }
    _cascade.removeLast();
    final text = out.toString();
    out
      ..clear()
      ..write(saved);
    _ind = ind;
    _guards.addAll(g);
    final ls = text.trimRight().split('\n');
    final f = e.isNullAware ? 'D.AlsoIf' : 'D.Also';
    if (ls.length == 1 && ls.single.length < 90) return '$f(${expr(e.target)}, $v => { ${ls.single.trim()} })';
    return '$f(${expr(e.target)}, $v =>\n{\n$text})';
  }

  String switchExpr(SwitchExpression e) {
    final st = e.expression.staticType!;
    final t = _want is RecordType && e.staticType is RecordType ? _want! : e.staticType!;
    final b = StringBuffer();
    for (final c in e.cases) {
      final g = c.guardedPattern;
      final p = g.pattern;
      String head;
      if (p is ConstantPattern && constantLike(p.expression) && g.whenClause == null && !isDouble(st)) {
        head = _constCase(p.expression);
      } else {
        final x = tmp('c');
        final cond = [
          pat(p, x, st),
          if (g.whenClause != null) paren(g.whenClause!.expression),
        ].where((c) => c != 'true').join(' && ');
        head = cond.isEmpty ? '_' : 'var $x when $cond';
        if (cond.contains('$x is var ') && cond.split('&&').length == 1 && g.whenClause == null) {
          head = 'var ${cond.split(' is var ').last}';
        }
      }
      final v = expr(c.expression, to: t).replaceAll('\n', '\n    ');
      b.write('    $head => $v,\n');
    }
    return '(${paren(e.expression)} switch\n{\n$b}${''})'.replaceFirstMapped(RegExp(r'^\('), (m) => '((${type(t)})(') + ')';
  }
}

/// `void`, para los cuerpos que no devuelven nada.
abstract final class VoidTypeMark {
  static DartType of(ResolvedUnitResult u) => u.typeProvider.voidType;
}

class _LocalFinder extends RecursiveAstVisitor<void> {
  _LocalFinder(this.found);
  final List<_Local> found;

  AstNode _scope(AstNode n) {
    AstNode? p = n.parent;
    while (p != null) {
      if (p is Block || p is FunctionExpression || p is FunctionBody || p is ForStatement || p is ForElement ||
          p is CatchClause || p is ConstructorDeclaration || p is MethodDeclaration || p is SwitchExpressionCase || p is SwitchStatement ||
          p is FieldDeclaration || p is TopLevelVariableDeclaration || p is EnumConstantDeclaration) {
        return p;
      }
      p = p.parent;
    }
    return n.root;
  }

  void add(Element? e, AstNode at, [AstNode? scope]) {
    if (e == null || e.name == null || e.name!.isEmpty) return;
    final s = scope ?? _scope(at);
    found.add(_Local(e, e.name == '_' ? '_' : e.name!, s.offset, s.end));
  }

  @override
  void visitVariableDeclaration(VariableDeclaration node) {
    final e = node.declaredFragment?.element;
    if (e is LocalVariableElement) add(e, node);
    super.visitVariableDeclaration(node);
  }

  @override
  void visitDeclaredIdentifier(DeclaredIdentifier node) {
    add(node.declaredFragment?.element, node);
    super.visitDeclaredIdentifier(node);
  }

  @override
  void visitDeclaredVariablePattern(DeclaredVariablePattern node) {
    add(node.declaredFragment?.element, node);
    super.visitDeclaredVariablePattern(node);
  }

  @override
  void visitCatchClauseParameter(CatchClauseParameter node) {
    add(node.declaredFragment?.element, node);
    super.visitCatchClauseParameter(node);
  }

  @override
  void visitFunctionDeclarationStatement(FunctionDeclarationStatement node) {
    add(node.functionDeclaration.declaredFragment?.element, node);
    super.visitFunctionDeclarationStatement(node);
  }

  @override
  void visitFormalParameterList(FormalParameterList node) {
    final p = node.parent;
    if (p is FunctionExpression || p is MethodDeclaration || p is ConstructorDeclaration) {
      for (final x in node.parameters) {
        add(x.declaredFragment?.element, x, p);
      }
    }
    super.visitFormalParameterList(node);
  }
}

class _Refs extends RecursiveAstVisitor<void> {
  _Refs(this.on);
  final void Function(Element) on;
  @override
  void visitSimpleIdentifier(SimpleIdentifier node) {
    final e = node.element;
    if (e != null) on(e);
  }
}

class _Writes extends RecursiveAstVisitor<void> {
  _Writes(this.on);
  final void Function(Element) on;
  void _w(Expression e) {
    if (e is SimpleIdentifier && e.element != null) on(e.element!);
  }

  @override
  void visitAssignmentExpression(AssignmentExpression node) {
    final l = node.leftHandSide;
    if (l is SimpleIdentifier && node.writeElement != null) on(node.writeElement!);
    _w(l);
    super.visitAssignmentExpression(node);
  }

  @override
  void visitPostfixExpression(PostfixExpression node) {
    if (node.operator.lexeme != '!') _w(node.operand);
    super.visitPostfixExpression(node);
  }

  @override
  void visitPrefixExpression(PrefixExpression node) {
    if (node.operator.lexeme == '++' || node.operator.lexeme == '--') _w(node.operand);
    super.visitPrefixExpression(node);
  }
}

class _Captures extends RecursiveAstVisitor<void> {
  _Captures(this.on);
  final void Function(Element) on;
  @override
  void visitFunctionExpression(FunctionExpression node) {
    node.body.accept(_Refs(on));
  }
}

class _Acts extends RecursiveAstVisitor<void> {
  _Acts(this.e);
  final Emitter e;
  bool found = false;
  static const _changes = {'nextInt', 'nextDouble', 'nextBool', 'remove', 'removeLast', 'removeAt', 'add', 'putIfAbsent', 'call'};
  @override
  void visitFunctionExpression(FunctionExpression node) {}
  @override
  void visitMethodInvocation(MethodInvocation node) {
    final el = node.methodName.element;
    if (el is! ExecutableElement || !Emitter.isCore(el) || _changes.contains(el.name)) found = true;
    super.visitMethodInvocation(node);
  }

  @override
  void visitFunctionExpressionInvocation(FunctionExpressionInvocation node) => found = true;
  @override
  void visitAssignmentExpression(AssignmentExpression node) => found = true;
  @override
  void visitPostfixExpression(PostfixExpression node) {
    if (node.operator.lexeme != '!') found = true;
    super.visitPostfixExpression(node);
  }

  @override
  void visitPrefixExpression(PrefixExpression node) {
    if (node.operator.lexeme == '++' || node.operator.lexeme == '--') found = true;
    super.visitPrefixExpression(node);
  }
}
