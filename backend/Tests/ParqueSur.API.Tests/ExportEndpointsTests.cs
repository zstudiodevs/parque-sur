using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.API.Export;
using ParqueSur.Billing.Application.Jobs;
using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Enums;

namespace ParqueSur.API.Tests;

/// <summary>
/// Exportación a Excel de los listados: el archivo trae todas las filas que cumplen los mismos filtros que el listado
/// (sin paginar), con las etiquetas en español. Se lee el .xlsx con ClosedXML.
/// </summary>
public class ExportEndpointsTests(ApiFixture fixture) : ApiTest(fixture)
{
    /// <summary>Encabezados y filas de la primera hoja, como texto.</summary>
    /// <param name="Formats">El formato numérico de cada columna en la primera fila de datos.</param>
    private sealed record Sheet(
        string Name, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyDictionary<string, string>> Rows, IReadOnlyDictionary<string, string> Formats)
    {
        public IEnumerable<string> Column(string header) => Rows.Select(r => r[header]);
    }

    /// <summary>El valor de la celda como texto, sin depender de la cultura: fechas dd/MM/yyyy y números invariantes.</summary>
    private static string Text(IXLCell cell) => cell.DataType switch
    {
        XLDataType.DateTime => cell.GetDateTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
        _ => cell.GetString(),
    };

    private static async Task<Sheet> ReadSheet(HttpResponseMessage response, string fileName)
    {
        await AssertStatus(response, HttpStatusCode.OK);
        Assert.Equal(ExcelExport.ContentType, response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"{fileName}-{Today:yyyy-MM-dd}.xlsx", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName);

        using var workbook = new XLWorkbook(await response.Content.ReadAsStreamAsync(Ct));
        var sheet = workbook.Worksheets.First();
        var used = sheet.RangeUsed()!;
        var headers = used.Row(1).Cells().Select(c => c.GetString()).ToList();
        var rows = used.RowsUsed().Skip(1)
            .Select(row => (IReadOnlyDictionary<string, string>)headers
                .Select((header, i) => (header, value: Text(row.Cell(i + 1))))
                .ToDictionary(x => x.header, x => x.value))
            .ToList();
        var formats = headers
            .Select((header, i) => (header, format: sheet.Cell(2, i + 1).Style.NumberFormat.Format))
            .ToDictionary(x => x.header, x => x.format);
        Assert.True(sheet.AutoFilter.IsEnabled);
        Assert.Equal(1, sheet.SheetView.SplitRow);
        return new Sheet(sheet.Name, headers, rows, formats);
    }

    private async Task<int> GenerateCharges()
    {
        await using var scope = Fixture.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MonthlyChargesJob>().RunAsync(Ct);
    }

    [Fact]
    public async Task Memberships_ExportsEveryMatchWithTheListFilters()
    {
        var admin = await SignInAdmin();
        var family = await CreatePlan(admin.Client, "Grupo familiar", PlanKind.Family);
        var individual = await CreatePlan(admin.Client, "Individual", PlanKind.Individual);
        var juana = await SignIn("juana@parquesur.test", "Juana");
        var pedro = await SignIn("pedro@parquesur.test", "Pedro", gender: Gender.Male);
        var familyMembership = await ActiveMembership(admin.Client, juana, family.Id);
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{familyMembership.Id}/members/minor",
            new AddMinorRequest("Tomás", "Pérez", Today.AddYears(-8), Gender.Male), Json, Ct));
        await ActiveMembership(admin.Client, pedro, individual.Id);

        var all = await ReadSheet(await admin.Client.GetAsync("/api/Memberships/export", Ct), "afiliaciones");

        Assert.Equal("Afiliaciones", all.Name);
        Assert.Equal(
            ["N.º de socio", "Titular", "Email", "Teléfono", "Plan", "Tipo", "Estado", "Integrantes", "Miembros", "Miembros pendientes",
             "Inscripciones pendientes", "Solicitada"],
            all.Headers);
        // Más recientes primero, con los datos de Users
        Assert.Equal(["Pedro Pérez", "Juana Pérez"], all.Column("Titular"));
        var row = all.Rows[1];
        Assert.Equal(
            ("juana@parquesur.test", "+5491123456789", "Grupo familiar", "Grupo familiar", "Activa", "Juana Pérez, Tomás Pérez", "2"),
            (row["Email"], row["Teléfono"], row["Plan"], row["Tipo"], row["Estado"], row["Integrantes"], row["Miembros"]));
        Assert.Equal(Today.ToString("dd/MM/yyyy"), row["Solicitada"]);

        // Género: Tomás (menor sin cuenta) y Pedro son varones; Juana, la única mujer
        Assert.Equal(["Pedro Pérez", "Juana Pérez"],
            (await ReadSheet(await admin.Client.GetAsync("/api/Memberships/export?gender=Male", Ct), "afiliaciones")).Column("Titular"));
        Assert.Equal(["Juana Pérez"],
            (await ReadSheet(await admin.Client.GetAsync("/api/Memberships/export?gender=Female", Ct), "afiliaciones")).Column("Titular"));
        // Plan y búsqueda
        Assert.Equal(["Pedro Pérez"],
            (await ReadSheet(await admin.Client.GetAsync($"/api/Memberships/export?planId={individual.Id}", Ct), "afiliaciones")).Column("Titular"));
        Assert.Equal(["Juana Pérez"],
            (await ReadSheet(await admin.Client.GetAsync("/api/Memberships/export?search=juana", Ct), "afiliaciones")).Column("Titular"));
        Assert.Empty((await ReadSheet(await admin.Client.GetAsync("/api/Memberships/export?status=Pending", Ct), "afiliaciones")).Rows);
    }

    [Fact]
    public async Task Memberships_ListFiltersByGenderAndPlan()
    {
        var admin = await SignInAdmin();
        var individual = await CreatePlan(admin.Client, "Individual", PlanKind.Individual);
        var juana = await SignIn("juana@parquesur.test", "Juana");
        var pedro = await SignIn("pedro@parquesur.test", "Pedro", gender: Gender.Male);
        var juanaMembership = await ActiveMembership(admin.Client, juana, individual.Id);
        await ActiveMembership(admin.Client, pedro, (await CreatePlan(admin.Client, "Otro", PlanKind.Individual)).Id);

        var women = await Read<Shared.Pagination.PagedResult<MembershipSummaryDto>>(
            await admin.Client.GetAsync($"/api/Memberships?gender=Female&planId={individual.Id}", Ct));

        Assert.Equal([juanaMembership.Id], women.Items.Select(m => m.Id));
        Assert.Equal(0, (await Read<Shared.Pagination.PagedResult<MembershipSummaryDto>>(
            await admin.Client.GetAsync($"/api/Memberships?gender=Male&planId={individual.Id}", Ct))).Total);
    }

    [Fact]
    public async Task Enrollments_ExportsWithTheStatusAndSportFilters()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (hockey, primera) = await CreateSport(admin.Client, "Hockey");
        var (_, voley) = await CreateSport(admin.Client, "Vóley");
        var juana = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, juana, plan.Id);
        var memberId = membership.Members[0].Id;
        // Hockey la da de alta el Admin (activa); vóley la pide la socia (pendiente)
        await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/{memberId}/enrollments", new EnrollRequest(primera.Id), Json, Ct));
        await Read<MembershipDto>(await juana.Client.PostAsJsonAsync(
            $"/api/Memberships/me/members/{memberId}/enrollments", new EnrollRequest(voley.Id), Json, Ct));

        var all = await ReadSheet(await admin.Client.GetAsync("/api/Enrollments/export", Ct), "inscripciones");

        Assert.Equal(["N.º de socio", "Socio", "Deporte", "Categoría", "Estado", "Bonificada", "Solicitada"], all.Headers);
        Assert.Equal(["Vóley", "Hockey"], all.Column("Deporte"));
        Assert.Equal(["Pendiente", "Inscripto"], all.Column("Estado"));
        Assert.All(all.Rows, r => Assert.Equal(("Juana Pérez", "Primera", "No"), (r["Socio"], r["Categoría"], r["Bonificada"])));
        Assert.Equal(["Hockey"],
            (await ReadSheet(await admin.Client.GetAsync($"/api/Enrollments/export?sportId={hockey.Id}", Ct), "inscripciones")).Column("Deporte"));
        Assert.Equal(["Vóley"],
            (await ReadSheet(await admin.Client.GetAsync("/api/Enrollments/export?status=Pending", Ct), "inscripciones")).Column("Deporte"));
    }

    [Fact]
    public async Task Debtors_ExportsTheDebtWithTheFilters()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client, "Individual", PlanKind.Individual, 10000);
        var juana = await SignIn("juana@parquesur.test", "Juana");
        await ActiveMembership(admin.Client, juana, plan.Id);
        await GenerateCharges();

        var sheet = await ReadSheet(await admin.Client.GetAsync("/api/Billing/debtors/export", Ct), "deudores");

        Assert.Equal(
            ["Titular", "Email", "Teléfono", "Cuotas vencidas", "Deuda vencida", "Vencimiento más viejo", "Total pendiente", "Meses adeudados"],
            sheet.Headers);
        var row = Assert.Single(sheet.Rows);
        Assert.Equal(("Juana Pérez", "juana@parquesur.test", "1", "10/09/2026", "2026-09"),
            (row["Titular"], row["Email"], row["Cuotas vencidas"], row["Vencimiento más viejo"], row["Meses adeudados"]));
        Assert.Equal(("10000", "10000"), (row["Deuda vencida"], row["Total pendiente"]));
        Assert.Equal("\"$\" #,##0.00", sheet.Formats["Deuda vencida"]);
        Assert.Empty((await ReadSheet(await admin.Client.GetAsync("/api/Billing/debtors/export?minOverdue=2", Ct), "deudores")).Rows);
        Assert.Empty((await ReadSheet(await admin.Client.GetAsync("/api/Billing/debtors/export?search=pedro", Ct), "deudores")).Rows);
    }

    [Fact]
    public async Task Roster_ExportsThePlayersMatchingTheSearch_OnlyForTheCoach()
    {
        var admin = await SignInAdmin();
        var plan = await CreatePlan(admin.Client);
        var (_, category) = await CreateSport(admin.Client);
        var coach = await SignIn("coach@parquesur.test", "Carla");
        await ActiveMembership(admin.Client, coach, plan.Id);
        var juana = await SignIn("juana@parquesur.test", "Juana");
        var membership = await ActiveMembership(admin.Client, juana, plan.Id);
        membership = await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
            $"/api/Memberships/{membership.Id}/members/minor", new AddMinorRequest("Lucía", "Pérez", Today.AddYears(-10), Gender.Female), Json, Ct));
        foreach (var member in membership.Members)
        {
            await Read<MembershipDto>(await admin.Client.PostAsJsonAsync(
                $"/api/Memberships/{membership.Id}/members/{member.Id}/enrollments", new EnrollRequest(category.Id), Json, Ct));
        }
        await Read<CoachAssignmentDto>(await admin.Client.PostAsJsonAsync(
            "/api/Coaches", new AssignCoachRequest(coach.Email, category.Id, CoachRole.HeadCoach, null), Json, Ct));
        var url = $"/api/Coaches/me/categories/{category.Id}/players/export";

        var all = await ReadSheet(await coach.Client.GetAsync(url, Ct), "plantel");

        Assert.Equal(2, all.Rows.Count);
        var lucia = all.Rows.Single(r => r["Nombre"] == "Lucía");
        Assert.Equal(("Pérez", "Activo", "No", "Juana Pérez", "juana@parquesur.test", "+5491123456789"),
            (lucia["Apellido"], lucia["Estado"], lucia["Con cuenta"], lucia["Titular"], lucia["Email del titular"], lucia["Teléfono del titular"]));
        // El buscador ignora tildes y mayúsculas, como el de la pantalla
        Assert.Equal(["Lucía"], (await ReadSheet(await coach.Client.GetAsync($"{url}?search=LUCIA", Ct), "plantel")).Column("Nombre"));
        await Problem(await juana.Client.GetAsync(url, Ct), HttpStatusCode.Forbidden, "NotCoachOfCategory");
    }
}
