// Traducido de features/flight/presentation/follow_camera.dart.
#nullable disable
namespace Worldloom.Features.Flight.Presentation;


/// <summary>
/// Cámara en tercera persona que sigue al viajero con suavidad.
///
/// No usa `FollowCameraController` del motor porque ese asume que "arriba"
/// es siempre +Y; aquí arriba depende de dónde estás en el planeta.
/// </summary>
public partial class FollowCamera
{
    /// <summary>
    /// Brazo libre bajo el que, bajo tierra, la vista pasa por encima del
    /// hombro (techo bajo, sin lugar detrás).
    /// </summary>
    public const double CrampedArm = 0.5;
    /// <summary>Bajo tierra, el brazo se mira cada esto (u) como mucho.</summary>
    public const double BuriedStep = 0.15;
    public const double _baseFov = 0.8726646259971648;
    public const double _maxExtraFov = 0.2792526803190927;
    public const double DefaultSensitivity = 0.0022;
    /// <summary>Radianes por píxel (se ajusta en el menú, Esc).</summary>
    public static double Sensitivity = DefaultSensitivity;
    public const double DefaultFirstPersonFov = 50.0;
    /// <summary>
    /// Campo de visión vertical en primera persona, en grados (slider del
    /// panel, pedido del dueño). En tercera persona sigue en 50°.
    /// </summary>
    public static double FirstPersonFov = DefaultFirstPersonFov;
    /// <summary>
    /// Cuánto cierra el campo de visión [aimZoom] a tope (`combate.md`
    /// §18.11).
    /// </summary>
    public const double AimFovClose = 0.2;
    /// <summary>
    /// Cuánto se acerca y cuánto se corre a la derecha sobre el hombro
    /// (fracción de la distancia, u a la escala del viajero).
    /// </summary>
    public const double ShoulderCloser = 0.45;
    /// <summary>
    /// Cuánto se acerca y cuánto se corre a la derecha sobre el hombro
    /// (fracción de la distancia, u a la escala del viajero).
    /// </summary>
    public const double ShoulderSide = 0.4;
    /// <summary>
    /// Nadando en la superficie, los ojos en 1.ª persona quedan al menos
    /// así de arriba del agua (u; `pesca_y_cocina.md` §5.4.1). En 3.ª, 0,6.
    /// </summary>
    public const double SwimEyeClear = 0.24;
    public const double _returnAfter = 1.2;
    /// <summary>La inclinación del vuelo montado en una criatura (null: en otra cosa). No la de la silla.</summary>
    public double? CreaturePitch;
    /// <summary>Va en una montura (el ave o una criatura).</summary>
    public bool Ridden = false;
    /// <summary>Opción (Esc): mouse arriba mira abajo, como en los simuladores.</summary>
    public static bool InvertY = false;
    /// <summary>
    /// Opción (Esc): el ave va hacia donde mira la cámara. Entonces el
    /// rumbo de la cámara no vuelve solo detrás del ave (si no, nunca
    /// llegaría a girar).
    /// </summary>
    public static bool SteerByCamera = false;
    public const double _minZoom = 0.85;
    /// <summary>
    /// Tope del alejamiento: montado, [maxZoom]; a pie, [footMaxZoom]
    /// (§3.1: ×5,5 dejaba al viajero diminuto, a ~13 u).
    /// </summary>
    public const double MaxZoom = 5.5;
    /// <summary>
    /// Tope del alejamiento: montado, [maxZoom]; a pie, [footMaxZoom]
    /// (§3.1: ×5,5 dejaba al viajero diminuto, a ~13 u).
    /// </summary>
    public const double FootMaxZoom = 2.0;
    /// <summary>El radio de la cámara contra rocas y troncos (× el tamaño).</summary>
    public const double CameraRadius = 0.06;
    /// <summary>
    /// Distancia mínima de los ojos a una roca, tronco o pieza: más que la
    /// esquina del plano cercano pegado ([nearTight] a 100° y 21:9: ~0,115).
    /// </summary>
    public const double NearClearance = 0.14;
    /// <summary>
    /// Plano cercano de siempre (el del motor) y el de pegado a algo sólido
    /// (a menos de [nearTightReach]); solo ahí se pierde algo de precisión
    /// de profundidad.
    /// </summary>
    public const double NearWide = 0.1;
    /// <summary>
    /// Plano cercano de siempre (el del motor) y el de pegado a algo sólido
    /// (a menos de [nearTightReach]); solo ahí se pierde algo de precisión
    /// de profundidad.
    /// </summary>
    public const double NearTight = 0.035;
    /// <summary>
    /// Plano cercano de siempre (el del motor) y el de pegado a algo sólido
    /// (a menos de [nearTightReach]); solo ahí se pierde algo de precisión
    /// de profundidad.
    /// </summary>
    public const double NearTightReach = 0.45;
    public const double _fpTime = 0.25;
    /// <summary>Resorte de la altura montada en tierra y en el aire (rad/s).</summary>
    public const double MountOmega = 4.0;
    /// <summary>Resorte de la altura montada en tierra y en el aire (rad/s).</summary>
    public const double MountAirOmega = 25.0;
    /// <summary>Lo más que se aparta la altura de la real (× tamaño de la cámara).</summary>
    public const double MountMaxLag = 0.06;
    /// <summary>Se reemplaza al cambiar de planeta.</summary>
    public FlightWorld World;
    /// <summary>
    /// Cuerpos grandes que la cámara no atraviesa (el caparazón de un
    /// titán, `colosales.md` §9.1), además del suelo y los obstáculos.
    /// </summary>
    public System.Func<Vector3, bool> SolidAt;
    /// <summary>Si un punto está dentro de la roca, sin margen (`picar.md` §6).</summary>
    public System.Func<Vector3, bool> RockAt;
    /// <summary>
    /// El viajero bajo tierra (en un túnel o una cueva, `cuevas_v2.md` §7):
    /// la cámara no se sube al suelo de afuera (lo veía a través del techo);
    /// la frena lo sólido de [solidAt] (la densidad de la cueva).
    /// </summary>
    public System.Func<bool> Buried;
    public global::Worldloom.Motor.Node Node;
    public CameraComponent Component;
    public PerspectiveProjection _projection;
    public Vector3 _eye;
    /// <summary>Cuánto del brazo de la cámara se usa (0–1) por lo que tapa (§3.1).</summary>
    public double _clearK = 1.0;
    /// <summary>Lo que se muestra (con la cámara libre mezclada, si hay).</summary>
    public Vector3 _shownEye;
    /// <summary>
    /// Cámara libre del modo construcción (`construccion.md` §5): con
    /// [overrideAmount] &gt; 0 la cámara se mezcla hacia [overrideEye] mirando
    /// hacia [overrideView] (el seguimiento sigue corriendo debajo, así al
    /// volver no salta).
    /// </summary>
    public Vector3 OverrideEye;
    /// <summary>
    /// Cámara libre del modo construcción (`construccion.md` §5): con
    /// [overrideAmount] &gt; 0 la cámara se mezcla hacia [overrideEye] mirando
    /// hacia [overrideView] (el seguimiento sigue corriendo debajo, así al
    /// volver no salta).
    /// </summary>
    public Vector3 OverrideView;
    public double OverrideAmount = 0.0;
    /// <summary>El campo de visión (rad) con la cámara puesta desde afuera, o null: el de siempre.</summary>
    public double? OverrideFov;
    /// <summary>0 en el suelo, 1 en el aire (suavizado): acerca la cámara al caminar.</summary>
    public double _air = 0.0;
    /// <summary>Inclinación del vuelo que sigue la cámara (suavizada).</summary>
    public double _pitch = 0.0;
    /// <summary>Tiempo acumulado, para la vibración del viento.</summary>
    public double _clock = 0.0;
    // Mirar con el mouse (`camera.md` §6): la cámara tiene su PROPIO rumbo
    // ([_heading], en el plano del suelo) que solo mueve el mouse. A/D giran
    // al viajero, no a la cámara; si no tocas el mouse, el rumbo vuelve de a
    // poco detrás del viajero.
    public Vector3 _heading;
    public double _lookPitch = 0.0;
    public double _idle = 99.0;
    public double _zoom = 1.0;
    /// <summary>
    /// 3.ª persona de frente (F3, `primera_persona.md` §3.2): la cámara
    /// va delante del viajero, en el mismo rumbo, mirándole la cara. En
    /// 1.ª persona no cuenta (queda puesta para que el paso de frente a 1.ª
    /// vaya de la cara a los ojos, sin dar la vuelta).
    /// </summary>
    public bool Facing = false;
    public bool _wasFacing = false;
    /// <summary>Zoom de apuntar (0–1): la tensión del arco (`combate.md` §17.3).</summary>
    public double AimZoom = 0.0;
    /// <summary>
    /// Aumento del catalejo (`mapa_y_marcas.md` §6.2): 1 sin catalejo; el
    /// campo de visión se divide por él.
    /// </summary>
    public double Scope = 1.0;
    /// <summary>
    /// La vista con peso del golpe (`combate.md` §18.11): inclinación (rad,
    /// + baja la derecha), cabeceo (rad, + abajo) y avance (u). Las pide el
    /// combate cada cuadro; la cámara las sigue suave.
    /// </summary>
    public double LeanRoll = 0.0;
    /// <summary>
    /// La vista con peso del golpe (`combate.md` §18.11): inclinación (rad,
    /// + baja la derecha), cabeceo (rad, + abajo) y avance (u). Las pide el
    /// combate cada cuadro; la cámara las sigue suave.
    /// </summary>
    public double LeanPitch = 0.0;
    /// <summary>
    /// La vista con peso del golpe (`combate.md` §18.11): inclinación (rad,
    /// + baja la derecha), cabeceo (rad, + abajo) y avance (u). Las pide el
    /// combate cada cuadro; la cámara las sigue suave.
    /// </summary>
    public double LeanPush = 0.0;
    /// <summary>
    /// El tirón del pez (`pesca_y_cocina.md` §4.2.10): giro (rad, + derecha)
    /// e inclinación (rad, + baja la derecha) hacia el lado al que jalas.
    /// La cámara los sigue en ~0,3 s y vuelve sola al centro cuando bajan.
    /// </summary>
    public double PullYaw = 0.0;
    /// <summary>
    /// El tirón del pez (`pesca_y_cocina.md` §4.2.10): giro (rad, + derecha)
    /// e inclinación (rad, + baja la derecha) hacia el lado al que jalas.
    /// La cámara los sigue en ~0,3 s y vuelve sola al centro cuando bajan.
    /// </summary>
    public double PullRoll = 0.0;
    public double _pullYaw = 0.0;
    public double _pullRoll = 0.0;
    /// <summary>
    /// Apuntar en 3.ª persona (`combate.md` §17.9), 0–1: tensando el arco o
    /// cargando un hechizo, la cámara se pone sobre el hombro derecho (se
    /// acerca y se corre a la derecha) y la mira queda al centro.
    /// </summary>
    public double ShoulderAim = 0.0;
    public double _shoulder = 0.0;
    /// <summary>
    /// Tensando el arco (0–1; a pie, montado o en el aire): la vista de 3.ª
    /// persona sube a la de los ojos, así la mira no toca el suelo a ~2 u
    /// por el encuadre (`combate.md` §5.0).
    /// </summary>
    public double AimLift = 0.0;
    public double _aimLift = 0.0;
    /// <summary>
    /// Pescando con la línea afuera en 3.ª persona (`pesca_y_cocina.md`
    /// §4.2.12), 0–1: el mismo hombro, más suave; manda el mayor de los
    /// dos (el combate pone [shoulderAim] cada cuadro).
    /// </summary>
    public double FishingShoulder = 0.0;
    public double _roll = 0.0;
    public double _leanP = 0.0;
    public double _push = 0.0;
    /// <summary>Giro horizontal pendiente (lo aplica [update], que conoce el "arriba").</summary>
    public double _pendingYaw = 0.0;
    public double _maxZoomNow = MaxZoom;
    /// <summary>
    /// Las manos de 1.ª persona están encogidas hacia los ojos para no
    /// entrar en el mundo (`combate.md` §18.27): el plano cercano se acerca
    /// para no cortarlas.
    /// </summary>
    public bool TightNear = false;
    /// <summary>
    /// Si se pidió primera persona (la transición dura [_fpTime]). El juego
    /// empieza en 1.ª persona (`primera_persona.md` §3).
    /// </summary>
    public bool FirstPerson = true;
    public double _fp = 1.0;
    /// <summary>Sacudida al golpear (rad): giro y cabeceo que se apagan en ~0,15 s.</summary>
    public double _kickYaw = 0.0;
    /// <summary>Sacudida al golpear (rad): giro y cabeceo que se apagan en ~0,15 s.</summary>
    public double _kickPitch = 0.0;
    public readonly SmoothFollow _anchorFollow = new SmoothFollow();
    public readonly SmoothFollow _headFollow = new SmoothFollow();
    public readonly Vector3 _view = Vector3.Create(0.0, 0.0, 1.0);
    public readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    public FollowCamera(FlightWorld world, double far)
    {
        this.World = world;
        _projection = new PerspectiveProjection(far: far, fovRadiansY: _baseFov);
        Component = new CameraComponent(projection: _projection);
        var o1_ = new global::Worldloom.Motor.Node(name: "follow-camera");
        o1_.AddComponent(Component);
        Node = o1_;
    }

    /// <summary>Dónde está la cámara ahora (para decidir el detalle del terreno).</summary>
    public Vector3 Eye
    {
        get => (_shownEye ?? _eye) ?? new Vector3(default(Vector3.CtorZero));
    }

    /// <summary>La vista de ahora (1.ª, 3.ª detrás o 3.ª de frente).</summary>
    public global::Worldloom.Features.Flight.Domain.CameraView CameraView
    {
        get => global::Worldloom.Features.Flight.Domain.CameraView.Of(firstPerson: FirstPerson, facing: Facing);
    }

    /// <summary>F3: pasa a la vista siguiente (1.ª → detrás → de frente → 1.ª).</summary>
    public void CycleView()
    {
        var next = CameraView.Next;
        FirstPerson = next.FirstPerson;
        if (!next.FirstPerson)
        {
            Facing = next.Facing;
        }
    }

    /// <summary>Cuánto mira la cámara hacia abajo (+) o arriba (−), en radianes.</summary>
    public double LookPitch
    {
        get => _lookPitch;
    }

    /// <summary>El mouse se movió [dx], [dy] píxeles (y hacia abajo).</summary>
    public void Look(double dx, double dy)
    {
        if ((dx == 0) && (dy == 0))
        {
            return;
        }
        _idle = 0.0;
        // Mouse a la derecha: la vista gira a la derecha (probado en el juego;
        // con `-=` quedaba al revés).
        _pendingYaw += dx * Sensitivity;
        // Mouse hacia abajo: la cámara sube y mira hacia abajo. Hacia arriba
        // se puede mirar casi al cielo (−1,45 rad).
        double y = InvertY ? -dy : dy;
        // Montado en 1.ª se mira hasta casi a plomo (`mount.md` §23).
        _lookPitch = D.Clamp((double)(_lookPitch + y * Sensitivity), -1.45, (Ridden && FirstPerson) ? 1.45 : 1.1);
    }

    /// <summary>
    /// La vista gira [angle] con lo que te lleva (una balsa), con el signo de
    /// `atan2(a×b·arriba, a·b)`.
    /// </summary>
    public void Carry(double angle)
    {
        _pendingYaw += angle;
    }

    /// <summary>
    /// Rueda: [steps] &gt; 0 aleja, &lt; 0 acerca (de 1,2 a 8 u). Pasado el
    /// acercamiento mínimo entra a primera persona; hacia atrás sale
    /// (`mount.md` §2).
    /// </summary>
    public void Zoom(double steps)
    {
        if (steps < 0L && _zoom <= _minZoom + 1e-3)
        {
            FirstPerson = true;
            return;
        }
        if (steps > 0L && FirstPerson)
        {
            FirstPerson = false;
            return;
        }
        _zoom = D.Clamp((double)(_zoom * D.Pow(1.12, steps)), _minZoom, _maxZoomNow);
    }

    /// <summary>Suma una sacudida (`primera_persona.md` §3): en 3.ª persona, la mitad.</summary>
    public void Kick(double yaw, double pitch)
    {
        double k = FirstPerson ? 1.0 : 0.5;
        _kickYaw += yaw * k;
        _kickPitch += pitch * k;
    }

    /// <summary>0 en tercera persona, 1 en primera (con la transición).</summary>
    public double FirstPersonAmount
    {
        get => _fp * _fp * (3L - 2L * _fp);
    }

    /// <summary>
    /// Hacia dónde mira la cámara en el plano del suelo (para caminar en
    /// relación a ella).
    /// </summary>
    public Vector3 Heading
    {
        get => _heading ?? new Vector3(default(Vector3.CtorZero));
    }

    /// <summary>Coloca la cámara de golpe detrás del jugador (al aparecer).</summary>
    public void Snap(FlightState s)
    {
        _eye = null;
        _heading = null;
        _lookPitch = 0.0;
        _air = s.IsGrounded ? 0.0 : 1.0;
        Update(s, (double)1L / 60L);
    }

    /// <summary>
    /// [size]: cuánto más grande es lo que se sigue (el ave montada: la
    /// cámara se aleja para que quepa). [head]: dónde van los ojos en
    /// primera persona. [freeLook]: a pie en primera persona la vista no
    /// vuelve sola atrás (W camina hacia donde miras).
    /// </summary>
    public void Update(FlightState s, double dt, double size = 1.0, Vector3 head = null, bool freeLook = false, bool onFoot = false)
    {
        _maxZoomNow = onFoot ? FootMaxZoom : MaxZoom;
        if (_zoom > _maxZoomNow)
        {
            _zoom = _maxZoomNow;
        }
        _fp = D.Clamp((double)(_fp + ((FirstPerson ? dt : -dt) / _fpTime)), 0.0, 1.0);
        _air += ((s.IsGrounded ? 0.0 : 1.0) - _air) * (1L - System.Math.Exp((-3L) * dt));
        _clock += dt;
        // 0 a rapidez de crucero, 1 a la máxima (solo en el aire).
        double speed01 = D.Clamp((double)((System.Math.Abs(s.Speed) - 4.5) / 17.5), 0.0, 1.0) * _air;
        // Pegada al viajero, como en la referencia del dueño (más inmersivo);
        // a toda velocidad, todavía más cerca: el campo de visión se abre y
        // así el viajero no se ve lejos.
        double distance = (_lerp(1.3, 1.5, _air) - 0.35 * speed01) * size;
        double height = (_lerp(0.5, 0.45, _air) - 0.1 * speed01) * size;
        var up = s.Up;
        // Montado (§8): la altura del ancla y de los ojos siguen suave; el
        // rebote de los pasos y las facetas del terreno no pasan.
        var anchor = _smoothRadial(_anchorFollow, s.Position, s, dt, size, mounted: !onFoot);
        if (head is not null)
        {
            head = _smoothRadial(_headFollow, head, s, dt, size, mounted: !onFoot);
        }
        // Rumbo de la cámara: en el plano del suelo de aquí (el planeta es
        // redondo: se vuelve a aplanar cada cuadro).
        var fwd = (s.Forward - (up * s.Forward.Dot(up)));
        Vector3 flatFwd = (fwd.Length2 > 1e-8) ? fwd.Normalized() : _anyTangent(up);
        var heading = _heading ?? flatFwd;
        heading = heading - (up * heading.Dot(up));
        heading = (heading.Length2 > 1e-8) ? heading.Normalized() : flatFwd;
        if (_pendingYaw != 0)
        {
            heading = _rotate(heading, up, _pendingYaw).Normalized();
            _pendingYaw = 0.0;
        }
        // Sin tocar el mouse un rato, vuelve sola y suave detrás del viajero
        // (más lento en el suelo; un poco más rápido volando rápido, para no
        // perder de vista hacia dónde vas).
        _idle += dt;
        // Manejando con la cámara, la cámara es el timón: no vuelve sola
        // detrás ni se endereza (pedido del dueño, 2026-12-05). Si no, al
        // soltar el mouse el ave cambiaba de rumbo por su cuenta.
        bool steering = SteerByCamera && (!freeLook);
        if (_idle > _returnAfter && (!(freeLook && FirstPerson)) && (!steering) && (!(Ridden && FirstPerson && _lookPitch > DiveLook.From)))
        {
            double rate2 = 0.6 + 0.8 * _air + 1.2 * speed01;
            double k = 1L - System.Math.Exp((-rate2) * dt);
            double angle = System.Math.Atan2(heading.Cross(flatFwd).Dot(up), heading.Dot(flatFwd));
            heading = _rotate(heading, up, angle * k).Normalized();
        }
        _heading = heading;
        // Qué tan desalineada está la cámara del viajero (0 detrás, 1 de lado
        // o más): la inclinación del vuelo solo se sigue estando detrás.
        double behind = D.Clamp((double)heading.Dot(flatFwd), 0.0, 1.0);
        // Como en la referencia del dueño: en el aire la cámara va detrás de
        // la DIRECCIÓN DEL VUELO. En picada queda arriba y detrás, mirando
        // hacia donde caes; al subir, abajo y detrás.
        // Cayendo sin ave (salto, caída libre) la cámara casi no se inclina:
        // apuntar al suelo mareaba. En picada baja un poco, para ver a dónde.
        // Manejando con la cámara tampoco sigue la inclinación del vuelo: la
        // cámara manda y el ave la sigue (si no, mirar abajo hacía picar,
        // la cámara bajaba con el ave y picaba más).
        // De frente tampoco: la cara del viajero queda a la altura de siempre.
        double follow = (steering || Facing) ? 0.0 : (s.IsFalling ? 0.35 : 0.9);
        // Sobre una criatura casi no se inclina: al despegar con W la cámara se
        // iba abajo, mirando al cielo (`camera.md` §7).
        double nose = CreaturePitch is { } own ? own * ((own > 0) ? 0.1 : 0.45) : D.Clamp((double)s.PitchAngle, -1.3, 1.0) * follow;
        // Montado en 1.ª, la vista es solo del mouse (`camera.md` §9).
        double wantedPitch = nose * _air * behind * ((Ridden && !Facing) ? 1L - FirstPersonAmount : 1L);
        _pitch += (wantedPitch - _pitch) * (1L - System.Math.Exp((-5L) * dt));
        var along = (heading * System.Math.Cos(_pitch)) + (up * System.Math.Sin(_pitch));
        // De frente (F3): el mismo lugar, pero delante del viajero.
        var back = ((Facing ? along : -along) * (distance * _zoom)) + (up * (height * _zoom));
        if (_lookPitch != 0)
        {
            var side = back.Cross(up);
            if (side.Length2 > 1e-8)
            {
                // No pasar por encima de la cabeza (75°); por debajo sí puede ir
                // hasta casi el suelo del viajero: el suelo la frena abajo.
                double elevation = System.Math.Asin(D.Clamp((double)(back.Normalized().Dot(up)), -1.0, 1.0));
                double pitch = D.Clamp((double)_lookPitch, (((-85L) * System.Math.PI) / 180L) - elevation, ((75L * System.Math.PI) / 180L) - elevation);
                back = _rotate(back, side.Normalized(), pitch);
            }
        }
        var desired = anchor + back;
        // Sobre el hombro al apuntar (§17.9): solo en 3.ª persona.
        bool isBuried = (Buried is { } t2_ ? t2_() : default(bool?)) ?? false;
        double cramped = (isBuried && _clearK < CrampedArm) ? 1.0 : 0.0;
        double aim = Facing ? 0.0 : D.Clamp((double)System.Math.Max(System.Math.Max(ShoulderAim, FishingShoulder), cramped), 0.0, 1.0);
        _shoulder += (aim * (1L - FirstPersonAmount) - _shoulder) * (1L - System.Math.Exp((-10L) * dt));
        var shoulderShift = new Vector3(default(Vector3.CtorZero));
        if (_shoulder > 1e-4)
        {
            var right = up.Cross(along);
            if (right.Length2 > 1e-8)
            {
                right.Normalize();
                // Más cerca (hacia el viajero) y a la derecha; lo mismo se corre
                // el punto al que mira, así la mira sigue al centro.
                desired = anchor + (back * (1L - ShoulderCloser * _shoulder));
                shoulderShift.SetFrom(right * (ShoulderSide * size * _shoulder));
                desired = desired + shoulderShift;
            }
        }
        // El viento sacude un poco la cámara a toda velocidad.
        if (speed01 > 0L)
        {
            var side = s.Forward.Cross(up);
            double shake = 0.012 * speed01 * speed01;
            desired = desired + ((side * (System.Math.Sin(_clock * 23L) * shake)) + (up * (System.Math.Sin(_clock * 31L + 1.7) * shake)));
        }
        // Firme: casi no se queda atrás aunque vayas rapidísimo.
        double t = 1L - System.Math.Exp((-(8L + System.Math.Abs(s.Speed) * 1.4)) * dt);
        // De detrás a de frente (o al revés) corta al otro lado: girar
        // alrededor pasaría por el cuerpo del viajero (§3.2).
        if (Facing != _wasFacing)
        {
            _wasFacing = Facing;
            _eye = null;
        }
        Vector3 eye = (_eye is null) ? desired : _eye + ((desired - _eye) * t);
        // Mirando hacia otro lado, el viajero queda al centro.
        double looking = System.Math.Min(1.0, ((1L - behind) + System.Math.Abs(_lookPitch)) * 2L);
        var target = anchor + (up * (0.25 * size)) + (along * (Facing ? 0.0 : 0.4 * size * (1L - looking))) + shoulderShift;
        // Hacia dónde mira: desde donde QUERÍA estar la cámara. Si el suelo la
        // empuja hacia arriba, igual sigue mirando hacia arriba (antes, en el
        // suelo, al subir la vista la cámara chocaba y volvía a mirar abajo).
        var view = (target - desired).Normalized();
        // Que la cámara no se meta bajo tierra al pasar cerca de colinas.
        var dir = eye.Normalized();
        // Buceando, la cámara puede bajar al agua (solo no atraviesa el fondo).
        double minAt(Vector3 d)
        {
            return (s.IsDiving ? World.FloorRadius(d) : World.SurfaceRadius(d)) + 0.25;
        }
        double minR = minAt(dir);
        if ((!isBuried) && eye.Length < minR)
        {
            // Primero se acerca al viajero por la línea de vista (como chocar
            // con la loma): al pie de un barranco, subirla en vertical la
            // dejaba en la cima, lejos y alta, sin ver al viajero ni la caña
            // (fotos de la tensión, `pesca_y_cocina.md` §4.2.12). Solo si ni
            // cerca hay lugar, se sube como antes.
            var closer = CameraClearance.PullIn(anchor + (up * (0.25 * size)), eye, (Vector3 c) => c.Length >= minAt(c.Normalized()));
            eye.SetFrom(closer ?? (dir * minR));
        }
        // Lo que sigue al viajero es el ojo sin recortar: si se guardaba el
        // recortado, al cuadro siguiente volvía a alejarse, chocaba y se
        // recortaba otra vez (en un hoyo la cámara temblaba sin parar).
        _eye = eye.Clone();
        // Ni dentro de rocas, troncos o lomas (§3.1): se acerca al viajero
        // hasta lo primero que tapa (al instante; vuelve a alejarse suave).
        if (FirstPersonAmount < 0.999)
        {
            var pivot = anchor + (up * (0.25 * size));
            double r = CameraRadius * size;
            double free2 = CameraClearance.ReachFine(pivot, eye, (Vector3 p) =>
            {
                var d = p.Normalized();
                return ((!isBuried) && p.Length < World.SurfaceRadius(d) + 0.05) || (World.ObstaclePush(p, r) is not null) || ((SolidAt is { } t3_ ? t3_(p) : default(bool?)) ?? false);
            }, maxStep: isBuried ? (double?)(BuriedStep) : (double?)(null));
            _clearK = CameraClearance.Follow(_clearK, free2, dt);
            if (_clearK < 1L)
            {
                eye.SetFrom(pivot + ((eye - pivot) * _clearK));
            }
        }
        else
        {
            _clearK = 1.0;
        }
        // Tensando el arco: la vista sube a la de los ojos
        // (horizontal con el mouse quieto). La de 3.ª mira 6–12° abajo para
        // encuadrar al viajero, y así la mira tocaba el suelo a ~2 u y la
        // flecha iba ahí (`combate.md` §5.0, dueño v0.5.2).
        _aimLift += ((Facing ? 0.0 : D.Clamp((double)AimLift, 0.0, 1.0)) - _aimLift) * (1L - System.Math.Exp((-10L) * dt));
        if (_aimLift > 1e-4)
        {
            var side = up.Cross(along);
            if (side.Length2 > 1e-8)
            {
                var aimLook = _rotate(along, side.Normalized(), D.Clamp((double)_lookPitch, -1.45, 1.45));
                double k = _aimLift;
                view = ((view * (1L - k)) + (aimLook * k)).Normalized();
            }
        }
        // Primera persona: los ojos del viajero, mirando con el mouse.
        double fp = FirstPersonAmount;
        if (fp > 0L && (head is not null))
        {
            var side = up.Cross(along);
            Vector3 look = (side.Length2 > 1e-8) ? _rotate(along, side.Normalized(), D.Clamp((double)_lookPitch, -1.45, 1.45)) : along;
            eye.SetFrom(eye + ((head - eye) * fp));
            view = ((view * (1L - fp)) + (look * fp)).Normalized();
        }
        // Nadando en la superficie (`pesca_y_cocina.md` §5.4.1): la cámara
        // nunca roza el agua. Con el crol la cabeza baja y los ojos quedaban
        // en la línea del agua (media vista adentro, y con olas entraba y
        // salía); en 3.ª, al mirar arriba, bajaba hasta el agua.
        if (s.Afloat && (!s.IsDiving))
        {
            var d = eye.Normalized();
            double min = World.SurfaceRadius(d) + _lerp(0.6, SwimEyeClear, fp);
            if (eye.Length < min)
            {
                eye.SetFrom(d * min);
            }
        }
        // Pegado a una piedra, el plano cercano no la corta (`scenery_v2.md`
        // §20.6): los ojos quedan a [nearClearance] de toda forma sólida, en
        // 1.ª y 3.ª persona, a pie y montado; y si hay una cerca, el plano
        // cercano se acerca (con la vista de 1.ª persona a 100° y pantalla
        // ancha sus esquinas llegan a ~0,26 u con 0,1 de distancia).
        var clear = World.ObstaclePush(eye, NearClearance);
        if (clear is not null)
        {
            eye.Add(clear);
        }
        // También junto a lo picado y a las cuevas ([solidAt]: a menos de
        // 0,35 u de la roca): las paredes de lo picado empujan solo con los
        // pies a más de 0,3 u bajo el suelo, así que en un hoyo bajo, en 1.ª
        // persona, los ojos llegaban a la pared y el plano cercano ancho la
        // cortaba (se veía dentro del terreno, `picar.md` §6).
        bool nearRock = (SolidAt is { } t4_ ? t4_(eye) : default(bool?)) ?? false;
        if (nearRock && (RockAt is not null))
        {
            eye.Add(EyeRoom.Push(eye, -view, RockAt));
        }
        _projection.Near = (TightNear || (World.ObstaclePush(eye, NearTightReach) is not null) || nearRock) ? NearTight : NearWide;
        var shown = eye;
        double free = D.Clamp((double)OverrideAmount, 0.0, 1.0);
        var oEye = OverrideEye;
        var oView = OverrideView;
        if (free > 0L && (oEye is not null) && (oView is not null))
        {
            double k = free * free * (3L - 2L * free);
            shown = eye + ((oEye - eye) * k);
            var mixed = (view * (1L - k)) + (oView * k);
            if (mixed.Length2 > 1e-8)
            {
                view = mixed.Normalized();
            }
        }
        // Sacudida del golpe: gira la vista un poco y se apaga sola.
        if ((_kickYaw != 0) || (_kickPitch != 0))
        {
            var side = view.Cross(up);
            if (side.Length2 > 1e-8)
            {
                side.Normalize();
                view = _rotate(_rotate(view, up, _kickYaw), side, _kickPitch).Normalized();
            }
            double decay = System.Math.Exp((-20L) * dt);
            _kickYaw *= decay;
            _kickPitch *= decay;
            if (System.Math.Abs(_kickYaw) < 1e-5)
            {
                _kickYaw = 0.0;
            }
            if (System.Math.Abs(_kickPitch) < 1e-5)
            {
                _kickPitch = 0.0;
            }
        }
        // La vista con peso: sigue lo pedido en ~0,04 s; en 3.ª persona, la
        // mitad.
        double lk = 1L - System.Math.Exp((-25L) * dt);
        double share = 0.5 + 0.5 * FirstPersonAmount;
        _roll += (LeanRoll * share - _roll) * lk;
        _leanP += (LeanPitch * share - _leanP) * lk;
        _push += (LeanPush * share - _push) * lk;
        double pk = 1L - System.Math.Exp((-6L) * dt);
        _pullYaw += (PullYaw - _pullYaw) * pk;
        _pullRoll += (PullRoll - _pullRoll) * pk;
        if (System.Math.Abs(_pullYaw) > 1e-5)
        {
            view = _rotate(view, up, _pullYaw).Normalized();
        }
        double roll = _roll + _pullRoll;
        var camUp = up;
        if (System.Math.Abs(roll) > 1e-5 || System.Math.Abs(_leanP) > 1e-5)
        {
            var side = view.Cross(up);
            if (side.Length2 > 1e-8)
            {
                side.Normalize();
                view = _rotate(view, side, _leanP).Normalized();
                camUp = _rotate(up, view, -roll);
            }
        }
        if (System.Math.Abs(_push) > 1e-5)
        {
            shown = shown + (view * _push);
        }
        _shownEye = shown;
        _view.SetFrom(view);
        _up.SetFrom(up);
        Node.LookAtFrom(shown, shown + view, up: camUp);
        // En 1.ª el propio cuerpo queda muy cerca del ojo: no se corta.
        _projection.Near = (FirstPersonAmount > 0.5) ? 0.03 : 0.1;
        // Más rapidez, campo de visión más abierto: sensación de velocidad.
        double @base = _baseFov + (((FirstPersonFov * System.Math.PI) / 180L) - _baseFov) * FirstPersonAmount;
        // Apuntar con el arco cierra la vista hasta 20 % (`combate.md` §17.3,
        // §18.11).
        double fov = ((@base + _maxExtraFov * speed01) * (1L - AimFovClose * D.Clamp((double)AimZoom, 0.0, 1.0))) / System.Math.Max(Scope, (double)1L);
        // El catalejo entra y sale rápido (~0,25 s); lo demás, suave.
        if (OverrideFov is { } wanted) fov += (wanted - fov) * free;
        double rate = (OverrideFov is not null || Scope > 1.01 || _projection.FovRadiansY < fov * 0.8) ? 12.0 : 3.0;
        _projection.FovRadiansY += (fov - _projection.FovRadiansY) * (1L - System.Math.Exp((-rate) * dt));
    }

    /// <summary>
    /// Cámara montada (`camera.md` §8): la altura (distancia al centro del
    /// planeta) de [p] pasa por un [SmoothFollow]: sigue las pendientes sin
    /// atraso y deja solo un balanceo leve, bajo y amortiguado de los pasos
    /// y las facetas. En tierra o en el agua, ω = [mountOmega]; en el aire
    /// casi rígida ([mountAirOmega]), para no atrasarse al subir o picar. A
    /// pie, nada.
    /// </summary>
    /// <summary>
    /// El suelo lleva al viajero (el lomo de un titán): la cámara va con él, sin
    /// perseguirlo (`colosales.md` §12.6.3).
    /// </summary>
    public void Carry(Vector3 delta)
    {
        _eye?.Add(delta);
    }

    public Vector3 _smoothRadial(SmoothFollow f, Vector3 p, FlightState s, double dt, double size, bool mounted)
    {
        if (!mounted)
        {
            f.Clear();
            return p;
        }
        double r = p.Length;
        if (r < 1e-6)
        {
            return p;
        }
        var o5_ = f;
        o5_.Omega = (s.IsGrounded || s.InWater) ? MountOmega : MountAirOmega;
        o5_.MaxLag = MountMaxLag * size;
        return p * (f.Step(dt, r) / r);
    }

    /// <summary>Hacia dónde mira la cámara (unitario, del último cuadro).</summary>
    public Vector3 View
    {
        get => _view;
    }

    /// <summary>El campo de visión vertical de ahora (radianes).</summary>
    public double FovY
    {
        get => _projection.FovRadiansY;
    }

    /// <summary>
    /// Pasa un punto del mundo a píxeles de una vista de [width]×[height].
    /// [behind]: queda detrás de la cámara (x, y apuntan hacia dónde está).
    /// </summary>
    public (bool Behind, double X, double Y) Project(Vector3 world, double width, double height)
    {
        var f = _view;
        // Con +Z adelante y +Y arriba, +X es la derecha: arriba × adelante
        // (adelante × arriba daba la izquierda y las marcas salían en espejo).
        var right = _up.Cross(f);
        if (right.Length2 < 1e-9)
        {
            return (Behind: true, X: width / 2L, Y: height / 2L);
        }
        right.Normalize();
        var up = f.Cross(right);
        var rel = world - Eye;
        double z = rel.Dot(f);
        bool behind = z < 0.05;
        if (behind)
        {
            z = System.Math.Max(System.Math.Abs(z), 0.05);
        }
        double t = System.Math.Tan(_projection.FovRadiansY / 2L);
        double aspect = width / System.Math.Max(height, (double)1L);
        double nx = rel.Dot(right) / (z * t * aspect);
        double ny = rel.Dot(up) / (z * t);
        if (behind)
        {
            nx = -nx;
            ny = -ny;
        }
        return (Behind: behind, X: ((nx + 1L) / 2L) * width, Y: ((1L - ny) / 2L) * height);
    }

    public static double _lerp(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    public static Vector3 _anyTangent(Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        return ((t.Length2 > 1e-6) ? t : up.Cross(Vector3.Create(1.0, 0.0, 0.0))).Normalized();
    }

    /// <summary>Gira [v] un ángulo [a] alrededor del eje unitario [k] (Rodrigues).</summary>
    public static Vector3 _rotate(Vector3 v, Vector3 k, double a)
    {
        double c = System.Math.Cos(a);
        double s = System.Math.Sin(a);
        return (v * c) + (k.Cross(v) * s) + (k * (k.Dot(v) * (1L - c)));
    }
}
