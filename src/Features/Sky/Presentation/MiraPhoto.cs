#nullable disable
namespace Worldloom.Features.Sky.Presentation;

/// <summary>
/// `--foto-mira sol|tormenta|contra`: deja la cámara quieta a 6 u del suelo mirando
/// hacia donde se pone el sol, hacia la tormenta de `WL_TORMENTA` o al lado contrario
/// del sol. Con `WL_FOTOS` cada pocos segundos se ve si el cielo cambia de a poco
/// (`lighting.md`, «Del día a la noche»; `clouds.md` §17).
/// </summary>
public static class MiraPhoto
{
    static readonly double _rush = double.TryParse(System.Environment.GetEnvironmentVariable("WL_APURO"), System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 1;

    /// <summary>`WL_GIRO=2`: cada tantos segundos mira un cuarto de vuelta más allá.</summary>
    static readonly double _spin = double.TryParse(System.Environment.GetEnvironmentVariable("WL_GIRO"), System.Globalization.CultureInfo.InvariantCulture, out var g) ? g : 0;

    /// <summary>`WL_ALTO`: a cuántas unidades del suelo.</summary>
    static readonly double _tall = double.TryParse(System.Environment.GetEnvironmentVariable("WL_ALTO"), System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 6;

    public static void Start(string where)
    {
        Vector3 eye = null, look = null, first = null;
        var clock = new System.Diagnostics.Stopwatch();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) =>
        {
            var c = Worldloom.Features.Creatures.Presentation.CreatureController.Live;
            if (c is null || c.Game.PlanetLoading) return;
            var g = c.Game;
            if (eye is null)
            {
                var up = g.LocalState.Rider.Position.Normalized();
                eye = up * (g.FlightWorld.SurfaceRadius(up) + _tall);
                var to = g.SunDirection * (where == "contra" ? -1.0 : 1.0);
                if (where == "tormenta")
                {
                    // El mismo eje con el que `WeatherMap` pone la tormenta.
                    var side = System.Math.Abs(up.Y) < 0.9 ? Vector3.Create(0, 1, 0) : Vector3.Create(1, 0, 0);
                    to = side;
                }
                if (where == "inicio" && g.Config.Start is { } start)
                {
                    // Lo primero que ve quien empieza (`worldgen.md` §22.7), a `WL_ALTO` del suelo.
                    double tall = double.TryParse(System.Environment.GetEnvironmentVariable("WL_ALTO"), System.Globalization.CultureInfo.InvariantCulture, out var h2) ? h2 : 0.5;
                    up = start.At; to = start.Look; eye = up * (g.FlightWorld.SurfaceRadius(up) + tall);
                }
                to = (to - up * to.Dot(up)).Normalized();
                look = eye + to * 100 + up * (where == "tormenta" ? 32 : where == "inicio" ? 8 : 22);
                // Desde arriba, mirando abajo: a la boca de la cueva.
                if (where == "inicio" && eye.Length - g.FlightWorld.SurfaceRadius(up) > 5) look = up * g.FlightWorld.SurfaceRadius(up) + to * 28;
            }
            if (_spin > 0)
            {
                if (first is null) (first, _) = (look - eye, 0);
                clock.Start();
                var up = eye.Normalized(); double a = System.Math.Floor(clock.Elapsed.TotalSeconds / _spin) * System.Math.PI / 2, tall = first.Dot(up);
                var flat = first - up * tall;
                look = eye + flat * System.Math.Cos(a) + up.Cross(flat) * System.Math.Sin(a) + up * tall;
            }
            if (CampController.Live is { } camp) camp.HideHands = () => true;
            // `WL_APURO=4`: el día pasa cuatro veces más rápido.
            if (_rush > 1) g.AdvanceHours((_rush - 1) * 0.025 / 60);
            g.PhotoCam = (eye, look); g.FollowOverride(eye, (look - eye).Normalized(), 1.0);
        });
    }
}
