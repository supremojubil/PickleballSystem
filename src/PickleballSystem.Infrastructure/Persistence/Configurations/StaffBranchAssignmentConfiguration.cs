using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickleballSystem.Domain.Entities;
using PickleballSystem.Infrastructure.Identity;

namespace PickleballSystem.Infrastructure.Persistence.Configurations;

public class StaffBranchAssignmentConfiguration : IEntityTypeConfiguration<StaffBranchAssignment> {
    public void Configure(EntityTypeBuilder<StaffBranchAssignment> builder) {
        builder.ToTable("StaffBranchAssignments");

        builder.HasKey(assignment => assignment.Id);

        builder.HasOne(assignment => assignment.Organization)
            .WithMany()
            .HasForeignKey(assignment => assignment.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(assignment => assignment.Branch)
            .WithMany()
            .HasForeignKey(assignment => assignment.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(assignment => assignment.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(assignment => new { assignment.UserId, assignment.BranchId }).IsUnique();
        builder.HasIndex(assignment => assignment.BranchId);
    }
}
