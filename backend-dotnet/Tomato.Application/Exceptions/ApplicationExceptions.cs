namespace Tomato.Application.Exceptions;

public sealed class ApplicationValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public ApplicationValidationException(string message, IReadOnlyList<string>? errors = null)
        : base(message)
    {
        Errors = errors ?? [message];
    }
}
