using ParqueSur.Shared.Exceptions;

namespace ParqueSur.Users.Domain.Exceptions;

internal class PrivacyPolicyNotAcceptedException()
    : DomainException("The privacy policy must be accepted to register.");
