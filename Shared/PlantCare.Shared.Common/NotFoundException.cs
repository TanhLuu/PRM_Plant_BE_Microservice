namespace PlantCare.Shared.Common;

/// <summary>
/// The record does not exist, or the caller may not know that it does. Reported as 404.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}
