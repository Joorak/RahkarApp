using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rahkar.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCategoryImageFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // SQLite: rename ImageUrl -> Image1Url if present; add Image2Url, PromoText
        migrationBuilder.Sql("""
            -- Image1Url
            ALTER TABLE "ProductCategories" ADD COLUMN "Image1Url" TEXT NULL;
            """);

        migrationBuilder.Sql("""
            UPDATE "ProductCategories" SET "Image1Url" = "ImageUrl" WHERE "Image1Url" IS NULL AND "ImageUrl" IS NOT NULL;
            """);

        migrationBuilder.Sql("""
            ALTER TABLE "ProductCategories" ADD COLUMN "Image2Url" TEXT NULL;
            """);

        migrationBuilder.Sql("""
            ALTER TABLE "ProductCategories" ADD COLUMN "PromoText" TEXT NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // SQLite cannot drop columns easily in older versions — no-op safe down
    }
}
