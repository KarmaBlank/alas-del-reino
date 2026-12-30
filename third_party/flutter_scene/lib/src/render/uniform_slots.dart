import 'package:flutter/foundation.dart';
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;

final Expando<Map<String, gpu.UniformSlot>> _slotsByShader = Expando(
  'uniform slots',
);
gpu.Shader? _lastShader;
Map<String, gpu.UniformSlot>? _lastSlots;

/// Shares one [gpu.UniformSlot] per shader and name.
///
/// [gpu.Shader.getUniformSlot] allocates a fresh slot per call, and binds run
/// per draw. A slot is an immutable (shader, name) pair, so sharing it is
/// safe.
extension CachedUniformSlots on gpu.Shader {
  /// [getUniformSlot], cached per shader and name.
  gpu.UniformSlot cachedUniformSlot(String name) {
    // Draws are sorted by pipeline, so consecutive lookups usually hit the
    // same shader and skip the expando.
    var slots = identical(this, _lastShader) ? _lastSlots : null;
    if (slots == null) {
      slots = _slotsByShader[this] ??= <String, gpu.UniformSlot>{};
      _lastShader = this;
      _lastSlots = slots;
    }
    return slots[name] ??= getUniformSlot(name);
  }
}

// Worldloom: what the shader answered about a slot, -1 for
// "not there".
class _SlotLayout {
  int size = _unasked;
  final Map<String, int> offsets = {};
  static const _unasked = -2;
}

final Expando<_SlotLayout> _layouts = Expando('uniform layouts');

/// Worldloom: a slot's size and member offsets never change once the shader is
/// compiled, and asking crosses into native code with a string each time. The
/// binds asked again on every draw. In debug a hot reload can change them, so
/// there it always asks.
extension CachedSlotLayout on gpu.UniformSlot {
  /// [gpu.UniformSlot.sizeInBytes], asked once.
  int? get cachedSizeInBytes {
    if (kDebugMode) return sizeInBytes;
    final layout = _layouts[this] ??= _SlotLayout();
    if (layout.size == _SlotLayout._unasked) layout.size = sizeInBytes ?? -1;
    return layout.size < 0 ? null : layout.size;
  }

  /// [gpu.UniformSlot.getMemberOffsetInBytes], asked once per member.
  int? cachedMemberOffset(String member) {
    if (kDebugMode) return getMemberOffsetInBytes(member);
    final layout = _layouts[this] ??= _SlotLayout();
    final offset = layout.offsets[member] ??=
        getMemberOffsetInBytes(member) ?? -1;
    return offset < 0 ? null : offset;
  }
}
