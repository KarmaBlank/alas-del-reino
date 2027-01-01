// Traducido de features/combat/presentation/body_weapon.dart.
#nullable disable
namespace Worldloom.Features.Combat.Presentation;


/// <summary>
/// El arma en el cuerpo del viajero en 3.ª persona (`combate.md` §17.9):
/// los brazos con IK hacia las metas de [BodyArms] y lo que lleva en
/// cada mano. Se aplica después de la animación del paso.
/// </summary>
public partial class BodyWeapon
{
    /// <summary>Las armas que se ven en el cuerpo (lo demás lo anima su sistema).</summary>
    public static readonly DartSet<string> Shown = DartSet<string>.Of(new string[] { CombatItems.Espada, CombatItems.EspadaEscudo, CombatItems.Mandoble, CombatItems.Lanza, CombatItems.Maza, CombatItems.Arco, BowForm.Short, BowForm.ShortCopper, BowForm.ShortIron, CombatItems.ArcoCobre, CombatItems.ArcoHierro, CombatItems.Baston, CombatItems.Varita });
    public static bool Shows(string id) => Shown.Contains(id) || ForgedBlade.Of(id) is not null;
    /// <summary>La mano está a esto bajo el codo (`TravelerModel`).</summary>
    public static readonly Vector3 _handAt = Vector3.Create(0.0, -0.044, 0.0);
    /// <summary>
    /// Cuánto asoma la flecha delante del agarre (u del modelo) y su largo
    /// en la malla (la de vuelo, 0,2 u, × [arrowScale]).
    /// </summary>
    public const double ArrowPast = 0.01;
    public const double ArrowScale = 0.45;
    public const double ArrowLength = 0.09000000000000001;
    /// <summary>La malla de [id] a la escala del modelo (null si no se empuña).</summary>
    public readonly System.Func<string, Node> ItemFor;
    public readonly System.Func<string, Node> ShieldFor;
    public readonly Node Orb;
    /// <summary>
    /// El arco del cuerpo (§18.17): la madera con el agarre en el origen
    /// (`ResourceMeshes.bowLimbs`), los dos tramos de cuerda (cilindros de
    /// alto 1 por Y) que van de las puntas a la mano que tira y la flecha
    /// montada (punta en el origen, por +Z). Cuelgan del tronco.
    /// El arco de [id] (cada tier con sus refuerzos, §5.0.2).
    /// </summary>
    public readonly System.Func<string, Node> BowFor;
    public readonly Node BowArrow;
    public Node _bow;
    public readonly DartList<Node> BowString;
    public Node _right;
    public Node _left;
    public TravelerModel _on;
    public bool _strung = false;

    public BodyWeapon(System.Func<string, Node> itemFor, System.Func<string, Node> shieldFor, Node orb, System.Func<string, Node> bowFor, DartList<Node> bowString, Node bowArrow)
    {
        this.ItemFor = itemFor;
        this.ShieldFor = shieldFor;
        this.Orb = orb;
        this.BowFor = bowFor;
        this.BowString = bowString;
        this.BowArrow = bowArrow;
    }

    double _bowSize = 1.0;
    ArrowKind _arrowShown = ArrowKind.Normal;
    /// <summary>La malla de cada flecha (la pone la vista del campamento).</summary>
    public System.Func<ArrowKind, Mesh> ArrowFor;

    /// <summary>
    /// Pone los brazos de [t] con el arma [id] de clase [kind] en la pose
    /// [pose]; [pitch]: cuánto mira abajo la cámara (para el arco);
    /// [loaded]: si quedan flechas (la flecha va encordada en reposo).
    /// </summary>
    public void Apply(TravelerModel t, WeaponKind kind, string id, WeaponPose pose, double pitch = 0.0, bool loaded = true, ArrowKind arrow = null)
    {
        _bowSize = BowForm.Size(id);
        if (arrow is not null && arrow != _arrowShown)
        {
            _arrowShown = arrow;
            BowArrow.Mesh = ArrowFor(arrow);
        }
        double off = pose.Off;
        double twist = BodyArms.Twist(kind, yaw: pose.Yaw, off: off);
        t.Torso.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), twist) * t.Torso.Rotation;
        (Vector3 Along, Vector3 Hand, Vector3 Wide) right = default;
        (Vector3 Along, Vector3 Hand, Vector3 Wide)? left = default;
        if (kind == WeaponKind.Bow)
        {
            var (r, l) = BodyArms.Bow(BodyArms.Aim(pitch, twist), off);
            right = r;
            left = l;
        }
        else
        {
            var (hand, blade) = HandView.BladeForBody(pose);
            right = BodyArms.Right(hand, blade);
            left = BodyArms.Left(kind, right, off);
        }
        // El arco va en la izquierda; lo demás, en la derecha.
        Node rightItem = (kind == WeaponKind.Bow) ? (Node)(null) : (Node)(ItemFor(id));
        Node leftItem = ((Node)(kind switch
        {
            var c1_ when c1_ == WeaponKind.Bow => _bow = BowFor(id),
            var c2_ when c2_ == WeaponKind.Shield => ShieldFor(id),
            var c3_ when c3_ == WeaponKind.Caster => (off > 0.02) ? (Node)(Orb) : (Node)(null),
            _ => null,
        }));
        _attach(t, rightItem, leftItem, strung: kind == WeaponKind.Bow);
        var rs = _arm(t, 0L, BodyArms.RightShoulder, BodyArms.RightPole, right);
        _place(_right, rs, right);
        if (left is not null)
        {
            var ls = _arm(t, 1L, BodyArms.LeftShoulder, BodyArms.LeftPole, left.Value);
            _place(_left, ls, left.Value);
            if (kind == WeaponKind.Bow)
            {
                _string(ls, rs, off, pose.Extend, loaded: loaded);
            }
        }
        if (kind == WeaponKind.Caster)
        {
            Orb.Scale = Vector3.All(0.6 + 0.6 * D.Clamp((double)off, 0.0, 1.0));
        }
    }

    public ArmSolve _arm(TravelerModel t, long i, Vector3 shoulder, Vector3 pole, (Vector3 Along, Vector3 Hand, Vector3 Wide) g)
    {
        var s = ArmIk.Solve(shoulder, g.Hand, pole);
        t.Shoulders[i].Rotation = s.Shoulder;
        t.Elbows[i].Rotation = s.Elbow;
        return s;
    }

    public void _place(Node item, ArmSolve s, (Vector3 Along, Vector3 Hand, Vector3 Wide) g)
    {
        if (item is null)
        {
            return;
        }
        item.Position = _handAt.Clone();
        var along = g.Along;
        var wide = g.Wide;
        item.Rotation = ((along is null) || (wide is null)) ? Quaternion.Identity() : ArmIk.Item(s.Forearm, along, wide);
    }

    /// <summary>
    /// La cuerda y la flecha (§18.17, §18.18), en el tronco: de las puntas
    /// del arco a la mano derecha mientras tensa ([draw] &gt; 0); si no, la
    /// cuerda recta detrás del agarre. La flecha va de la cuerda hacia el
    /// agarre y asoma delante del arco: encordada desde el reposo si
    /// quedan flechas ([loaded]); al soltar ([release] &gt; 0) no hay.
    /// </summary>
    public void _string(ArmSolve left, ArmSolve right, double draw, double release, bool loaded = true)
    {
        var q = left.Forearm * ((_bow is { } t5_ ? t5_.Rotation : default(Quaternion)) ?? Quaternion.Identity());
        Vector3 onBow(Vector3 p)
        {
            return left.Hand + q.Rotated(p);
        }
        var up = onBow(ResourceMeshes.BowTip(1.0, _bowSize));
        var down = onBow(ResourceMeshes.BowTip(-1.0, _bowSize));
        bool drawing = draw > 0.02 && release <= 0L;
        Vector3 nock = drawing ? right.Hand.Clone() : (D.Also((up + down), o6_ => { o6_.Scale(0.5); }));
        _segment(BowString[0], up, nock);
        _segment(BowString[1], down, nock);
        bool shown = loaded && release <= 0L;
        BowArrow.Visible = shown;
        if (!shown)
        {
            return;
        }
        var dir = (left.Hand - nock);
        dir.Normalize();
        // Nunca más corta que la de verdad: en reposo asoma casi entera.
        double len = System.Math.Max(ArrowLength, nock.DistanceTo(left.Hand) + ArrowPast);
        var o7_ = BowArrow;
        o7_.Position = nock + (dir * len);
        o7_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 0.0, 1.0), dir);
        o7_.Scale = Vector3.All(len / ArrowLength);
    }

    /// <summary>Pone el tramo [n] (un cilindro de alto 1 por Y) de [a] a [b].</summary>
    public static void _segment(Node n, Vector3 a, Vector3 b)
    {
        var d = b - a;
        double len = d.Length;
        if (len < 1e-6)
        {
            n.Visible = false;
            return;
        }
        var o8_ = n;
        o8_.Visible = true;
        o8_.Position = (D.Also((a + b), o9_ => { o9_.Scale(0.5); }));
        o8_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), d / len);
        o8_.Scale = Vector3.Create(1.0, len, 1.0);
    }

    /// <summary>
    /// La punta de la flecha montada, en el mundo (de ahí sale la que vuela,
    /// §18.17); null si no se ve.
    /// </summary>
    public Vector3 ArrowTipWorld()
    {
        if ((_on is null) || (!BowArrow.Visible) || (BowArrow.Parent is null))
        {
            return null;
        }
        return BowArrow.GlobalTransform.GetTranslation();
    }

    /// <summary>
    /// Cuelga [right] y [left] de los codos (quita lo anterior); con el arco
    /// ([strung]), la cuerda y la flecha del tronco.
    /// </summary>
    public void _attach(TravelerModel t, Node right, Node left, bool strung = false)
    {
        if ((_on == t) && D.Identical(_right, right) && D.Identical(_left, left) && (_strung == strung))
        {
            return;
        }
        Hide();
        _on = t;
        _strung = strung;
        if (strung)
        {
            foreach (var n in BowString)
            {
                t.Torso.Add(n);
            }
            t.Torso.Add(D.Also(BowArrow, o10_ => { o10_.Visible = false; }));
        }
        if (right is not null)
        {
            t.Elbows[0].Add(right);
            right.Visible = true;
        }
        if (left is not null)
        {
            t.Elbows[1].Add(left);
            left.Visible = true;
        }
        _right = right;
        _left = left;
    }

    /// <summary>Quita lo que llevaba el cuerpo (1.ª persona, montado, herramientas).</summary>
    public void Hide()
    {
        var t = _on;
        if (t is not null)
        {
            if (_right is not null)
            {
                t.Elbows[0].Remove(_right);
            }
            if (_left is not null)
            {
                t.Elbows[1].Remove(_left);
            }
            if (_strung)
            {
                foreach (var n in BowString)
                {
                    t.Torso.Remove(n);
                }
                t.Torso.Remove(BowArrow);
            }
        }
        _right = _left = null;
        _strung = false;
        _on = null;
    }
}
