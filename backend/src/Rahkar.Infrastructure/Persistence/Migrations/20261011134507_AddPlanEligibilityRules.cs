using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rahkar.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanEligibilityRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "MaxAmountRial",
                table: "PlanRequiredCollaterals",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxCount",
                table: "PlanRequiredCollaterals",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MinAmountRial",
                table: "PlanRequiredCollaterals",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DisplayText",
                table: "PersonInquiries",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NormalizedJson",
                table: "PersonInquiries",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "AllowedCategoryCodes",
                table: "FacilityPlans",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "MaxOverdueAmountRial",
                table: "FacilityPlans",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxOverdueFacilityCount",
                table: "FacilityPlans",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequireNoBouncedCheque",
                table: "FacilityPlans",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequireNoOpenLeasingCase",
                table: "FacilityPlans",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "InquiryOutputDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    InquiryDefinitionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OutputKey = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    ValueType = table.Column<int>(type: "INTEGER", nullable: false),
                    JsonPath = table.Column<string>(type: "TEXT", nullable: true),
                    DefaultAggregation = table.Column<int>(type: "INTEGER", nullable: false),
                    ArrayFilter = table.Column<string>(type: "TEXT", nullable: true),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InquiryOutputDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InquiryOutputDefinitions_InquiryDefinitions_InquiryDefinitionId",
                        column: x => x.InquiryDefinitionId,
                        principalTable: "InquiryDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlanEligibilityRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    InquiryDefinitionId = table.Column<Guid>(type: "TEXT", nullable: true),
                    InquiryCode = table.Column<string>(type: "TEXT", nullable: false),
                    OutputKey = table.Column<string>(type: "TEXT", nullable: false),
                    JsonPathOverride = table.Column<string>(type: "TEXT", nullable: true),
                    ValueType = table.Column<int>(type: "INTEGER", nullable: false),
                    Operator = table.Column<int>(type: "INTEGER", nullable: false),
                    Aggregation = table.Column<int>(type: "INTEGER", nullable: false),
                    ArrayFilter = table.Column<string>(type: "TEXT", nullable: true),
                    ArrayValueField = table.Column<string>(type: "TEXT", nullable: true),
                    ExpectedValue = table.Column<string>(type: "TEXT", nullable: false),
                    ExpectedValueTo = table.Column<string>(type: "TEXT", nullable: true),
                    ExpectedValuesCsv = table.Column<string>(type: "TEXT", nullable: true),
                    FailIfMissing = table.Column<bool>(type: "INTEGER", nullable: false),
                    FailIfExpired = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsMandatory = table.Column<bool>(type: "INTEGER", nullable: false),
                    DisplayOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanEligibilityRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanEligibilityRules_FacilityPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "FacilityPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlanEligibilityRules_InquiryDefinitions_InquiryDefinitionId",
                        column: x => x.InquiryDefinitionId,
                        principalTable: "InquiryDefinitions",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PlanRequiredDocuments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlanId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DocumentType = table.Column<string>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false),
                    IsMandatory = table.Column<bool>(type: "INTEGER", nullable: false),
                    DisplayOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    CreatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanRequiredDocuments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanRequiredDocuments_FacilityPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "FacilityPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InquiryOutputDefinitions_InquiryDefinitionId",
                table: "InquiryOutputDefinitions",
                column: "InquiryDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanEligibilityRules_InquiryDefinitionId",
                table: "PlanEligibilityRules",
                column: "InquiryDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanEligibilityRules_PlanId",
                table: "PlanEligibilityRules",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanRequiredDocuments_PlanId",
                table: "PlanRequiredDocuments",
                column: "PlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InquiryOutputDefinitions");

            migrationBuilder.DropTable(
                name: "PlanEligibilityRules");

            migrationBuilder.DropTable(
                name: "PlanRequiredDocuments");

            migrationBuilder.DropColumn(
                name: "MaxAmountRial",
                table: "PlanRequiredCollaterals");

            migrationBuilder.DropColumn(
                name: "MaxCount",
                table: "PlanRequiredCollaterals");

            migrationBuilder.DropColumn(
                name: "MinAmountRial",
                table: "PlanRequiredCollaterals");

            migrationBuilder.DropColumn(
                name: "DisplayText",
                table: "PersonInquiries");

            migrationBuilder.DropColumn(
                name: "NormalizedJson",
                table: "PersonInquiries");

            migrationBuilder.DropColumn(
                name: "AllowedCategoryCodes",
                table: "FacilityPlans");

            migrationBuilder.DropColumn(
                name: "MaxOverdueAmountRial",
                table: "FacilityPlans");

            migrationBuilder.DropColumn(
                name: "MaxOverdueFacilityCount",
                table: "FacilityPlans");

            migrationBuilder.DropColumn(
                name: "RequireNoBouncedCheque",
                table: "FacilityPlans");

            migrationBuilder.DropColumn(
                name: "RequireNoOpenLeasingCase",
                table: "FacilityPlans");
        }
    }
}
