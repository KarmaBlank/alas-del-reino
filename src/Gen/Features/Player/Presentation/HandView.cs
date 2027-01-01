// Traducido de features/player/presentation/hand_view.dart.
#nullable disable
namespace Worldloom.Features.Player.Presentation;


/// <summary>Qué hace la mano izquierda de la vista (`combate.md` §17.1).</summary>
public sealed partial class OffHand : DartEnum
{
    /// <summary>Lo de siempre: la antorcha si está en [HandView.leftItem].</summary>
    public static readonly OffHand Free = new("free", 0);
    /// <summary>El escudo ([HandView.leftItem]); sube con [WeaponPose.off].</summary>
    public static readonly OffHand Shield = new("shield", 1);
    /// <summary>Sobre el pomo del arma de la derecha (el mandoble).</summary>
    public static readonly OffHand TwoHand = new("twoHand", 2);
    /// <summary>
    /// El arco ([HandView.leftItem]) al centro; la derecha tira la cuerda
    /// con [WeaponPose.off] (la tensión).
    /// </summary>
    public static readonly OffHand Bow = new("bow", 3);
    /// <summary>
    /// La mano de hechizos (bastón o varita, §17.4): la palma abierta con
    /// la luz ([HandView.leftItem]) que crece con [WeaponPose.off] (la
    /// carga); con [HandView.barrier], al frente y aplastada (la Barrera).
    /// </summary>
    public static readonly OffHand Spell = new("spell", 4);

    public static readonly DartList<OffHand> Values = DartList<OffHand>.Unmodifiable(new OffHand[] { Free, Shield, TwoHand, Bow, Spell });

    private OffHand(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las manos a la vista en 1.ª persona (`primera_persona.md` §4): dos
/// antebrazos con manga y puño pegados a la cámara, con lo que llevas en
/// cada mano. Se mueven con fórmulas ([HandSway], [ChopSwing]). Fuera de
/// la 1.ª persona bajan por debajo de la vista (no desaparecen de golpe).
/// Sin reservas de memoria por cuadro.
/// </summary>
public partial class HandView
{
    /// <summary>
    /// El largo del brazo izquierdo (malla): con el arco alzado llega del
    /// borde de abajo a la izquierda hasta la empuñadura (§18.26).
    /// </summary>
    public const double BowSleeve = 0.4;
    /// <summary>
    /// Las tomas verticales (`trailer.md` §6.2.1) la corren hacia el centro,
    /// en partes de [holdZ]: en 9:16 la herramienta quedaba fuera del cuadro.
    /// </summary>
    public static double ShotShift = 0.0;
    /// <summary>
    /// Puntos de lo que lleva cada mano (en la malla, antes de
    /// [TravelerBody.scale]): a lo largo del mango hasta más allá de la
    /// punta del mandoble y los dos lados de una cabeza (§18.27). Si sobran
    /// en algo corto, solo se encoge un poco antes: en pantalla no cambia
    /// nada.
    /// </summary>
    public static readonly DartList<Vector3> _itemSamples = D.Build(new DartList<Vector3>(), l1_ =>
    {
        foreach (var it2_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (0.0, 0.03),
            (0.0, -0.05),
            (0.0, -0.11),
            (0.0, -0.17),
            (0.035, -0.1),
            (-0.035, -0.1),
        }))
        {
            double x = it2_.Item1;
            double y = it2_.Item2;
            l1_.Add(D.Also(Vector3.Create(x, y, 0.0), o3_ => { o3_.Scale(TravelerBody.Scale); }));
        }
    });
    /// <summary>
    /// El campo de visión propio de las manos y las armas (vertical): con
    /// el del mundo en 100° todo se achicaba y se estiraba (§18.23).
    /// </summary>
    public const double ViewFov = 1.1344640137963142;
    /// <summary>Tramos de cada brazo del arco (y puntos: uno más).</summary>
    public const long BowSegments = 5;
    /// <summary>
    /// Radio de cada tramo, del agarre a la punta (× [TravelerBody.scale] ×
    /// [handScale] ≈ ×1,75 en el mundo: ~14 px en el agarre a 0,4 u del
    /// ojo con 50°, ~6 en la punta).
    /// </summary>
    public static readonly DartList<double> _limbRadius = DartList<double>.Unmodifiable(new double[] { 0.0042, 0.0037, 0.0032, 0.0026, 0.002 });
    /// <summary>
    /// Inclinación del arco en el marco con que se arma (el del reposo
    /// aprobado): la punta de arriba hacia la izquierda.
    /// </summary>
    public const double BowCant = 0.20943951023931953;
    /// <summary>Cuánto gira el arco sobre su eje para verse de perfil en reposo.</summary>
    public const double BowTwist = 1.3089969389957472;
    /// <summary>
    /// El puño en reposo (el aprobado, §18.21).
    ///
    /// §18.25: a la izquierda (~27 % del ancho), lejos de la mira.
    /// </summary>
    public static readonly Vector3 BowRestFist = Vector3.Create(-0.29, -0.12, 0.58);
    /// <summary>
    /// Inclinación del arco tensado desde la vertical: casi acostado, la
    /// pala de arriba hacia la derecha (sube ~7° hacia la derecha).
    /// </summary>
    public const double BowDrawCant = 1.4486232791552935;
    /// <summary>La empuñadura tensando: abajo y apenas a la izquierda de la mira.</summary>
    public static readonly Vector3 BowFist = Vector3.Create(-0.012, -0.045, 0.52);
    /// <summary>Dónde descansa la flecha: arriba del puño. La flecha pasa por acá.</summary>
    public static readonly Vector3 _rest = BowFist + Vector3.Create(0.008, 0.016, 0.0);
    /// <summary>
    /// La derecha a tope: abajo al centro, cerca de la cámara, justo
    /// detrás de la flecha (que va derecho a la mira).
    /// </summary>
    public static readonly Vector3 BowAnchor = Vector3.Create(-0.0025, -0.105, 0.3);
    /// <summary>
    /// La parte del tensado en que la derecha trae la flecha y la encaja en
    /// la cuerda (el resto es tirar).
    /// </summary>
    public const double BowNockPart = 0.15;
    /// <summary>Hasta dónde apunta la flecha: la mira, a esta distancia (u).</summary>
    public const double BowAimDistance = 8.0;
    /// <summary>
    /// La derecha sin flecha en la cuerda: abajo a la derecha, fuera de
    /// cuadro.
    /// </summary>
    public static readonly Vector3 BowIdleHand = Vector3.Create(0.07, -0.16, 0.22);
    /// <summary>Medio arco (u, del puño a la punta).</summary>
    public const double BowHalfView = 0.15;
    /// <summary>Media empuñadura (u): de ahí salen las palas.</summary>
    public const double BowGripHalf = 0.018;
    /// <summary>
    /// La curva de las palas hacia la cuerda (u, en la punta), en reposo y
    /// cuánto más a tope; y la recurva de las puntas (hacia afuera), que se
    /// abre la mitad a tope.
    /// </summary>
    public const double BowBend = 0.045;
    /// <summary>
    /// La curva de las palas hacia la cuerda (u, en la punta), en reposo y
    /// cuánto más a tope; y la recurva de las puntas (hacia afuera), que se
    /// abre la mitad a tope.
    /// </summary>
    public const double BowFlex = 0.03;
    /// <summary>
    /// La curva de las palas hacia la cuerda (u, en la punta), en reposo y
    /// cuánto más a tope; y la recurva de las puntas (hacia afuera), que se
    /// abre la mitad a tope.
    /// </summary>
    public const double BowRecurve = 0.02;
    /// <summary>
    /// Largo de la flecha en la vista (u): a tope asoma ~0,08 u delante
    /// del arco.
    /// </summary>
    public static readonly double ArrowLength = BowAnchor.DistanceTo(_rest) + 0.08;
    /// <summary>
    /// La línea de la flecha (derecho adelante) y dónde la encaja la
    /// derecha, apenas detrás del arco.
    /// </summary>
    public static readonly Vector3 _arrowDir = D.Also((_rest - BowAnchor), o4_ => { o4_.Normalize(); });
    public static readonly Vector3 _pullStart = _rest - (_arrowDir * 0.03);
    /// <summary>La pose de reposo: cuánto más se inclina a la izquierda (rad).</summary>
    public const double BowLowRoll = -0.3839724354387525;
    /// <summary>Hacia atrás del arco en el marco de armado (el de §18.21).</summary>
    public static readonly Vector3 _bowBack = D.Also(Vector3.Create(0.01378, 0.02192, -0.3), o5_ => { o5_.Normalize(); });
    /// <summary>El eje del arco en el marco de armado.</summary>
    public static readonly Vector3 _bowUp = ((System.Func<Vector3>)(() =>
    {
        var u = Vector3.Create(-System.Math.Sin(BowCant), System.Math.Cos(BowCant), 0.0);
        var o6_ = (u - (_bowBack * u.Dot(_bowBack)));
        o6_.Normalize();
        return o6_;
    }))();
    /// <summary>
    /// Hacia dónde se curvan las palas (y queda la cuerda) en el marco de
    /// armado.
    /// </summary>
    public static readonly Vector3 _bowCurve = ((System.Func<Vector3>)(() =>
    {
        var right = _bowBack.Cross(_bowUp);
        right.Normalize();
        var o7_ = ((_bowBack * System.Math.Cos(BowTwist)) - (right * System.Math.Sin(BowTwist)));
        o7_.Normalize();
        return o7_;
    }))();
    /// <summary>El eje del arco tensado (en la cámara).</summary>
    public static readonly Vector3 BowDrawUp = Vector3.Create(System.Math.Sin(BowDrawCant), System.Math.Cos(BowDrawCant), 0.0);
    public static readonly Vector3 _z = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>
    /// Giros del marco de armado al reposo y al tensado: en reposo, el
    /// aprobado (10° más a la izquierda); tensado, el eje a [bowDrawUp] y
    /// la curva hacia la cámara (la cuerda hacia la derecha que tira).
    /// </summary>
    public static readonly Quaternion _restTurn = Quaternion.AxisAngle(_z, BowLowRoll);
    public static readonly Quaternion _drawTurn = ((System.Func<Quaternion>)(() =>
    {
        var from = Matrix3.Columns(_bowUp, _bowCurve, D.Also(_bowUp.Cross(_bowCurve), o8_ => { o8_.Normalize(); }));
        var c = Vector3.Create(0.0, 0.0, -1.0);
        var to = Matrix3.Columns(BowDrawUp, c, D.Also(BowDrawUp.Cross(c), o9_ => { o9_.Normalize(); }));
        var o10_ = Quaternion.FromRotation(D.As<Matrix3>(to * from.Transposed()));
        o10_.Normalize();
        return o10_;
    }))();
    /// <summary>
    /// Dónde queda la derecha justo después de soltar: un poco atrás, abajo
    /// y afuera de [bowAnchor], siguiendo el tiro.
    /// </summary>
    public static readonly Vector3 BowFollow = BowAnchor + Vector3.Create(0.02, -0.02, -0.01);
    /// <summary>
    /// Hacia dónde va cada codo con el arco alzado (ejes de la cámara): el
    /// izquierdo entra por abajo a la **izquierda** y el derecho baja por
    /// abajo al centro, atrás.
    /// </summary>
    public static readonly Vector3 BowLeftElbow = D.Also(Vector3.Create(-0.35, -0.8, -0.5), o11_ => { o11_.Normalize(); });
    public static readonly Vector3 BowRightElbow = D.Also(Vector3.Create(0.3, -0.6, -0.75), o12_ => { o12_.Normalize(); });
    public static readonly Quaternion _bowLeftArm = _fromYZ(BowDrawUp, -BowLeftElbow);
    public static readonly Quaternion _bowRightArm = _fromYZ(Vector3.Create(0.0, 1.0, 0.0), -BowRightElbow);
    /// <summary>El campo de visión con el que se diseñó la vista del arco (50°).</summary>
    public const double DesignFov = 0.8726646259971648;
    /// <summary>
    /// Nada de la vista del arco más cerca que esto (u): el plano cercano
    /// de la cámara es 0,1 y la manga sale hacia atrás desde el puño.
    /// </summary>
    public const double MinDepth = 0.16;
    /// <summary>
    /// La escala de lo que lleva la derecha en la vista (ejes del objeto:
    /// x el ancho del filo, y el largo, z el grosor): más grande y más
    /// grueso que en el cuerpo, para que se lea contra el pasto (§18.23).
    /// </summary>
    public static readonly Vector3 ViewItemScale = Vector3.Create(1.4, 1.1, 1.6);
    /// <summary>
    /// Cuánto se acorta o alarga en la vista (por el nombre del nodo de
    /// vista): el mandoble y la lanza, para que la punta no pase por el
    /// círculo de la mira (§18.25); las herramientas, para que la cabeza
    /// quede bajo la mitad de la vista (§18.29).
    /// </summary>
    public static readonly DartMap<string, double> ViewFit = new DartMap<string, double>
    {
        { "vista-mandoble", 0.75 },
        { "vista-lanza", 0.8 },
        { "vista-azada", 1.1 },
        { "pico-vista", 0.9 },
    };
    /// <summary>
    /// Cuánto más lejos de la cámara va todo (posición y tamaño juntos: en
    /// pantalla se ve igual). Así la manga sale por el borde antes de
    /// llegar al plano cercano de la cámara (0,1 u), que la cortaba.
    /// </summary>
    public const double Depth = 1.35;
    /// <summary>
    /// Tamaño de los brazos de la vista (y de lo que llevan): chicos y
    /// abajo, como en los juegos de 1.ª persona (§4).
    /// </summary>
    public const double HandScale = 0.972;
    /// <summary>
    /// Largo de la manga (en el espacio del brazo, × [TravelerBody.scale]):
    /// llega fuera de la pantalla con cualquier campo de visión (≤ 116°).
    /// </summary>
    public const double SleeveLength = 0.26;
    /// <summary>
    /// Dónde va la mano que lleva algo, en el espacio de la cámara (x a la
    /// derecha, y arriba, z adelante): abajo a la derecha, en el tercio de
    /// abajo de la vista y medio fuera del borde.
    /// Encuadre del reposo (§18.25): el puño al ~80 % del ancho y ~95 % del
    /// alto (casi en la esquina de abajo a la derecha) con la vista a 65°.
    /// </summary>
    public const double HoldX = 0.20385;
    /// <summary>
    /// Dónde va la mano que lleva algo, en el espacio de la cámara (x a la
    /// derecha, y arriba, z adelante): abajo a la derecha, en el tercio de
    /// abajo de la vista y medio fuera del borde.
    /// Encuadre del reposo (§18.25): el puño al ~80 % del ancho y ~95 % del
    /// alto (casi en la esquina de abajo a la derecha) con la vista a 65°.
    /// </summary>
    public const double HoldY = -0.17145000000000002;
    /// <summary>
    /// Dónde va la mano que lleva algo, en el espacio de la cámara (x a la
    /// derecha, y arriba, z adelante): abajo a la derecha, en el tercio de
    /// abajo de la vista y medio fuera del borde.
    /// Encuadre del reposo (§18.25): el puño al ~80 % del ancho y ~95 % del
    /// alto (casi en la esquina de abajo a la derecha) con la vista a 65°.
    /// </summary>
    public const double HoldZ = 0.2997;
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _skinColor = _linear(0xd9a27eL, 1.0);
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _fingerColor = _linear(0xc48a66L, 1.0);
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _sleeveColor = _linear(0x6a8fccL, 1.0);
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _cuffColor = _linear(0x4a6aa0L, 1.0);
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _leatherColor = _linear(0x9a6638L, 1.0);
    // Los colores van en **lineal** (lo que espera el motor): escritos en
    // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
    // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
    // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
    // pone como una cara al sol.
    public static readonly Vector4 _strapColor = _linear(0xe0bc84L, 1.0);
    /// <summary>
    /// Cuánto más claro va lo de la vista que su color (sin luz): ~ una
    /// cara de frente al sol del mundo (5,8 × coseno / π, exposición
    /// 0,72), así la vista se ve como el mundo de día pero nunca a
    /// contraluz ni a la sombra (§18.24).
    /// </summary>
    public const double ViewGain = 1.0;
    /// <summary>
    /// Hacia dónde está la luz clave de la vista (ejes de la cámara):
    /// arriba, a la izquierda y del lado de la cámara (§18.26).
    /// </summary>
    public static readonly Vector3 KeyLight = D.Also(Vector3.Create(-0.45, 0.75, -0.5), o13_ => { o13_.Normalize(); });
    public static readonly Vector3 _x = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _y = Vector3.Create(0.0, 1.0, 0.0);
    /// <summary>
    /// Del puño hacia el codo en guardia: atrás, abajo y a la derecha (sale
    /// por la esquina de abajo a la derecha, en diagonal). Más de lado que
    /// hacia atrás: la manga cruza el borde de la pantalla antes del plano
    /// cercano de la cámara.
    /// </summary>
    public static readonly Vector3 _toElbow = Vector3.Create(0.35, -0.55, -0.75);
    public static readonly Vector3 _elbow = new Vector3(default(Vector3.CtorZero));
    public static readonly Vector3 _cone = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// El antebrazo con el balde: el puño de lado (el asa cruza de
    /// derecha a izquierda por los dedos), con la manga en su cono.
    /// </summary>
    public static readonly Quaternion _carryArm = ((System.Func<Quaternion>)(() =>
    {
        var a = _fromYZ(Vector3.Create(-0.9, 0.2, 0.35), -_toElbow);
        return SleeveFix(a) * a;
    }))();
    /// <summary>
    /// Cuánto sube, entra y se aleja el puño con el balde (u, ejes de la
    /// cámara): con la guardia de siempre el balde quedaba fuera de cuadro,
    /// debajo del puño, y tan cerca que tapaba media vista.
    /// </summary>
    public const double CarryLift = 0.14850000000000002;
    /// <summary>
    /// Cuánto sube, entra y se aleja el puño con el balde (u, ejes de la
    /// cámara): con la guardia de siempre el balde quedaba fuera de cuadro,
    /// debajo del puño, y tan cerca que tapaba media vista.
    /// </summary>
    public const double CarryIn = 0.0405;
    /// <summary>
    /// Cuánto sube, entra y se aleja el puño con el balde (u, ejes de la
    /// cámara): con la guardia de siempre el balde quedaba fuera de cuadro,
    /// debajo del puño, y tan cerca que tapaba media vista.
    /// </summary>
    public const double CarryOut = 0.1215;
    /// <summary>Cuánto se adelanta el puño al echar, con la inclinación a tope.</summary>
    public const double PourReach = 0.0675;
    /// <summary>
    /// Hacia dónde apunta la cabeza de la herramienta en guardia: arriba,
    /// adelante y apenas hacia adentro (como en Minecraft/Skyrim).
    ///
    /// §18.25: inclinada ~35° hacia el centro y la punta algo adelante; la
    /// punta o la cabeza queda al ~62 % del ancho, a la altura de la mira,
    /// fuera del círculo de la mira.
    /// </summary>
    public static readonly Vector3 _headUp = Vector3.Create(-0.38, 0.8, 0.45);
    /// <summary>El brazo en guardia (mano derecha).</summary>
    public static readonly Quaternion _armGuard = _fromYZ(_headUp, -_toElbow);
    /// <summary>
    /// La herramienta en guardia: cabeza arriba y el filo hacia adentro,
    /// de perfil a la cámara (se lee qué es).
    /// </summary>
    public static readonly Quaternion _itemGuard = _fromXY(Vector3.Create(-0.85, -0.35, 0.25), -_headUp);
    /// <summary>La herramienta dentro del puño (fija respecto del brazo).</summary>
    public static readonly Quaternion _itemInFist = _armGuard.Conjugated() * _itemGuard;
    /// <summary>Tajo: mango adelante, filo hacia la izquierda (hacia donde barre).</summary>
    public static readonly Quaternion _armStrike = _fromXY(Vector3.Create(-1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, -1.0)) * _itemInFist.Conjugated();
    /// <summary>De arriba abajo: mango adelante y la cabeza (+X) hacia abajo.</summary>
    public static readonly Quaternion _armStrikeDown = _fromXY(Vector3.Create(0.0, -1.0, 0.0), Vector3.Create(0.0, 0.0, -1.0)) * _itemInFist.Conjugated();
    /// <summary>Hacia dónde apunta la cabeza de la herramienta en guardia.</summary>
    public static readonly Vector3 _toolHeadUp = Vector3.Create(-0.3, 0.92, 0.18);
    /// <summary>Hacia dónde mira el filo en guardia: al frente y un poco adentro.</summary>
    public static readonly Vector3 _toolEdge = Vector3.Create(-0.45, 0.0, 0.9);
    public static readonly Quaternion _toolArmGuard = _fromYZ(_toolHeadUp, -_toElbow);
    public static readonly Quaternion _toolInFist = _toolArmGuard.Conjugated() * _fromXY(_toolEdge, -_toolHeadUp);
    /// <summary>
    /// Los golpes de la herramienta: la misma herramienta en el mundo que
    /// con [_armStrike] y [_armStrikeDown] (el golpe no cambia).
    /// </summary>
    public static readonly Quaternion _toolStrike = _fromXY(Vector3.Create(-1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, -1.0)) * _toolInFist.Conjugated();
    public static readonly Quaternion _toolStrikeDown = _fromXY(Vector3.Create(0.0, -1.0, 0.0), Vector3.Create(0.0, 0.0, -1.0)) * _toolInFist.Conjugated();
    public static readonly Quaternion _toolGuardBase = Quaternion.AxisAngle(_y, (-ChopSwing.Guard) * 0.8) * _toolArmGuard;
    /// <summary>Los nodos de vista de las herramientas de trabajo (§18.29).</summary>
    public static readonly DartSet<string> ToolViews = DartSet<string>.Of(new string[] { "hacha-vista", "pico-vista", "martillo-vista", "vista-azada", "vista-regadera" });
    /// <summary>
    /// La antorcha dentro del puño: el palo arriba (la llama en −Y de la
    /// malla), inclinada hacia adelante y apenas hacia afuera.
    /// </summary>
    public static readonly Quaternion _torchInFist = _armGuard.Conjugated() * _fromXY(Vector3.Create(1.0, 0.0, 0.0), -Vector3.Create(0.12, 0.85, 0.5));
    /// <summary>
    /// La guardia antes del giro del barrido en reposo (el barrido la
    /// devuelve a [_armGuard]).
    /// </summary>
    public static readonly Quaternion _guardBase = Quaternion.AxisAngle(_y, (-ChopSwing.Guard) * 0.8) * _armGuard;
    /// <summary>
    /// El filo del hacha en su malla (`ResourceMeshes.axe`), de arriba a
    /// abajo de la cabeza.
    /// </summary>
    public static readonly Vector3 _filoTop = Vector3.Create(0.035, -0.053, 0.0);
    /// <summary>
    /// El filo del hacha en su malla (`ResourceMeshes.axe`), de arriba a
    /// abajo de la cabeza.
    /// </summary>
    public static readonly Vector3 _filoBottom = Vector3.Create(0.03, -0.092, 0.0);
    /// <summary>Largo visible de la hoja en la vista (u, ejes de la cámara).</summary>
    public const double ViewBlade = 0.21600000000000003;
    /// <summary>
    /// La hoja como se ve con la pose [w] (§18.8): las direcciones desde el
    /// ojo (ejes de la cámara: x derecha, y arriba, z adelante) de la mano
    /// y de la punta. La mano sigue la guardia más la pose (sin vaivén).
    /// Para el cuerpo en 3.ª persona (`combate.md` §17.9): cuánto se movió
    /// la mano desde su guardia y hacia dónde va la hoja (ejes de la
    /// cámara, sin normalizar la mano).
    /// </summary>
    public const double BodyReachZ = 0.2;
    /// <summary>Lo más que se aparta la mano del cuerpo a los lados o en alto.</summary>
    public const double BodyReach = 0.1;
    public const double FlameOffset = 0.15300000000000002;
    public const long MoteCount = 5;
    /// <summary>
    /// Cuánto sigue alzado el arco después de soltar (s), por si tiras
    /// otra.
    /// </summary>
    public const double BowStayUp = 0.6;
    /// <summary>
    /// El puño derecho con el arco (cerca de la cámara se veía enorme y
    /// tapaba medio arco).
    /// </summary>
    public const double BowFistScale = 0.65;
    /// <summary>Cuánto baja el puño derecho bajo la flecha con el arco (u).</summary>
    public const double BowFistDrop = 0.012;
    /// <summary>
    /// El arco en la vista: los brazos arriba y abajo, la curva adelante,
    /// apenas inclinado.
    /// </summary>
    public static readonly Quaternion _bowUpright = Quaternion.AxisAngle(_z, 0.15) * _fromXY(Vector3.Create(0.0, 0.0, 1.0), Vector3.Create(0.0, 1.0, 0.0));
    /// <summary>Del agarre al lugar de la izquierda en el mango del mandoble.</summary>
    public const double PommelOffset = 0.054;
    /// <summary>Cuánto baja la derecha al bloquear con escudo (u): sale de cuadro.</summary>
    public const double ShieldSwordDrop = 0.3;
    /// <summary>
    /// El escudo sin vaivén con la subida [k] (0–1) y el empujón [wz] de
    /// la pose (ejes de la cámara): el puño, el antebrazo y el escudo en
    /// el puño.
    /// Dónde se arma el escudo (el encuadre aprobado de §18.23; el reposo
    /// de la derecha se alejó en §18.25 y el escudo no).
    /// </summary>
    public const double _shieldX = 0.1215;
    /// <summary>
    /// El escudo sin vaivén con la subida [k] (0–1) y el empujón [wz] de
    /// la pose (ejes de la cámara): el puño, el antebrazo y el escudo en
    /// el puño.
    /// Dónde se arma el escudo (el encuadre aprobado de §18.23; el reposo
    /// de la derecha se alejó en §18.25 y el escudo no).
    /// </summary>
    public const double _shieldY = -0.1053;
    /// <summary>
    /// El escudo sin vaivén con la subida [k] (0–1) y el empujón [wz] de
    /// la pose (ejes de la cámara): el puño, el antebrazo y el escudo en
    /// el puño.
    /// Dónde se arma el escudo (el encuadre aprobado de §18.23; el reposo
    /// de la derecha se alejó en §18.25 y el escudo no).
    /// </summary>
    public const double _shieldZ = 0.2025;
    public static readonly Vector3 _hangFwd = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>
    /// Las manos y lo que llevan cuelgan de acá: la cámara con su propio
    /// campo de visión ([viewFov], `combate.md` §18.23). Sus hijos van en
    /// los ejes de la cámara (x derecha, y arriba, z adelante); el nodo
    /// estira x e y en `tan(fov/2)/tan(viewFov/2)`, así se proyectan como
    /// con [viewFov] sea cual sea el campo de visión del mundo, sin
    /// acercarse al plano cercano.
    /// </summary>
    public readonly Node _view = new Node(name: "vista-manos");
    public readonly Vector3 _viewStretch = Vector3.All(1.0);
    public double _stretch = 1.0;
    public double _tuck = 1.0;
    /// <summary>Las puntas del arco en la vista (para [tuckAway]).</summary>
    public readonly DartList<Vector3> _bowTips = DartList<Vector3>.Of(new Vector3[]
    {
        new Vector3(default(Vector3.CtorZero)),
        new Vector3(default(Vector3.CtorZero)),
    });
    public readonly DartList<Vector3> _tuckPoints = new DartList<Vector3>();
    private System.Action<Matrix4> _setViewLate;
    private bool _setViewLateSet;
    public System.Action<Matrix4> _setView
    {
        get
        {
            if (!_setViewLateSet) { _setViewLate = _poseView; _setViewLateSet = true; }
            return _setViewLate;
        }
        set { _setViewLate = value; _setViewLateSet = true; }
    }
    // ── La mano de hechizos abierta (§17.4) ──
    // Palma plana hacia arriba (+Y), cuatro dedos hacia adelante (+Z) un
    // poco abiertos y curvados, y el pulgar afuera: se lee como una mano que
    // sostiene la luz, no como un puño.
    public readonly Node _openHand = D.Also(new Node(name: "mano-abierta"), o14_ => { o14_.Visible = false; });
    // ── El arco de la vista (§17.3, §18.18) ──
    // Lo arma la mano y no la malla fija: una duela recurva de 5 tramos por
    // brazo (madera clara y puntas oscuras) que se dobla con la tensión, el
    // agarre forrado, la cuerda de las puntas a la mano derecha y la flecha
    // encordada desde que tomas el arco. Ejes del arco = ejes de la cámara
    // (x derecha, y arriba, z adelante); el agarre en el puño izquierdo.
    public readonly Node _bowRig = D.Also(new Node(name: "arco-vista"), o15_ => { o15_.Visible = false; });
    public readonly DartList<Node> _bowLimbs = new DartList<Node>();
    public readonly DartList<Node> _bowString = new DartList<Node>();
    public Node _arrow;
    public Node _bowGrip;
    /// <summary>
    /// Lo de la vista con la luz horneada en el color de cada vértice: las
    /// manos y lo que llevan (sus mallas ya traen caras claras y oscuras).
    /// </summary>
    public readonly UnlitMaterial _baked = D.Also(new UnlitMaterial(), o16_ => { o16_.VertexColorWeight = 1.0; o16_.AtEye = true; });
    /// <summary>
    /// Las mallas que ya pasaron a [_baked] (lo que llevan las manos lo
    /// arma otro y viene con su luz del mundo).
    /// </summary>
    public readonly DartSet<Node> _adopted = new DartSet<Node>();
    public readonly DartList<(UnlitMaterial, Vector4)> _materials = new DartList<(UnlitMaterial, Vector4)>();
    /// <summary>
    /// Cuánta luz del mundo reciben los brazos (0–1): la pone el campamento
    /// con la hora (de noche, a la sombra de la noche); nunca más claros que
    /// el entorno (§4).
    /// </summary>
    public double Light = 1.0;
    /// <summary>
    /// Con el arco: si quedan flechas (`combate.md` §18.18). Con flechas la
    /// derecha lleva una encordada desde que tomas el arco.
    /// </summary>
    public bool BowLoaded = true;
    /// <summary>El tamaño del arco en la mano (`BowForm.Size`) y la flecha que lleva.</summary>
    public double BowSize = 1.0;
    public Worldloom.Features.Combat.Domain.ArrowKind BowArrowKind = Worldloom.Features.Combat.Domain.ArrowKind.Normal;
    Worldloom.Features.Combat.Domain.ArrowKind _arrowShown;
    UnlitMaterial _arrowTip, _arrowFeather;

    /// <summary>La punta y las plumas de la que va a salir (`combate_v3.md` §4).</summary>
    void _paintArrow()
    {
        if (_arrowShown == BowArrowKind || _arrowTip is null)
        {
            return;
        }
        _arrowShown = BowArrowKind;
        bool normal = BowArrowKind == Worldloom.Features.Combat.Domain.ArrowKind.Normal;
        var (head, _, feather) = Worldloom.Features.Combat.Data.ArrowMesh.Look(BowArrowKind);
        _arrowTip.BaseColorFactor = normal ? Vector4.Create(0.72, 0.74, 0.78, 1.0) : Vector4.Create(head.X, head.Y, head.Z, 1.0);
        _arrowFeather.BaseColorFactor = normal ? Vector4.Create(0.85, 0.12, 0.06, 1.0) : Vector4.Create(feather.X, feather.Y, feather.Z, 1.0);
    }

    public double _shownLight = -1.0;
    public readonly Vector3 _eye = new Vector3(default(Vector3.CtorZero));
    public readonly DartList<Node> _arms = new DartList<Node>();
    public readonly DartList<Node> _items = new DartList<Node>();
    public readonly DartList<Node> _fists = new DartList<Node>();
    public readonly DartList<Node> _thumbs = new DartList<Node>();
    /// <summary>
    /// Gesto de agarrar (`primera_persona.md` §11): tiempo (−1 sin gesto)
    /// y con qué mano (0 derecha, 1 izquierda).
    /// </summary>
    public double _grabT = -1.0;
    public long _grabHand = 0;
    /// <summary>
    /// Dónde está la mano que agarra (en el mundo): a dónde vuela lo
    /// recogido. Vale tras [update] con la 1.ª persona a la vista.
    /// </summary>
    public readonly Vector3 GrabAt = new Vector3(default(Vector3.CtorZero));
    public readonly HandSway Sway = new HandSway();
    public readonly ChopPose _chop = new ChopPose();
    /// <summary>
    /// Lo que se ve en cada mano (un nodo con su malla, en el espacio de la
    /// mano: el mango a lo largo de −Y como las herramientas de
    /// `ResourceMeshes`). null: la mano no se ve. El combate puede poner el
    /// arma en la derecha (`combate.md`).
    /// </summary>
    public Node RightItem;
    /// <summary>
    /// Lo que se ve en cada mano (un nodo con su malla, en el espacio de la
    /// mano: el mango a lo largo de −Y como las herramientas de
    /// `ResourceMeshes`). null: la mano no se ve. El combate puede poner el
    /// arma en la derecha (`combate.md`).
    /// </summary>
    public Node LeftItem;
    public Node _shownRight;
    public Node _shownLeft;
    /// <summary>
    /// La pose del arma (`combate.md` §4.6): la pone el combate cada cuadro
    /// con espada, lanza, maza o arco en la mano; sin tajo de herramienta
    /// manda ella (desplazamiento y giro sobre la guardia).
    /// </summary>
    public WeaponPose Weapon = WeaponPose.Rest;
    /// <summary>La mano izquierda (§17.1).</summary>
    public global::Worldloom.Features.Player.Presentation.OffHand OffHand = global::Worldloom.Features.Player.Presentation.OffHand.Free;
    /// <summary>La Barrera está arriba (§17.4, con [OffHand.spell]).</summary>
    public bool Barrier = false;
    public double _barrierUp = 0.0;
    /// <summary>Cuánto está arriba el escudo (suavizado, 0–1).</summary>
    public double _shieldUp = 0.0;
    /// <summary>
    /// Los hilos (`santuarios_y_mazmorras.md` §3): [clothHeld] con las dos
    /// manos en alto sosteniendo la tela de luz; [threadPull] (mundo,
    /// unitario) la izquierda estirada hacia donde tira el gancho. [bodyFwd]
    /// es hacia dónde va el cuerpo: las manos van con él, no con la vista.
    /// </summary>
    public bool ClothHeld = false;
    /// <summary>Comiendo (§13): la mano en la boca, el tirón del mordisco y lo que queda.</summary>
    public double EatLift = 0, EatBite = 0, EatLeft = 1;
    double _fit = 1;
    public Vector3 ThreadPull;
    /// <summary>
    /// Lo que agarra la izquierda (mundo): el puño va justo ahí, no solo
    /// hacia allá (la espadilla, `balsa_y_viento.md` §4).
    /// </summary>
    public Vector3 GripAt;
    public readonly Vector3 _gripPos = new Vector3(default(Vector3.CtorZero));
    public bool _gripping = false;
    public readonly Vector3 BodyFwd = Vector3.Create(0.0, 0.0, 1.0);
    public double _clothK = 0.0;
    /// <summary>Nadando: cuánto (0–1), cuánto de eso bajo el agua, la fase de la brazada y cuánto avanza.</summary>
    public (double Amount, double Under, double Phase, double Move, double UnderMove) Swim;
    readonly double[] _bendX = new double[2], _bendY = new double[2], _bendZ = new double[2];
    public double _pullK = 0.0;
    public readonly Vector3 _pullDir = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>Mostrar la mano derecha aunque vaya vacía (al recoger).</summary>
    public bool RightBare = false;
    /// <summary>
    /// El golpe va de arriba abajo (el pico, `picar.md` §6) en vez de
    /// horizontal.
    /// </summary>
    public bool Overhead = false;
    /// <summary>
    /// Cuánto se inclina lo que cuelga del asa al echar el agua (rad,
    /// `HangPose.tilt`; `combate.md` §18.28).
    /// </summary>
    public double HangTilt = 0.0;
    /// <summary>
    /// Cuánto se ve (0 escondidas abajo, 1 a la vista): sigue a la 1.ª
    /// persona con fundido.
    /// </summary>
    public double _shown = 0.0;
    // De trabajo.
    public readonly Vector3 _r = new Vector3(default(Vector3.CtorZero));
    // De trabajo.
    public readonly Vector3 _u = new Vector3(default(Vector3.CtorZero));
    // De trabajo.
    public readonly Vector3 _f = new Vector3(default(Vector3.CtorZero));
    // De trabajo.
    public readonly Vector3 _local = new Vector3(default(Vector3.CtorZero));
    // De trabajo.
    public readonly Vector3 _pivot = new Vector3(default(Vector3.CtorZero));
    // De trabajo.
    public readonly Vector3 _prevF = new Vector3(default(Vector3.CtorZero));
    public readonly Quaternion _camRot = Quaternion.Identity();
    public readonly Quaternion _q = Quaternion.Identity();
    public readonly Quaternion _q2 = Quaternion.Identity();
    public readonly Quaternion _q3 = Quaternion.Identity();
    public readonly Quaternion _q4 = Quaternion.Identity();
    public readonly Matrix3 _m3 = new Matrix3(default(Matrix3.CtorZero));
    public bool _hasPrev = false;
    public double _prevRadius = 0.0;
    /// <summary>Va sentado en una montura: la mano no acusa cada paso.</summary>
    public bool Seated = false;
    /// <summary>
    /// El punto de la llama de la antorcha de la izquierda (en el mundo),
    /// para su luz. Vale lo de [leftItem] + [flameOffset].
    /// </summary>
    public readonly Vector3 FlameAt = new Vector3(default(Vector3.CtorZero));
    public double _spellT = 0.0;
    /// <summary>Desde que salió el último hechizo (s; −1: nada), para el destello.</summary>
    public double _castT = -1.0;
    /// <summary>
    /// Las motas de la carga (§18.31): giran alrededor de la luz de la mano
    /// y se cierran hacia ella con la carga [c]. Usan la malla de la luz
    /// (su mismo color). [g]: la escala de la luz, para que la órbita no
    /// crezca con ella.
    /// </summary>
    public readonly DartList<Node> _motes = new DartList<Node>();
    public Node _motesOn;
    public double _bowRaise = 0.0;
    public double _bowUpLeft = 0.0;
    public double _bowHeld = 0.0;
    public double _bowClock = 0.0;
    public bool _smallFist = false;
    public readonly Vector3 _hangUp = new Vector3(default(Vector3.CtorZero));

    /// <summary>
    /// Los brazos que unen cada mano con su hombro (`primera_persona_v2.md` §3):
    /// de la muñeca al codo y del codo al hombro. Con [HangFromEyes], la manga
    /// suelta de antes (fotos lado a lado).
    /// </summary>
    readonly DartList<Node> _sleeves = new DartList<Node>(), _lower = new DartList<Node>(), _upper = new DartList<Node>();
    public static bool HangFromEyes = false;
    /// <summary>Largo de cada hueso (u) mientras la mano no quede más lejos.</summary>
    public const double Bone = ArmIk.Upper * TravelerBody.Scale;
    /// <summary>
    /// Lo más lejos (u) que un hombro alcanza su mano: el golpe a dos manos
    /// llega a 0,76.
    /// </summary>
    public const double MostReach = Bone * 11;
    /// <summary>De la mano a la muñeca (u de la vista).</summary>
    const double Wrist = 0.02;

    /// <summary>
    /// Une las manos con los hombros de [body]. Después de [TuckAway]: la vista
    /// ya está en su lugar. El codo sale por fórmula, abajo y afuera del cuerpo.
    /// </summary>
    public void Reach(TravelerModel body)
    {
        var from = body.Shoulders;
        var frame = body.Torso.GlobalTransform;
        for (long i = 0; i < 2; i++)
        {
            bool on = _arms[i].Visible && !HangFromEyes;
            _lower[i].Visible = _upper[i].Visible = on;
            body.ArmTaken[1 - i] = _arms[i].Visible;
            _sleeves[i].Visible = !on;
            if (!on)
            {
                continue;
            }
            var arm = _arms[i];
            arm.Scale = Vector3.All(HandScale);
            var wrist = arm.Position + arm.Rotation.AsRotationMatrix().Transformed(Vector3.Create(0.0, 0.0, -Wrist));
            var at = _toView(from[1 - i].GlobalTransform.GetTranslation());
            if (Swim.Amount > 0.0)
            {
                // Acostado, el hombro del cuerpo queda delante de los ojos: va el de la vista.
                at += (Vector3.Create((i == 0) ? 0.15 : -0.15, -0.16, -0.05) - at) * Swim.Amount;
            }
            // En el tronco: abajo, afuera y atrás. En pantalla la derecha es +X,
            // que en el cuerpo es el hombro 1.
            var pole = _axisToView(frame, Vector3.Create((i == 0) ? 0.85 : -0.85, -0.8, -0.2));
            // El cuerpo y la vista en lugares distintos (subir a la montura con el
            // gancho): sin brazo antes que un brazo estirado de uno a otro.
            if (_gap(at, wrist) > MostReach)
            {
                _lower[i].Visible = _upper[i].Visible = false;
                continue;
            }
            // El límite del cuerpo (§3.5): si la mano queda más lejos que el brazo, todo
            // se acerca al ojo por su rayo. En pantalla la mano y lo que lleva se ven
            // igual, y el brazo mide lo que mide.
            double near = OwnBody.Within(at, wrist, Bone);
            if (near < 1)
            {
                arm.Position = arm.Position * near;
                arm.Scale = Vector3.All(HandScale * near);
                wrist *= near;
            }
            // Al estirar el brazo, el hombro va con la mano: baja y avanza con el
            // torso. Si no, la manga pasa pegada a los ojos y se ve enorme.
            double lean = D.Clamp((at.DistanceTo(wrist) - 2 * Bone) / (Bone * 5), 0.0, 1.0);
            lean *= lean * (3 - 2 * lean);
            at += Vector3.Create((i == 0) ? 0.12 : -0.12, -0.15, 0.20) * lean;
            // El codo no cambia de lado de golpe: cuando la mano pasa por la línea del
            // hombro al polo, saltaba de una punta a la otra (`primera_persona.md` §3.5).
            if (pole.X * _bendX[i] + pole.Y * _bendY[i] + pole.Z * _bendZ[i] > -0.2)
            {
                (pole.X, pole.Y, pole.Z) = (pole.X + (_bendX[i] - pole.X) * 0.7, pole.Y + (_bendY[i] - pole.Y) * 0.7, pole.Z + (_bendZ[i] - pole.Z) * 0.7);
            }
            (_bendX[i], _bendY[i], _bendZ[i]) = (pole.X, pole.Y, pole.Z);
            var elbow = OwnBody.Elbow(at, wrist, pole, Bone);
            at = OwnBody.Shoulder(elbow, at, Bone);
            var back = arm.Rotation.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0));
            _bone(_lower[i], wrist, elbow, back, near);
            _bone(_upper[i], elbow, at, back, near);
        }
    }

    /// <summary>
    /// Cuánto hay de [a] a [b] en el mundo: con la vista encogida o estirada, sus
    /// ejes miden otra cosa y un brazo normal parecía demasiado largo.
    /// </summary>
    double _gap(Vector3 a, Vector3 b) => Vector3.Create((a.X - b.X) * _viewStretch.X, (a.Y - b.Y) * _viewStretch.Y, (a.Z - b.Z) * _viewStretch.Z).Length;

    /// <summary>Un punto del mundo en los ejes de la vista (los de las manos).</summary>
    Vector3 _toView(Vector3 world)
    {
        var d = world - _eye;
        return Vector3.Create(d.Dot(_r) / _viewStretch.X, d.Dot(_u) / _viewStretch.Y, d.Dot(_f) / _viewStretch.Z);
    }

    Vector3 _axisToView(Matrix4 frame, Vector3 v)
    {
        var w = Vector3.Create(
            frame[0L] * v.X + frame[4L] * v.Y + frame[8L] * v.Z,
            frame[1L] * v.X + frame[5L] * v.Y + frame[9L] * v.Z,
            frame[2L] * v.X + frame[6L] * v.Y + frame[10L] * v.Z);
        return Vector3.Create(w.Dot(_r), w.Dot(_u), w.Dot(_f)).Normalized();
    }

    /// <summary>Pone un hueso de [a] a [b] (la malla mide 1 hacia −Z).</summary>
    static void _bone(Node n, Vector3 a, Vector3 b, Vector3 up, double size)
    {
        var way = a - b;
        double length = way.Length;
        if (length < 1e-6)
        {
            return;
        }
        n.Position = a;
        n.Rotation = _fromYZ(up, way / length);
        n.Scale = Vector3.Create(HandScale * TravelerBody.Scale * size, HandScale * TravelerBody.Scale * size, length);
    }

    public HandView(Node parent)
    {
        var skin = _material(_skinColor, 0.85);
        // Los dedos un poco más oscuros: se lee la mano cerrada (no un bulto).
        var fingers = _material(_fingerColor, 0.85);
        const double s = 1.8;
        Node part(Geometry g, Material m)
        {
            var o17_ = new Node(mesh: new Mesh(g, m));
            o17_.ShadowCastingMode = ShadowCastingMode.Off;
            o17_.Layers = RenderLayers.Clouds;
            return o17_;
        }
        // Las manos con su luz horneada (§18.24): puño con dedos que cierran
        // el agarre, pulgar, brazal de cuero y un antebrazo corto y fino.
        MeshGeometry baked(MeshArrays m)
        {
            return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
        }
        var fistGeo = baked(HandMesh.Fist(_v3(_skinColor), _v3(_fingerColor)));
        var thumbGeo = baked(HandMesh.Thumb(_v3(_skinColor)));
        var armGeo = baked(HandMesh.Forearm(_v3(_leatherColor), _v3(_strapColor), _v3(_sleeveColor)));
        // La izquierda con la manga larga: con el arco tensado llega del borde
        // de abajo a la izquierda hasta la empuñadura, cerca del centro
        // (§18.26); con lo demás la manga extra queda fuera de cuadro.
        var longArmGeo = baked(HandMesh.Forearm(_v3(_leatherColor), _v3(_strapColor), _v3(_sleeveColor), length: BowSleeve));
        var lowerGeo = baked(HandMesh.LowerArm(_v3(_leatherColor), _v3(_strapColor), _v3(_sleeveColor)));
        var upperGeo = baked(HandMesh.UpperArm(_v3(_sleeveColor)));
        for (long i = 0; i < 2; i++)
        {
            var arm = new Node(name: (i == 0) ? "mano-der" : "mano-izq");
            arm.Visible = false;
            arm.Scale = Vector3.All(HandScale);
            var thumb = part(thumbGeo, _baked);
            thumb.Position = Vector3.Create((-0.0105) * s, 0.002 * s, 0.006 * s);
            thumb.Scale = Vector3.All(s);
            _thumbs.Add(thumb);
            // Los dedos se cierran alrededor del eje Y del brazo, por donde pasa
            // el mango (§18.25): el mango sale por arriba y por abajo del puño.
            var fist = new Node(name: "puño");
            fist.Rotation = FistTurn((i == 0) ? 1.0 : -1.0);
            fist.Add(D.Also(part(fistGeo, _baked), o18_ => { o18_.Scale = Vector3.All(s); }));
            fist.Add(thumb);
            _fists.Add(fist);
            arm.Add(D.Also(part((i == 0) ? armGeo : longArmGeo, _baked), o19_ =>
            {
                o19_.Scale = Vector3.All(s);
                _sleeves.Add(o19_);
            }));
            _lower.Add(part(lowerGeo, _baked));
            _upper.Add(part(upperGeo, _baked));
            _view.Add(_lower[i]);
            _view.Add(_upper[i]);
            arm.Add(fist);
            var item = new Node(name: "objeto");
            arm.Add(item);
            if (i == 1)
            {
                arm.Add(_buildBow(part));
                arm.Add(_buildOpenHand(part, skin, fingers));
            }
            _arms.Add(arm);
            _items.Add(item);
            _view.Add(arm);
        }
        // Lo de la derecha, más grande y grueso que en la mano del cuerpo
        // (`combate.md` §18.23).
        _items[0].Scale = ViewItemScale;
        parent.Add(_view);
    }

    /// <summary>Cuánto está encogida la vista hacia los ojos (1: nada), §18.27.</summary>
    public double Tuck
    {
        get => _tuck;
    }

    /// <summary>
    /// Encoge la vista hacia los ojos lo justo para que nada de las manos
    /// quede dentro de algo sólido ([solid]: suelo, paredes, piedras), §18.27.
    /// En pantalla se ve igual (cada punto sigue en su rayo); solo queda más
    /// cerca que el mundo. Se llama después de [update]. Devuelve el factor.
    /// </summary>
    public double TuckAway(System.Func<Vector3, bool> solid, System.Func<Vector3, double> ground = null)
    {
        _tuck = 1.0;
        if (_shown < 0.002)
        {
            return 1.0;
        }
        var pts = _tuckPoints;
        pts.Clear();
        var m = new Matrix4(default(Matrix4.CtorZero));
        void add(Vector3 local)
        {
            // De la vista (sin encoger) al mundo.
            var c = Vector3.Create(local.X * _stretch, local.Y * _stretch, local.Z);
            c.ApplyQuaternion(_camRot);
            c.Add(_eye);
            pts.Add(c);
        }
        for (long i = 0; i < 2; i++)
        {
            var arm = _arms[i];
            if (!arm.Visible)
            {
                continue;
            }
            add(arm.Position);
            var item = _items[i];
            if (item.Visible && item.Children.IsNotEmpty)
            {
                m.SetFrom(arm.LocalTransform);
                m.Multiply(item.LocalTransform);
                foreach (var q in _itemSamples)
                {
                    add(m.Transformed3(q));
                }
            }
        }
        if (_bowRig.Visible)
        {
            foreach (var t in _bowTips)
            {
                add(t);
            }
        }
        if (pts.IsEmpty)
        {
            return 1.0;
        }
        _tuck = ViewTuck.Solve(_eye, pts, solid, ground: ground);
        if (_tuck < 1L)
        {
            _viewStretch.SetValues(_stretch * _tuck, _stretch * _tuck, _tuck);
            _view.MutateLocalTransform(_setView);
        }
        return _tuck;
    }

    public void _poseView(Matrix4 m)
    {
        m.SetFromTranslationRotationScale(_eye, _camRot, _viewStretch);
    }

    /// <summary>
    /// Cuánto se estiran x e y de la vista con el campo de visión [fovY]
    /// del mundo para verse como con [viewFov].
    /// </summary>
    public static double ViewStretch(double fovY)
    {
        return System.Math.Tan(fovY / 2L) / System.Math.Tan(ViewFov / 2L);
    }

    public Node _buildOpenHand(System.Func<Geometry, Material, Node> part, Material skin, Material fingers)
    {
        const double s = 1.8;
        _openHand.Add(part(new CuboidGeometry(Vector3.Create(0.02, 0.006, 0.02) * s), skin));
        for (long k = 0; k < 4; k++)
        {
            double x = ((-0.0072) + k * 0.0048) * s;
            double len = (((k == 0) || (k == 3)) ? 0.012 : 0.015) * s;
            _openHand.Add(D.Also(part(new CapsuleGeometry(radius: 0.0021 * s, height: len, radialSegments: 5L, capRings: 1L), D.IsEven(k) ? skin : fingers), o20_ =>
            {
                o20_.Position = Vector3.Create(x * 1.1, 0.0018 * s, 0.01 * s + (len / 2L));
                o20_.Rotation = Quaternion.AxisAngle(_y, (k - 1.5) * 0.12) * Quaternion.AxisAngle(_x, (System.Math.PI / 2L) - 0.25);
            }));
        }
        _openHand.Add(D.Also(part(new CapsuleGeometry(radius: 0.0025 * s, height: 0.01 * s, radialSegments: 5L, capRings: 1L), skin), o21_ =>
        {
            o21_.Position = Vector3.Create(0.0125 * s, 0.001 * s, 0.002 * s);
            o21_.Rotation = Quaternion.AxisAngle(_y, 0.7) * Quaternion.AxisAngle(_x, (System.Math.PI / 2L) - 0.2);
        }));
        return _openHand;
    }

    public Node _buildBow(System.Func<Geometry, Material, Node> part)
    {
        const double s = 1.8;
        // Colores en lineal (lo que espera el motor; en sRGB salían lavados).
        // Sin luz del mundo (§18.24): colores claros que se leen.
        var wood = _material(Vector4.Create(0.66, 0.4, 0.17, 1.0), 0.6);
        var horn = _material(Vector4.Create(0.3, 0.17, 0.08, 1.0), 0.5);
        var grip = _material(Vector4.Create(0.36, 0.2, 0.1, 1.0), 0.9);
        var @string = _material(Vector4.Create(0.92, 0.88, 0.74, 1.0), 0.9);
        var shaft = _material(Vector4.Create(0.86, 0.68, 0.42, 1.0), 0.8);
        var tip = _material(Vector4.Create(0.72, 0.74, 0.78, 1.0), 0.45);
        var feather = _material(Vector4.Create(0.85, 0.12, 0.06, 1.0), 0.9);
        var featherB = _material(Vector4.Create(0.95, 0.93, 0.88, 1.0), 0.9);
        Node seg(double r0, double r1, Material m)
        {
            var n = new Node(name: "tramo");
            n.Add(part(new CylinderGeometry(bottomRadius: r0 * s, topRadius: r1 * s, height: 1.0, radialSegments: 6L), m));
            _bowRig.Add(n);
            return n;
        }
        // El agarre forrado (cuero oscuro) a lo largo del eje del arco.
        _bowGrip = seg(0.0036, 0.0036, grip);
        for (long side = 0; side < 2; side++)
        {
            for (long k = 0; k < BowSegments; k++)
            {
                double r0 = _limbRadius[k];
                double r1 = (k + 1 < BowSegments) ? _limbRadius[k + 1] : _limbRadius[k] * 0.8;
                // La última, la punta recurva, oscura (2 tonos).
                _bowLimbs.Add(seg(r0, r1, (k == (BowSegments - 1)) ? horn : wood));
            }
        }
        // Cuerda de ~1,5 px a 0,4 u (cruda, no blanca).
        for (long k = 0; k < 2; k++)
        {
            _bowString.Add(seg(0.0006, 0.0006, @string));
        }
        // Gruesa y clara, con plumas roja y blanca (§18.24).
        _arrow = seg(0.0026, 0.0026, shaft);
        _arrowTip = tip;
        _arrowFeather = feather;
        // La punta y las plumas, en el espacio de la flecha (y de −0,5 a 0,5
        // a lo largo; las escala [_segment] con el largo, así que el alto va
        // dividido por él): punta de ~0,02 u en rombo y plumas de ~0,05 u.
        const double headLen = 0.04;
        const double featherLen = 0.1;
        var o22_ = _arrow;
        o22_.Add(D.Also(part(new CuboidGeometry(Vector3.Create(0.009, headLen, 0.009) * s), tip), o23_ =>
        {
            o23_.Position = Vector3.Create(0.0, 0.5 - ((headLen * s) / 2L), 0.0);
            o23_.Rotation = Quaternion.AxisAngle(_y, System.Math.PI / 4L);
        }));
        o22_.Add(D.Also(part(new CuboidGeometry(Vector3.Create(0.0008, featherLen, 0.012) * s), feather), o24_ => { o24_.Position = Vector3.Create(0.0, (-0.5) + ((featherLen * s) / 2L) + 0.03, 0.0); }));
        o22_.Add(D.Also(part(new CuboidGeometry(Vector3.Create(0.012, featherLen, 0.0008) * s), featherB), o25_ => { o25_.Position = Vector3.Create(0.0, (-0.5) + ((featherLen * s) / 2L) + 0.03, 0.0); }));
        return _bowRig;
    }

    /// <summary>Pone el tramo [n] (un cilindro de alto 1 a lo largo de Y) de [a] a [b].</summary>
    public static void _segment(Node n, Vector3 a, Vector3 b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double dz = b.Z - a.Z;
        double len = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (len < 1e-6)
        {
            n.Visible = false;
            return;
        }
        n.Visible = true;
        double ux = dx / len;
        double uy = dy / len;
        double uz = dz / len;
        // De +Y a la dirección: eje Y×u, w = 1 + u·Y.
        var q = Quaternion.Create(uz, 0.0, -ux, 1L + uy);
        if (q.Length2 < 1e-9)
        {
            q.SetValues(1.0, 0.0, 0.0, 0.0);
        }
        q.Normalize();
        var o26_ = n;
        o26_.Position = Vector3.Create((a.X + b.X) / 2L, (a.Y + b.Y) / 2L, (a.Z + b.Z) / 2L);
        o26_.Rotation = q;
        o26_.Scale = Vector3.Create(1.0, len, 1.0);
    }

    /// <summary>
    /// Una pala del arco ([side] 1 arriba, −1 abajo) con la tensión [d]:
    /// [bowSegments] + 1 puntos de la empuñadura a la punta, en el marco de
    /// armado y desde su puño.
    /// </summary>
    public static DartList<Vector3> _limb(double side, double d, double size = 1.0)
    {
        double bend = BowBend + BowFlex * d;
        double recurve = BowRecurve * (1L - 0.5 * d);
        double tipY = BowHalfView * size * (1L - 0.05 * d);
        return D.Build(new DartList<Vector3>(), l27_ =>
        {
            for (long kLoop = 0; kLoop <= BowSegments; kLoop++)
            {
                long k = kLoop;
                l27_.Add(((System.Func<Vector3>)(() =>
                {
                    double u = (double)k / BowSegments;
                    double r = D.Clamp((double)((u - 0.72) / 0.28), 0.0, 1.0);
                    return (_bowUp * (side * (BowGripHalf + (tipY - BowGripHalf) * u))) + (_bowCurve * (bend * u * u - recurve * r * r));
                }))());
            }
        });
    }

    /// <summary>
    /// Dónde va cada cosa del arco con la tensión [d] (0–1), el tirón de
    /// soltar [release] (1 → 0), si quedan flechas ([loaded]) y cuánto
    /// está alzado ([raise], 0 en reposo – 1 alzado; por omisión alzado si
    /// tensa o acaba de soltar):
    /// - en reposo la cuerda va **recta** y no hay flecha; la derecha,
    ///   fuera de cuadro;
    /// - al tensar, el primer [bowNockPart] la derecha trae la flecha a la
    ///   cuerda; luego la tira hasta [bowAnchor] (rápido al principio, lento
    ///   al final) y las palas se doblan;
    /// - al soltar la mano sigue atrás y baja; la cuerda vuelve y vibra.
    /// </summary>
    public static global::Worldloom.Features.Player.Presentation.BowLayout BowLayout(double d, double release = 0.0, bool loaded = true, double? raise = default, double size = 1.0)
    {
        d = D.Clamp((double)d, 0.0, 1.0);
        release = (d > 0L) ? 0.0 : D.Clamp((double)release, 0.0, 1.0);
        raise = D.Clamp((double)(raise ?? ((d > 0L || release > 0L) ? 1.0 : 0.0)), 0.0, 1.0);
        double pull = (loaded && d > BowNockPart) ? (d - BowNockPart) / (1L - BowNockPart) : 0.0;
        double ease(double k)
        {
            return k * k * (3L - 2L * k);
        }
        // El marco de ahora: del reposo al tensado.
        double e = ease(raise.Value);
        var at = BowRestFist + ((BowFist - BowRestFist) * e);
        var turn = Quaternion.Copy(_restTurn);
        _slerp(turn, _drawTurn, e);
        Vector3 frame(Vector3 local)
        {
            var o28_ = local.Clone();
            o28_.ApplyQuaternion(turn);
            o28_.Add(at);
            return o28_;
        }
        // Un punto puesto en la cámara para el arco tensado, movido con él.
        var back = _drawTurn.Conjugated();
        Vector3 drawn(Vector3 p)
        {
            return frame(D.Also((p - BowFist), o29_ => { o29_.ApplyQuaternion(back); }));
        }
        var up = D.Build(new DartList<Vector3>(), l30_ =>
        {
            foreach (var p in _limb(1.0, pull, size))
            {
                l30_.Add(frame(p));
            }
        });
        var down = D.Build(new DartList<Vector3>(), l31_ =>
        {
            foreach (var p in _limb(-1.0, pull, size))
            {
                l31_.Add(frame(p));
            }
        });
        var restNock = (((Vector3)(object)up.Last) + ((Vector3)(object)down.Last));
        restNock.Scale(0.5);
        var hand = BowIdleHand.Clone();
        bool onString = false;
        if (release > 0L)
        {
            // El primer 25 %: de la mejilla a [bowFollow]; luego baja.
            double t = 1L - release;
            hand = (t < 0.25) ? drawn(BowAnchor + ((BowFollow - BowAnchor) * ease(t / 0.25))) : drawn(BowFollow) + ((BowIdleHand - drawn(BowFollow)) * ease((t - 0.25) / 0.75));
        }
        else if (loaded && d > 0L)
        {
            if (d < BowNockPart)
            {
                // Trae la flecha desde abajo hasta la cuerda.
                hand = BowIdleHand + ((drawn(_pullStart) - BowIdleHand) * ease(d / BowNockPart));
            }
            else
            {
                // Tira por la línea de la flecha: siempre pasa por la empuñadura.
                double k = 1L - (1L - pull) * (1L - pull);
                hand = drawn(_pullStart + ((BowAnchor - _pullStart) * k));
                onString = true;
            }
        }
        // La flecha se ve desde que la mano llega cerca de la cuerda.
        bool withArrow = loaded && d > BowNockPart * 0.5 && release <= 0L;
        // La cuerda suelta vibra un instante (3 vaivenes que se apagan).
        double shake = 0.006 * release * System.Math.Sin(release * System.Math.PI * 6L);
        Vector3 nock = onString ? hand.Clone() : (restNock + ((D.Also(Vector3.Create(0.0, 0.0, -1.0), o32_ => { o32_.ApplyQuaternion(turn); })) * shake));
        var dir = _arrowDir.Clone();
        dir.ApplyQuaternion(turn * back);
        return new global::Worldloom.Features.Player.Presentation.BowLayout(fist: at.Clone(), hand: hand, limbUp: up, limbDown: down, nock: nock, arrowTail: withArrow ? (Vector3)(hand.Clone()) : (Vector3)(null), arrowTip: withArrow ? (Vector3)(hand + (dir * ArrowLength)) : (Vector3)(null));
    }

    /// <summary>
    /// La vista del arco con otro campo de visión [fovY] (`combate.md`
    /// §18.9): cada punto se acerca a la cámara en `tan(25°)/tan(fov/2)`
    /// sin moverse de lado, así se proyecta igual que con 50°. Lo que
    /// quedaría más cerca que [minDepth] (el plano cercano corta) se aleja
    /// sobre su mismo rayo.
    /// </summary>
    public static global::Worldloom.Features.Player.Presentation.BowLayout BowForFov(global::Worldloom.Features.Player.Presentation.BowLayout l, double fovY)
    {
        double c = System.Math.Tan(DesignFov / 2L) / System.Math.Tan(fovY / 2L);
        Vector3 f(Vector3 p)
        {
            var q = Vector3.Create(p.X, p.Y, p.Z * c);
            if (q.Z < MinDepth)
            {
                q.Scale(MinDepth / q.Z);
            }
            return q;
        }
        return new global::Worldloom.Features.Player.Presentation.BowLayout(fist: f(l.Fist), hand: f(l.Hand), limbUp: D.Build(new DartList<Vector3>(), l33_ =>
        {
            foreach (var p in l.LimbUp)
            {
                l33_.Add(f(p));
            }
        }), limbDown: D.Build(new DartList<Vector3>(), l34_ =>
        {
            foreach (var p in l.LimbDown)
            {
                l34_.Add(f(p));
            }
        }), nock: f(l.Nock), arrowTail: (l.ArrowTail is null) ? (Vector3)(null) : (Vector3)(f(l.ArrowTail)), arrowTip: (l.ArrowTip is null) ? (Vector3)(null) : (Vector3)(f(l.ArrowTip)));
    }

    /// <summary>
    /// Arma el arco de [l] en los ejes del arco (los de la cámara, desde el
    /// puño y a la escala del brazo).
    /// </summary>
    public void _poseBow(global::Worldloom.Features.Player.Presentation.BowLayout l)
    {
        Vector3 rig(Vector3 p)
        {
            var o35_ = (p - l.Fist);
            o35_.Scale(1L / HandScale);
            return o35_;
        }
        for (long k = 0; k < BowSegments; k++)
        {
            _segment(_bowLimbs[k], rig(l.LimbUp[k]), rig(l.LimbUp[k + 1]));
            _segment(_bowLimbs[BowSegments + k], rig(l.LimbDown[k]), rig(l.LimbDown[k + 1]));
        }
        _segment(_bowGrip, rig(((Vector3)(object)l.LimbDown.First)), rig(((Vector3)(object)l.LimbUp.First)));
        _segment(_bowString[0], rig(l.TipUp), rig(l.Nock));
        _segment(_bowString[1], rig(l.TipDown), rig(l.Nock));
        if (l.ArrowTail is var s36_ && s36_ is { } t37_ && t37_ is var tail)
        {
            _segment(_arrow, rig(tail), rig(l.ArrowTip));
        }
        else
        {
            _arrow.Visible = false;
        }
    }

    /// <summary>
    /// Dónde va cada cosa de la derecha sin vaivén, con la pose del arma
    /// [w] (ejes de la cámara): el puño, el giro del antebrazo (con la
    /// manga en su cono, §18.7) y el del objeto dentro del puño.
    /// Con [tool], la guardia de las herramientas de trabajo (§18.29).
    /// </summary>
    public static (Quaternion Arm, Vector3 At, Quaternion Item) RightPlace(WeaponPose w, bool tool = false)
    {
        var arm = WeaponArm(w, tool: tool);
        var @fixed = SleeveFix(arm) * arm;
        return (Arm: @fixed, At: Vector3.Create(HoldX + w.X * Depth, HoldY + w.Y * Depth, HoldZ + w.Z * Depth), Item: @fixed.Conjugated() * arm * (tool ? _toolInFist : _itemInFist));
    }

    public static Vector3 _v3(Vector4 c)
    {
        return Vector3.Create(c.X, c.Y, c.Z);
    }

    /// <summary>
    /// El nombre del nodo de vista de una herramienta que cambia de material:
    /// «pico-vista:pico_cobre». La pose va por la clase; el color, por el objeto.
    /// </summary>
    public static string ViewName(string kind, string id) => $"{kind}:{id}";
    static string KindOf(string name) => name is null || name.IndexOf(':') < 0 ? name : name[..name.IndexOf(':')];
    static string ItemOf(string name) => name.IndexOf(':') < 0 ? null : name[(name.IndexOf(':') + 1)..];

    /// <summary>
    /// La malla de lo que se lleva, por el nombre del nodo de vista (para
    /// hornearle la luz; null si no se conoce y queda con sus colores).
    /// </summary>
    public static MeshArrays BakeSource(string name)
    {
        return ((MeshArrays)(name switch
        {
            var a_ when KindOf(a_) == "hacha-vista" => ResourceMeshes.Axe(ItemOf(a_)),
            "antorcha-vista" => ResourceMeshes.Torch(),
            var e_ when KindOf(e_) == "escudo-vista" => Combat.Data.ForgedMesh.Shield(ForgedBlade.ShieldOf(ItemOf(e_))),
            var p_ when KindOf(p_) == "pico-vista" => DigMeshes.Pick(ItemOf(p_)),
            var c38_ when DartString.StartsWith(name, "vista-") => ResourceMeshes.Held(DartString.Substring(name, 6L)),
            _ => null,
        }));
    }

    /// <summary>
    /// Pasa [n] y sus hijos a la luz propia de la vista: cada parte con
    /// material iluminado se dibuja con [_baked] (sus colores por vértice).
    /// </summary>
    public void _adopt(Node n, long hand)
    {
        if (!_adopted.Add(n))
        {
            return;
        }
        var mesh = n.Mesh;
        // Con su malla conocida: la luz clave horneada desde arriba a la
        // izquierda, con un lado en sombra (§18.26).
        var src = BakeSource(n.Name);
        if (src is not null)
        {
            Quaternion q = (hand == 0) ? ((System.Func<Quaternion>)(() =>
            {
                (Quaternion Arm, Vector3 At, Quaternion Item) r = RightPlace(WeaponPose.Rest, tool: ToolViews.Contains(KindOf(n.Name)));
                return r.Arm * r.Item;
            }))() : ((System.Func<Quaternion>)(() =>
            {
                (Quaternion Arm, Vector3 At, Quaternion Item) r = ShieldPlace(0.0, 0.0);
                return r.Arm * r.Item;
            }))();
            var local = Vector3.Copy(KeyLight);
            local.ApplyQuaternion(q.Conjugated());
            var m = HandMesh.Relit(src, local);
            n.Mesh = new Mesh(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false), _baked);
        }
        else if ((mesh is not null) && mesh.Primitives.Any((MeshPrimitive p) => p.Material is PhysicallyBasedMaterial))
        {
            n.Mesh = new Mesh(default(Mesh.CtorPrimitives), primitives: D.Build(new DartList<MeshPrimitive>(), l40_ =>
            {
                foreach (var p in mesh.Primitives)
                {
                    l40_.Add(new MeshPrimitive(p.Geometry, (p.Material is PhysicallyBasedMaterial) ? (Material)(_baked) : (Material)(p.Material)));
                }
            }));
        }
        foreach (var c in n.Children)
        {
            _adopt(c, hand);
        }
    }

    /// <summary>Un color sRGB #rrggbb pasado a lineal, por [tone].</summary>
    public static Vector4 _linear(long hex, double tone)
    {
        double c(long shift)
        {
            return D.Pow((double)((D.Shr(hex, shift)) & 0xff) / 255, 2.2) * tone;
        }
        return Vector4.Create(c(16L), c(8L), c(0L), 1.0);
    }

    /// <summary>Los colores de la piel y la manga (lineales), para los tests.</summary>
    public static DartList<Vector4> ArmColors
    {
        get => DartList<Vector4>.Of(new Vector4[] { _skinColor, _fingerColor, _sleeveColor, _cuffColor });
    }

    /// <summary>
    /// Un color liso de la vista, sin luz del mundo (§18.24). [rough] queda
    /// por compatibilidad de las llamadas.
    /// </summary>
    public UnlitMaterial _material(Vector4 color, double rough)
    {
        var m = new UnlitMaterial();
        m.VertexColorWeight = 0.0;
        m.BaseColorFactor = Vector4.Copy(color);
        _materials.Add((m, color));
        return m;
    }

    /// <summary>
    /// Empieza el gesto: agarra con la izquierda si va libre (sin
    /// antorcha), si no con la derecha.
    /// </summary>
    public void Grab()
    {
        _grabT = 0.0;
        _grabHand = (LeftItem is null) ? 1L : 0L;
    }

    /// <summary>La mano está a la vista (1.ª persona): [grabAt] vale.</summary>
    public bool Showing
    {
        get => _shown > 0.5;
    }

    /// <summary>
    /// Dónde está el puño [hand] (0 derecha, 1 izquierda) en el mundo; vale
    /// tras [update] con la 1.ª persona a la vista.
    /// </summary>
    public Vector3 FistAt(long hand)
    {
        return _arms[hand].GlobalTransform.GetTranslation();
    }

    /// <summary>Las manos de los hilos, encima de la pose de siempre.</summary>
    public void _threadHands(double dt, double hide)
    {
        double to(double now, bool on)
        {
            return now + ((on ? 1.0 : 0.0) - now) * (1L - System.Math.Exp((-11L) * dt));
        }
        _clothK = to(_clothK, ClothHeld);
        var pull = ThreadPull;
        _pullK = to(_pullK, pull is not null);
        if (pull is not null)
        {
            _pullDir.SetFrom(pull);
            _gripping = GripAt is not null;
        }
        if (GripAt is var s41_ && s41_ is { } t42_ && t42_ is var g)
        {
            _gripPos.SetFrom(g);
        }
        // Una dirección del mundo en los ejes de la vista.
        Vector3 view(Vector3 w)
        {
            return Vector3.Create(w.Dot(_r), w.Dot(_u), w.Dot(_f));
        }
        void pose(long i, Vector3 at, Vector3 fore, double k)
        {
            var arm = _arms[i];
            var low = at.Clone();
            low.Y = (-0.3) * Depth;
            Vector3 from = arm.Visible ? arm.Position.Clone() : low;
            var turn = _fromYZ(Vector3.Create((i == 0) ? -0.4 : 0.4, 0.3, -0.9), fore);
            Quaternion was = arm.Visible ? arm.Rotation.Clone() : turn;
            arm.Visible = true;
            arm.Position = from + ((at - from) * k);
            arm.Rotation = _slerpish(was, turn, k);
        }
        if (_pullK > 0.004)
        {
            double k = _pullK * _pullK * (3L - 2L * _pullK);
            var d = view(_pullDir);
            if (_gripping)
            {
                var at = view(_gripPos - _eye);
                // Las manos se dibujan con su propio campo de visión ([viewFov]):
                // se deshace para que el puño caiga sobre lo del mundo.
                at.X /= _stretch;
                at.Y /= _stretch;
                // Del hombro (abajo a la izquierda del ojo) al puño.
                var shoulder = view(_eye.Normalized() * (-0.12));
                shoulder.X -= 0.12;
                pose(1L, at * 1.12, at - shoulder, k);
            }
            // Casi al frente, inclinada hacia el ancla: siempre a la vista.
            var reach = Vector3.Create(d.X * 0.5 - 0.35, d.Y * 0.5 - 0.28, System.Math.Max(0.55, d.Z));
            reach.Normalize();
            if (!_gripping)
            {
                pose(1L, D.Also(reach * (0.27 * Depth), o43_ => { o43_.Y -= hide; }), Vector3.Create(d.X + 0.35, d.Y + 0.45, System.Math.Max(0.4, d.Z)), k);
            }
        }
        if (Swim.Amount > 0.004)
        {
            for (int i = 0; i < 2; i++)
            {
                var h = SwimHands.At(1 - i, Swim.Phase, Swim.Move, Swim.UnderMove, Swim.Under);
                double s = (i == 0) ? 1 : -1;
                pose(i, Vector3.Create(h.X * s, h.Y - hide, h.Z), Vector3.Create(h.ForeX * s, h.ForeY, h.ForeZ), Swim.Amount);
            }
        }
        if (_clothK > 0.004)
        {
            double k = _clothK * _clothK * (3L - 2L * _clothK);
            var up = _eye.Normalized();
            var fwd = BodyFwd - (up * BodyFwd.Dot(up));
            if (fwd.Length2 < 1e-6)
            {
                return;
            }
            fwd.Normalize();
            var side = up.Cross(fwd);
            for (long i = 0; i < 2; i++)
            {
                double s = (i == 0) ? 1.0 : -1.0;
                double sag = 0.004 * System.Math.Sin(_spellT * 3L + i * 1.3);
                var at = (fwd * 0.27) + (up * (0.15 + sag)) + (side * (0.215 * s));
                // El antebrazo sube hacia la tela, un poco hacia adentro.
                var fore = (up * 0.9) + (fwd * 0.55) - (side * (0.05 * s));
                pose(i, view(at) * Depth, view(fore), k);
            }
        }
    }

    public static Quaternion _slerpish(Quaternion a, Quaternion b, double t)
    {
        double s = (a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0L) ? -1.0 : 1.0;
        var o44_ = Quaternion.Create(a.X + (b.X * s - a.X) * t, a.Y + (b.Y * s - a.Y) * t, a.Z + (b.Z * s - a.Z) * t, a.W + (b.W * s - a.W) * t);
        o44_.Normalize();
        return o44_;
    }

    /// <summary>
    /// La derecha lleva algo colgado del asa (el balde): nivelado con el
    /// mundo, no fijo en el puño.
    /// </summary>
    public bool _hangs
    {
        get => _hanging(_shownRight);
    }

    public static bool _hanging(Node item)
    {
        var n = (item is { } t45_ ? t45_.Name : default(string));
        return (n is not null) && DartString.StartsWith(n, "vista-") && HangPose.Hangs(DartString.Substring(n, 6L));
    }

    /// <summary>La derecha lleva una herramienta de trabajo (no un arma).</summary>
    public bool _tool
    {
        get => ToolViews.Contains(KindOf(_shownRight?.Name));
    }

    /// <summary>
    /// Las poses de guardia de las herramientas, para los tests: (brazo,
    /// herramienta en el puño).
    /// </summary>
    public static (Quaternion, Quaternion) ToolGuard
    {
        get => (_toolArmGuard, _toolInFist);
    }

    /// <summary>La base ortonormal con [y] y [z] (z manda) como rotación.</summary>
    public static Quaternion _fromYZ(Vector3 y, Vector3 z)
    {
        var zz = z.Normalized();
        var yy = (y - (zz * y.Dot(zz)));
        yy.Normalize();
        var xx = yy.Cross(zz);
        xx.Normalize();
        var o47_ = Quaternion.FromRotation(Matrix3.Columns(xx, yy, zz));
        o47_.Normalize();
        return o47_;
    }

    /// <summary>La base ortonormal con [x] e [y] (y manda) como rotación.</summary>
    public static Quaternion _fromXY(Vector3 x, Vector3 y)
    {
        var yy = y.Normalized();
        var xx = (x - (yy * x.Dot(yy)));
        xx.Normalize();
        var zz = xx.Cross(yy);
        zz.Normalize();
        var o48_ = Quaternion.FromRotation(Matrix3.Columns(xx, yy, zz));
        o48_.Normalize();
        return o48_;
    }

    /// <summary>
    /// El pulgar del lado de adentro: [side] 1 con la pose de la derecha,
    /// −1 en espejo.
    /// </summary>
    public void _thumbInside(long hand, double side)
    {
        var t = _thumbs[hand];
        double x = (-side) * 0.0105 * TravelerBody.Scale;
        if (t.Position.X != x)
        {
            t.Position = Vector3.Create(x, t.Position.Y, t.Position.Z);
            // El pulgar cruza hacia el centro del puño: del otro lado, girado.
            t.Rotation = (side > 0L) ? Quaternion.Identity() : Quaternion.AxisAngle(_z, System.Math.PI);
        }
    }

    /// <summary>
    /// Las poses de guardia, para los tests: (brazo, herramienta en el puño,
    /// antorcha en el puño).
    /// </summary>
    public static (Quaternion, Quaternion, Quaternion) GuardPoses
    {
        get => (_armGuard, _itemInFist, _torchInFist);
    }

    /// <summary>Las poses del tajo y del golpe de arriba abajo (brazo), para tests.</summary>
    public static (Quaternion, Quaternion) StrikePoses
    {
        get => (_armStrike, _armStrikeDown);
    }

    /// <summary>
    /// El brazo derecho con la pose del arma [w] (sin el giro de la vista):
    /// de la guardia al tajo según [WeaponPose.extend] y luego girado
    /// (giro + a la izquierda, cabeceo + abajo, alabeo + a la izquierda).
    /// </summary>
    public static Quaternion WeaponArm(WeaponPose w, bool tool = false)
    {
        var q = Quaternion.Copy(tool ? _toolArmGuard : _armGuard);
        _slerp(q, tool ? _toolStrike : _armStrike, D.Clamp((double)w.Extend, 0.0, 1.0));
        return Quaternion.AxisAngle(_y, -w.Yaw) * Quaternion.AxisAngle(_x, w.Pitch) * Quaternion.AxisAngle(_z, w.Roll) * q;
    }

    /// <summary>
    /// El brazo derecho en el golpe de trabajo (sin la manga corregida):
    /// de la guardia al golpe según [raise], girado por el barrido [yaw] y,
    /// de arriba abajo, cabeceado por [pitch].
    /// </summary>
    public static Quaternion SwingArm(double raise, double pitch, double yaw, bool overhead = false, bool tool = false)
    {
        var q = Quaternion.Copy(tool ? _toolGuardBase : _guardBase);
        _slerp(q, overhead ? (tool ? _toolStrikeDown : _armStrikeDown) : (tool ? _toolStrike : _armStrike), raise);
        var turn = Quaternion.AxisAngle(_y, yaw);
        return overhead ? turn * Quaternion.AxisAngle(_x, -pitch) * q : turn * q;
    }

    /// <summary>
    /// El cabeceo y el giro del golpe con la pose [p]: de lado o, con
    /// [overhead], de arriba abajo.
    /// </summary>
    public static (double, double) _chopTurn(ChopPose p, bool overhead)
    {
        return overhead ? ((p.Sweep - ChopSwing.Guard) * 0.9, ChopSwing.Guard * 0.8) : (0.0, p.Sweep * 0.8);
    }

    /// <summary>El puño derecho en el golpe, sin vaivén (ejes de la cámara).</summary>
    public static Vector3 _chopFist(ChopPose p, bool overhead)
    {
        const double reach = 0.18900000000000003;
        const double g = 0.2;
        var (pitch, yaw) = _chopTurn(p, overhead);
        double cp = System.Math.Cos(pitch);
        return Vector3.Create(HoldX + (System.Math.Sin(yaw) * cp - System.Math.Sin(g)) * reach, HoldY + 0.04 * p.Raise + System.Math.Sin(pitch) * reach, HoldZ + (System.Math.Cos(yaw) * cp - System.Math.Cos(g)) * reach);
    }

    /// <summary>
    /// Dónde está el filo del hacha que se ve con la pose [p] (ejes de la
    /// cámara: derecha, arriba, adelante; `recursos.md` §5.18). [shift]: lo
    /// que se guía la mano hacia el blanco; [stretch]: [viewStretch]. La
    /// misma cuenta que dibuja [update]: con esto pega el tajo.
    /// </summary>
    public static (Vector3, Vector3) AxeEdge(ChopPose p, Vector3 shift = null, double stretch = 1.0, bool overhead = false)
    {
        var fist = _chopFist(p, overhead);
        var (pitch, yaw) = _chopTurn(p, overhead);
        if (shift is not null)
        {
            fist.AddScaled(shift, p.Raise);
        }
        var q = SwingArm(p.Raise, pitch, yaw, overhead: overhead, tool: true) * _toolInFist;
        Vector3 at(Vector3 v)
        {
            var e = Vector3.Create(v.X * ViewItemScale.X, v.Y * ViewItemScale.Y, v.Z * ViewItemScale.Z);
            e.Scale(TravelerBody.Scale * HandScale);
            e.ApplyQuaternion(q);
            e.Add(fist);
            return Vector3.Create(e.X * stretch, e.Y * stretch, e.Z);
        }
        return (at(_filoTop), at(_filoBottom));
    }

    /// <summary>El filo dibujado ahora, leído de los nodos (en el mundo), para medir.</summary>
    public (Vector3, Vector3)? AxeEdgeWorld()
    {
        if (_shown < 0.5 || (KindOf(_shownRight?.Name) != "hacha-vista"))
        {
            return null;
        }
        var g = _shownRight.GlobalTransform;
        return (g.Transformed3(_filoTop.Clone()), g.Transformed3(_filoBottom.Clone()));
    }

    /// <summary>La herramienta de trabajo dentro del puño (para tests).</summary>
    public static Quaternion ToolInFist
    {
        get => _toolInFist;
    }

    /// <summary>
    /// La hoja que se ve ahora en el mundo (`combate.md` §18.16): del puño
    /// a la punta ([viewBlade] por el −Y del arma de la derecha). null si
    /// la mano no está a la vista (3.ª persona, montado).
    /// La punta de la flecha montada en el arco de la vista, en el mundo
    /// (`combate.md` §18.17): de ahí sale la que vuela. null si no se ve.
    /// </summary>
    public Vector3 ArrowTipWorld()
    {
        if (_shown < 0.5 || (!_bowRig.Visible) || (!_arrow.Visible))
        {
            return null;
        }
        return _arrow.GlobalTransform.Transformed3(Vector3.Create(0.0, 0.5, 0.0));
    }

    public (Vector3, Vector3)? BladeWorld()
    {
        if (_shown < 0.5 || (!_arms[0].Visible) || (!_items[0].Visible))
        {
            return null;
        }
        var g = _items[0].GlobalTransform;
        var grip = g.GetTranslation();
        var dir = Vector3.Create(-g[4L], -g[5L], -g[6L]);
        if (dir.Length2 < 1e-12)
        {
            return null;
        }
        dir.Normalize();
        return (grip, grip + (dir * ViewBlade));
    }

    /// <summary>
    /// La boca del balde colgado en la vista (mundo) y su radio (u), para
    /// el chorro (`water.md` §12.12); null si no cuelga nada a la vista.
    /// </summary>
    public (Vector3 At, double R)? HangMouthWorld()
    {
        if (_shown < 0.5 || (!_hangs) || (!_arms[0].Visible))
        {
            return null;
        }
        var slot = _items[0];
        if (slot.Children.IsEmpty)
        {
            return null;
        }
        var g = ((Node)(object)slot.Children.First).GlobalTransform;
        var at = g.Transformed3(Vector3.Create(0.0, -ResourceMeshes.BucketRim, 0.0));
        var rim = g.Transformed3(Vector3.Create(0.02, -ResourceMeshes.BucketRim, 0.0));
        return (At: at, R: rim.DistanceTo(at));
    }

    public static (Vector3, Vector3) BladeForBody(WeaponPose w)
    {
        return (Vector3.Create(D.Clamp((double)w.X, -BodyReach, BodyReach) * Depth, D.Clamp((double)w.Y, -BodyReach, BodyReach) * Depth, System.Math.Min(w.Z, BodyReachZ) * Depth), D.Also(Vector3.Create(0.0, -1.0, 0.0), o51_ => { o51_.ApplyQuaternion(WeaponArm(w) * _itemInFist); }));
    }

    public static (Vector3, Vector3) BladeInView(WeaponPose w)
    {
        var (hand, tip) = BladeInEye(w, ViewBlade);
        return (D.Also(hand, o52_ => { o52_.Normalize(); }), D.Also(tip, o53_ => { o53_.Normalize(); }));
    }

    /// <summary>
    /// La hoja de verdad (`golpes_reales.md` §3.1): el puño y la punta de un
    /// arma de [length] u, en u desde el ojo (ejes de la cámara).
    /// </summary>
    public static (Vector3, Vector3) BladeInEye(WeaponPose w, double length)
    {
        var hand = Vector3.Create(HoldX + w.X * Depth, HoldY + w.Y * Depth, HoldZ + w.Z * Depth);
        var dir = Vector3.Create(0.0, -1.0, 0.0);
        dir.ApplyQuaternion(WeaponArm(w) * _itemInFist);
        return (hand, hand + (dir * length));
    }

    /// <summary>
    /// Cuánto le falta al codo (la manga, −Z del brazo) para quedar en su
    /// cono (§18.7): a la derecha (x ≥ 0,2), abajo (y ≤ −0,25) y sin ir
    /// hacia adelante (z ≤ 0,2). ≥ 0: dentro; así la manga sale por abajo a
    /// la derecha y nunca cruza la vista ni el plano cercano.
    /// </summary>
    public static double SleeveMargin(Vector3 e)
    {
        return System.Math.Min(e.X - 0.2, System.Math.Min((-0.25) - e.Y, 0.2 - e.Z));
    }

    /// <summary>
    /// El giro mínimo que lleva el codo de [arm] a su cono (identidad si ya
    /// está). Se aplica al antebrazo (con la manga) y el arma recibe el
    /// inverso en el puño: la muñeca se dobla y la punta y el barrido del
    /// golpe no cambian.
    /// </summary>
    public static Quaternion SleeveFix(Quaternion arm)
    {
        var o54_ = _elbow;
        o54_.SetValues(0.0, 0.0, -1.0);
        o54_.ApplyQuaternion(arm);
        if (SleeveMargin(_elbow) >= 0L)
        {
            return Quaternion.Identity();
        }
        // El punto del cono más cercano: recortar y normalizar converge.
        _cone.SetFrom(_elbow);
        for (long i = 0; i < 32 && SleeveMargin(_cone) < 0L; i++)
        {
            var o55_ = _cone;
            o55_.X = System.Math.Max(_cone.X, 0.2 + 0.01);
            o55_.Y = System.Math.Min(_cone.Y, (-0.25) - 0.01);
            o55_.Z = System.Math.Min(_cone.Z, 0.2 - 0.01);
            o55_.Normalize();
        }
        // Medio ángulo (eje e×c, w = 1 + e·c): exacto también en giros chicos
        // (`Quaternion.fromTwoVectors` toma < 2° como cero).
        var c = _elbow.Cross(_cone);
        var o56_ = Quaternion.Create(c.X, c.Y, c.Z, 1L + _elbow.Dot(_cone));
        o56_.Normalize();
        return o56_;
    }

    /// <summary>La herramienta dentro del puño, para medir la punta en los tests.</summary>
    public static Quaternion ItemInFist
    {
        get => _itemInFist;
    }

    /// <summary>[q] en espejo (izquierda ↔ derecha de la vista).</summary>
    public static void _mirror(Quaternion q)
    {
        q.SetValues(q.X, -q.Y, -q.Z, q.W);
    }

    /// <summary>
    /// Avanza y ubica las manos. [cam]: transformación de la cámara;
    /// [firstPerson] 0–1; [gait] fase del paso del cuerpo; [walk], [run]
    /// 0–1; [swingT] tiempo del tajo (−1 sin tajo) y si pegó.
    /// </summary>
    public void Update(double dt, Matrix4 cam, double firstPerson, double gait = 0.0, double walk = 0.0, double run = 0.0, bool grounded = true, bool sliding = false, double swingT = -1.0, bool swingHit = false, double swingHitAt = 0.33, Vector3 chopShift = null, double fovY = 0.8726646259971648)
    {
        // Cámara: derecha, arriba, adelante (el motor mira por −Z de la
        // matriz de vista; el nodo de la cámara apunta con +Z, como
        // `CampController`).
        _f.SetValues(cam[8L], cam[9L], cam[10L]);
        _u.SetValues(cam[4L], cam[5L], cam[6L]);
        if (_f.Length2 < 1e-12 || _u.Length2 < 1e-12)
        {
            return;
        }
        _f.Normalize();
        _u.Normalize();
        // La derecha de la pantalla: el eje X del nodo de la cámara
        // (arriba × adelante en flutter_scene). Antes se usaba adelante ×
        // arriba, que es la izquierda: la mano salía del lado contrario.
        _u.CrossInto(_f, _r);
        _r.Normalize();
        // Giro de la vista para la inercia.
        double yawRate = 0.0;
        double pitchRate = 0.0;
        if (_hasPrev && dt > 0L)
        {
            // Girar a la derecha: positivo (la mano se queda a la izquierda).
            yawRate = (-_prevF.Dot(_r)) / dt;
            pitchRate = (-_prevF.Dot(_u)) / dt;
        }
        // Subir o caer (u/s): el planeta está centrado en el origen, así que
        // es cuánto cambió la distancia del ojo al centro.
        double radius = System.Math.Sqrt(cam[12L] * cam[12L] + cam[13L] * cam[13L] + cam[14L] * cam[14L]);
        double climb = (_hasPrev && dt > 0L) ? (radius - _prevRadius) / dt : 0.0;
        _prevRadius = radius;
        // Montado, el trote sube y baja la vista a cada paso: no es caer (§3.4).
        if (Seated)
        {
            climb = 0.0;
            pitchRate = 0.0;
        }
        _prevF.SetFrom(_f);
        _hasPrev = true;
        _spellT += dt;
        if (_castT >= 0L)
        {
            _castT += dt;
            if (_castT >= SpellLook.FlashTime)
            {
                _castT = -1.0;
            }
        }
        if (_grabT >= 0L)
        {
            _grabT += dt;
            if (_grabT >= GrabGesture.Duration)
            {
                _grabT = -1.0;
            }
        }
        double grabReach = GrabGesture.Reach(_grabT);
        double grabClose = GrabGesture.Close(_grabT);
        // Cambio de lo que llevas: baja, cambia y sube.
        if ((!D.Identical(RightItem, _shownRight)) && (!Sway.Swapping))
        {
            // El balde vacío y lleno son el mismo: cambia sin bajar la mano,
            // así se ve inclinarse al echar (§18.28).
            if (_hanging(RightItem) && _hanging(_shownRight))
            {
                _setItem(0L, RightItem);
                _shownRight = RightItem;
            }
            else
            {
                Sway.StartSwap();
            }
        }
        bool swapNow = Sway.Step(dt, gait: gait, walk: walk, run: run, grounded: grounded, sliding: sliding, yawRate: yawRate, pitchRate: pitchRate, climb: climb);
        if (swapNow || (_shown < 0.01 && (!D.Identical(RightItem, _shownRight))))
        {
            _setItem(0L, RightItem);
            _shownRight = RightItem;
        }
        if (!D.Identical(LeftItem, _shownLeft))
        {
            _setItem(1L, LeftItem);
            _shownLeft = LeftItem;
        }
        _shown += (((firstPerson > 0.5) ? 1.0 : 0.0) - _shown) * (1L - System.Math.Exp((-14L) * dt));
        if (_shown < 0.002)
        {
            foreach (var a in _arms)
            {
                if (a.Visible)
                {
                    a.Visible = false;
                }
            }
            for (long i = 0; i < 2; i++)
            {
                _lower[i].Visible = _upper[i].Visible = false;
            }
            return;
        }
        // Rotación de la cámara (columnas: derecha, arriba, adelante).
        _m3.SetValues(_r.X, _r.Y, _r.Z, _u.X, _u.Y, _u.Z, _f.X, _f.Y, _f.Z);
        _camRot.SetFromRotation(_m3);
        var eye = _eye;
        eye.SetValues(cam[12L], cam[13L], cam[14L]);
        (_view.EyeAt ??= new Vector3(default(Vector3.CtorZero))).SetFrom(eye);
        if (ShotShift != 0)
        {
            // En el tajo, más: que el golpe no salga por el borde.
            double chop = (swingT < 0L) ? 0.0 : System.Math.Sin(System.Math.PI * System.Math.Min((double)1L, swingT / ChopSwing.Duration));
            eye.AddScaled(_r, (-(ShotShift + 0.3 * chop)) * HoldZ);
        }
        double k = _stretch = ViewStretch(fovY);
        // Se posa a tamaño completo; [tuckAway] la encoge después (§18.27).
        _tuck = 1.0;
        _viewStretch.SetValues(k, k, 1.0);
        _view.MutateLocalTransform(_setView);
        double hide = (1L - _shown) * 0.12 * Depth;
        if (Light != _shownLight)
        {
            _shownLight = Light;
            double k2 = D.Clamp((double)Light, 0.0, 1.0);
            double g = k2 * ViewGain;
            foreach (var it57_ in _materials)
            {
                var m = it57_.Item1;
                var c = it57_.Item2;
                m.BaseColorFactor.SetValues(c.X * g, c.Y * g, c.Z * g, 1.0);
            }
            _baked.BaseColorFactor.SetValues(g, g, g, 1.0);
        }
        // Derecha: con el tajo, gira alrededor del hombro.
        var right = _arms[0];
        bool grabRight = _grabT >= 0L && (_grabHand == 0);
        right.Visible = (_shownRight is not null) || RightBare || grabRight;
        if (right.Visible)
        {
            ChopSwing.Pose(swingT, swingHit, _chop, hitAt: swingHitAt);
            bool active = swingT >= 0L;
            double sweep = active ? _chop.Sweep : ChopSwing.Guard;
            double raise = active ? _chop.Raise : 0.0;
            // De arriba abajo: el barrido se vuelve cabeceo (la carga, arriba).
            double pitch = Overhead ? (sweep - ChopSwing.Guard) * 0.9 : 0.0;
            // En el tajo guiado (§5.18) el vaivén se apaga: el filo va adonde
            // dice [axeEdge].
            double calm = (active && (chopShift is not null)) ? 1L - raise : 1.0;
            double yaw = (Overhead ? ChopSwing.Guard : sweep) * 0.8 + Sway.LagYaw * calm;
            // Hombro (en el espacio de la cámara: x derecha, y arriba, z
            // adelante) y la mano a 0,14 u de él, girada por el barrido: en
            // guardia queda en [holdX], [holdY], [holdZ].
            const double reach = 0.18900000000000003;
            _pivot.SetValues(HoldX - System.Math.Sin(ChopSwing.Guard * 0.8) * reach, HoldY + 0.04 * raise, HoldZ - System.Math.Cos(ChopSwing.Guard * 0.8) * reach);
            double cp = System.Math.Cos(pitch);
            _local.SetValues(_pivot.X + System.Math.Sin(yaw) * reach * cp + Sway.X * Depth * calm, _pivot.Y + System.Math.Sin(pitch) * reach + Sway.Y * Depth * calm - hide - 0.1 * Depth * Sway.Lower * calm + Sway.LagPitch * 0.1 * Depth * calm, _pivot.Z + System.Math.Cos(yaw) * reach * cp + Sway.Z * Depth * calm);
            if (active && (chopShift is not null))
            {
                _local.AddScaled(chopShift, raise);
            }
            // Con un arma (sin tajo de herramienta) la mano sigue la pose del
            // combate: se suma a la guardia (`combate.md` §4.6).
            var w = Weapon;
            if (!active)
            {
                var o58_ = _local;
                o58_.X += w.X * Depth;
                o58_.Y += w.Y * Depth;
                o58_.Z += w.Z * Depth;
                // Bloqueando con escudo, la espada baja detrás de él (§18.24).
                if (OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Shield)
                {
                    _local.Y -= ShieldSwordDrop * _shieldUp;
                }
                // El balde, más arriba para que se vea; al echar, adelante.
                if (_hangs)
                {
                    _local.Add(CarryShift(HangTilt));
                }
            }
            if (!active && EatLift > 0)
            {
                // A la boca: abajo al centro y cerca; cada mordisco tira hacia ti.
                _local.X += (0.03 * Depth - _local.X) * EatLift;
                _local.Y += ((-0.07 + 0.014 * EatBite) * Depth - _local.Y) * EatLift;
                _local.Z += ((0.235 - 0.02 * EatBite) * Depth - _local.Z) * EatLift;
            }
            var eaten = System.Math.Max(0.001, EatLeft);
            _items[0].Scale = Vector3.Create(ViewItemScale.X * eaten, ViewItemScale.Y * _fit * eaten, ViewItemScale.Z * eaten);
            if (grabRight)
            {
                _reachOut(_local, grabReach, 0.02 * Depth);
            }
            _place(right, eye, _local);
            // Brazo: de la guardia (antebrazo en diagonal hacia la esquina,
            // cabeza arriba) al tajo (mango adelante, filo hacia la izquierda),
            // girado con el barrido. La herramienta va fija en el puño.
            bool tool = _tool;
            Quaternion inFist = tool ? _toolInFist : _itemInFist;
            _items[0].Rotation = inFist;
            _thumbInside(0L, 1.0);
            if (!active)
            {
                // Guardia o pose del arma (en reposo es la misma guardia).
                _q2.SetAxisAngle(_y, Sway.LagYaw);
                _q3.SetAxisAngle(_z, Sway.Roll);
                // La manga en su cono (§18.7): el antebrazo se corrige y el
                // arma, con el inverso en el puño, sigue apuntando igual.
                var arm = WeaponArm(w, tool: tool);
                var @fixed = SleeveFix(arm) * arm;
                right.Rotation = _q3 * _q2 * @fixed;
                _items[0].Rotation = @fixed.Conjugated() * arm * inFist;
                if (_hangs)
                {
                    _hang(right, eye);
                }
            }
            else
            {
                // El golpe de la herramienta, también con la manga en su cono
                // (§18.32): sin esto, el martillo y el pico alzados llevaban el
                // codo arriba y la manga tapaba media vista.
                var arm = SwingArm(raise, pitch, yaw, overhead: Overhead, tool: tool);
                var @fixed = SleeveFix(arm) * arm;
                right.Rotation = @fixed;
                _items[0].Rotation = @fixed.Conjugated() * arm * inFist;
            }
        }
        // Izquierda: la antorcha. Con la derecha libre va abajo a la derecha
        // (donde iría una herramienta); si la derecha lleva algo, abajo a la
        // izquierda, en espejo. Con escudo o a dos manos, §17.
        var left = _arms[1];
        bool grabLeft = _grabT >= 0L && (_grabHand == 1);
        double up = D.Clamp((double)((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Shield) ? Weapon.Off : 0.0), 0.0, 1.0);
        _shieldUp += (up - _shieldUp) * (1L - System.Math.Exp((-22L) * dt));
        _barrierUp += ((Barrier ? 1.0 : 0.0) - _barrierUp) * (1L - System.Math.Exp((-18L) * dt));
        bool casting = (OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Spell) && (_shownLeft is not null) && (!grabLeft);
        bool bowing = (OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Bow) && (_shownLeft is not null) && (!grabLeft);
        // Con el arco se ve el armado de la mano y no la malla fija.
        _bowRig.Visible = bowing;
        // La derecha tira cerca de la cámara: más chica, no tapa el arco.
        if (bowing != _smallFist)
        {
            _smallFist = bowing;
            _fists[0].Scale = Vector3.All(bowing ? BowFistScale : 1.0);
        }
        _items[1].Visible = !bowing;
        if (casting)
        {
            left.Visible = true;
            _spell(left, eye, hide);
        }
        else if ((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Bow) && (_shownLeft is not null) && (!grabLeft))
        {
            left.Visible = true;
            right.Visible = true;
            _bow(dt, left, right, eye, hide);
        }
        else if ((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.TwoHand) && right.Visible && (!grabLeft))
        {
            left.Visible = true;
            _twoHands(left, right);
        }
        else if ((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Shield) && (_shownLeft is not null) && (!grabLeft))
        {
            left.Visible = true;
            _shield(left, eye, hide);
        }
        else
        {
            left.Visible = (_shownLeft is not null) || grabLeft;
        }
        if (left.Visible && (!casting) && (!((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Bow) && (_shownLeft is not null) && (!grabLeft))) && (!((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.TwoHand) && right.Visible && (!grabLeft))) && (!((OffHand == global::Worldloom.Features.Player.Presentation.OffHand.Shield) && (_shownLeft is not null) && (!grabLeft))))
        {
            bool torchRight = (_shownLeft is not null) && (!right.Visible);
            double side = torchRight ? 1.0 : -1.0;
            _local.SetValues(side * HoldX - (Sway.X * 0.7 + Sway.LagYaw * 0.1) * Depth, HoldY + (Sway.Y * 0.8 + Sway.LagPitch * 0.1) * Depth - hide, HoldZ + Sway.Z * Depth);
            // Sin antorcha la izquierda solo sale a agarrar: sube desde abajo.
            if (grabLeft && (_shownLeft is null))
            {
                _local.Y -= 0.1 * Depth * (1L - grabReach);
            }
            if (grabLeft)
            {
                _reachOut(_local, grabReach, (-0.02) * Depth);
            }
            _place(left, eye, _local);
            // La pose de guardia de la derecha; a la izquierda, en espejo (brazo
            // y antorcha).
            _q4.SetFrom(_armGuard);
            _q.SetFrom(_torchInFist);
            if (!torchRight)
            {
                _mirror(_q4);
                _mirror(_q);
            }
            left.Rotation = _q4;
            _items[1].Rotation = _q;
            _thumbInside(1L, side);
            // La llama: el extremo del palo (−Y en la malla), que queda arriba.
            // (En el mundo: pasa por el nodo de la vista.)
            FlameAt.SetValues(0.0, -FlameOffset, 0.0);
            _items[1].GlobalTransform.Transform3(FlameAt);
        }
        _threadHands(dt, hide);
        _fistPose(grabReach, grabClose);
        // La izquierda que lanza va abierta (la palma con la luz); los dedos
        // se abren más al cargar y al sostener la Barrera.
        _fists[1].Visible = !casting;
        _openHand.Visible = casting;
        if (casting)
        {
            double o = System.Math.Max(D.Clamp((double)Weapon.Off, 0.0, 1.0), _barrierUp);
            _openHand.Scale = Vector3.Create(1L + 0.18 * o, 1.0, 1L + 0.08 * o);
        }
        GrabAt.SetValues(0.0, 0.0, 0.0);
        _arms[_grabHand].GlobalTransform.Transform3(GrabAt);
    }

    /// <summary>
    /// La mano de hechizos (§17.4): abajo a la izquierda con una luz
    /// chica; al cargar sube al frente y la luz crece y titila; con la
    /// Barrera, al centro y la luz se aplasta en un escudo de frente.
    /// </summary>
    public void _spell(Node left, Vector3 eye, double hide)
    {
        double c = D.Clamp((double)Weapon.Off, 0.0, 1.0);
        double b = _barrierUp;
        double k = System.Math.Max(c * 0.7, b);
        _local.SetValues((-HoldX) * 0.95 + HoldX * 0.75 * k - (Sway.X * 0.7 + Sway.LagYaw * 0.1) * Depth, HoldY + (0.01 + 0.035 * c + 0.05 * b) * Depth + (Sway.Y * 0.8 + Sway.LagPitch * 0.1) * Depth - hide, HoldZ + (0.01 + 0.03 * k + Sway.Z) * Depth);
        _place(left, eye, _local);
        _q4.SetFrom(_armGuard);
        _mirror(_q4);
        left.Rotation = _q4;
        // La luz va en los ejes de la cámara (para aplastarla de frente),
        // delante de la palma.
        _items[1].Rotation = _q4.Conjugated();
        _thumbInside(1L, -1.0);
        var orb = _shownLeft;
        const double s = 1.8;
        double flicker = 1L + 0.08 * System.Math.Sin(_spellT * 31L) * c;
        // A carga plena late (§18.31); al soltar, se infla un instante.
        double full = (c >= 0.999) ? 1L + 0.18 * System.Math.Sin(_spellT * 12L) : 1.0;
        double g = (0.75 + 1.3 * c) * flicker * full + 1.6 * SpellLook.FlashScale(_castT);
        orb.Position = Vector3.Create(0.0, (0.012 + 0.01 * b) * s, (0.02 + 0.01 * c) * s);
        orb.Scale = Vector3.Create(s * (g + 3.2 * b), s * (g + 3.2 * b), s * (g * (1L - b) + 0.35 * b));
        _orbMotes(orb, c * (1L - b), g);
    }

    /// <summary>Salió un hechizo (§18.31): la luz de la mano se infla 0,2 s.</summary>
    public void CastFlash()
    {
        _castT = 0.0;
    }

    /// <summary>
    /// El radio de la órbita de las motas (u del cuerpo, antes de la escala
    /// del modelo) con la carga [c]: de 0,045 a 0,016.
    /// </summary>
    public static double MoteOrbit(double c)
    {
        return 0.045 - 0.029 * D.Clamp((double)c, 0.0, 1.0);
    }

    public void _orbMotes(Node orb, double c, double g)
    {
        if (!D.Identical(_motesOn, orb))
        {
            foreach (var m in _motes)
            {
                if (m.Parent is { } t59_) t59_.Remove(m);
            }
            _motes.Clear();
            for (long i = 0; i < MoteCount; i++)
            {
                var m = new Node(name: "mota", mesh: orb.Mesh);
                m.ShadowCastingMode = ShadowCastingMode.Off;
                m.Layers = orb.Layers;
                _motes.Add(m);
                orb.Add(m);
            }
            _motesOn = orb;
        }
        bool on = c > 0.02;
        double r = MoteOrbit(c) / System.Math.Max(0.3, g);
        double spin = _spellT * (3L + 9L * c);
        for (long i = 0; i < _motes.Length; i++)
        {
            var m = _motes[i];
            m.Visible = on;
            if (!on)
            {
                continue;
            }
            double a = spin + ((i * 2 * System.Math.PI) / _motes.Length);
            double tilt = System.Math.Sin(a * 0.5 + i) * 0.6;
            m.Position = Vector3.Create(System.Math.Cos(a) * r, System.Math.Sin(tilt) * r * 0.5, System.Math.Sin(a) * r);
            m.Scale = Vector3.All((0.22 + 0.12 * c) / System.Math.Max(0.3, g));
        }
    }

    /// <summary>
    /// La izquierda sobre el pomo del arma de la derecha (el mandoble,
    /// §17.2): misma orientación, un poco más atrás en el mango.
    /// </summary>
    public void _twoHands(Node left, Node right)
    {
        (Quaternion Arm, Vector3 At, Quaternion Item) p = TwoHandLeft(right.Position, right.Rotation, _items[0].Rotation);
        var o60_ = left;
        o60_.Rotation = p.Arm;
        o60_.Position = p.At;
        _items[1].Rotation = p.Item;
        _thumbInside(1L, 1.0);
    }

    /// <summary>
    /// La izquierda en el mango del arma a dos manos que la derecha lleva
    /// en [at] con el antebrazo [arm] y el arma [item] en el puño.
    /// </summary>
    public static (Quaternion Arm, Vector3 At, Quaternion Item) TwoHandLeft(Vector3 at, Quaternion arm, Quaternion item)
    {
        // Con la muñeca de la manga (§18.7): por el mango, no el antebrazo.
        var off = Vector3.Create(0.0, PommelOffset * HandScale * ViewItemScale.Y, 0.0);
        off.ApplyQuaternion(arm * item);
        return (Arm: arm.Clone(), At: at + off, Item: item.Clone());
    }

    /// <summary>
    /// El arco (§17.3, §18.9): la izquierda tendida al frente con el arco,
    /// quieta; la derecha lleva la flecha a la cuerda y tira hasta bajo el
    /// ojo (casi fuera de cuadro); al soltar, un tirón. Ver [bowLayout].
    /// </summary>
    public void _bow(double dt, Node left, Node right, Vector3 eye, double hide)
    {
        _paintArrow();
        double d = D.Clamp((double)Weapon.Off, 0.0, 1.0);
        // Alzado mientras tensa y un rato después de soltar; sube rápido y
        // baja tranquilo (§18.20).
        if (d > 0L || Weapon.Extend > 0L)
        {
            _bowUpLeft = BowStayUp;
        }
        else
        {
            _bowUpLeft = System.Math.Max(0.0, _bowUpLeft - dt);
        }
        double want = (_bowUpLeft > 0L) ? 1.0 : 0.0;
        _bowRaise += (want - _bowRaise) * (1L - System.Math.Exp((-((want > _bowRaise) ? 14L : 5L)) * dt));
        // A tope mucho rato, el pulso tiembla apenas (§18.20).
        _bowHeld = (d >= 0.99) ? _bowHeld + dt : 0.0;
        _bowClock += dt;
        var (tx, ty) = BowTremor(_bowHeld, _bowClock);
        double sx = (Sway.X * 0.6 + Sway.LagYaw * 0.1) * Depth + tx;
        double sy = (Sway.Y * 0.7 + Sway.LagPitch * 0.1) * Depth - hide + ty;
        var l = BowForFov(BowLayout(d, release: Weapon.Extend, loaded: BowLoaded, raise: _bowRaise, size: BowSize), ViewFov);
        _local.SetValues(l.Fist.X - sx, l.Fist.Y + sy, l.Fist.Z);
        _place(left, eye, _local);
        // En reposo, la guardia de siempre (aprobada); alzado, cada codo a
        // su costado (§18.22).
        var (la, ra) = BowArms(_bowRaise);
        _q4.SetFrom(la);
        left.Rotation = _q4;
        _items[1].Rotation = _q4.Conjugated() * _bowUpright;
        _bowRig.Rotation = _q4.Conjugated();
        _thumbInside(1L, -1.0);
        // El puño debajo de la flecha (la cola encima de los nudillos): no la
        // tapa (§18.24).
        _local.SetValues(l.Hand.X - sx, l.Hand.Y + sy - BowFistDrop, l.Hand.Z);
        _place(right, eye, _local);
        right.Rotation = ra;
        _thumbInside(0L, 1.0);
        _poseBow(l);
        _bowTips[0].SetFrom(((Vector3)(object)l.LimbUp.Last));
        _bowTips[1].SetFrom(((Vector3)(object)l.LimbDown.Last));
    }

    /// <summary>
    /// Los antebrazos con el arco (izquierdo, derecho) según cuánto está
    /// alzado [raise]: en reposo, la guardia de siempre; alzado, cada codo
    /// a su costado.
    /// </summary>
    public static (Quaternion, Quaternion) BowArms(double raise)
    {
        var l = Quaternion.Copy(_armGuard);
        _mirror(l);
        _slerp(l, _bowLeftArm, raise);
        var r = Quaternion.Copy(_armGuard);
        _slerp(r, _bowRightArm, raise);
        return (l, r);
    }

    /// <summary>Alzado (1) o en reposo (0) con la tensión [d], sin el suavizado.</summary>
    public static double BowRaisedFor(double d)
    {
        return (d > 0L) ? 1.0 : 0.0;
    }

    /// <summary>
    /// El temblor del pulso con el arco a tope hace [held] s (u, x e y):
    /// nada los primeros 1,5 s; luego crece hasta ~1,5 mm en otro 1,5 s.
    /// Solo se ve (la flecha sale igual a la mira).
    /// </summary>
    public static (double, double) BowTremor(double held, double t)
    {
        double a = 0.0015 * D.Clamp((double)((held - 1.5) / 1.5), 0.0, 1.0);
        if (a <= 0L)
        {
            return (0.0, 0.0);
        }
        return ((a * (System.Math.Sin(t * 11L) + 0.5 * System.Math.Sin(t * 17.3 + 1L))) / 1.5, (a * (System.Math.Sin(t * 9.1 + 2L) + 0.5 * System.Math.Sin(t * 15.7))) / 1.5);
    }

    /// <summary>
    /// El escudo en la izquierda (§17.2): abajo a la izquierda en guardia,
    /// al centro y de frente al bloquear.
    /// </summary>
    public void _shield(Node left, Vector3 eye, double hide)
    {
        double k = _shieldUp * _shieldUp * (3L - 2L * _shieldUp);
        (Quaternion Arm, Vector3 At, Quaternion Item) p = ShieldPlace(k, Weapon.Z);
        _local.SetValues(p.At.X - (Sway.X * 0.7 + Sway.LagYaw * 0.1) * Depth, p.At.Y + (Sway.Y * 0.8 + Sway.LagPitch * 0.1) * Depth - hide, p.At.Z + Sway.Z * Depth);
        _place(left, eye, _local);
        left.Rotation = p.Arm;
        _items[1].Rotation = p.Item;
        _thumbInside(1L, -1.0);
    }

    /// <summary>
    /// El giro de la malla del puño (dedos a lo largo de X) para que cierre
    /// alrededor del mango (eje Y del brazo): el dorso hacia afuera
    /// ([side] 1 derecha, −1 izquierda).
    /// </summary>
    public static Quaternion FistTurn(double side)
    {
        return Quaternion.AxisAngle(_z, ((-side) * System.Math.PI) / 2L);
    }

    public static (Quaternion Arm, Vector3 At, Quaternion Item) ShieldPlace(double k, double wz)
    {
        var arm = Quaternion.Copy(_armGuard);
        _mirror(arm);
        return (Arm: arm, At: Vector3.Create((-_shieldX) * 1.12 + _shieldX * 1.42 * k, _shieldY + 0.006 * Depth - 0.015 * Depth * (1L - k), _shieldZ + (0.01 + 0.06 * k + wz * k) * Depth), Item: ShieldInFist(k));
    }

    /// <summary>
    /// El escudo dentro del puño izquierdo con la subida [k] (0–1): la
    /// cara (+Z del escudo) hacia adelante, girada hacia afuera en guardia.
    /// </summary>
    public static Quaternion ShieldInFist(double k)
    {
        var arm = Quaternion.Copy(_armGuard);
        _mirror(arm);
        var want = Quaternion.AxisAngle(_y, 0.3 * (1L - k)) * Quaternion.AxisAngle(_x, (-0.15) * (1L - k));
        return arm.Conjugated() * want;
    }

    /// <summary>
    /// Lleva [local] hacia adelante y abajo, a lo que se agarra ([k] 0..1;
    /// [x] el lado de la mano).
    /// </summary>
    public static void _reachOut(Vector3 local, double k, double x)
    {
        var o61_ = local;
        o61_.X += (x - local.X) * k;
        o61_.Y += ((-0.1) * Depth - local.Y) * k;
        o61_.Z += (0.21 * Depth - local.Z) * k;
    }

    /// <summary>Pone [arm] en [eye] + el punto [local] del espacio de la cámara.</summary>
    public void _place(Node arm, Vector3 eye, Vector3 local)
    {
        // Los brazos cuelgan de [_view]: ya están en los ejes de la cámara.
        arm.Position = local;
    }

    /// <summary>Puño: abierto (más plano y ancho) al estirarse, cerrado al tomar.</summary>
    public void _fistPose(double reach, double close)
    {
        for (long i = 0; i < 2; i++)
        {
            bool mine = _grabT >= 0L && (_grabHand == i);
            double open = mine ? reach * (1L - close) : 0.0;
            double shut = mine ? close : 0.0;
            _fists[i].Scale = Vector3.Create(1L + 0.25 * open - 0.12 * shut, 1L - 0.3 * open - 0.08 * shut, 1L + 0.2 * open - 0.15 * shut);
        }
    }

    /// <summary>
    /// El balde colgado del asa (§18.28): el brazo de lado y el balde con
    /// la boca arriba en el mundo, inclinado [hangTilt] al echar.
    /// </summary>
    public void _hang(Node right, Vector3 eye)
    {
        right.Rotation = _q3 * _q2 * _carryArm;
        // El arriba del mundo en los ejes de la cámara (columnas: _r, _u, _f).
        var up = eye.Normalized();
        _hangUp.SetValues(up.Dot(_r), up.Dot(_u), up.Dot(_f));
        _items[0].Rotation = HangInFist(right.Rotation, _hangUp, HangTilt);
    }

    /// <summary>
    /// Cuánto se mueve el puño con el balde desde la guardia (ejes de la
    /// cámara) con la inclinación [tilt].
    /// </summary>
    public static Vector3 CarryShift(double tilt)
    {
        double p = D.Clamp((double)(tilt / HangPose.PourAngle), 0.0, 1.0);
        return Vector3.Create(-CarryIn, CarryLift + 0.3 * PourReach * p, CarryOut + PourReach * p);
    }

    /// <summary>
    /// El giro del balde dentro del puño con el antebrazo [arm], el arriba
    /// del mundo [up] (ejes de la cámara) y la inclinación [tilt].
    /// </summary>
    public static Quaternion HangInFist(Quaternion arm, Vector3 up, double tilt)
    {
        var grip = arm.AsRotationMatrix().Transformed(Vector3.Create(0.0, 1.0, 0.0));
        return arm.Conjugated() * HangPose.Level(up, grip, _hangFwd, tiltAngle: tilt);
    }

    /// <summary>Dónde va la derecha con el balde, sin vaivén (como [rightPlace]).</summary>
    public static (Quaternion Arm, Vector3 At, Quaternion Item) CarryPlace(Vector3 up, double tilt)
    {
        return D.Let<(Vector3, Quaternion, Quaternion), (Quaternion Arm, Vector3 At, Quaternion Item)>((Vector3.Create(HoldX, HoldY, HoldZ) + CarryShift(tilt), _carryArm.Clone(), HangInFist(_carryArm, up, tilt)), static r_ => (Arm: r_.Item2, At: r_.Item1, Item: r_.Item3));
    }

    public void _setItem(long hand, Node item)
    {
        var slot = _items[hand];
        foreach (var c in slot.Children.ToList())
        {
            slot.Remove(c);
        }
        if (item is not null)
        {
            _adopt(item, hand);
            slot.Add(item);
        }
        // Lo largo se acorta en la vista para que la punta no pase por la
        // mira (§18.25).
        if (hand == 0)
        {
            double fit = ViewFit.Get(KindOf(item?.Name)) ?? 1.0;
            _fit = fit;
            _items[0].Scale = Vector3.Create(ViewItemScale.X, ViewItemScale.Y * fit, ViewItemScale.Z);
        }
    }

    /// <summary>[a] ← slerp(a, b, t), sin reservar.</summary>
    public static void _slerp(Quaternion a, Quaternion b, double t)
    {
        if (t <= 0L)
        {
            return;
        }
        double bx = b.X;
        double by = b.Y;
        double bz = b.Z;
        double bw = b.W;
        double d = a.X * bx + a.Y * by + a.Z * bz + a.W * bw;
        if (d < 0L)
        {
            d = -d;
            bx = -bx;
            by = -by;
            bz = -bz;
            bw = -bw;
        }
        double ka = default;
        double kb = default;
        if (d > 0.9995)
        {
            ka = 1L - t;
            kb = t;
        }
        else
        {
            double th = System.Math.Acos(D.Clamp((double)d, -1.0, 1.0));
            double sn = System.Math.Sin(th);
            ka = System.Math.Sin((1L - t) * th) / sn;
            kb = System.Math.Sin(t * th) / sn;
        }
        a.SetValues(a.X * ka + bx * kb, a.Y * ka + by * kb, a.Z * ka + bz * kb, a.W * ka + bw * kb);
        a.Normalize();
    }
}

/// <summary>
/// Los puntos del arco en la vista (ejes de la cámara, u; `combate.md`
/// §18.9). La flecha solo existe mientras se tira de la cuerda.
/// </summary>
public partial class BowLayout
{
    public readonly Vector3 Fist;
    public readonly Vector3 Hand;
    public readonly Vector3 Nock;
    /// <summary>Los brazos del arco, del agarre a la punta (arriba y abajo).</summary>
    public readonly DartList<Vector3> LimbUp;
    /// <summary>Los brazos del arco, del agarre a la punta (arriba y abajo).</summary>
    public readonly DartList<Vector3> LimbDown;
    public readonly Vector3 ArrowTail;
    public readonly Vector3 ArrowTip;

    public BowLayout(Vector3 fist, Vector3 hand, DartList<Vector3> limbUp, DartList<Vector3> limbDown, Vector3 nock, Vector3 arrowTail = null, Vector3 arrowTip = null)
    {
        this.Fist = fist;
        this.Hand = hand;
        this.LimbUp = limbUp;
        this.LimbDown = limbDown;
        this.Nock = nock;
        this.ArrowTail = arrowTail;
        this.ArrowTip = arrowTip;
    }

    public Vector3 TipUp
    {
        get => ((Vector3)(object)LimbUp.Last);
    }

    public Vector3 TipDown
    {
        get => ((Vector3)(object)LimbDown.Last);
    }
}
