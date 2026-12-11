using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Repositories;
using ParqueSur.Shared.Enums;

namespace ParqueSur.Members.Persistence.Tests;

/// <summary>Base de los tests: vacía la base al empezar y resuelve cada operación en un scope (DbContext) nuevo.</summary>
public abstract class MembersTest(MembersDatabaseFixture fixture) : IAsyncLifetime
{
    protected static readonly Guid AdminId = Guid.NewGuid();

    protected MembersDatabaseFixture Fixture { get; } = fixture;

    /// <summary>Hoy en el club, según el reloj de la fixture (el mismo que usan los repositorios).</summary>
    protected DateOnly Today => Fixture.Clock.Today;

    /// <summary>Nacimiento de un adulto (los datos personales de los socios con cuenta viven en Users).</summary>
    protected DateOnly AdultBirthDate => Today.AddYears(-40);

    public virtual async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected Task<T> Plans<T>(Func<IPlansRepository, Task<T>> action) => Fixture.Run(action);

    protected Task Plans(Func<IPlansRepository, Task> action) => Fixture.Run(action);

    protected Task<T> Memberships<T>(Func<IMembershipsRepository, Task<T>> action) => Fixture.Run(action);

    protected Task<T> Coaches<T>(Func<ICoachesRepository, Task<T>> action) => Fixture.Run(action);

    protected Task Coaches(Func<ICoachesRepository, Task> action) => Fixture.Run(action);

    protected Task<T> Committees<T>(Func<ICommitteesRepository, Task<T>> action) => Fixture.Run(action);

    private protected async Task<T> Db<T>(Func<MembersDbContext, Task<T>> action)
    {
        await using var scope = Fixture.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<MembersDbContext>());
    }

    // --- Planes ----------------------------------------------------------------------------------

    /// <summary>Plan con una cuota vigente desde hace un mes (o sin cuota si <paramref name="fee"/> es null).</summary>
    protected async Task<PlanDto> CreatePlan(
        string name = "Grupo familiar", PlanKind kind = PlanKind.Family, bool isPublic = true, decimal? fee = 10000, bool isBonified = false)
    {
        var plan = await Plans(r => r.CreatePlan(new CreatePlanRequest(name, kind, null, isPublic, isBonified), CancellationToken.None));
        if (fee is { } amount)
            await Plans(r => r.AddFee(plan.Id, new AddPlanFeeRequest(amount, Today.AddMonths(-1)), CancellationToken.None));
        return await Plans(r => r.GetPlan(plan.Id, CancellationToken.None));
    }

    // --- Afiliaciones ----------------------------------------------------------------------------

    /// <summary>Solicitud del socio (pendiente).</summary>
    protected Task<MembershipDto> Request(Guid planId, Guid? holderUserId = null, DateOnly? holderBirthDate = null)
    {
        var userId = holderUserId ?? Guid.NewGuid();
        return Memberships(r => r.CreateMembership(
            planId, userId, holderBirthDate ?? AdultBirthDate, userId, approvedByUserId: null, CancellationToken.None));
    }

    /// <summary>Alta en ventanilla (nace activa).</summary>
    protected Task<MembershipDto> CreateApproved(Guid planId, Guid? holderUserId = null) =>
        Memberships(r => r.CreateMembership(
            planId, holderUserId ?? Guid.NewGuid(), AdultBirthDate, AdminId, AdminId, CancellationToken.None));

    protected Task<MembershipDto> Approve(Guid membershipId, Guid? newPlanId = null) =>
        Memberships(r => r.Approve(membershipId, AdminId, newPlanId, AdultBirthDate, CancellationToken.None));

    protected Task<MembershipDto> Get(Guid membershipId) =>
        Memberships(r => r.GetMembership(membershipId, CancellationToken.None));

    protected Task<MembershipDto> AddAccountMember(Guid membershipId, Guid userId, bool byAdmin) =>
        Memberships(r => r.AddMemberWithAccount(membershipId, userId, byAdmin, CancellationToken.None));

    protected Task<MembershipDto> AddMinor(
        Guid membershipId, string firstName = "Lucía", string lastName = "Pérez", DateOnly? birthDate = null, bool byAdmin = true) =>
        Memberships(r => r.AddMinor(
            membershipId, new AddMinorRequest(firstName, lastName, birthDate ?? Today.AddYears(-8), Gender.Female), byAdmin, CancellationToken.None));

    /// <summary>El miembro con esa cuenta (o el menor con ese nombre) de la afiliación.</summary>
    protected static MemberDto Member(MembershipDto membership, Guid userId) => membership.Members.Single(m => m.UserId == userId);

    protected static MemberDto Minor(MembershipDto membership, string firstName) =>
        membership.Members.Single(m => m.UserId == null && m.FirstName == firstName);

    // --- Inscripciones ---------------------------------------------------------------------------

    /// <summary>Categoría disponible y mixta, sin límites de edad (lo que el servicio arma desde Sports).</summary>
    protected static EnrollmentCategoryDto Category(
        Guid? sportId = null, Guid? categoryId = null, CategoryGender gender = CategoryGender.Mixed, int? minAge = null, int? maxAge = null,
        bool isAvailable = true) =>
        new(categoryId ?? Guid.NewGuid(), sportId ?? Guid.NewGuid(), gender, minAge, maxAge, isAvailable);

    /// <summary>Inscribe como un Admin (nace activa) o como el propio socio (pendiente).</summary>
    protected Task<MembershipDto> Enroll(Guid membershipId, Guid memberId, EnrollmentCategoryDto? category = null, bool byAdmin = true)
    {
        var requestedBy = byAdmin ? AdminId : Guid.NewGuid();
        return Memberships(r => r.Enroll(
            membershipId, memberId, category ?? Category(), Gender.Female, sportAge: 14, requestedBy, byAdmin ? AdminId : null, CancellationToken.None));
    }

    /// <summary>La inscripción más reciente del miembro.</summary>
    protected static EnrollmentDto LastEnrollment(MembershipDto membership, Guid memberId) =>
        membership.Members.Single(m => m.Id == memberId).Enrollments[0];
}
