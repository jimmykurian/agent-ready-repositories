using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkItems.Domain;

namespace WorkItems.Infrastructure.Persistence;

internal sealed class WorkItemConfiguration : IEntityTypeConfiguration<WorkItem>
{
    public void Configure(EntityTypeBuilder<WorkItem> builder)
    {
        builder.ToTable("work_items");

        builder.HasKey(workItem => workItem.Id);

        builder.Property(workItem => workItem.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(workItem => workItem.Title)
            .HasColumnName("title")
            .HasMaxLength(WorkItem.MaxTitleLength)
            .IsRequired();

        builder.Property(workItem => workItem.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(workItem => workItem.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(workItem => workItem.CompletedAtUtc)
            .HasColumnName("completed_at_utc");

        builder.HasIndex(workItem => workItem.CreatedAtUtc);
    }
}
