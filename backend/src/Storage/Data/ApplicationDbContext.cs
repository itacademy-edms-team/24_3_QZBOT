using Backend.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Backend.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityUserContext<ApplicationUser>(options)
{
    public DbSet<AnalysisRun> AnalysisRuns => Set<AnalysisRun>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<CourtCase> CourtCases => Set<CourtCase>();
    public DbSet<HttpRequestLog> HttpRequestLogs => Set<HttpRequestLog>();
    public DbSet<CourtCaseStatus> CourtCaseStatuses => Set<CourtCaseStatus>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AnalysisRun>(entity =>
        {
            entity.HasOne<Document>().WithMany().HasForeignKey(run => run.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<CourtCase>().WithMany().HasForeignKey(run => run.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(run => new { run.DocumentId, run.CreatedAt });
            entity.HasIndex(run => new { run.CaseId, run.CreatedAt });
            entity.ToTable(table => table.HasCheckConstraint("CK_AnalysisRuns_Target",
                "([DocumentId] IS NULL AND [CaseId] IS NOT NULL) OR ([DocumentId] IS NOT NULL AND [CaseId] IS NULL)"));
        });

        builder.Entity<ArchiveUpload>(entity =>
        {
            entity.ToTable("ArchiveUploads");
            entity.Property(upload => upload.Note).HasMaxLength(Document.MaxNoteLength);
        });

        builder.Entity<CourtCase>(entity =>
        {
            entity.Property(item => item.Title).HasMaxLength(255);
            entity.HasIndex(item => new { item.OwnerId, item.CreatedAt });
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(item => item.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<CourtCaseStatus>()
                .WithMany()
                .HasForeignKey(item => item.StatusId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<HttpRequestLog>(entity =>
        {
            entity.Property(log => log.Method).HasMaxLength(32);
            entity.Property(log => log.RouteTemplate).HasMaxLength(512);
            entity.Property(log => log.TraceId).HasMaxLength(128);
            entity.Property(log => log.RequestHeaders).HasMaxLength(2048);
            entity.Property(log => log.RequestBody).HasMaxLength(2048);
            entity.Property(log => log.UserId).HasMaxLength(450);
            entity.HasIndex(log => log.StartedAtUtc);
        });

        builder.Entity<Document>(entity =>
        {
            entity.Property(document => document.Note).HasMaxLength(Document.MaxNoteLength);
            entity.HasOne(document => document.ArchiveUpload)
                .WithMany()
                .HasForeignKey(document => document.ArchiveUploadId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasKey(document => document.Id);
            entity.Property(document => document.OwnerId).IsRequired();
            entity.Property(document => document.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(document => document.StorageKey).HasMaxLength(128).IsRequired();
            entity.Property(document => document.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(document => document.Sha256).HasMaxLength(64).IsRequired();
            entity.Property(document => document.UploadedAt).IsRequired();

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(document => document.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(document => document.StorageKey).IsUnique();
            entity.HasIndex(document => new { document.OwnerId, document.UploadedAt });
            entity.HasIndex(document => document.CaseId);
            entity.HasOne(document => document.Case)
                .WithMany(item => item.Documents)
                .HasForeignKey(document => document.CaseId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(table => table.HasCheckConstraint("CK_Documents_SizeBytes", "[SizeBytes] > 0"));
        });

        builder.Entity<CourtCaseStatus>(entity =>
        {
            entity.Property(status => status.Name).HasMaxLength(CourtCaseStatus.MaxNameLength);
            entity.Property(status => status.NormalizedName).HasMaxLength(CourtCaseStatus.MaxNameLength);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(status => status.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(status => new { status.OwnerId, status.NormalizedName })
                .IsUnique()
                .HasFilter("[OwnerId] IS NOT NULL");

            entity.HasData(
                new CourtCaseStatus
                {
                    Id = CourtCaseStatus.InProgressId,
                    Name = CourtCaseStatus.InProgressName,
                    NormalizedName = CourtCaseStatus.InProgressName.ToUpperInvariant()
                },
                new CourtCaseStatus
                {
                    Id = CourtCaseStatus.CompletedId,
                    Name = CourtCaseStatus.CompletedName,
                    NormalizedName = CourtCaseStatus.CompletedName.ToUpperInvariant()
                });
        });
    }
}
