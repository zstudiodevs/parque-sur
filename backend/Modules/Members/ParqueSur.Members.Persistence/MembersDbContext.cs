using Microsoft.EntityFrameworkCore;
using ParqueSur.Shared.Infrastructure.Persistence;
using ParqueSur.Members.Domain.Entities;
using ParqueSur.Members.Persistence.Configurations;

namespace ParqueSur.Members.Persistence;

internal class MembersDbContext(DbContextOptions<MembersDbContext> options) : DbContext(options)
{
    /// <summary>Secuencia de SQL Server para los números de socio (se asignan al aprobar a cada miembro).</summary>
    public const string MemberNumberSequence = "MemberNumbers";

    public DbSet<MembershipPlan> Plans => Set<MembershipPlan>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<SportEnrollment> Enrollments => Set<SportEnrollment>();
    public DbSet<CoachAssignment> CoachAssignments => Set<CoachAssignment>();
    public DbSet<SportCommitteeAssignment> SportCommitteeAssignments => Set<SportCommitteeAssignment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(DependencyInjection.Schema);
        builder.HasPostgresExtension(PostgresExtensions.CaseInsensitiveText);
        builder.HasSequence<long>(MemberNumberSequence)
            .StartsAt(1)
            .IncrementsBy(1);

        builder.ApplyConfiguration(new MembershipPlanEntityTypeConfiguration());
        builder.ApplyConfiguration(new PlanFeeEntityTypeConfiguration());
        builder.ApplyConfiguration(new MembershipEntityTypeConfiguration());
        builder.ApplyConfiguration(new MemberEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportEnrollmentEntityTypeConfiguration());
        builder.ApplyConfiguration(new CoachAssignmentEntityTypeConfiguration());
        builder.ApplyConfiguration(new SportCommitteeAssignmentEntityTypeConfiguration());
    }
}
