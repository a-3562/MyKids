namespace MyKids.Api.Domain.Exceptions;

public sealed class NotFoundException(string resource, object key)
    : DomainException($"{resource} '{key}' was not found.");
