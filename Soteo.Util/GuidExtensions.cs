namespace Soteo.Util;

public static class GuidExtensions
{
    extension(Guid self)
    {
        public static Guid EnsureNotEmpty(Guid value, string? errorMessage = null)
        {
            errorMessage ??= "Guid should not be empty";
            return value == Guid.Empty ? throw new ArgumentException(errorMessage) : value;
        }
    }
}
