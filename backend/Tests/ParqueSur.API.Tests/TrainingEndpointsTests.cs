using System.Net;
using System.Net.Http.Json;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Notifications.Contracts.Dtos;
using ParqueSur.Notifications.Contracts.Enums;
using ParqueSur.Schedule.Contracts.Dtos;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.API.Tests;

/// <summary>Entrenamientos de punta a punta: Schedule con Members, Users, Sports y Notifications reales.</summary>
public class TrainingEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    /// <summary>El reloj de los tests arranca el domingo 27/09/2026: el martes que viene es el 29.</summary>
    private static readonly DateOnly Tuesday = new(2026, 9, 29);

    [Fact]
    public async Task CoachSchedules_PlayerSeesItInTheWeek_AndIsToldWhenItIsCancelled()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (_, category) = await CreateSport(admin.Client);
        var coach = await SignIn("coach@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, coach, plan.Id);
        var player = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, player, plan.Id);
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{membership.Members[0].Id}/enrollments", new EnrollRequest(category.Id), Json, Ct));
        await Read<CoachAssignmentDto>(await admin.Client.PostAsJsonAsync(
            "/api/Coaches", new AssignCoachRequest(coach.Email, category.Id, CoachRole.HeadCoach, null), Json, Ct));

        // La jugadora no gestiona horarios
        var request = new CreateTrainingSlotRequest(category.Id, DayOfWeek.Tuesday, new TimeOnly(18, 0), new TimeOnly(19, 30), "Cancha 2");
        await Problem(await player.Client.PostAsJsonAsync("/api/Trainings", request, Json, Ct), HttpStatusCode.Forbidden, "NotMatchManager");

        var slot = await Read<TrainingSlotDto>(await coach.Client.PostAsJsonAsync("/api/Trainings", request, Json, Ct), HttpStatusCode.Created);

        var week = await Read<IReadOnlyList<TrainingOccurrenceDto>>(await player.Client.GetAsync("/api/Trainings/me", Ct));
        var tuesday = Assert.Single(week);
        Assert.Equal((Tuesday, new TimeOnly(18, 0), false, false, "Juana Pérez"),
            (tuesday.Date, tuesday.StartTime, tuesday.IsCancelled, tuesday.CanManage, Assert.Single(tuesday.Players)));

        await Read<TrainingSlotDto>(await coach.Client.PostAsJsonAsync(
            $"/api/Trainings/{slot.Id}/cancellations", new CancelTrainingRequest(Tuesday, "Lluvia"), Json, Ct));

        Assert.True(Assert.Single(await Read<IReadOnlyList<TrainingOccurrenceDto>>(await player.Client.GetAsync("/api/Trainings/me", Ct))).IsCancelled);
        var notice = (await Read<PagedResult<NotificationDto>>(await player.Client.GetAsync("/api/Notifications", Ct))).Items[0];
        Assert.Equal((NotificationType.TrainingCancelled, "Se suspende el entrenamiento: Primera"), (notice.Type, notice.Title));

        // Se restablece por la fecha en la ruta
        var restored = await Read<TrainingSlotDto>(await coach.Client.DeleteAsync($"/api/Trainings/{slot.Id}/cancellations/2026-09-29", Ct));
        Assert.Empty(restored.Cancellations);
        Assert.Single(await Read<IReadOnlyList<TrainingSlotDto>>(await coach.Client.GetAsync($"/api/Trainings?categoryId={category.Id}", Ct)));
    }

    [Fact]
    public async Task Create_EndBeforeStart_ReturnsBadRequest()
    {
        var admin = await SignInAdmin();
        var (_, category) = await CreateSport(admin.Client);

        await Problem(
            await admin.Client.PostAsJsonAsync("/api/Trainings",
                new CreateTrainingSlotRequest(category.Id, DayOfWeek.Tuesday, new TimeOnly(19, 0), new TimeOnly(18, 0), null), Json, Ct),
            HttpStatusCode.BadRequest,
            "TrainingEndBeforeStart");
    }
}
