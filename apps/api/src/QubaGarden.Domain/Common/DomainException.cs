namespace QubaGarden.Domain.Common;

/// <summary>Domain qaydası pozulduqda atılır. Infrastructure və ya API xətası deyil.</summary>
public sealed class DomainException(string message) : Exception(message);
