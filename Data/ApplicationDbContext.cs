using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CoffeeXP_MIS.Models;
using CoffeeXP_MIS.Services;

namespace CoffeeXP_MIS.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        private readonly int? _currentBusinessId;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
            _currentBusinessId = null;
            _httpContextAccessor = null;
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantProvider tenantProvider, IHttpContextAccessor? httpContextAccessor = null)
            : base(options)
        {
            _currentBusinessId = tenantProvider?.CurrentBusinessId;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>Effective tenant at runtime: from constructor or HttpContext.Items (set by middleware). Used by query filters so each Admin only sees their business's data.</summary>
        private int? CurrentBusinessId => _currentBusinessId ?? GetBusinessIdFromHttpContext();

        public DbSet<Business> Businesses => Set<Business>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<ProductIngredient> ProductIngredients => Set<ProductIngredient>();
        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<SaleDetail> SaleDetails => Set<SaleDetail>();
        public DbSet<InventoryLog> InventoryLogs => Set<InventoryLog>();
        public DbSet<Expense> Expenses => Set<Expense>();
        public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
        public DbSet<Budget> Budgets => Set<Budget>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<StockRequest> StockRequests => Set<StockRequest>();

        public DbSet<SaleArchive> SalesArchive => Set<SaleArchive>();
        public DbSet<SaleDetailArchive> SaleDetailsArchive => Set<SaleDetailArchive>();
        public DbSet<InventoryLogArchive> InventoryLogsArchive => Set<InventoryLogArchive>();

        public DbSet<Plan> Plans => Set<Plan>();
        public DbSet<Subscription> Subscriptions => Set<Subscription>();
        public DbSet<Payment> Payments => Set<Payment>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Business>(e =>
            {
                e.ToTable("Businesses");
                e.HasKey(x => x.BusinessId);
                e.Property(x => x.BusinessName).HasMaxLength(200).IsRequired();
                e.Property(x => x.Email).HasMaxLength(256);
                e.Property(x => x.Status).HasMaxLength(50);
                e.Property(x => x.SubscriptionStatus).HasMaxLength(50);
                e.Property(x => x.TrialEndsAt).HasColumnType("datetime2(0)");
                e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
            });

            builder.Entity<Plan>(e =>
            {
                e.ToTable("Plans");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
                e.Property(x => x.Price).HasColumnType("decimal(18,2)");
                e.Property(x => x.BillingCycle).HasMaxLength(20).IsRequired();
                e.Property(x => x.Features).HasMaxLength(2000);
            });

            builder.Entity<Subscription>(e =>
            {
                e.ToTable("Subscriptions");
                e.HasKey(x => x.Id);
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.Property(x => x.StartedAt).HasColumnType("datetime2(0)");
                e.Property(x => x.EndsAt).HasColumnType("datetime2(0)");
                e.Property(x => x.PaymentProvider).HasMaxLength(100);
                e.Property(x => x.PaymentReference).HasMaxLength(200);
                e.HasOne(x => x.Business).WithMany(x => x.Subscriptions).HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Plan).WithMany(x => x.Subscriptions).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Payment>(e =>
            {
                e.ToTable("Payments");
                e.HasKey(x => x.Id);
                e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.Property(x => x.PaymentMethod).HasMaxLength(50);
                e.Property(x => x.Reference).HasMaxLength(200);
                e.Property(x => x.PaidAt).HasColumnType("datetime2(0)");
                e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
                e.HasOne(x => x.Business).WithMany(x => x.Payments).HasForeignKey(x => x.BusinessId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Subscription).WithMany(x => x.Payments).HasForeignKey(x => x.SubscriptionId).IsRequired(false).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ApplicationUser>(e =>
            {
                e.Property(x => x.FirstName).HasMaxLength(100);
                e.Property(x => x.LastName).HasMaxLength(100);
                e.Property(x => x.DeletedAt).HasColumnType("datetime2(0)");
                e.Ignore(x => x.DisplayName);
                e.HasQueryFilter(x => x.IsActive);
                e.HasOne(x => x.Business)
                    .WithMany(x => x.Users)
                    .HasForeignKey(x => x.BusinessId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Category>(e =>
            {
                e.ToTable("Categories");
                e.HasKey(x => x.CategoryId);
                e.Property(x => x.CategoryName).HasMaxLength(150).IsRequired();
                e.Property(x => x.DeletedAt).HasColumnType("datetime2(0)");
                e.HasQueryFilter(x => x.IsActive && (CurrentBusinessId == null || x.BusinessId == CurrentBusinessId));
                e.HasIndex(x => new { x.BusinessId, x.CategoryName }).HasFilter("[IsActive] = 1").IsUnique();
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Product>(e =>
            {
                e.ToTable("Products");
                e.HasKey(x => x.ProductId);
                e.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
                e.Property(x => x.Price).HasColumnType("decimal(18,2)");
                e.Property(x => x.DeletedAt).HasColumnType("datetime2(0)");
                e.HasQueryFilter(x => x.IsActive && (CurrentBusinessId == null || x.BusinessId == CurrentBusinessId));
                e.HasIndex(x => x.ProductName);
                e.HasIndex(x => x.BusinessId);

                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Category)
                    .WithMany(x => x.Products)
                    .HasForeignKey(x => x.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint("CK_Products_price_nonnegative", "[Price] >= 0"));
            });

            builder.Entity<InventoryItem>(e =>
            {
                e.ToTable("Inventory_Items");
                e.HasKey(x => x.InventoryItemId);
                e.Property(x => x.ItemName).HasMaxLength(200).IsRequired();
                e.Property(x => x.Unit).HasMaxLength(50);
                e.Property(x => x.UnitCost).HasColumnType("decimal(18,2)");
                e.HasIndex(x => x.ItemName);
                e.HasIndex(x => x.BusinessId);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint(
                    "CK_Inventory_Items_nonnegative",
                    "[CurrentStock] >= 0 AND [ReorderLevel] >= 0 AND [UnitCost] >= 0"
                ));
            });

            builder.Entity<ProductIngredient>(e =>
            {
                e.ToTable("Product_Ingredients");
                e.HasKey(x => x.ProductIngredientId);
                e.Property(x => x.QuantityRequired).HasColumnType("decimal(18,4)");
                e.HasIndex(x => new { x.ProductId, x.InventoryItemId }).IsUnique();
                e.HasOne(x => x.Product)
                    .WithMany(x => x.ProductIngredients)
                    .HasForeignKey(x => x.ProductId)
                    .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.InventoryItem)
                    .WithMany(x => x.ProductIngredients)
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_Product_Ingredients_quantity_positive", "[QuantityRequired] > 0"));
            });

            builder.Entity<Sale>(e =>
            {
                e.ToTable("Sales");
                e.HasKey(x => x.SaleId);
                e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.SaleDate).HasColumnType("datetime2(0)");
                e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.Property(x => x.VoidedByUserId).HasMaxLength(450);
                e.Property(x => x.VoidReason).HasMaxLength(500);
                e.Property(x => x.VoidedAt).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.UserId);
                e.HasIndex(x => x.SaleDate);
                e.HasIndex(x => x.Status);
                e.HasIndex(x => x.BusinessId);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);

                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint("CK_Sales_total_amount_nonnegative", "[TotalAmount] >= 0"));
            });

            builder.Entity<SaleDetail>(e =>
            {
                e.ToTable("Sale_Details");
                e.HasKey(x => x.SaleDetailId);
                e.Property(x => x.Subtotal).HasColumnType("decimal(18,2)");
                e.HasIndex(x => new { x.SaleId, x.ProductId }).IsUnique();
                e.HasIndex(x => x.SaleId);
                e.HasIndex(x => x.ProductId);

                e.HasOne(x => x.Sale)
                    .WithMany(x => x.SaleDetails)
                    .HasForeignKey(x => x.SaleId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(x => x.Product)
                    .WithMany(x => x.SaleDetails)
                    .HasForeignKey(x => x.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint("CK_Sale_Details_quantity_positive", "[Quantity] > 0 AND [Subtotal] >= 0"));
            });

            builder.Entity<InventoryLog>(e =>
            {
                e.ToTable("Inventory_Logs");
                e.HasKey(x => x.InventoryLogId);
                e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.ChangeType).HasMaxLength(50).IsRequired();
                e.Property(x => x.LogDate).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.InventoryItemId);
                e.HasIndex(x => x.UserId);
                e.HasIndex(x => x.LogDate);
                e.HasIndex(x => x.BusinessId);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);

                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.InventoryItem)
                    .WithMany(x => x.InventoryLogs)
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Expense>(e =>
            {
                e.ToTable("Expenses");
                e.HasKey(x => x.ExpenseId);
                e.Property(x => x.ExpenseName).HasMaxLength(200).IsRequired();
                e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
                e.Property(x => x.ExpenseDate).HasColumnType("datetime2(0)");
                e.Property(x => x.RecordedByUserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.Category).HasMaxLength(100);
                e.Property(x => x.Notes).HasMaxLength(500);
                e.Property(x => x.ReceiptUrl).HasMaxLength(500);
                e.Property(x => x.DeletedAt).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.ExpenseDate);
                e.HasIndex(x => x.RecordedByUserId);
                e.HasIndex(x => x.BusinessId);
                e.HasIndex(x => x.ExpenseCategoryId);
                e.HasQueryFilter(x =>
                    (CurrentBusinessId == null || x.BusinessId == CurrentBusinessId) &&
                    x.DeletedAt == null);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.ExpenseCategory)
                    .WithMany(x => x.Expenses)
                    .HasForeignKey(x => x.ExpenseCategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.ToTable(t => t.HasCheckConstraint("CK_Expenses_amount_nonnegative", "[Amount] >= 0"));
            });

            builder.Entity<ExpenseCategory>(e =>
            {
                e.ToTable("ExpenseCategories");
                e.HasKey(x => x.ExpenseCategoryId);
                e.Property(x => x.Name).HasMaxLength(100).IsRequired();
                e.Property(x => x.DeletedAt).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.BusinessId);
                e.HasIndex(x => new { x.BusinessId, x.Name }).IsUnique();
                e.HasQueryFilter(x =>
                    (CurrentBusinessId == null || x.BusinessId == CurrentBusinessId) &&
                    x.DeletedAt == null &&
                    x.IsActive);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<Budget>(e =>
            {
                e.ToTable("Budgets");
                e.HasKey(x => x.BudgetId);
                e.Property(x => x.PeriodType).HasMaxLength(50).IsRequired();
                e.Property(x => x.ProjectedSales).HasColumnType("decimal(18,2)");
                e.Property(x => x.ProjectedCost).HasColumnType("decimal(18,2)");
                e.Property(x => x.ActualSales).HasColumnType("decimal(18,2)");
                e.Property(x => x.ActualCost).HasColumnType("decimal(18,2)");
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.Property(x => x.CreatedAt).HasColumnType("datetime2(0)");
                e.Property(x => x.CreatedByUserId).HasMaxLength(450).IsRequired();
                e.HasIndex(x => x.CreatedByUserId);
                e.HasIndex(x => new { x.StartDate, x.EndDate });
                e.HasIndex(x => x.BusinessId);
                e.HasIndex(x => x.Status);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint(
                    "CK_Budgets_date_range",
                    "[StartDate] <= [EndDate] AND [ProjectedSales] >= 0 AND [ProjectedCost] >= 0 AND [ActualSales] >= 0 AND [ActualCost] >= 0"
                ));
            });

            builder.Entity<AuditLog>(e =>
            {
                e.ToTable("Audit_Logs");
                e.HasKey(x => x.AuditId);
                e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.Action).HasMaxLength(250).IsRequired();
                e.Property(x => x.LogDate).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.UserId);
                e.HasIndex(x => x.LogDate);
                e.HasIndex(x => x.BusinessId);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<StockRequest>(e =>
            {
                e.ToTable("Stock_Requests");
                e.HasKey(x => x.StockRequestId);
                e.Property(x => x.RequestedByUserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.Status).HasMaxLength(20).IsRequired();
                e.Property(x => x.ReviewedByUserId).HasMaxLength(450);
                e.Property(x => x.Notes).HasMaxLength(500);
                e.Property(x => x.ReviewNotes).HasMaxLength(500);
                e.Property(x => x.RequestedAt).HasColumnType("datetime2(0)");
                e.HasIndex(x => x.InventoryItemId);
                e.HasIndex(x => x.RequestedByUserId);
                e.HasIndex(x => x.Status);
                e.HasIndex(x => x.RequestedAt);
                e.HasIndex(x => x.BusinessId);
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
                e.HasOne(x => x.Business)
                    .WithMany()
                    .HasForeignKey(x => x.BusinessId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.InventoryItem)
                    .WithMany()
                    .HasForeignKey(x => x.InventoryItemId)
                    .OnDelete(DeleteBehavior.Restrict);

                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.RequestedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(x => x.ReviewedByUserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);

                e.ToTable(t => t.HasCheckConstraint("CK_Stock_Requests_quantity_positive", "[QuantityRequested] > 0"));
            });

            builder.Entity<SaleArchive>(e =>
            {
                e.ToTable("Sales_Archive");
                e.HasKey(x => x.ArchiveId);
                e.HasIndex(x => x.SaleId);
                e.HasIndex(x => x.BusinessId);
                e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.SaleDate).HasColumnType("datetime2(0)");
                e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
                e.Property(x => x.ArchivedAt).HasColumnType("datetime2(0)");
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
            });

            builder.Entity<SaleDetailArchive>(e =>
            {
                e.ToTable("Sale_Details_Archive");
                e.HasKey(x => x.ArchiveDetailId);
                e.HasIndex(x => x.SaleId);
                e.HasIndex(x => x.BusinessId);
                e.Property(x => x.Subtotal).HasColumnType("decimal(18,2)");
                e.Property(x => x.ArchivedAt).HasColumnType("datetime2(0)");
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
            });

            builder.Entity<InventoryLogArchive>(e =>
            {
                e.ToTable("Inventory_Logs_Archive");
                e.HasKey(x => x.ArchiveLogId);
                e.HasIndex(x => x.InventoryLogId);
                e.HasIndex(x => x.BusinessId);
                e.Property(x => x.UserId).HasMaxLength(450).IsRequired();
                e.Property(x => x.ChangeType).HasMaxLength(50).IsRequired();
                e.Property(x => x.LogDate).HasColumnType("datetime2(0)");
                e.Property(x => x.ArchivedAt).HasColumnType("datetime2(0)");
                e.HasQueryFilter(x => CurrentBusinessId == null || x.BusinessId == CurrentBusinessId);
            });
        }

        public override int SaveChanges()
        {
            SetTenantIdOnAddedEntities();
            PreventFinancialRecordDeletion();
            return base.SaveChanges();
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SetTenantIdOnAddedEntities();
            PreventFinancialRecordDeletion();
            return await base.SaveChangesAsync(cancellationToken);
        }

        private void SetTenantIdOnAddedEntities()
        {
            bool anyRequiresBusiness = false;
            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State != EntityState.Added) continue;
                var entity = entry.Entity;
                if (entity is Product p && p.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is Category c && c.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is InventoryItem i && i.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is Sale s && s.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is Expense ex && ex.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is Budget b && b.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is StockRequest sr && sr.BusinessId == 0) anyRequiresBusiness = true;
                else if (entity is InventoryLog il && il.BusinessId == 0) anyRequiresBusiness = true;
            }

            // Use tenant from constructor, or fallback to HttpContext.Items (set by middleware) so we always see the request's tenant at save time
            var businessId = _currentBusinessId ?? GetBusinessIdFromHttpContext();

            if (anyRequiresBusiness && !businessId.HasValue)
                throw new InvalidOperationException(
                    "Cannot save: your account is not assigned to a business. Contact Super Admin to set your Business, or log out and log back in after assignment.");

            if (!businessId.HasValue) return;
            var bid = businessId.Value;
            if (!Businesses.Any(b => b.BusinessId == bid))
                throw new InvalidOperationException(
                    $"Business with ID {bid} was not found. Run SQL_EnsureBusinessesExist.sql or create the business in Super Admin > Businesses.");

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State != EntityState.Added) continue;
                var entity = entry.Entity;
                if (entity is Category c && c.BusinessId == 0) c.BusinessId = bid;
                else if (entity is Product p && p.BusinessId == 0) p.BusinessId = bid;
                else if (entity is InventoryItem i && i.BusinessId == 0) i.BusinessId = bid;
                else if (entity is Sale s && s.BusinessId == 0) s.BusinessId = bid;
                else if (entity is Expense ex && ex.BusinessId == 0) ex.BusinessId = bid;
                else if (entity is Budget b && b.BusinessId == 0) b.BusinessId = bid;
                else if (entity is StockRequest sr && sr.BusinessId == 0) sr.BusinessId = bid;
                else if (entity is InventoryLog il && il.BusinessId == 0) il.BusinessId = bid;
                else if (entity is AuditLog al && !al.BusinessId.HasValue) al.BusinessId = bid;
                else if (entity is SaleArchive sa && sa.BusinessId == 0) sa.BusinessId = bid;
                else if (entity is SaleDetailArchive sda && sda.BusinessId == 0) sda.BusinessId = bid;
                else if (entity is InventoryLogArchive ila && ila.BusinessId == 0) ila.BusinessId = bid;
            }
        }

        /// <summary>Fallback: read tenant from HttpContext.Items (set by TenantResolutionMiddleware) when constructor had null.</summary>
        private int? GetBusinessIdFromHttpContext()
        {
            if (_httpContextAccessor?.HttpContext?.Items == null) return null;
            return _httpContextAccessor.HttpContext.Items[TenantProvider.HttpContextItemsKey] is int id ? id : null;
        }

        private void PreventFinancialRecordDeletion()
        {
            var deleted = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Deleted)
                .Select(e => e.Entity)
                .ToList();

            if (deleted.Any(e => e is Sale || e is SaleDetail || e is InventoryLog || e is Expense || e is AuditLog))
                throw new FinancialRecordsGuardException();
        }
    }
}
