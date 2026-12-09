using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParqueSur.Members.Persistence;
using ParqueSur.Members.Persistence.Tests;
using ParqueSur.Testing;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(MembersDatabaseFixture))]
// Los tests comparten la base y la vacían al empezar: no pueden correr en paralelo
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace ParqueSur.Members.Persistence.Tests;

public class MembersDatabaseFixture() : DatabaseFixture(
    "Members",
    "\"Members\".\"SportCommitteeAssignments\"",
    "\"Members\".\"CoachAssignments\"",
    "\"Members\".\"Enrollments\"",
    "\"Members\".\"Members\"",
    "\"Members\".\"Memberships\"",
    "\"Members\".\"PlanFees\"",
    "\"Members\".\"Plans\"")
{
    protected override void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddMembersPersistence(configuration);
}
