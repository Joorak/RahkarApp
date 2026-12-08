using Rahkar.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<InquiryDefinition> InquiryDefinitions => Set<InquiryDefinition>();
    public DbSet<PersonInquiry> PersonInquiries => Set<PersonInquiry>();
    public DbSet<PersonAttributeDefinition> PersonAttributeDefinitions => Set<PersonAttributeDefinition>();
    public DbSet<PersonAttribute> PersonAttributes => Set<PersonAttribute>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductMedia> ProductMedia => Set<ProductMedia>();
    public DbSet<ProductAttributeDefinition> ProductAttributeDefinitions => Set<ProductAttributeDefinition>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();
    public DbSet<ProductReservation> ProductReservations => Set<ProductReservation>();
    public DbSet<FacilityPlan> FacilityPlans => Set<FacilityPlan>();
    public DbSet<PlanRequiredCollateral> PlanRequiredCollaterals => Set<PlanRequiredCollateral>();
    public DbSet<PlanInquiryRequirement> PlanInquiryRequirements => Set<PlanInquiryRequirement>();
    public DbSet<PlanRequiredDocument> PlanRequiredDocuments => Set<PlanRequiredDocument>();
    public DbSet<PlanEligibilityRule> PlanEligibilityRules => Set<PlanEligibilityRule>();
    public DbSet<InquiryOutputDefinition> InquiryOutputDefinitions => Set<InquiryOutputDefinition>();
    public DbSet<FacilityRequest> FacilityRequests => Set<FacilityRequest>();
    public DbSet<RequestItem> RequestItems => Set<RequestItem>();
    public DbSet<RequestGuarantor> RequestGuarantors => Set<RequestGuarantor>();
    public DbSet<RequestCollateral> RequestCollaterals => Set<RequestCollateral>();
    public DbSet<RequestStatusLog> RequestStatusLogs => Set<RequestStatusLog>();
    public DbSet<PersonDocument> PersonDocuments => Set<PersonDocument>();
    public DbSet<Installment> Installments => Set<Installment>();
    public DbSet<PaymentGateway> PaymentGateways => Set<PaymentGateway>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply configurations from assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Soft delete filter
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(Domain.Common.BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(GenerateSoftDeleteFilter(entityType.ClrType));
            }
        }
    }

    private static System.Linq.Expressions.LambdaExpression GenerateSoftDeleteFilter(Type type)
    {
        var param = System.Linq.Expressions.Expression.Parameter(type, "e");
        var prop = System.Linq.Expressions.Expression.Property(param, nameof(Domain.Common.BaseEntity.IsDeleted));
        var condition = System.Linq.Expressions.Expression.Equal(prop, System.Linq.Expressions.Expression.Constant(false));
        return System.Linq.Expressions.Expression.Lambda(condition, param);
    }
}
