using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Proxy.Server.Data;

public class ProxyDbContext(DbContextOptions<ProxyDbContext> options) : DbContext(options)
{
	public DbSet<Mcp> Mcps => Set<Mcp>();
	public DbSet<PendingAuthorization> PendingAuthorizations => Set<PendingAuthorization>();

	protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
	{
		configurationBuilder.Properties<DateTime>().HaveConversion<UtcConverter>();
		configurationBuilder.Properties<Enum>().HaveConversion<string>();
	}

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Mcp>(mcp =>
		{
			mcp.ComplexCollection(m => m.Headers, headers => headers.ToJson());
			mcp.ComplexProperty(m => m.OAuth);
		});

		modelBuilder.Entity<PendingAuthorization>(pending =>
		{
			pending.HasKey(p => p.State);
			pending.HasOne<Mcp>().WithMany().HasForeignKey(p => p.McpId).OnDelete(DeleteBehavior.Cascade);
		});
	}

	public override int SaveChanges(bool acceptAllChangesOnSuccess)
	{
		StampUpdatedAt();
		return base.SaveChanges(acceptAllChangesOnSuccess);
	}

	public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
	{
		StampUpdatedAt();
		return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
	}

	void StampUpdatedAt()
	{
		var now = DateTime.UtcNow;
		foreach (var entry in ChangeTracker.Entries<Mcp>())
			if (entry.State is EntityState.Added or EntityState.Modified)
				entry.Entity.UpdatedAt = now;
	}

	// SQLite has no date type, so a read DateTime comes back without a Kind: every DateTime is stored and read as UTC
	class UtcConverter() : ValueConverter<DateTime, DateTime>(
		value => value.ToUniversalTime(),
		value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
