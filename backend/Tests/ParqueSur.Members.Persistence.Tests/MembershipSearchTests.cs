using ParqueSur.Members.Contracts.Dtos;
using ParqueSur.Members.Contracts.Enums;
using ParqueSur.Shared.Pagination;

namespace ParqueSur.Members.Persistence.Tests;

public class MembershipSearchTests(MembersDatabaseFixture fixture) : MembersTest(fixture)
{
    private record Dataset(MembershipDto Pending, MembershipDto Active, MembershipDto Cancelled, Guid PendingHolderId, Guid ActiveHolderId);

    /// <summary>
    /// En este orden: una pendiente; una activa con un socio pendiente, la menor "Lucía Fernández" y una inscripción
    /// pendiente del titular; y una cancelada.
    /// </summary>
    private async Task<Dataset> CreateDataset()
    {
        var plan = await CreatePlan();
        var pendingHolderId = Guid.NewGuid();
        var pending = await Request(plan.Id, pendingHolderId);

        var activeHolderId = Guid.NewGuid();
        var active = await CreateApproved(plan.Id, activeHolderId);
        await AddAccountMember(active.Id, Guid.NewGuid(), byAdmin: false);
        await AddMinor(active.Id, "Lucía", "Fernández");
        await Enroll(active.Id, active.Members[0].Id, byAdmin: false);

        var cancelled = await CreateApproved(plan.Id);
        await Memberships(r => r.Cancel(cancelled.Id, CancellationToken.None));

        return new Dataset(pending, active, cancelled, pendingHolderId, activeHolderId);
    }

    private Task<PagedResult<MembershipSummaryDto>> Search(
        MembershipStatus? status = null, bool pendingMembers = false, IReadOnlyCollection<Guid>? userIds = null, string? search = null,
        int page = 1, int pageSize = 20) =>
        Memberships(r => r.SearchMemberships(status, pendingMembers, userIds, search, page, pageSize, CancellationToken.None));

    [Fact]
    public async Task Search_WithoutFilters_NewestFirst()
    {
        var data = await CreateDataset();

        var result = await Search();

        Assert.Equal(3, result.Total);
        Assert.Equal([data.Cancelled.Id, data.Active.Id, data.Pending.Id], result.Items.Select(m => m.Id));
    }

    [Fact]
    public async Task Search_ReturnsSummaryCounts()
    {
        var data = await CreateDataset();

        var active = (await Search(MembershipStatus.Active)).Items.Single();

        Assert.Equal(
            new MembershipSummaryDto(
                data.Active.Id, MembershipStatus.Active, "Grupo familiar", PlanKind.Family, data.ActiveHolderId, string.Empty, string.Empty,
                MemberCount: 3, PendingMemberCount: 1, PendingEnrollmentCount: 1, active.RequestedAt),
            active);
    }

    [Theory]
    [InlineData(MembershipStatus.Pending, 1)]
    [InlineData(MembershipStatus.Active, 1)]
    [InlineData(MembershipStatus.Cancelled, 1)]
    [InlineData(MembershipStatus.Suspended, 0)]
    public async Task Search_ByStatus(MembershipStatus status, int expected)
    {
        await CreateDataset();

        var result = await Search(status);

        Assert.Equal(expected, result.Total);
        Assert.All(result.Items, m => Assert.Equal(status, m.Status));
    }

    [Fact]
    public async Task Search_WithPendingMembers()
    {
        var data = await CreateDataset();

        var result = await Search(pendingMembers: true);

        // La solicitud pendiente también cuenta: su titular está pendiente
        Assert.Equal([data.Active.Id, data.Pending.Id], result.Items.Select(m => m.Id));
    }

    [Fact]
    public async Task Search_ByUserIdsResolvedInUsers()
    {
        var data = await CreateDataset();

        var result = await Search(userIds: [data.PendingHolderId], search: "juana");

        Assert.Equal([data.Pending.Id], result.Items.Select(m => m.Id));
    }

    [Theory]
    [InlineData("Fernán")]
    [InlineData(" lucía ")]
    [InlineData("FERNÁNDEZ")]
    public async Task Search_ByMinorName_IgnoresCase(string search)
    {
        var data = await CreateDataset();

        var result = await Search(userIds: [], search: search);

        Assert.Equal([data.Active.Id], result.Items.Select(m => m.Id));
    }

    [Fact]
    public async Task Search_NoMatches_ReturnsEmpty()
    {
        await CreateDataset();

        var result = await Search(userIds: null, search: "zzz");

        Assert.Equal(0, result.Total);
        Assert.Empty(result.Items);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("Luc_a")]
    public async Task Search_WildcardsAreLiteral(string search)
    {
        await CreateDataset();

        Assert.Equal(0, (await Search(userIds: [], search: search)).Total);
    }

    [Fact]
    public async Task Search_BlankText_IsIgnored()
    {
        await CreateDataset();

        Assert.Equal(3, (await Search(userIds: [], search: "   ")).Total);
    }

    [Theory]
    [InlineData(1, 2, 1, 2, 2)]
    [InlineData(2, 2, 2, 2, 1)]
    [InlineData(3, 2, 3, 2, 0)]
    [InlineData(0, 0, 1, 1, 1)]
    [InlineData(-1, 1000, 1, 100, 3)]
    public async Task Search_PagesAndClampsArguments(int page, int pageSize, int expectedPage, int expectedPageSize, int expectedItems)
    {
        await CreateDataset();

        var result = await Search(page: page, pageSize: pageSize);

        Assert.Equal((3, expectedPage, expectedPageSize, expectedItems), (result.Total, result.Page, result.PageSize, result.Items.Count));
    }
}
