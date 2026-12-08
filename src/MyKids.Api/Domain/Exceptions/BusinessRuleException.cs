namespace MyKids.Api.Domain.Exceptions;

public sealed class BusinessRuleException(string message) : DomainException(message);
