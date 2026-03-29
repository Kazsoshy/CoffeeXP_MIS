namespace CoffeeXP_MIS.Services;

/// <summary>
/// Archive and soft-delete operations. Reusable, production-ready.
/// </summary>
public interface IArchiveService
{
    /// <summary>
    /// Soft-deletes a product: sets IsActive=false, DeletedAt=now. Does not hard delete.
    /// </summary>
    Task SoftDeleteProductAsync(int productId, CancellationToken ct = default);

    /// <summary>
    /// Archives a category: sets IsActive=false, DeletedAt=now. Fails if any product uses this category.
    /// </summary>
    Task SoftDeleteCategoryAsync(int categoryId, CancellationToken ct = default);

    /// <summary>
    /// Restores an archived category: sets IsActive=true, DeletedAt=null.
    /// </summary>
    Task RestoreCategoryAsync(int categoryId, CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes a category. Fails if any product uses this category.
    /// </summary>
    Task PermanentlyDeleteCategoryAsync(int categoryId, CancellationToken ct = default);

    /// <summary>
    /// Deactivates a user: sets IsActive=false, DeletedAt=now, and locks the account. Does not hard delete.
    /// </summary>
    Task DeactivateUserAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Reactivates a deactivated user: sets IsActive=true, DeletedAt=null, and clears lockout.
    /// </summary>
    Task ReactivateUserAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Restores a soft-deleted product: sets IsActive=true, DeletedAt=null.
    /// </summary>
    Task RestoreProductAsync(int productId, CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes a product from the database. Fails if product has any SaleDetails (financial records).
    /// Admin/SuperAdmin only.
    /// </summary>
    Task PermanentlyDeleteProductAsync(int productId, CancellationToken ct = default);
}
