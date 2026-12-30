#nullable disable
namespace Worldloom.Test.Core.Ui;

/// <summary>La ventanita nunca tapa su casilla ni se sale (`ui.md` §14).</summary>
public static class UiTipTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("va hacia el centro de la pantalla y no tapa la casilla", () =>
        {
            var screen = new Size(1920, 1080);
            var cell = new Size(54, 54);
            foreach (var x in new[] { 10.0, 500, 1300, 1850 })
                foreach (var y in new[] { 10.0, 500, 1000 })
                {
                    var (left, right, top, bottom) = UiTip.Place(new Offset(x, y), cell, screen, 8);
                    double a = left ?? screen.Width - right.Value - UiTip.Width;
                    Comprobar.Expect(a >= 0 && a + UiTip.Width <= screen.Width, Comprobar.IsTrue);
                    Comprobar.Expect(a >= x + cell.Width || a + UiTip.Width <= x, Comprobar.IsTrue);
                    Comprobar.Expect((top ?? 0) >= 0 && (bottom ?? 0) >= 0 && (top is null) != (bottom is null), Comprobar.IsTrue);
                }
        });
    }
}
