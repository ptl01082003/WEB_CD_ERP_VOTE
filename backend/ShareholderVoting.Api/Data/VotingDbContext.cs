using Microsoft.EntityFrameworkCore;
using ShareholderVoting.Api.Domain;

namespace ShareholderVoting.Api.Data;

public sealed class VotingDbContext(DbContextOptions<VotingDbContext> options) : DbContext(options)
{
    public DbSet<Meeting> Meetings => Set<Meeting>();
    public DbSet<User> Users => Set<User>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportBatchRow> ImportBatchRows => Set<ImportBatchRow>();
    public DbSet<ShareholderSnapshot> ShareholderSnapshots => Set<ShareholderSnapshot>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<Resolution> Resolutions => Set<Resolution>();
    public DbSet<ResolutionOption> ResolutionOptions => Set<ResolutionOption>();
    public DbSet<Vote> Votes => Set<Vote>();
    public DbSet<VoteSelection> VoteSelections => Set<VoteSelection>();
    public DbSet<VoteAggregate> VoteAggregates => Set<VoteAggregate>();
    public DbSet<QuorumSnapshot> QuorumSnapshots => Set<QuorumSnapshot>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<ProxyAuthorization> ProxyAuthorizations => Set<ProxyAuthorization>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Meeting>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.TotalEligibleShares).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(x => x.Username).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<ImportBatch>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.ImportBatches).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<ImportBatchRow>(entity =>
        {
            entity.HasOne(x => x.ImportBatch).WithMany(x => x.Rows).HasForeignKey(x => x.ImportBatchId);
            entity.Property(x => x.ShareQuantity).HasPrecision(20, 4);
            entity.Property(x => x.VotingWeight).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<ShareholderSnapshot>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.ShareholderSnapshots).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.ImportBatch).WithMany().HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.MeetingId, x.ShareholderCode }).IsUnique();
            entity.HasIndex(x => new { x.MeetingId, x.VotingEligible });
            entity.Property(x => x.ShareQuantity).HasPrecision(20, 4);
            entity.Property(x => x.VotingWeight).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.Tickets).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Snapshot).WithMany(x => x.Tickets).HasForeignKey(x => x.SnapshotId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => x.Sid).IsUnique();
            entity.HasIndex(x => x.TokenHash).IsUnique();
            entity.HasIndex(x => new { x.MeetingId, x.SnapshotId, x.Status });
            entity.HasIndex(x => new { x.MeetingId, x.SnapshotId }).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<CheckIn>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.CheckIns).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Snapshot).WithMany(x => x.CheckIns).HasForeignKey(x => x.SnapshotId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Ticket).WithMany().HasForeignKey(x => x.TicketId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.MeetingId, x.SnapshotId }).IsUnique();
            entity.HasIndex(x => new { x.MeetingId, x.TicketId }).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<Resolution>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.Resolutions).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.MeetingId, x.Code }).IsUnique();
            entity.Property(x => x.ThresholdPercent).HasPrecision(5, 2);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<ResolutionOption>(entity =>
        {
            entity.HasOne(x => x.Resolution).WithMany(x => x.Options).HasForeignKey(x => x.ResolutionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.ResolutionId, x.Code }).IsUnique();
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.HasIndex(x => new { x.ResolutionId, x.SnapshotId, x.VoteRound }).IsUnique();
            entity.HasIndex(x => new { x.MeetingId, x.SnapshotId });
            entity.Property(x => x.Weight).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<VoteSelection>(entity =>
        {
            entity.HasOne(x => x.Vote).WithMany(x => x.Selections).HasForeignKey(x => x.VoteId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.ResolutionOption).WithMany().HasForeignKey(x => x.ResolutionOptionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.VoteId, x.ResolutionOptionId }).IsUnique();
            entity.Property(x => x.SelectedWeight).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<VoteAggregate>(entity =>
        {
            entity.HasIndex(x => new { x.ResolutionId, x.ResolutionOptionId }).IsUnique();
            entity.Property(x => x.AggregatedWeight).HasPrecision(20, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<QuorumSnapshot>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.QuorumSnapshots).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.MeetingId, x.CapturedAtUtc });
            entity.Property(x => x.PresentShares).HasPrecision(20, 4);
            entity.Property(x => x.EligibleShares).HasPrecision(20, 4);
            entity.Property(x => x.QuorumPercentByShareholders).HasPrecision(9, 4);
            entity.Property(x => x.QuorumPercentByShares).HasPrecision(9, 4);
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(x => new { x.MeetingId, x.CreatedAtUtc });
            entity.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAtUtc });
            entity.HasIndex(x => x.CorrelationId);
        });

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.HasIndex(x => new { x.MeetingId, x.Channel, x.Status });
            entity.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<ProxyAuthorization>(entity =>
        {
            entity.HasOne(x => x.Meeting).WithMany(x => x.ProxyAuthorizations).HasForeignKey(x => x.MeetingId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.GrantorSnapshot).WithMany(x => x.ProxyAuthorizations).HasForeignKey(x => x.GrantorSnapshotId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(x => new { x.MeetingId, x.GrantorSnapshotId, x.Status });
            entity.HasIndex(x => new { x.MeetingId, x.Status, x.EffectiveFromUtc });
            entity.Property(x => x.RowVersion).IsRowVersion();
        });
    }
}
