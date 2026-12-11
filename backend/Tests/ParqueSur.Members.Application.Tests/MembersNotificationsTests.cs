using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Members.Contracts.Services;
using ParqueSur.Members.Persistence.Exceptions;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Publishing;
using ParqueSur.Shared.Enums;
using ParqueSur.Shared.ResultPattern;

namespace ParqueSur.Members.Application.Tests;

/// <summary>A quién avisan las operaciones de Members y con qué texto (el publicador es un sustituto).</summary>
public class MembersNotificationsTests : MembersServiceTest
{
    private readonly IMembershipsService membershipsService;
    private readonly IEnrollmentsService enrollmentsService;

    public MembersNotificationsTests()
    {
        membershipsService = MembershipsService();
        enrollmentsService = EnrollmentsService();
    }

    // --- Afiliaciones ------------------------------------------------------------------------------

    [Fact]
    public async Task Approve_NotifiesHolderAndMembersApprovedWithIt()
    {
        var holder = User("Juana", "Pérez");
        var partner = User("Pedro", "Gómez");
        GivenUsers(holder, partner);
        var holderMember = AccountMember(holder.Id, isHolder: true, MemberStatus.Pending);
        var partnerMember = AccountMember(partner.Id, status: MemberStatus.Pending);
        var minor = Minor() with { Status = MemberStatus.Pending };
        var before = Membership(10000, holderMember, partnerMember, minor) with { Status = MembershipStatus.Pending };
        var after = before with
        {
            Status = MembershipStatus.Active,
            Members = [.. before.Members.Select(m => m with { Status = MemberStatus.Active })],
        };
        memberships.GetMembership(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.Approve(before.Id, AdminId, null, holder.BirthDate, Arg.Any<CancellationToken>()).Returns(after);

        Success(await membershipsService.ApproveAsync(before.Id, AdminId, new ApproveMembershipRequest(null), Ct));

        Assert.Equal(2, Published().Count);
        var toHolder = PublishedTo(holder.Id);
        Assert.Equal(
            (NotificationType.MembershipApproved, "Tu afiliación fue aprobada",
                "Ya eres socio de Parque Sur con el plan Grupo familiar. Ahora puedes inscribirte a un deporte desde Mi afiliación.",
                "/membership?inscribir=true", true),
            (toHolder.Type, toHolder.Title, toHolder.Body, toHolder.Link, toHolder.SendEmail));
        var toPartner = PublishedTo(partner.Id);
        Assert.Equal(
            (NotificationType.MemberApproved,
                "Se aprobó la afiliación de Juana Pérez y ya formas parte del grupo. Ahora puedes inscribirte a un deporte desde Mi afiliación.",
                "/membership?inscribir=true", false),
            (toPartner.Type, toPartner.Body, toPartner.Link, toPartner.SendEmail));
    }

    [Fact]
    public async Task Approve_AdminApprovingOwnMembership_IsNotNotified()
    {
        var admin = User() with { Id = AdminId };
        GivenUsers(admin);
        var before = Membership(10000, AccountMember(AdminId, isHolder: true, MemberStatus.Pending)) with { Status = MembershipStatus.Pending };
        memberships.GetMembership(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.Approve(default, default, default, default, Ct).ReturnsForAnyArgs(before with { Status = MembershipStatus.Active });

        Success(await membershipsService.ApproveAsync(before.Id, AdminId, new ApproveMembershipRequest(null), Ct));

        Assert.Empty(Published());
    }

    [Fact]
    public async Task Reject_NotifiesHolderWithReason()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true, MemberStatus.Rejected))
            with { Status = MembershipStatus.Rejected, RejectionReason = "Falta el apto médico" };
        memberships.Reject(membership.Id, AdminId, "Falta el apto médico", Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.RejectAsync(membership.Id, AdminId, new RejectMembershipRequest("Falta el apto médico"), Ct));

        var notification = PublishedTo(holder.Id);
        Assert.Equal(
            (NotificationType.MembershipRejected, "Tu solicitud de afiliación fue rechazada", "Motivo: Falta el apto médico"),
            (notification.Type, notification.Title, notification.Body));
    }

    [Fact]
    public async Task Suspend_NotifiesEveryMemberWithAccountStillInTheGroup()
    {
        var holder = User();
        var partner = User("Pedro");
        var removed = User("Rita");
        GivenUsers(holder, partner, removed);
        var membership = Membership(10000,
            AccountMember(holder.Id, isHolder: true),
            AccountMember(partner.Id),
            AccountMember(removed.Id, status: MemberStatus.Removed),
            Minor()) with { Status = MembershipStatus.Suspended };
        memberships.Suspend(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.SuspendAsync(membership.Id, Ct));

        Assert.Equal([holder.Id, partner.Id], Published().Select(n => n.UserId));
        Assert.All(Published(), n => Assert.Equal(NotificationType.MembershipSuspended, n.Type));
    }

    [Fact]
    public async Task Failure_PublishesNothing()
    {
        var id = Guid.NewGuid();
        memberships.Suspend(id, Arg.Any<CancellationToken>()).ThrowsAsync(new MembershipNotFoundException(id));

        AssertFailure(await membershipsService.SuspendAsync(id, Ct), OperationErrorType.NotFound, "MembershipNotFound");
        Assert.Empty(Published());
    }

    [Fact]
    public async Task PublisherFails_OperationStillSucceeds()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true)) with { Status = MembershipStatus.Suspended };
        memberships.Suspend(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);
        notifications.PublishAsync(default!, Ct).ThrowsAsyncForAnyArgs(new InvalidOperationException("caído"));

        Assert.Equal(MembershipStatus.Suspended, Success(await membershipsService.SuspendAsync(membership.Id, Ct)).Status);
    }

    [Fact]
    public async Task Notifications_ArePublishedEvenIfTheRequestIsCancelledAfterSaving()
    {
        var holder = User();
        GivenUsers(holder);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true));
        memberships.Reactivate(membership.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.ReactivateAsync(membership.Id, Ct));

        await notifications.Received(1).PublishAsync(Arg.Any<IReadOnlyCollection<NewNotification>>(), CancellationToken.None);
    }

    // --- Miembros ----------------------------------------------------------------------------------

    [Fact]
    public async Task AddMyMemberWithAccount_NotifiesAddedUserButNotTheHolderWhoDidIt()
    {
        var holder = User("Juana", "Pérez");
        var partner = User("Pedro");
        GivenUsers(holder, partner);
        var before = Membership(10000, AccountMember(holder.Id, isHolder: true));
        var after = before with { Members = [.. before.Members, AccountMember(partner.Id, status: MemberStatus.Pending)] };
        memberships.GetCurrentMembershipOfUser(holder.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.AddMemberWithAccount(before.Id, partner.Id, false, Arg.Any<CancellationToken>()).Returns(after);

        Success(await membershipsService.AddMyMemberWithAccountAsync(holder.Id, new AddMemberWithAccountRequest(partner.Email), Ct));

        var notification = Assert.Single(Published());
        Assert.Equal(
            (partner.Id, NotificationType.MemberAdded, "Juana Pérez te sumó a su grupo"),
            (notification.UserId, notification.Type, notification.Title));
    }

    [Fact]
    public async Task RemoveMinor_ByAdmin_NotifiesHolderOnly()
    {
        var holder = User();
        GivenUsers(holder);
        var minor = Minor("Lucía") with { Status = MemberStatus.Removed };
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true), minor);
        memberships.RemoveMember(membership.Id, minor.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.RemoveMemberAsync(membership.Id, minor.Id, Ct));

        var notification = Assert.Single(Published());
        Assert.Equal(
            (holder.Id, NotificationType.MemberRemoved, "Lucía Pérez ya no forma parte de tu grupo"),
            (notification.UserId, notification.Type, notification.Title));
    }

    [Fact]
    public async Task ApproveMember_InvitesTheMemberToEnrollAndTellsTheHolder()
    {
        var holder = User("Juana", "Pérez");
        var partner = User("Pedro", "Gómez");
        GivenUsers(holder, partner);
        var partnerMember = AccountMember(partner.Id);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true), partnerMember);
        memberships.ApproveMember(membership.Id, partnerMember.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.ApproveMemberAsync(membership.Id, partnerMember.Id, Ct));

        var toPartner = PublishedTo(partner.Id);
        Assert.Equal(
            ("Se aprobó tu incorporación al grupo de Juana Pérez. Ahora puedes inscribirte a un deporte desde Mi afiliación.",
                "/membership?inscribir=true"),
            (toPartner.Body, toPartner.Link));
        var toHolder = PublishedTo(holder.Id);
        Assert.Equal(("Se aprobó a Pedro Gómez", "/membership"), (toHolder.Title, toHolder.Link));
    }

    [Fact]
    public async Task RejectMember_NotifiesMemberAndHolder()
    {
        var holder = User("Juana", "Pérez");
        var partner = User("Pedro", "Gómez");
        GivenUsers(holder, partner);
        var partnerMember = AccountMember(partner.Id, status: MemberStatus.Rejected);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true), partnerMember);
        memberships.RejectMember(membership.Id, partnerMember.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await membershipsService.RejectMemberAsync(membership.Id, partnerMember.Id, Ct));

        Assert.Equal("La administración no aprobó tu incorporación al grupo de Juana Pérez.", PublishedTo(partner.Id).Body);
        Assert.Equal("No se aprobó a Pedro Gómez", PublishedTo(holder.Id).Title);
    }

    // --- Inscripciones -----------------------------------------------------------------------------

    [Fact]
    public async Task ApproveEnrollment_OfAdult_NotifiesTheMember()
    {
        var holder = User();
        var partner = User("Pedro");
        GivenUsers(holder, partner);
        var category = CategoryInfo(sportName: "Hockey", name: "Primera");
        GivenCategories(category);
        var enrollment = Enrollment(category.SportId, category.Id);
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true), AccountMember(partner.Id, enrollments: enrollment));
        memberships.ApproveEnrollment(membership.Id, enrollment.Id, AdminId, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await enrollmentsService.ApproveAsync(membership.Id, enrollment.Id, AdminId, Ct));

        var notification = Assert.Single(Published());
        Assert.Equal(
            (partner.Id, NotificationType.EnrollmentApproved, "Inscripción a Hockey aprobada", "Tu inscripción en Hockey, categoría Primera, fue aprobada.", false),
            (notification.UserId, notification.Type, notification.Title, notification.Body, notification.SendEmail));
    }

    [Fact]
    public async Task RejectEnrollment_OfMinor_NotifiesHolderWithReason()
    {
        var holder = User();
        GivenUsers(holder);
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 10");
        GivenCategories(category);
        var enrollment = Enrollment(category.SportId, category.Id, EnrollmentStatus.Rejected) with { RejectionReason = "Cupo completo" };
        var membership = Membership(10000, AccountMember(holder.Id, isHolder: true), Minor("Lucía", enrollments: enrollment));
        memberships.RejectEnrollment(membership.Id, enrollment.Id, AdminId, "Cupo completo", Arg.Any<CancellationToken>()).Returns(membership);

        Success(await enrollmentsService.RejectAsync(membership.Id, enrollment.Id, AdminId, new RejectEnrollmentRequest("Cupo completo"), Ct));

        var notification = PublishedTo(holder.Id);
        Assert.Equal(
            "La inscripción de Lucía Pérez en Hockey fue rechazada. Motivo: Cupo completo",
            notification.Body);
    }

    [Fact]
    public async Task EnrollByAdmin_NotifiesTheNewEnrollment()
    {
        var holder = User(birthDate: Today.AddYears(-30));
        GivenUsers(holder);
        var old = CategoryInfo(sportName: "Básquet", name: "Mayores", gender: CategoryGender.Mixed);
        var category = CategoryInfo(sportName: "Hockey", name: "Primera");
        GivenCategories(old, category);
        var existing = Enrollment(old.SportId, old.Id);
        var holderMember = AccountMember(holder.Id, isHolder: true, MemberStatus.Active, existing);
        var before = Membership(10000, holderMember);
        var created = Enrollment(category.SportId, category.Id) with { MemberId = holderMember.Id };
        var after = before with { Members = [holderMember with { Enrollments = [.. holderMember.Enrollments, created] }] };
        memberships.GetMembership(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.Enroll(default, default, default!, default, default, default, default, Ct).ReturnsForAnyArgs(after);

        Success(await enrollmentsService.EnrollAsync(before.Id, holderMember.Id, AdminId, new EnrollRequest(category.Id), Ct));

        Assert.Equal("Tu inscripción en Hockey, categoría Primera, ya está activa.", PublishedTo(holder.Id).Body);
    }

    // --- Bonificaciones y cambio de plan -----------------------------------------------------------

    [Fact]
    public async Task BonifyEnrollment_OfMinor_TellsTheHolderTheNewTotal()
    {
        var holder = User("Juana", "Pérez");
        GivenUsers(holder);
        var category = CategoryInfo(sportName: "Hockey", name: "Sub 10");
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, "Hockey", 5000));
        var enrollment = Bonified(Enrollment(category.SportId, category.Id));
        var membership = Membership(30000, AccountMember(holder.Id, isHolder: true), Minor("Lucía", enrollments: enrollment));
        memberships.BonifyEnrollment(membership.Id, enrollment.Id, AdminId, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await enrollmentsService.BonifyAsync(membership.Id, enrollment.Id, AdminId, Ct));

        var notification = Assert.Single(Published());
        Assert.Equal(
            (holder.Id, NotificationType.EnrollmentBonified, "Bonificamos el arancel de Hockey",
                "El arancel de Hockey de Lucía Pérez no se cobra desde la próxima cuota. Cuota mensual: $ 30.000.",
                "/membership", true),
            (notification.UserId, notification.Type, notification.Title, notification.Body, notification.Link, notification.SendEmail));
    }

    [Fact]
    public async Task RemoveBonification_TellsTheHolderItIsChargedAgain()
    {
        var holder = User("Juana", "Pérez");
        GivenUsers(holder);
        var category = CategoryInfo(sportName: "Hockey");
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, "Hockey", 5000));
        var enrollment = Enrollment(category.SportId, category.Id);
        var membership = Membership(30000, AccountMember(holder.Id, isHolder: true, enrollments: enrollment));
        memberships.RemoveEnrollmentBonification(membership.Id, enrollment.Id, Arg.Any<CancellationToken>()).Returns(membership);

        Success(await enrollmentsService.RemoveBonificationAsync(membership.Id, enrollment.Id, AdminId, Ct));

        var notification = PublishedTo(holder.Id);
        Assert.Equal(
            ("El arancel de Hockey ya no está bonificado",
                "El arancel de Hockey de Juana Pérez se cobra desde la próxima cuota. Cuota mensual: $ 35.000."),
            (notification.Title, notification.Body));
    }

    [Fact]
    public async Task ChangePlan_ToBonifiedPlan_TellsTheHolderTheNewTotal()
    {
        var holder = User("Juana", "Pérez");
        GivenUsers(holder);
        var category = CategoryInfo(sportName: "Hockey");
        GivenCategories(category);
        GivenSports(SportInfo(category.SportId, "Hockey", 5000));
        var before = Membership(30000, AccountMember(holder.Id, isHolder: true, enrollments: Enrollment(category.SportId, category.Id)));
        var after = BonifiedPlan(before with { Plan = before.Plan with { Id = Guid.NewGuid() } });
        memberships.GetMembership(before.Id, Arg.Any<CancellationToken>()).Returns(before);
        memberships.ChangePlan(before.Id, after.Plan.Id, holder.BirthDate, Arg.Any<CancellationToken>()).Returns(after);

        Success(await membershipsService.ChangePlanAsync(before.Id, AdminId, new ChangePlanRequest(after.Plan.Id), Ct));

        var notification = PublishedTo(holder.Id);
        Assert.Equal(
            (NotificationType.MembershipPlanChanged, "Cambió el plan de tu afiliación",
                "Tu afiliación pasó al plan Secretaría (la cuota social está bonificada). Cuota mensual: $ 5.000, desde la próxima cuota."),
            (notification.Type, notification.Title, notification.Body));
    }
}
