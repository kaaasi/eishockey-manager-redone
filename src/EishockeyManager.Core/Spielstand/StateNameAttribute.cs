namespace EishockeyManager.Core;

/// <summary>
/// [REMAKE] Name eines Feldes im Spielstand, wenn er vom Namen im Code abweicht. Trägt vor allem der Schreibzugriff auf eine Sammlung,
/// deren Lesesicht den Namen des Feldes behält: Der Spielstand kennt beide nicht als zwei Dinge.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class StateNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
