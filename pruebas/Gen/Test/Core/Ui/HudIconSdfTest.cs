// Traducido de test/core/ui/hud_icon_sdf_test.dart.
#nullable disable
namespace Worldloom.Test.Core.Ui;

public static partial class HudIconSdfTestLib
{

    /// <summary>Íconos del HUD por SDF (`docs/specs/iconografia.md` §6).</summary>
    public static void MainOf()
    {
        Comprobar.Test("las primitivas dan la distancia con signo correcta", () =>
        {
            Comprobar.Expect(HudIconSdfLib.SdCircle(3.0, 0.0, 0.0, 0.0, 1.0), Comprobar.CloseTo(2L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.SdCircle(0.0, 0.0, 0.0, 0.0, 1.0), Comprobar.CloseTo(-1L, 1e-9));
            // Cápsula pareja: distancia al segmento menos el radio.
            Comprobar.Expect(HudIconSdfLib.SdTaperedSegment(0.0, 3.0, -2.0, 0.0, 2.0, 0.0, 1.0, 1.0), Comprobar.CloseTo(2L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.SdTaperedSegment(5.0, 0.0, -2.0, 0.0, 2.0, 0.0, 1.0, 1.0), Comprobar.CloseTo(2L, 1e-9));
            // Elipse: borde exacto en las puntas de los ejes.
            Comprobar.Expect(HudIconSdfLib.SdEllipse(4.0, 0.0, 0.0, 0.0, 4.0, 2.0, 0.0), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.SdEllipse(0.0, 2.0, 0.0, 0.0, 4.0, 2.0, 0.0), Comprobar.CloseTo(0L, 1e-9));
            // Corazón: la punta en el origen y adentro arriba.
            Comprobar.Expect(HudIconSdfLib.SdHeart(0.0, 0.0), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.SdHeart(0.0, 0.5), Comprobar.LessThan(0L));
            // Arco: pasa por sus puntas.
            Comprobar.Expect(HudIconSdfLib.SdArc(-6.0, 9.4, -6.0, 9.4, 0.0, 3.4, 1.2), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.OpSubtract(-1.0, -0.5), 0.5);
        });
        Comprobar.Test("cada ícono pinta dentro de su caja, ni muy chico ni lleno, y distinto", () =>
        {
            const long s = 48;
            var masks = new DartMap<HudIcon, DartList<bool>>();
            foreach (bool mono in DartList<bool>.Of(new bool[] { false, true }))
            {
                foreach (var icon in HudIcon.Values)
                {
                    byte[] px = HudIconSdfLib.RasterHudIcon(icon, s, mono: mono, ss: 2L);
                    long on = 0;
                    long edge = 0;
                    DartList<bool> mask = new DartList<bool>();
                    for (long y = 0; y < s; y++)
                    {
                        for (long x = 0; x < s; x++)
                        {
                            bool o = (long)px[(y * s + x) * 4 + 3] > 127;
                            mask.Add(o);
                            if (o)
                            {
                                on++;
                            }
                            // El borde de la caja queda libre: nada se corta.
                            if (o && ((x == 0) || (y == 0) || (x == (s - 1)) || (y == (s - 1))))
                            {
                                edge++;
                            }
                        }
                    }
                    Comprobar.Expect(edge, 0L, reason: $"{icon.EnumName} toca el borde");
                    Comprobar.Expect((double)on / (s * s), Comprobar.InInclusiveRange(0.25, 0.8), reason: icon.EnumName);
                    if (!mono)
                    {
                        masks[icon] = mask;
                    }
                }
            }
            foreach (var a in HudIcon.Values)
            {
                foreach (var b in HudIcon.Values)
                {
                    if (a.Index >= b.Index)
                    {
                        continue;
                    }
                    long diff = 0;
                    long union = 0;
                    for (long i = 0; i < s * s; i++)
                    {
                        if (masks[a][i] != masks[b][i])
                        {
                            diff++;
                        }
                        if (masks[a][i] || masks[b][i])
                        {
                            union++;
                        }
                    }
                    Comprobar.Expect((double)diff / union, Comprobar.GreaterThan(0.1), reason: $"{a.EnumName} y {b.EnumName}");
                }
            }
        });
        Comprobar.Test("contorno, halo y relleno salen del mismo campo", () =>
        {
            var heart = HudIconSdfLib.HudIconLayers(HudIcon.Vida);
            // Muy adentro: relleno; cerca del borde: tinta; afuera cerca: halo.
            Comprobar.Expect(HudIconSdfLib.HudIconSample(heart, 0.0, 0.0), HudIconPalette.Vida);
            Comprobar.Expect(HudIconSdfLib.HudIconSample(heart, 0.0, -8.6), HudIconPalette.Ink);
            Comprobar.Expect(HudIconSdfLib.HudIconSample(heart, 0.0, (-8.6) - 1.4), HudIconPalette.Paper);
            Comprobar.Expect(HudIconSdfLib.HudIconSample(heart, 0.0, -12.0), 0L);
        });
        Comprobar.Test("el rayo: corte recto arriba y punta aguda abajo (pedido del dueño)", () =>
        {
            var v = HudIconSdfLib.HudBoltVertices();
            Comprobar.Expect(v.Length, 7L);
            Comprobar.Expect(v[0].Item2, v[1].Item2, reason: "el corte de arriba es horizontal");
            Comprobar.Expect(v[1].Item1 - v[0].Item1, Comprobar.GreaterThan(5L));
            // La punta es el vértice más bajo, sin nada a su altura.
            (double, double) tip = v[4];
            foreach (var it1_ in v.Indexed)
            {
                long i = it1_.Item1;
                (double, double) p = it1_.Item2;
                if (i != 4)
                {
                    Comprobar.Expect(p.Item2, Comprobar.GreaterThan(tip.Item2 + 5L));
                }
            }
            // Polígono exacto: el borde de arriba está a distancia 0.
            Comprobar.Expect(HudIconSdfLib.SdPolygon((v[0].Item1 + v[1].Item1) / 2L, v[0].Item2, v), Comprobar.CloseTo(0L, 1e-9));
            Comprobar.Expect(HudIconSdfLib.SdPolygon((v[0].Item1 + v[1].Item1) / 2L, v[0].Item2 + 1L, v), Comprobar.CloseTo(1L, 1e-9));
        });
        Comprobar.Test("los tokens de la UI y la paleta de los íconos coinciden", () =>
        {
            Comprobar.Expect(UiColors.StatHp.ToARGB32(), HudIconPalette.Vida);
            Comprobar.Expect(UiColors.StatStamina.ToARGB32(), HudIconPalette.Estamina);
            Comprobar.Expect(UiColors.StatFood.ToARGB32(), HudIconPalette.Hambre);
            Comprobar.Expect(UiColors.StatArmor.ToARGB32(), HudIconPalette.Armadura);
            Comprobar.Expect(UiColors.StatTrinket.ToARGB32(), HudIconPalette.Complemento);
            Comprobar.Expect(UiColors.StatGem.ToARGB32(), HudIconPalette.Gema);
            Comprobar.Expect(UiColors.StatMana.ToARGB32(), HudIconPalette.Mana);
            Comprobar.Expect(UiColors.Ink.ToARGB32(), HudIconPalette.Ink);
            Comprobar.Expect(UiColors.PaperSolid.ToARGB32(), HudIconPalette.Paper);
        });
    }
}
