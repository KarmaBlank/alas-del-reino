/// What draws a geometry, a primitive, or an instanced mesh, told when it
/// changes so the next scene pre-pass enters its node (Worldloom).
///
/// Implemented by `RenderItem`; apart so what is drawn needs no import of the
/// render layer.
abstract interface class DrawOwner {
  void markSourceDirty();
}
