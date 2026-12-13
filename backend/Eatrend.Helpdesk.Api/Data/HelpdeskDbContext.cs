using Eatrend.Helpdesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Eatrend.Helpdesk.Api.Data;

public sealed class HelpdeskDbContext(DbContextOptions<HelpdeskDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<PriorityMatrixSetting> PriorityMatrixSettings => Set<PriorityMatrixSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasKey(ticket => ticket.Id);
            entity.HasIndex(ticket => ticket.IdempotencyKey).IsUnique();
            entity.HasIndex(ticket => ticket.ContentHash).IsUnique();
            entity.Property(ticket => ticket.ReporterName).HasMaxLength(100);
            entity.Property(ticket => ticket.ReporterEmail).HasMaxLength(254);
            entity.Property(ticket => ticket.Location).HasMaxLength(100);
            entity.Property(ticket => ticket.Title).HasMaxLength(150);
            entity.Property(ticket => ticket.Description).HasMaxLength(4000);
            entity.Property(ticket => ticket.ContentHash).HasMaxLength(64);
            entity.Property(ticket => ticket.IdempotencyKey).HasMaxLength(100);
        });
    }
}
