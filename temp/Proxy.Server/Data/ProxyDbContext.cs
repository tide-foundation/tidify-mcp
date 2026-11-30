using Microsoft.EntityFrameworkCore;

namespace Proxy.Server.Data;

public class ProxyDbContext(DbContextOptions<ProxyDbContext> options) : DbContext(options)
{
	public DbSet<Mcp> Mcps => Set<Mcp>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<Mcp>(mcp =>
		{
			mcp.ComplexCollection(m => m.Headers, headers => headers.ToJson());
			// SQLite has no date type, so a read DateTime comes back without a Kind: mark it UTC again
			mcp.Property(m => m.UpdatedAt).HasConversion(
				value => value.ToUniversalTime(),
				value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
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
}
