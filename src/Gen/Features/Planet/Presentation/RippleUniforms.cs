// Traducido de features/planet/presentation/ripple_uniforms.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// Los anillos de [WaterRipples] (`water.md` §11) para los materiales de
/// agua que no son el mar: los lagos de montaña (`lake.fmat`) y el agua de
/// celdas (`liquid.fmat`). Mismos uniformes que `water.fmat`
/// (`ripple0..23`, `ripple_str0..5`). Se arman una vez por cuadro y se
/// copian a cada material solo si cambiaron.
/// </summary>
public partial class RippleUniforms
{
    public readonly DartList<Vector4> Rings = DartList<Vector4>.Generate(WaterRipples.Capacity, (long _1) => Vector4.Create(0.0, 0.0, 0.0, -1.0));
    public readonly DartList<double> Strengths = DartList<double>.Filled(WaterRipples.Capacity, 0.0);
    public readonly DartList<Vector4> _str = DartList<Vector4>.Generate(D.DivInt(WaterRipples.Capacity, 4), (long _1) => new Vector4(default(Vector4.CtorZero)));
    /// <summary>Sube cada vez que cambian.</summary>
    public long Version = 0;
    public bool _had = false;
    public readonly DartExpando<long> _applied = new DartExpando<long>();

    /// <summary>
    /// Toma los anillos de [ripples] al tiempo [time] (sin anillos ni recién
    /// apagados, no hace nada).
    /// </summary>
    public void Update(WaterRipples ripples, double time)
    {
        bool any = ripples.Active.IsNotEmpty;
        if ((!any) && (!_had))
        {
            return;
        }
        _had = any;
        ripples.Pack(time, Rings, Strengths);
        for (long k = 0; k < _str.Length; k++)
        {
            _str[k].SetValues(Strengths[4 * k], Strengths[4 * k + 1], Strengths[4 * k + 2], Strengths[4 * k + 3]);
        }
        Version++;
    }

    /// <summary>Copia los anillos a [m] si cambiaron desde la última vez.</summary>
    public void ApplyTo(PreprocessedMaterial m)
    {
        if (_applied.Get(m) == Version)
        {
            return;
        }
        _applied[m] = Version;
        var p = m.Parameters;
        for (long i = 0; i < Rings.Length; i++)
        {
            p.SetVec4($"ripple{i}", Rings[i]);
        }
        for (long k = 0; k < _str.Length; k++)
        {
            p.SetVec4($"ripple_str{k}", _str[k]);
        }
    }
}
