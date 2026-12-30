#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// En el juego de antes juntaba a todas las criaturas en un dibujo, porque
/// cada dibujo le costaba al procesador. En Godot cada criatura va sola: su
/// esqueleto ya vive en la placa.
/// </summary>
public sealed class CreatureCrowd
{
    public const bool Enabled = false;
    public static CreatureCrowd Of(Scene scene) => null;
    public long Placed => 0;
    public void Add(CreatureModel m) { }
    public void Remove(CreatureModel m) { }
}

public sealed class CrowdSlot;
