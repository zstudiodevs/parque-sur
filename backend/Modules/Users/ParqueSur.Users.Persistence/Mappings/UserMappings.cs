using ParqueSur.Users.Contracts.Dtos;
using ParqueSur.Users.Domain.Entities;

namespace ParqueSur.Users.Persistence.Mappings;

internal static class UserMappings
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email!,
        user.FormattedAddress,
        user.City,
        user.Street,
        user.StreetNumber,
        user.Unit,
        user.BirthDate,
        user.Gender,
        user.PhoneNumber!,
        user.WhatsAppConsentAt,
        user.PrivacyPolicyAcceptedAt);
}
