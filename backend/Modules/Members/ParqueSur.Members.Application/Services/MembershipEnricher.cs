using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Pagination;
using ParqueSur.Sports.Contracts.Catalog;
using ParqueSur.Users.Contracts.Directory;

namespace ParqueSur.Members.Application.Services;

/// <summary>
/// Completa las respuestas de Members con datos de otros módulos: los datos personales de los socios con cuenta
/// (Users) y los nombres y aranceles de deportes y categorías (Sports), con el total mensual de la afiliación.
/// </summary>
internal class MembershipEnricher(IUserDirectory userDirectory, ISportsCatalog sportsCatalog)
{
    public async Task<MembershipDto> Enrich(MembershipDto membership, CancellationToken cancellationToken)
    {
        var users = await UsersById(membership.Members.Where(m => m.UserId is not null).Select(m => m.UserId!.Value), cancellationToken);
        var enrollments = membership.Members.SelectMany(m => m.Enrollments).ToList();
        var categories = (await sportsCatalog.GetCategories(enrollments.Select(e => e.CategoryId), cancellationToken))
            .ToDictionary(c => c.Id);
        var sports = (await sportsCatalog.GetSports(enrollments.Select(e => e.SportId), cancellationToken))
            .ToDictionary(s => s.Id);

        var members = membership.Members
            .Select(m =>
            {
                var member = m.UserId is { } id && users.TryGetValue(id, out var user)
                    ? m with
                    {
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Email = user.Email,
                        BirthDate = user.BirthDate,
                        Gender = user.Gender,
                    }
                    : m;
                return member with { Enrollments = [.. member.Enrollments.Select(e => WithNames(e, categories, sports))] };
            })
            .ToList();

        // Cada inscripción activa suma el arancel vigente de su deporte, salvo que esté bonificada
        var sportFees = members
            .SelectMany(m => m.Enrollments)
            .Where(e => e.Status == EnrollmentStatus.Active)
            .Select(e => new EnrollmentFeeDto(
                e.Id,
                e.MemberId,
                e.SportId,
                e.SportName,
                sports.TryGetValue(e.SportId, out var sport) ? sport.CurrentFee : null,
                e.IsBonified))
            .ToList();
        // La cuota de un plan bonificado es informativa: no se cobra
        var planFee = membership.Plan.IsBonified ? 0 : membership.CurrentFee?.Amount ?? 0;
        var total = planFee + sportFees.Where(f => !f.IsBonified).Sum(f => f.Amount ?? 0);

        return membership with { Members = members, SportFees = sportFees, MonthlyTotal = total };
    }

    public async Task<PagedResult<EnrollmentSummaryDto>> Enrich(PagedResult<EnrollmentSummaryDto> page, CancellationToken cancellationToken)
    {
        var users = await UsersById(page.Items.Where(i => i.UserId is not null).Select(i => i.UserId!.Value), cancellationToken);
        var categories = (await sportsCatalog.GetCategories(page.Items.Select(i => i.CategoryId), cancellationToken))
            .ToDictionary(c => c.Id);

        var items = page.Items
            .Select(item =>
            {
                var name = item.UserId is { } id && users.TryGetValue(id, out var user)
                    ? $"{user.FirstName} {user.LastName}"
                    : item.MemberName;
                return categories.TryGetValue(item.CategoryId, out var category)
                    ? item with { MemberName = name, SportName = category.SportName, CategoryName = category.Name }
                    : item with { MemberName = name };
            })
            .ToList();
        return page with { Items = items };
    }

    public async Task<Dictionary<Guid, UserSummaryDto>> UsersById(IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var users = await userDirectory.GetByIds(userIds, cancellationToken);
        return users.ToDictionary(u => u.Id);
    }

    private static EnrollmentDto WithNames(
        EnrollmentDto enrollment, Dictionary<Guid, CategoryInfoDto> categories, Dictionary<Guid, SportInfoDto> sports) =>
        categories.TryGetValue(enrollment.CategoryId, out var category)
            ? enrollment with { SportName = category.SportName, CategoryName = category.Name, CategoryGender = category.Gender }
            : enrollment with { SportName = sports.TryGetValue(enrollment.SportId, out var sport) ? sport.Name : string.Empty };
}
