using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Rahkar.Infrastructure.Persistence;

public static class DbSeeder
{
    /// <summary>
    /// افزودن ستون‌های Image1/2 و PromoText فقط در صورت نبودن (بدون log خطای EF).
    /// </summary>
    private static async Task EnsureCategoryImageColumnsAsync(ApplicationDbContext db, ILogger logger)
    {
        // بررسی ستون‌های موجود با pragma — تا ALTER تکراری و log قرمز ندهد
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            await using var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """SELECT name FROM pragma_table_info('ProductCategories');""";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                existing.Add(reader.GetString(0));
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not read ProductCategories columns via pragma");
        }

        foreach (var col in new[] { "Image1Url", "Image2Url", "PromoText" })
        {
            if (existing.Contains(col))
                continue;
            try
            {
                await db.Database.ExecuteSqlRawAsync(
                    $"""ALTER TABLE "ProductCategories" ADD COLUMN "{col}" TEXT NULL;""");
                logger.LogInformation("Added column ProductCategories.{Col}", col);
                existing.Add(col);
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Skip add column {Col} (likely already exists)", col);
            }
        }

        // کپی از ImageUrl قدیمی فقط اگر هر دو ستون موجود باشند
        if (existing.Contains("Image1Url") && existing.Contains("ImageUrl"))
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(
                    """UPDATE "ProductCategories" SET "Image1Url" = "ImageUrl" WHERE ("Image1Url" IS NULL OR "Image1Url" = '') AND "ImageUrl" IS NOT NULL;""");
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Skip ImageUrl -> Image1Url backfill");
            }
        }
    }





    private static async Task EnsurePersonProfileColumnsAsync(ApplicationDbContext db, ILogger logger)
    {
        async Task Ensure(string table, string col, string sqlType)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                await using var conn = db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT name FROM pragma_table_info('{table}');";
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) existing.Add(reader.GetString(0));
            }
            catch { return; }
            if (existing.Contains(col)) return;
            try
            {
                await db.Database.ExecuteSqlRawAsync($"""ALTER TABLE "{table}" ADD COLUMN "{col}" {sqlType};""");
                logger.LogInformation("Added {Table}.{Col}", table, col);
            }
            catch (Exception ex) { logger.LogDebug(ex, "Skip {Table}.{Col}", table, col); }
        }
        await Ensure("Persons", "PasswordHash", "TEXT NULL");
        await Ensure("Persons", "Address", "TEXT NULL");
        await Ensure("Persons", "PostalCode", "TEXT NULL");
        await Ensure("Persons", "Iban", "TEXT NULL");
        await Ensure("Persons", "LastIdentityInquiryId", "TEXT NULL");
    }

    private static async Task EnsureHumanReviewColumnsAsync(ApplicationDbContext db, ILogger logger)
    {
        async Task Ensure(string table, string col, string sqlType)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                await using var conn = db.Database.GetDbConnection();
                if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT name FROM pragma_table_info('{table}');";
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) existing.Add(reader.GetString(0));
            }
            catch { return; }
            if (existing.Contains(col)) return;
            try
            {
                await db.Database.ExecuteSqlRawAsync($"""ALTER TABLE "{table}" ADD COLUMN "{col}" {sqlType};""");
                logger.LogInformation("Added {Table}.{Col}", table, col);
            }
            catch (Exception ex) { logger.LogDebug(ex, "Skip {Table}.{Col}", table, col); }
        }
        await Ensure("FacilityPlans", "HumanReviewDays", "INTEGER NOT NULL DEFAULT 3");
        await Ensure("FacilityRequests", "HumanReviewDeadlineAt", "TEXT NULL");
        await Ensure("FacilityRequests", "CartTotalRial", "INTEGER NULL");
        await Ensure("FacilityRequests", "FacilityAmountRial", "INTEGER NULL");
        await Ensure("FacilityRequests", "RemainingPayableRial", "INTEGER NULL");
    }

    private static string[] MediaUrlsFor(string title)
    {
        if (title.Contains("تارا")) return new[] {
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/tara-1.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/tara-2.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/tara-3.webp" };
        if (title.Contains("۲۰۷") || title.Contains("207") || title.Contains("پژو")) return new[] {
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/207-i-1.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/207-i-2.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/207-i-3.webp" };
        if (title.Contains("دنا")) return new[] {
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/dena-plus-1.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/dena-plus-2.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/dena-plus-3.webp" };
        if (title.Contains("رانا")) return new[] {
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/runna-plus-1.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/runna-plus-2.webp",
            "https://www.saadatrent.com/mag/wp-content/uploads/2025/04/runna-plus-3.webp" };
        if (title.Contains("خانگی") || title.Contains("لوازم")) return new[] {
            "https://images.unsplash.com/photo-1556911220-bff31c812dba?w=800&q=80",
            "https://images.unsplash.com/photo-1584622650111-993a426fbf0a?w=800&q=80" };
        return new[] {
            "https://images.unsplash.com/photo-1494976388531-d1058494cdd8?w=800&q=80",
            "https://images.unsplash.com/photo-1503376780353-7e6692767b70?w=800&q=80" };
    }

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();

        // Create schema: use Migrations if present; otherwise EnsureCreated.
        // Note: MigrateAsync with zero migrations only creates history tables and leaves entity tables missing.
        // توسعه: در صورت PendingModelChanges یا ناسازگاری، DB پاک و با EnsureCreated ساخته می‌شود.
        try
        {
            var hasMigrations = db.Database.GetMigrations().Any();
            if (hasMigrations)
                await db.Database.MigrateAsync();
            else
                await db.Database.EnsureCreatedAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Migrate/EnsureCreated failed; recreating schema for development...");
            try { await db.Database.EnsureDeletedAsync(); } catch { /* ignore */ }
            // EnsureCreated مدل فعلی را بدون نیاز به migration هم‌تراز اعمال می‌کند
            await db.Database.EnsureCreatedAsync();
        }

        // ستون‌های جدید گروه کالا (حتی اگر migration قدیمی اعمال شده باشد)
        await EnsureCategoryImageColumnsAsync(db, logger);
        await EnsureHumanReviewColumnsAsync(db, logger);
        await EnsurePersonProfileColumnsAsync(db, logger);

        // اگر جدول اصلی نیست، بازسازی کامل
        try
        {
            _ = await db.ProductCategories.AnyAsync();
        }
        catch
        {
            logger.LogWarning("Schema incomplete; EnsureDeleted + EnsureCreated...");
            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();
            await EnsureCategoryImageColumnsAsync(db, logger);
        }

        try
        {
            if (await db.ProductCategories.AnyAsync() && await db.Products.AnyAsync())
                return; // already fully seeded
            if (await db.ProductCategories.AnyAsync() && !await db.Products.AnyAsync())
            {
                await SeedProductsOnlyAsync(db, logger);
                return;
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Schema still unavailable after init; recreating database.");
            await db.Database.EnsureDeletedAsync();
            await db.Database.EnsureCreatedAsync();
        }

        logger.LogInformation("Seeding database...");

        // --- Product Categories (با تصویر carousel / آیکون / متن تبلیغ) ---
        var homeAppliances = new ProductCategory
        {
            Title = "لوازم خانگی", Code = "HOME", IsLeaf = true, DisplayOrder = 1, IsActive = true,
            Image1Url = "/images/categories/home-1.jpg",
            Image2Url = "/images/categories/home-2.jpg",
            PromoText = "یخچال، اجاق و لوازم آشپزخانه را اقساطی بخرید"
        };
        var carPassenger = new ProductCategory
        {
            Title = "خودرو سواری", Code = "CAR-DOM", IsLeaf = true, DisplayOrder = 2, IsActive = true,
            Image1Url = "/images/categories/car-1.jpg",
            Image2Url = "/images/categories/car-2.jpg",
            PromoText = "خودرو صفر و کارکرده با تسهیلات منعطف"
        };
        var carWork = new ProductCategory
        {
            Title = "خودرو کار", Code = "CAR-WORK", IsLeaf = true, DisplayOrder = 3, IsActive = true,
            Image1Url = "/images/categories/truck-1.jpg",
            Image2Url = "/images/categories/truck-2.jpg",
            PromoText = "کامیون و خودروهای تجاری برای کسب‌وکار شما"
        };
        var office = new ProductCategory
        {
            Title = "تجهیزات اداری", Code = "OFFICE", IsLeaf = true, DisplayOrder = 4, IsActive = true,
            Image1Url = "/images/categories/office-1.jpg",
            Image2Url = "/images/categories/office-2.jpg",
            PromoText = "میز، صندلی و تجهیزات دفتر را قسطی تجهیز کنید"
        };
        var digital = new ProductCategory
        {
            Title = "لوازم دیجیتال", Code = "DIGITAL", IsLeaf = true, DisplayOrder = 5, IsActive = true,
            Image1Url = "/images/categories/digital-1.jpg",
            Image2Url = "/images/categories/digital-2.jpg",
            PromoText = "موبایل، لپ‌تاپ و گجت‌ها با اقساط آسان"
        };
        var gold = new ProductCategory
        {
            Title = "طلا و جواهر", Code = "GOLD", IsLeaf = true, DisplayOrder = 6, IsActive = true,
            Image1Url = "/images/categories/gold-1.jpg",
            Image2Url = "/images/categories/gold-2.jpg",
            PromoText = "طلا و جواهرات منتخب با شرایط ویژه"
        };
        // سازگاری با seed محصولات قبلی
        var carDomestic = carPassenger;
        var carForeign = new ProductCategory
        {
            Title = "خودرو خارجی", Code = "CAR-FOR", IsLeaf = true, DisplayOrder = 7, IsActive = true,
            Image1Url = "/images/categories/car-1.jpg",
            Image2Url = "/images/categories/car-2.jpg",
            PromoText = "برندهای خارجی با تسهیلات ویژه"
        };
        var medical = new ProductCategory
        {
            Title = "تجهیزات پزشکی", Code = "MEDICAL", IsLeaf = true, DisplayOrder = 8, IsActive = false,
            PromoText = "تجهیزات پزشکی و سلامت"
        };

        db.ProductCategories.AddRange(homeAppliances, carPassenger, carWork, office, digital, gold, carForeign, medical);
        await db.SaveChangesAsync();

        // --- Attribute definitions for CAR-DOM ---
        var attrYear = new ProductAttributeDefinition
        {
            Code = "MODEL_YEAR", Title = "سال ساخت", ProductCategoryId = carDomestic.Id,
            Scope = AttributeScope.Category, ValueType = AttributeValueType.Number,
            IsFilterable = true, IsSortable = true, IsRequired = true, DisplayOrder = 1, Unit = "سال",
            MinValue = 1390, MaxValue = 1410
        };
        var attrColor = new ProductAttributeDefinition
        {
            Code = "COLOR", Title = "رنگ", ProductCategoryId = carDomestic.Id,
            Scope = AttributeScope.Category, ValueType = AttributeValueType.Lookup,
            LookupTableName = "ColorPalette", LookupDataMember = "Code", LookupDisplayMember = "Title",
            IsFilterable = true, IsSortable = false, DisplayOrder = 2
        };
        var attrEngine = new ProductAttributeDefinition
        {
            Code = "ENGINE_CC", Title = "حجم موتور", ProductCategoryId = carDomestic.Id,
            Scope = AttributeScope.Category, ValueType = AttributeValueType.Number,
            IsFilterable = true, IsSortable = true, DisplayOrder = 3, Unit = "سی‌سی"
        };
        var attrGear = new ProductAttributeDefinition
        {
            Code = "GEARBOX", Title = "گیربکس", ProductCategoryId = carDomestic.Id,
            Scope = AttributeScope.Category, ValueType = AttributeValueType.Text,
            IsFilterable = true, IsSortable = false, DisplayOrder = 4
        };
        // شماره شاسی — یکتا در کل سیستم
        var attrChassis = new ProductAttributeDefinition
        {
            Code = "CHASSIS_NO", Title = "شماره شاسی", Scope = AttributeScope.ProductOnly,
            ValueType = AttributeValueType.Text, IsFilterable = true, IsSortable = false,
            IsRequired = true, IsUnique = true, DisplayOrder = 5
        };
        db.ProductAttributeDefinitions.AddRange(attrYear, attrColor, attrEngine, attrGear, attrChassis);

        // --- Sample products ---
        string Img(string code) => $"_content/Rahkar.UI/images/categories/{code}.jpg";
        var products = new List<Product>();
        string[] models = { "دنا پلاس توربو شارژ دستی", "تارا دستی مدل V1", "ریرا اتوماتیک فول آپشن", "پژو ۲۰۷ دستی", "سمند سورن پلاس", "رانا پلاس" };
        string[] colors = { "مشکی متالیک", "بژ متالیک", "آبی متالیک", "سفید", "نقره‌ای" };
        int[] years = { 1403, 1402, 1401, 1400 };
        var rnd = new Random(7);
        for (var i = 0; i < 24; i++)
        {
            var year = years[i % years.Length];
            var color = colors[i % colors.Length];
            var price = 5_000_000_000m + rnd.Next(0, 15) * 500_000_000m;
            var prod = new Product
            {
                ProductCategoryId = carDomestic.Id,
                Title = models[i % models.Length] + (i >= models.Length ? $" #{i}" : ""),
                Code = $"CAR-{i + 1:D3}",
                Description = "خودروی داخلی با شرایط تسهیلاتی. مشخصات کامل در جدول خصوصیات.",
                Price = price,
                Brand = "ایران‌خودرو",
                ExternalUrl = "https://www.ikco.ir/",
                IsActive = true, StockQuantity = 1,
                IsAmazing = i % 7 == 0,
                IsForYou = i % 5 == 0,
                IsClearance = i % 11 == 0,
                DisplayOrder = i,
                ModelYear = year,
                ColorName = color
            };
            var urls = MediaUrlsFor(prod.Title);
            for (var mi = 0; mi < urls.Length; mi++)
                prod.Media.Add(new ProductMedia { Url = urls[mi], MediaType = "Image", IsPrimary = mi == 0, DisplayOrder = mi });
            prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinition = attrYear, ValueNumber = year, ValueText = year.ToString() });
            prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinition = attrColor, ValueText = color, ValueLookupKey = color });
            prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinition = attrEngine, ValueNumber = 1600 + (i % 3) * 200, ValueText = (1600 + (i % 3) * 200).ToString() });
            prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinition = attrGear, ValueText = i % 2 == 0 ? "دستی" : "اتوماتیک" });
            products.Add(prod);
        }
        // a few home products
        for (var i = 0; i < 6; i++)
        {
            products.Add(new Product
            {
                ProductCategoryId = homeAppliances.Id,
                Title = $"لوازم خانگی {i + 1}",
                Code = $"HOME-{i + 1:D2}",
                Price = 50_000_000m + i * 10_000_000m,
                Brand = "جنرال",
                IsActive = true,
                IsAmazing = i < 2,
                Description = "لوازم خانگی با گارانتی",
                Media = { new ProductMedia { Url = Img("home"), MediaType = "Image", IsPrimary = true } }
            });
        }
        db.Products.AddRange(products);
        await db.SaveChangesAsync();


        // --- Inquiry Definitions (منبع، مبلغ، اعتبار) ---
        var inqIdentity = new InquiryDefinition
        {
            Code = "CIVIL_REGISTRY",
            Title = "اطلاعات شناسنامه‌ای و عکس",
            OwnerOrganization = "ثبت احوال",
            ApiUrl = "/api/inquiries/civil-registry",
            ResultType = "Json",
            ValidityMinutes = 1440,
            IsActive = true,
            IsInternal = false,
            Cost = 120000
        };
        var inqShahkar = new InquiryDefinition
        {
            Code = "SHAHKAR",
            Title = "انطباق شماره تلفن و کد ملی",
            OwnerOrganization = "سامانه CRA / شاهکار",
            ApiUrl = "/api/inquiries/shahkar",
            ResultType = "Json",
            ValidityMinutes = 1440,
            IsActive = true,
            Cost = 85000
        };
        var inqFacilities = new InquiryDefinition
        {
            Code = "FACILITY_SUMMARY",
            Title = "خلاصه وضعیت تسهیلات",
            OwnerOrganization = "بانک مرکزی",
            ApiUrl = "/api/inquiries/facility-summary",
            ResultType = "Json",
            ValidityMinutes = 720,
            IsActive = true,
            Cost = 450000
        };
        var inqCredit = new InquiryDefinition
        {
            Code = "CREDIT_GRADE",
            Title = "درجه اعتباری شخص",
            OwnerOrganization = "بانک مرکزی",
            ApiUrl = "/api/inquiries/credit-grade",
            ResultType = "Json",
            ValidityMinutes = 720,
            IsActive = true,
            Cost = 750000
        };
        var inqBounced = new InquiryDefinition
        {
            Code = "BOUNCED_CHEQUE",
            Title = "چک برگشتی",
            OwnerOrganization = "صیاد / بانک مرکزی",
            ApiUrl = "/api/inquiries/bounced-cheque",
            ResultType = "Json",
            ValidityMinutes = 720,
            IsActive = true,
            Cost = 200000
        };
        var inqInternal = new InquiryDefinition
        {
            Code = "INTERNAL_LEASING",
            Title = "پرونده باز لیزینگ",
            OwnerOrganization = "لیزینگ داخلی",
            ApiUrl = "/api/inquiries/internal-leasing",
            ResultType = "Json",
            ValidityMinutes = 60,
            IsActive = true,
            IsInternal = true,
            Cost = 0
        };
        var inqProperty = new InquiryDefinition
        {
            Code = "PROPERTY_VALUE",
            Title = "استعلام آدرس و ارزش تقریبی ملک",
            OwnerOrganization = "کارشناسی ملک",
            ApiUrl = "/api/inquiries/property-value",
            ResultType = "Json",
            ValidityMinutes = 2880,
            IsActive = true,
            Cost = 350000
        };

        db.InquiryDefinitions.AddRange(inqIdentity, inqShahkar, inqFacilities, inqCredit, inqBounced, inqInternal, inqProperty);
        await db.SaveChangesAsync();

        // --- Facility Plans ---
        var planHome = new FacilityPlan
        {
            Code = "HOME-12-36",
            Title = "لوازم خانگی - ۱۲ تا ۳۶ ماهه",
            Description = "تسهیلات لوازم خانگی تا ۷۰٪ فاکتور",
            IsActive = true,
            InterestRate = 26,
            MaxPercentageOfInvoice = 70,
            MaxAmount = 2_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 36,
            InstallmentIntervalMonths = 1,
            ProductCategoryId = homeAppliances.Id,
            PaymentMethod = "بدون ضامن با چک صیادی"
        };
        var planCarUsed = new FacilityPlan
        {
            Code = "CAR-USED",
            Title = "خودرو کارکرده - ایران‌خودرو",
            Description = "تسهیلات خودرو کارکرده",
            IsActive = true,
            InterestRate = 23,
            MaxPercentageOfInvoice = 50,
            MaxAmount = 5_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 36,
            ProductCategoryId = carDomestic.Id,
            PaymentMethod = "۲ ضامن معتبر + سند رهنی"
        };
        var planCarZero = new FacilityPlan
        {
            Code = "CAR-ZERO",
            Title = "خودرو صفر - تا ۷ میلیارد ریال",
            Description = "نرخ و بازپرداخت توافقی",
            IsActive = true,
            IsNegotiableRate = true,
            MaxAmount = 7_000_000_000,
            ProductCategoryId = carDomestic.Id,
            PaymentMethod = "وثیقه ملکی معادل ۲ برابر + بدون ضامن با چک صیادی"
        };
        var planMedical = new FacilityPlan
        {
            Code = "MED-70",
            Title = "تجهیزات پزشکی - ۷۰ درصد",
            Description = "تسهیلات تجهیزات پزشکی",
            IsActive = true,
            InterestRate = 27,
            MaxPercentageOfInvoice = 70,
            ProductCategoryId = medical.Id,
            PaymentMethod = "۱ ضامن بازاری یا کارمند رسمی"
        };
        var planDigital = new FacilityPlan
        {
            Code = "DIGITAL-STD",
            Title = "لوازم دیجیتال",
            Description = "تسهیلات لوازم دیجیتال",
            IsActive = true,
            InterestRate = 26,
            MaxPercentageOfInvoice = 70,
            MaxAmount = 1_000_000_000,
            ProductCategoryId = digital.Id,
            PaymentMethod = "بدون ضامن با چک صیادی"
        };

        planHome.HumanReviewDays = 0; // بدون بررسی انسانی — پرداخت فوری باقیمانده
        planCarUsed.HumanReviewDays = 5;
        planCarZero.HumanReviewDays = 7;
        planMedical.HumanReviewDays = 3;
        planDigital.HumanReviewDays = 0;
        db.FacilityPlans.AddRange(planHome, planCarUsed, planCarZero, planMedical, planDigital);
        await db.SaveChangesAsync();

        // Required collaterals for plans
        db.PlanRequiredCollaterals.AddRange(
            new PlanRequiredCollateral { PlanId = planCarUsed.Id, CollateralType = "ضامن", MinCount = 2, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarUsed.Id, CollateralType = "سند رهنی", MinCount = 1, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarZero.Id, CollateralType = "وثیقه ملکی", MinCount = 1, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarZero.Id, CollateralType = "چک صیادی", MinCount = 1, IsMandatory = false },
            new PlanRequiredCollateral { PlanId = planHome.Id, CollateralType = "چک صیادی", MinCount = 1, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planMedical.Id, CollateralType = "ضامن", MinCount = 1, IsMandatory = true }
        );

        // Inquiry requirements
        db.PlanInquiryRequirements.AddRange(
            new PlanInquiryRequirement { PlanId = planHome.Id, InquiryDefinitionId = inqIdentity.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planHome.Id, InquiryDefinitionId = inqShahkar.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planHome.Id, InquiryDefinitionId = inqFacilities.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planCarUsed.Id, InquiryDefinitionId = inqIdentity.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planCarUsed.Id, InquiryDefinitionId = inqCredit.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planCarZero.Id, InquiryDefinitionId = inqIdentity.Id, Stage = "CreditCheck" },
            new PlanInquiryRequirement { PlanId = planCarZero.Id, InquiryDefinitionId = inqCredit.Id, Stage = "CreditCheck" }
        );

        await db.SaveChangesAsync();

        // Demo customer
        var demoCustomer = new Person
        {
            FirstName = "علی",
            LastName = "رضایی",
            NationalId = "0012345678",
            MobileNumber = "09123456789",
            Type = PersonType.Natural,
            Roles = PersonRole.Customer,
            BirthOrEstablishmentDate = new DateOnly(1365, 5, 15),
            Email = "ali.rezaei@example.com",
            IsActive = true
        };
        db.Persons.Add(demoCustomer);

        var admin = new Person
        {
            FirstName = "ادمین",
            LastName = "سیستم",
            NationalId = "0000000000",
            MobileNumber = "09120000000",
            Type = PersonType.Natural,
            Roles = PersonRole.Admin | PersonRole.User,
            IsActive = true
        };
        db.Persons.Add(admin);
        await db.SaveChangesAsync();

        
        // Payment Gateways
        db.PaymentGateways.AddRange(
            new PaymentGateway { Code = "Mellat", Title = "بانک ملت", IsActive = true, DisplayOrder = 1 },
            new PaymentGateway { Code = "Parsian", Title = "بانک پارسیان", IsActive = true, DisplayOrder = 2 },
            new PaymentGateway { Code = "Melli", Title = "بانک ملی", IsActive = true, DisplayOrder = 3 }
        );
        await db.SaveChangesAsync();

        logger.LogInformation("Database seeded successfully.");
    }

    private static async Task SeedProductsOnlyAsync(ApplicationDbContext db, ILogger logger)
    {
        logger.LogInformation("Seeding products onto existing categories...");
        var carDomestic = await db.ProductCategories.FirstOrDefaultAsync(c => c.Code == "CAR-DOM");
        var homeAppliances = await db.ProductCategories.FirstOrDefaultAsync(c => c.Code == "HOME");
        if (carDomestic is null) return;

        if (!await db.ProductAttributeDefinitions.AnyAsync())
        {
            db.ProductAttributeDefinitions.AddRange(
                new ProductAttributeDefinition
                {
                    Code = "MODEL_YEAR", Title = "سال ساخت", ProductCategoryId = carDomestic.Id,
                    Scope = AttributeScope.Category, ValueType = AttributeValueType.Number,
                    IsFilterable = true, IsSortable = true, DisplayOrder = 1, Unit = "سال"
                },
                new ProductAttributeDefinition
                {
                    Code = "COLOR", Title = "رنگ", ProductCategoryId = carDomestic.Id,
                    Scope = AttributeScope.Category, ValueType = AttributeValueType.Lookup,
                    LookupTableName = "ColorPalette", LookupDataMember = "Code", LookupDisplayMember = "Title",
                    IsFilterable = true, DisplayOrder = 2
                },
                new ProductAttributeDefinition
                {
                    Code = "ENGINE_CC", Title = "حجم موتور", ProductCategoryId = carDomestic.Id,
                    Scope = AttributeScope.Category, ValueType = AttributeValueType.Number,
                    IsFilterable = true, IsSortable = true, DisplayOrder = 3, Unit = "سی‌سی"
                },
                new ProductAttributeDefinition
                {
                    Code = "GEARBOX", Title = "گیربکس", ProductCategoryId = carDomestic.Id,
                    Scope = AttributeScope.Category, ValueType = AttributeValueType.Text,
                    IsFilterable = true, DisplayOrder = 4
                },
                new ProductAttributeDefinition
                {
                    Code = "CHASSIS_NO", Title = "شماره شاسی", Scope = AttributeScope.ProductOnly,
                    ValueType = AttributeValueType.Text, IsRequired = true, IsUnique = true,
                    IsFilterable = true, DisplayOrder = 5
                });
            await db.SaveChangesAsync();
        }

        var defs = await db.ProductAttributeDefinitions.Where(d => d.ProductCategoryId == carDomestic.Id).ToListAsync();
        ProductAttributeDefinition? Def(string code) => defs.FirstOrDefault(d => d.Code == code);
        string Img(string code) => $"_content/Rahkar.UI/images/categories/{code}.jpg";
        string[] models = { "دنا پلاس توربو شارژ دستی", "تارا دستی مدل V1", "ریرا اتوماتیک فول آپشن", "پژو ۲۰۷ دستی", "سمند سورن پلاس", "رانا پلاس" };
        string[] colors = { "مشکی متالیک", "بژ متالیک", "آبی متالیک", "سفید", "نقره‌ای" };
        int[] years = { 1403, 1402, 1401, 1400 };
        var rnd = new Random(7);
        var products = new List<Product>();
        for (var i = 0; i < 24; i++)
        {
            var year = years[i % years.Length];
            var color = colors[i % colors.Length];
            var prod = new Product
            {
                ProductCategoryId = carDomestic.Id,
                Title = models[i % models.Length] + (i >= models.Length ? $" #{i}" : ""),
                Code = $"CAR-{i + 1:D3}",
                Description = "خودروی داخلی با شرایط تسهیلاتی.",
                Price = 5_000_000_000m + rnd.Next(0, 15) * 500_000_000m,
                Brand = "ایران‌خودرو",
                ExternalUrl = "https://www.ikco.ir/",
                IsActive = true,
                IsAmazing = i % 7 == 0,
                IsForYou = i % 5 == 0,
                IsClearance = i % 11 == 0,
                DisplayOrder = i,
                ModelYear = year,
                ColorName = color
            };
            var urls2 = MediaUrlsFor(prod.Title);
            for (var mi = 0; mi < urls2.Length; mi++)
                prod.Media.Add(new ProductMedia { Url = urls2[mi], MediaType = "Image", IsPrimary = mi == 0, DisplayOrder = mi });
            if (Def("MODEL_YEAR") is { } ydef)
                prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinitionId = ydef.Id, ValueNumber = year, ValueText = year.ToString() });
            if (Def("COLOR") is { } cdef)
                prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinitionId = cdef.Id, ValueText = color, ValueLookupKey = color });
            if (Def("ENGINE_CC") is { } edef)
                prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinitionId = edef.Id, ValueNumber = 1600 + (i % 3) * 200 });
            if (Def("GEARBOX") is { } gdef)
                prod.AttributeValues.Add(new ProductAttributeValue { AttributeDefinitionId = gdef.Id, ValueText = i % 2 == 0 ? "دستی" : "اتوماتیک" });
            products.Add(prod);
        }
        if (homeAppliances is not null)
        {
            for (var i = 0; i < 6; i++)
            {
                products.Add(new Product
                {
                    ProductCategoryId = homeAppliances.Id,
                    Title = $"لوازم خانگی {i + 1}",
                    Code = $"HOME-{i + 1:D2}",
                    Price = 50_000_000m + i * 10_000_000m,
                    Brand = "جنرال",
                    IsActive = true,
                    Media = { new ProductMedia { Url = Img("home"), MediaType = "Image", IsPrimary = true } }
                });
            }
        }
        db.Products.AddRange(products);
        await db.SaveChangesAsync();
        logger.LogInformation("Products seeded: {Count}", products.Count);
    }

}
