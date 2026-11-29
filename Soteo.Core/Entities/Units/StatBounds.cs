namespace Soteo.Core.Entities.Units;

public sealed record StatBounds(double Min, double Default, double Max)
{
    public StatBounds(double constant) : this(constant, constant, constant) { }
}
