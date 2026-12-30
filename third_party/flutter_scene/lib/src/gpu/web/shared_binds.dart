part of '_gpu.dart';

/// Textures and constant uniforms that many draws share. This backend has no
/// binding groups, so they are bound one by one.
class SharedBinds {
  SharedBinds(this.textureSlots, this.textures, this.samplers, this.uniforms);

  final List<UniformSlot> textureSlots;
  final List<Texture> textures;
  final List<SamplerOptions> samplers;
  final Map<UniformSlot, BufferView> uniforms;

  /// Bound since the owner last looked; a group left unused is dropped.
  bool recent = true;

  void bind(RenderPass pass) {
    recent = true;
    for (var i = 0; i < textures.length; i++) {
      pass.bindTexture(textureSlots[i], textures[i], sampler: samplers[i]);
    }
    uniforms.forEach(pass.bindUniform);
  }
}
