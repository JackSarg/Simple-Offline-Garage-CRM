namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// Base class for all database entities with standard audit fields.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
