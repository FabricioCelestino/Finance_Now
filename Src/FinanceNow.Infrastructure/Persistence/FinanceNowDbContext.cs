using FinanceNow.Domain.Categories;
using FinanceNow.Domain.Transactions;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FinanceNow.Infrastructure.Persistence;

public sealed class FinanceNowDbContext(DbContextOptions<FinanceNowDbContext> options)
    : IdentityUserContext<FinanceNowIdentityUser, Guid>(options)
{
    internal const string UniqueEmailIndex = "UX_AspNetUsers_NormalizedEmail";

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        // SQL Server error messages can include the rejected key value.
        // The API exception handler logs safe metadata for unexpected failures.
        optionsBuilder.ConfigureWarnings(warnings => warnings.Ignore(
            RelationalEventId.CommandError,
            CoreEventId.SaveChangesFailed,
            CoreEventId.QueryIterationFailed));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<FinanceNowIdentityUser>(user =>
        {
            user.Property(value => value.FirstName).HasMaxLength(60).IsRequired();
            user.Property(value => value.LastName).HasMaxLength(60).IsRequired();
            user.Property(value => value.PhoneNumber).HasMaxLength(14).IsRequired();
            user.Property(value => value.Email).HasMaxLength(100).IsRequired();
            user.Property(value => value.NormalizedEmail)
                .HasMaxLength(256)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            user.HasIndex(value => value.NormalizedEmail).HasDatabaseName(UniqueEmailIndex).IsUnique();
        });

        modelBuilder.Entity<Category>(category =>
        {
            category.ToTable("Categories", table =>
                table.HasCheckConstraint(
                    "CK_Categories_Type",
                    "[Type] IN (N'Receita', N'Despesa')"));

            category.HasKey(value => value.Id);
            category.Property(value => value.Id).ValueGeneratedOnAdd();
            category.Property(value => value.Description)
                .HasMaxLength(100)
                .IsRequired();
            category.Property(value => value.Type)
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();
            category.HasIndex(value => new { value.Type, value.Description })
                .IsUnique();

            category.HasData(
                new { Id = 1, Description = "Investimentos", Type = TransactionType.Receita },
                new { Id = 2, Description = "Aluguel", Type = TransactionType.Receita },
                new { Id = 3, Description = "Salário", Type = TransactionType.Receita },
                new { Id = 4, Description = "Extras", Type = TransactionType.Receita },
                new { Id = 5, Description = "Saúde", Type = TransactionType.Despesa },
                new { Id = 6, Description = "Transporte", Type = TransactionType.Despesa },
                new { Id = 7, Description = "Educação", Type = TransactionType.Despesa },
                new { Id = 8, Description = "Alimentação", Type = TransactionType.Despesa });
        });

        modelBuilder.Entity<FinancialTransaction>(transaction =>
        {
            transaction.ToTable("FinancialTransactions", table =>
            {
                table.HasCheckConstraint("CK_FinancialTransactions_Amount", "[Amount] > 0");
                table.HasCheckConstraint(
                    "CK_FinancialTransactions_Type",
                    "[Type] IN (N'Receita', N'Despesa')");
            });

            transaction.HasKey(value => value.Id);
            transaction.Property(value => value.Id).ValueGeneratedOnAdd();
            transaction.Property(value => value.Description)
                .HasColumnType("nvarchar(max)")
                .IsRequired();
            transaction.Property(value => value.Amount)
                .HasPrecision(18, 2)
                .IsRequired();
            transaction.Property(value => value.DueDate)
                .HasColumnType("date")
                .IsRequired();
            transaction.Property(value => value.Type)
                .HasConversion<string>()
                .HasMaxLength(16)
                .IsRequired();
            transaction.Property(value => value.CategoryId).IsRequired();
            transaction.HasOne(value => value.Category)
                .WithMany()
                .HasForeignKey(value => value.CategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
