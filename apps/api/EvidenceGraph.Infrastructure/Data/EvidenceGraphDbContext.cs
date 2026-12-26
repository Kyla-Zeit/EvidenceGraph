using EvidenceGraph.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvidenceGraph.Infrastructure.Data;

/// <summary>
/// Authoritative system of record (PostgreSQL in Docker Compose, in-memory
/// for tests). Neo4j is a derived projection rebuilt from this store; see
/// docs/adrs/ADR-001 and ADR-002.
/// </summary>
public class EvidenceGraphDbContext : DbContext
{
    public EvidenceGraphDbContext(DbContextOptions<EvidenceGraphDbContext> options)
        : base(options)
    {
    }

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<InvestigationCase> Cases => Set<InvestigationCase>();
    public DbSet<EvidenceItem> EvidenceItems => Set<EvidenceItem>();
    public DbSet<EvidenceChunk> EvidenceChunks => Set<EvidenceChunk>();
    public DbSet<Entity> Entities => Set<Entity>();
    public DbSet<EntityMention> EntityMentions => Set<EntityMention>();
    public DbSet<Relationship> Relationships => Set<Relationship>();
    public DbSet<InvestigativeEvent> Events => Set<InvestigativeEvent>();
    public DbSet<ContradictionCandidate> Contradictions => Set<ContradictionCandidate>();
    public DbSet<InvestigativeNote> Notes => Set<InvestigativeNote>();
    public DbSet<InvestigativeHypothesis> Hypotheses => Set<InvestigativeHypothesis>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AiAnalysisRun> AiAnalysisRuns => Set<AiAnalysisRun>();
    public DbSet<AiRetrievedContext> AiRetrievedContexts => Set<AiRetrievedContext>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<InvestigationCase>(e =>
        {
            e.HasIndex(c => c.CaseNumber).IsUnique();
            e.HasOne(c => c.LeadInvestigator)
                .WithMany(u => u.LeadCases)
                .HasForeignKey(c => c.LeadInvestigatorId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EvidenceItem>(e =>
        {
            e.HasIndex(i => new { i.CaseId, i.EvidenceNumber }).IsUnique();
            e.HasOne(i => i.Case)
                .WithMany(c => c.EvidenceItems)
                .HasForeignKey(i => i.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(i => i.UploadedByUser)
                .WithMany(u => u.UploadedEvidence)
                .HasForeignKey(i => i.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.ParentEvidence)
                .WithMany(i => i.Derivatives)
                .HasForeignKey(i => i.ParentEvidenceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EvidenceChunk>(e =>
        {
            e.HasIndex(c => new { c.EvidenceId, c.ChunkIndex }).IsUnique();
            e.HasOne(c => c.Evidence)
                .WithMany(i => i.Chunks)
                .HasForeignKey(c => c.EvidenceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Entity>(e =>
        {
            e.HasOne(en => en.Case)
                .WithMany(c => c.Entities)
                .HasForeignKey(en => en.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(en => en.ConfirmedByUser)
                .WithMany()
                .HasForeignKey(en => en.ConfirmedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EntityMention>(e =>
        {
            e.HasOne(m => m.Entity)
                .WithMany(en => en.Mentions)
                .HasForeignKey(m => m.EntityId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Evidence)
                .WithMany(i => i.Mentions)
                .HasForeignKey(m => m.EvidenceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Chunk)
                .WithMany(c => c.Mentions)
                .HasForeignKey(m => m.ChunkId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Relationship>(e =>
        {
            e.HasOne(r => r.Case)
                .WithMany(c => c.Relationships)
                .HasForeignKey(r => r.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.SourceEntity)
                .WithMany(en => en.SourceRelationships)
                .HasForeignKey(r => r.SourceEntityId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.TargetEntity)
                .WithMany(en => en.TargetRelationships)
                .HasForeignKey(r => r.TargetEntityId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Evidence)
                .WithMany(i => i.ProvenanceRelationships)
                .HasForeignKey(r => r.EvidenceId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<InvestigativeEvent>(e =>
        {
            e.HasOne(ev => ev.Case)
                .WithMany(c => c.Events)
                .HasForeignKey(ev => ev.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(ev => ev.SourceEvidence)
                .WithMany(i => i.ProvenanceEvents)
                .HasForeignKey(ev => ev.SourceEvidenceId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ContradictionCandidate>(e =>
        {
            e.HasOne(c => c.Case)
                .WithMany(cs => cs.Contradictions)
                .HasForeignKey(c => c.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvestigativeNote>(e =>
        {
            e.HasOne(n => n.Case)
                .WithMany(c => c.Notes)
                .HasForeignKey(n => n.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(n => n.AuthorUser)
                .WithMany()
                .HasForeignKey(n => n.AuthorUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvestigativeHypothesis>(e =>
        {
            e.HasOne(h => h.Case)
                .WithMany(c => c.Hypotheses)
                .HasForeignKey(h => h.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditEvent>(e =>
        {
            e.HasKey(a => a.AuditId);
            e.HasIndex(a => a.SequenceNumber).IsUnique();
            e.HasOne(a => a.User)
                .WithMany(u => u.AuditEvents)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Case)
                .WithMany(c => c.AuditEvents)
                .HasForeignKey(a => a.CaseId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AiAnalysisRun>(e =>
        {
            e.HasOne(r => r.Case)
                .WithMany(c => c.AiRuns)
                .HasForeignKey(r => r.CaseId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AiRetrievedContext>(e =>
        {
            e.HasOne(c => c.AiRun)
                .WithMany(r => r.RetrievedContexts)
                .HasForeignKey(c => c.AiRunId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Evidence)
                .WithMany()
                .HasForeignKey(c => c.EvidenceId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Chunk)
                .WithMany(ch => ch.RetrievedInRuns)
                .HasForeignKey(c => c.ChunkId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
