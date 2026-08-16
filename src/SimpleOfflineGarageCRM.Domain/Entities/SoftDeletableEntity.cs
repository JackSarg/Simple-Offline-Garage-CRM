namespace SimpleOfflineGarageCRM.Domain.Entities;

/// <summary>
/// Base class for entities that support soft deletion.
/// Records are never physically removed; IsDeleted hides them from queries.
/// </summary>
public abstract class SoftDeletableEntity : BaseEntity
{
    public bool IsDeleted { get; set; }
}
