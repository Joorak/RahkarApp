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
    /// <summary>
    /// پس از EnsureCreated، شناسه migrationها را در history ثبت می‌کند تا MigrateAsync دوباره اسکیمای قدیمی نسازد.
    /// </summary>
    private static async Task StampAllMigrationsAsync(ApplicationDbContext db, ILogger logger)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                    "ProductVersion" TEXT NOT NULL
                );
                """);
            foreach (var id in db.Database.GetMigrations())
            {
                await db.Database.ExecuteSqlRawAsync(
                    """INSERT OR IGNORE INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ({0}, {1});""",
                    id, "9.0.0");
            }
            logger.LogInformation("Stamped {Count} migrations after EnsureCreated.", db.Database.GetMigrations().Count());
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not stamp migration history");
        }
    }

    private static async Task<bool> TableExistsAsync(ApplicationDbContext db, string tableName)
    {
        try
        {
            await using var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$n;""";
            var p = cmd.CreateParameter();
            p.ParameterName = "$n";
            p.Value = tableName;
            cmd.Parameters.Add(p);
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<bool> ColumnExistsAsync(ApplicationDbContext db, string tableName, string columnName)
    {
        try
        {
            await using var conn = db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open)
                await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""SELECT COUNT(*) FROM pragma_table_info('{tableName}') WHERE name=$c;""";
            var p = cmd.CreateParameter();
            p.ParameterName = "$c";
            p.Value = columnName;
            cmd.Parameters.Add(p);
            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result) > 0;
        }
        catch
        {
            return false;
        }
    }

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
        // اگر migration قدیمی باشد ولی مدل جلوتر رفته (مثلاً InquiryPackages)، DB از روی مدل فعلی بازسازی می‌شود.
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
            await db.Database.EnsureCreatedAsync();
        }

        // تشخیص اسکیمای ناقص نسبت به مدل فعلی (جداول معماری جدید)
        var schemaOk = await TableExistsAsync(db, "InquiryPackages")
                       && await TableExistsAsync(db, "CustomerMessages")
                       && await TableExistsAsync(db, "ContractDocuments")
                       && await TableExistsAsync(db, "ContractTemplates")
                       && await ColumnExistsAsync(db, "FacilityPlans", "InquiryPackageId")
                       && await ColumnExistsAsync(db, "PaymentTransactions", "PersonId")
                       && await ColumnExistsAsync(db, "PaymentTransactions", "Purpose")
                       && await TableExistsAsync(db, "SmsTemplates")
                       && await ColumnExistsAsync(db, "RequestCollaterals", "SayyadId");
        if (!schemaOk)
        {
            logger.LogWarning(
                "Schema is behind current domain model (missing InquiryPackages / messages / contracts). " +
                "Recreating SQLite database with EnsureCreated for development...");
            try { await db.Database.EnsureDeletedAsync(); } catch { /* ignore */ }
            await db.Database.EnsureCreatedAsync();
            // جلوگیری از اعمال مجدد migrationهای قدیمی در اجرای بعدی
            await StampAllMigrationsAsync(db, logger);
        }

        // ستون‌های افزایشی قدیمی (اگر هنوز EnsureCreated کامل نبود)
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

        // --- بسته‌های اعتبارسنجی (مستقل از طرح) ---
        var pkgStandard = new InquiryPackage
        {
            Code = "PKG-STANDARD",
            Title = "بسته استاندارد خانگی/دیجیتال",
            Description = "هویت + شاهکار + خلاصه تسهیلات + درجه اعتباری",
            IsActive = true,
            DisplayOrder = 1
        };
        var pkgCar = new InquiryPackage
        {
            Code = "PKG-CAR",
            Title = "بسته خودرو",
            Description = "هویت + درجه اعتباری + چک برگشتی + پرونده لیزینگ",
            IsActive = true,
            DisplayOrder = 2
        };

        if (!await db.SmsTemplates.AnyAsync())
        {
            db.SmsTemplates.AddRange(
                new SmsTemplate
                {
                    Code = "SMS-INSTALLMENT-DUE",
                    Title = "یادآوری سررسید قسط",
                    IsActive = true,
                    BodyTemplate = "مشتری گرامی {{CustomerName}}، قسط درخواست {{RequestNumber}} در تاریخ {{Today}} سررسید می‌شود. مبلغ: {{Amount}} ریال. {{UserText}}"
                },
                new SmsTemplate
                {
                    Code = "SMS-REQUEST-STATUS",
                    Title = "اطلاع‌رسانی وضعیت درخواست",
                    IsActive = true,
                    BodyTemplate = "{{CustomerName}} عزیز، وضعیت درخواست {{RequestNumber}} به مرحله {{WizardStep}} تغییر یافت. {{UserText}}"
                },
                new SmsTemplate
                {
                    Code = "SMS-APPROVED",
                    Title = "تأیید درخواست",
                    IsActive = true,
                    BodyTemplate = "درخواست {{RequestNumber}} تأیید شد. برای ادامه خرید به سامانه مراجعه کنید."
                });
        }

        db.InquiryPackages.AddRange(pkgStandard, pkgCar);
        await db.SaveChangesAsync();

        db.InquiryPackageItems.AddRange(
            new InquiryPackageItem { PackageId = pkgStandard.Id, InquiryDefinitionId = inqIdentity.Id, DisplayOrder = 1 },
            new InquiryPackageItem { PackageId = pkgStandard.Id, InquiryDefinitionId = inqShahkar.Id, DisplayOrder = 2 },
            new InquiryPackageItem { PackageId = pkgStandard.Id, InquiryDefinitionId = inqFacilities.Id, DisplayOrder = 3 },
            new InquiryPackageItem { PackageId = pkgStandard.Id, InquiryDefinitionId = inqCredit.Id, DisplayOrder = 4 },
            new InquiryPackageItem { PackageId = pkgCar.Id, InquiryDefinitionId = inqIdentity.Id, DisplayOrder = 1 },
            new InquiryPackageItem { PackageId = pkgCar.Id, InquiryDefinitionId = inqCredit.Id, DisplayOrder = 2 },
            new InquiryPackageItem { PackageId = pkgCar.Id, InquiryDefinitionId = inqBounced.Id, DisplayOrder = 3 },
            new InquiryPackageItem { PackageId = pkgCar.Id, InquiryDefinitionId = inqInternal.Id, DisplayOrder = 4 }
        );
        db.InquiryPackageRules.AddRange(
            new InquiryPackageRule
            {
                PackageId = pkgStandard.Id, InquiryCode = "CREDIT_GRADE", OutputKey = "grade",
                ValueType = Domain.Enums.EligibilityValueType.CreditGrade,
                Operator = Domain.Enums.EligibilityOperator.GreaterOrEqual,
                ExpectedValue = "B", Description = "حداقل رتبه B", DisplayOrder = 1
            },
            new InquiryPackageRule
            {
                PackageId = pkgStandard.Id, InquiryCode = "FACILITY_SUMMARY", OutputKey = "OverdueCount",
                ValueType = Domain.Enums.EligibilityValueType.Number,
                Operator = Domain.Enums.EligibilityOperator.LessOrEqual,
                ExpectedValue = "3", Description = "حداکثر ۳ معوق", DisplayOrder = 2
            },
            new InquiryPackageRule
            {
                PackageId = pkgCar.Id, InquiryCode = "CREDIT_GRADE", OutputKey = "grade",
                ValueType = Domain.Enums.EligibilityValueType.CreditGrade,
                Operator = Domain.Enums.EligibilityOperator.GreaterOrEqual,
                ExpectedValue = "B+", Description = "حداقل رتبه B+", DisplayOrder = 1
            },
            new InquiryPackageRule
            {
                PackageId = pkgCar.Id, InquiryCode = "BOUNCED_CHEQUE", OutputKey = "hasBounced",
                ValueType = Domain.Enums.EligibilityValueType.Boolean,
                Operator = Domain.Enums.EligibilityOperator.IsFalse,
                ExpectedValue = "false", Description = "بدون چک برگشتی", DisplayOrder = 2
            }
        );
        await db.SaveChangesAsync();

        // --- Facility Plans (مرتبط با یک بسته + گروه کالا) ---
        var planHome = new FacilityPlan
        {
            Code = "HOME-12-36",
            Title = "لوازم خانگی - ۱۲ تا ۳۶ ماهه",
            Description = "تسهیلات لوازم خانگی تا ۷۰٪ فاکتور",
            IsActive = true,
            AmountBasis = Domain.Enums.AmountBasis.PercentageOfGoods,
            InterestRate = 26,
            MaxPercentageOfInvoice = 70,
            MaxAmount = 2_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 36,
            InstallmentIntervalMonths = 1,
            ProductCategoryId = homeAppliances.Id,
            AllowedCategoryCodes = "HOME",
            InquiryPackageId = pkgStandard.Id,
            PaymentMethod = "بدون ضامن با چک صیادی",
            HumanReviewDays = 0,
            DocumentGroupMode = Domain.Enums.RequirementGroupMode.PerGroupMinCount,
            CollateralGroupMode = Domain.Enums.RequirementGroupMode.PerGroupMinCount
        };
        var planCarUsed = new FacilityPlan
        {
            Code = "CAR-USED",
            Title = "خودرو کارکرده - ایران‌خودرو",
            Description = "تسهیلات خودرو کارکرده",
            IsActive = true,
            AmountBasis = Domain.Enums.AmountBasis.PercentageOfGoods,
            InterestRate = 23,
            MaxPercentageOfInvoice = 50,
            MaxAmount = 5_000_000_000,
            MinInstallments = 12,
            MaxInstallments = 36,
            ProductCategoryId = carDomestic.Id,
            AllowedCategoryCodes = "CAR-DOM",
            InquiryPackageId = pkgCar.Id,
            PaymentMethod = "۲ ضامن معتبر + سند رهنی",
            HumanReviewDays = 5
        };
        var planCarZero = new FacilityPlan
        {
            Code = "CAR-ZERO",
            Title = "خودرو صفر - تا ۷ میلیارد ریال",
            Description = "نرخ و بازپرداخت توافقی",
            IsActive = true,
            AmountBasis = Domain.Enums.AmountBasis.Negotiable,
            IsNegotiableRate = true,
            MaxAmount = 7_000_000_000,
            ProductCategoryId = carDomestic.Id,
            AllowedCategoryCodes = "CAR-DOM",
            InquiryPackageId = pkgCar.Id,
            PaymentMethod = "وثیقه ملکی معادل ۲ برابر + چک صیادی",
            HumanReviewDays = 7
        };
        var planMedical = new FacilityPlan
        {
            Code = "MED-70",
            Title = "تجهیزات پزشکی - ۷۰ درصد",
            Description = "تسهیلات تجهیزات پزشکی",
            IsActive = true,
            AmountBasis = Domain.Enums.AmountBasis.PercentageOfGoods,
            InterestRate = 27,
            MaxPercentageOfInvoice = 70,
            ProductCategoryId = medical.Id,
            AllowedCategoryCodes = "MEDICAL",
            InquiryPackageId = pkgStandard.Id,
            PaymentMethod = "۱ ضامن",
            HumanReviewDays = 3
        };
        var planDigital = new FacilityPlan
        {
            Code = "DIGITAL-STD",
            Title = "لوازم دیجیتال",
            Description = "تسهیلات لوازم دیجیتال",
            IsActive = true,
            AmountBasis = Domain.Enums.AmountBasis.PercentageOfGoods,
            InterestRate = 26,
            MaxPercentageOfInvoice = 70,
            MaxAmount = 1_000_000_000,
            ProductCategoryId = digital.Id,
            AllowedCategoryCodes = "DIGITAL",
            InquiryPackageId = pkgStandard.Id,
            PaymentMethod = "بدون ضامن با چک صیادی",
            HumanReviewDays = 0
        };

        db.FacilityPlans.AddRange(planHome, planCarUsed, planCarZero, planMedical, planDigital);
        await db.SaveChangesAsync();

        // تضامین با گروه/تراز
        db.PlanRequiredCollaterals.AddRange(
            new PlanRequiredCollateral { PlanId = planHome.Id, CollateralType = "چک صیادی", Title = "چک صیادی", GroupCode = "A", Weight = 1, MinCount = 1, IsMandatory = true, GuidanceText = "نمونه پر کردن چک صیادی را ببینید." },
            new PlanRequiredCollateral { PlanId = planCarUsed.Id, CollateralType = "ضامن", Title = "ضامن معتبر", GroupCode = "A", Weight = 1, MinCount = 2, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarUsed.Id, CollateralType = "سند رهنی", Title = "سند رهنی خودرو", GroupCode = "B", Weight = 2, MinCount = 1, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarZero.Id, CollateralType = "وثیقه ملکی", Title = "وثیقه ملکی", GroupCode = "A", Weight = 3, MinCount = 1, IsMandatory = true },
            new PlanRequiredCollateral { PlanId = planCarZero.Id, CollateralType = "چک صیادی", Title = "چک صیادی", GroupCode = "B", Weight = 1, MinCount = 1, IsMandatory = false },
            new PlanRequiredCollateral { PlanId = planMedical.Id, CollateralType = "ضامن", Title = "ضامن", GroupCode = "A", Weight = 1, MinCount = 1, IsMandatory = true }
        );

        // مدارک با گروه A (هویتی وزن ۱) و B (مالی وزن ۲)
        db.PlanRequiredDocuments.AddRange(
            new PlanRequiredDocument { PlanId = planHome.Id, DocumentType = "NationalCard", Title = "کارت ملی", GroupCode = "A", Weight = 1, IsMandatory = true, DisplayOrder = 1 },
            new PlanRequiredDocument { PlanId = planHome.Id, DocumentType = "IdBook", Title = "شناسنامه", GroupCode = "A", Weight = 1, IsMandatory = false, DisplayOrder = 2 },
            new PlanRequiredDocument { PlanId = planHome.Id, DocumentType = "SalarySlip", Title = "فیش حقوق", GroupCode = "B", Weight = 2, IsMandatory = false, DisplayOrder = 3 },
            new PlanRequiredDocument { PlanId = planHome.Id, DocumentType = "BankStatement", Title = "گردش حساب", GroupCode = "B", Weight = 2, IsMandatory = false, DisplayOrder = 4 },
            new PlanRequiredDocument { PlanId = planCarUsed.Id, DocumentType = "NationalCard", Title = "کارت ملی", GroupCode = "A", Weight = 1, IsMandatory = true, DisplayOrder = 1 },
            new PlanRequiredDocument { PlanId = planCarUsed.Id, DocumentType = "VehicleCard", Title = "کارت خودرو", GroupCode = "B", Weight = 2, IsMandatory = true, DisplayOrder = 2 }
        );

        // حداقل هر گروه: A حداقل ۱، B حداقل ۱ (برای HOME می‌توان TotalWeight هم گذاشت)
        db.PlanGroupRequirements.AddRange(
            new PlanGroupRequirement { PlanId = planHome.Id, Kind = "Document", GroupCode = "A", MinCount = 1, Description = "حداقل یک مدرک هویتی" },
            new PlanGroupRequirement { PlanId = planHome.Id, Kind = "Document", GroupCode = "B", MinCount = 1, Description = "حداقل یک مدرک مالی" },
            new PlanGroupRequirement { PlanId = planCarUsed.Id, Kind = "Collateral", GroupCode = "A", MinCount = 2, Description = "دو ضامن" },
            new PlanGroupRequirement { PlanId = planCarUsed.Id, Kind = "Collateral", GroupCode = "B", MinCount = 1, Description = "یک سند رهنی" }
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
        var gwMellat = new PaymentGateway { Code = "Mellat", Title = "بانک ملت", IsActive = true, DisplayOrder = 1 };
        var gwParsian = new PaymentGateway { Code = "Parsian", Title = "بانک پارسیان", IsActive = true, DisplayOrder = 2 };
        var gwMelli = new PaymentGateway { Code = "Melli", Title = "بانک ملی", IsActive = true, DisplayOrder = 3 };
        db.PaymentGateways.AddRange(gwMellat, gwParsian, gwMelli);
        await db.SaveChangesAsync();

        // —— سناریوی دمو غنی: درخواست‌ها، اقساط، پرداخت، پیام، قرارداد PDF ——
        await SeedDemoScenarioAsync(db, logger, demoCustomer, planHome, planCarUsed, planDigital,
            inqIdentity, inqShahkar, inqFacilities, inqCredit, inqBounced, inqInternal,
            gwMellat, homeAppliances, carDomestic);

        logger.LogInformation("Database seeded successfully (including demo scenario).");
    }

    /// <summary>
    /// درخواست‌های نمونه برای مشتری دمو با وضعیت‌های مختلف و داده‌های وابسته.
    /// </summary>
    private static async Task SeedDemoScenarioAsync(
        ApplicationDbContext db,
        ILogger logger,
        Person customer,
        FacilityPlan planHome,
        FacilityPlan planCarUsed,
        FacilityPlan planDigital,
        InquiryDefinition inqIdentity,
        InquiryDefinition inqShahkar,
        InquiryDefinition inqFacilities,
        InquiryDefinition inqCredit,
        InquiryDefinition inqBounced,
        InquiryDefinition inqInternal,
        PaymentGateway gateway,
        ProductCategory? homeCat,
        ProductCategory? carCat)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Today);

        // —— ۱) قرارداد جاری (Active) — در حال بازپرداخت ——
        var reqActive = new FacilityRequest
        {
            RequestNumber = "14030801-101",
            CustomerId = customer.Id,
            SelectedPlanId = planHome.Id,
            ProductCategoryId = homeCat?.Id,
            Status = RequestStatus.Active,
            WizardStep = "Done",
            RequestedAmount = 180_000_000,
            ApprovedAmount = 180_000_000,
            FacilityAmountRial = 180_000_000,
            CartTotalRial = 250_000_000,
            RemainingPayableRial = 0,
            InstallmentCount = 12,
            InterestRate = 26,
            SubmittedAt = now.AddMonths(-4),
            ApprovedAt = now.AddMonths(-4).AddDays(2),
            ContractedAt = now.AddMonths(-4).AddDays(3),
            CreatedAt = now.AddMonths(-4),
            Notes = "قرارداد جاری — در حال پرداخت اقساط"
        };
        db.FacilityRequests.Add(reqActive);
        await db.SaveChangesAsync();

        db.RequestItems.Add(new RequestItem
        {
            RequestId = reqActive.Id,
            Title = "ماشین لباسشویی پاکشوما",
            UnitPrice = 165_990_000,
            Quantity = 1
        });

        // ۱۲ قسط: ۴ پرداخت‌شده، ۱ سررسید، بقیه آینده
        var activeInstallments = BuildPmtSchedule(reqActive.Id, 180_000_000m, 26m, 12, today.AddMonths(-4));
        for (var i = 0; i < activeInstallments.Count; i++)
        {
            var inst = activeInstallments[i];
            if (i < 4)
            {
                inst.Status = InstallmentStatus.Paid;
                inst.PaidAmount = inst.TotalAmount;
                inst.PaidAt = inst.DueDate.ToDateTime(TimeOnly.MinValue).AddDays(1);
                inst.PaymentTrackingCode = $"PAY-A-{i + 1:D3}";
            }
            else if (i == 4)
            {
                inst.Status = InstallmentStatus.Due;
            }
            db.Installments.Add(inst);
        }
        await db.SaveChangesAsync();

        // پرداخت‌های اقساط پرداخت‌شده
        foreach (var inst in activeInstallments.Where(x => x.Status == InstallmentStatus.Paid))
        {
            db.PaymentTransactions.Add(new PaymentTransaction
            {
                PersonId = customer.Id,
                RequestId = reqActive.Id,
                InstallmentId = inst.Id,
                GatewayId = gateway.Id,
                Amount = inst.TotalAmount,
                Status = "Success",
                TrackingCode = inst.PaymentTrackingCode,
                GatewayRefId = Guid.NewGuid().ToString("N")[..12],
                Description = $"قسط {inst.InstallmentNumber}",
                PaidAt = inst.PaidAt,
                Purpose = PaymentPurpose.Installment,
                MethodType = PaymentMethodType.OnlineGateway,
                DaysLate = 0,
                PenaltyCalculated = 0
            });
        }

        db.ContractDocuments.Add(new ContractDocument
        {
            RequestId = reqActive.Id,
            Title = "قرارداد تسهیلات لوازم خانگی",
            FileUrl = "/contracts/demo-active-signed.pdf",
            FileSizeBytes = 48_000,
            IsElectronicallySigned = true,
            SignatureProvider = "امضای الکترونیک دولتی (نمونه)",
            SignatureTrackingCode = "ESIGN-ACT-14030801",
            SignedAtUtc = reqActive.ContractedAt,
            SignerNationalId = customer.NationalId,
            SignerFullName = $"{customer.FirstName} {customer.LastName}"
        });

        // —— ۲) قرارداد تسویه‌شده (Settled) ——
        var reqSettled = new FacilityRequest
        {
            RequestNumber = "14030115-055",
            CustomerId = customer.Id,
            SelectedPlanId = planDigital.Id,
            ProductCategoryId = homeCat?.Id, // دیجیتال/خانگی نمونه
            Status = RequestStatus.Settled,
            WizardStep = "Done",
            RequestedAmount = 90_000_000,
            ApprovedAmount = 90_000_000,
            FacilityAmountRial = 90_000_000,
            CartTotalRial = 120_000_000,
            RemainingPayableRial = 0,
            InstallmentCount = 6,
            InterestRate = 24,
            SubmittedAt = now.AddMonths(-10),
            ApprovedAt = now.AddMonths(-10).AddDays(1),
            ContractedAt = now.AddMonths(-10).AddDays(2),
            CreatedAt = now.AddMonths(-10),
            Notes = "تسویه کامل"
        };
        db.FacilityRequests.Add(reqSettled);
        await db.SaveChangesAsync();

        db.RequestItems.Add(new RequestItem
        {
            RequestId = reqSettled.Id,
            Title = "گوشی سامسونگ Galaxy A35",
            UnitPrice = 210_040_000,
            Quantity = 1
        });

        var settledInst = BuildPmtSchedule(reqSettled.Id, 90_000_000m, 24m, 6, today.AddMonths(-10));
        foreach (var inst in settledInst)
        {
            inst.Status = InstallmentStatus.Paid;
            inst.PaidAmount = inst.TotalAmount;
            inst.PaidAt = inst.DueDate.ToDateTime(TimeOnly.MinValue).AddDays(2);
            inst.PaymentTrackingCode = $"PAY-S-{inst.InstallmentNumber:D3}";
            db.Installments.Add(inst);
        }
        await db.SaveChangesAsync();

        foreach (var inst in settledInst)
        {
            db.PaymentTransactions.Add(new PaymentTransaction
            {
                PersonId = customer.Id,
                RequestId = reqSettled.Id,
                InstallmentId = inst.Id,
                GatewayId = gateway.Id,
                Amount = inst.TotalAmount,
                Status = "Success",
                TrackingCode = inst.PaymentTrackingCode,
                GatewayRefId = Guid.NewGuid().ToString("N")[..12],
                Description = $"قسط تسویه‌شده {inst.InstallmentNumber}",
                PaidAt = inst.PaidAt,
                Purpose = PaymentPurpose.Installment,
                MethodType = PaymentMethodType.OnlineGateway
            });
        }

        
        // نمونه پرداخت چکی با وضعیت نزد بانک
        db.PaymentTransactions.Add(new PaymentTransaction
        {
            PersonId = customer.Id,
            RequestId = reqActive.Id,
            Amount = 5_000_000,
            Status = "Success",
            TrackingCode = "CHQ-DEMO-001",
            Description = "پیش‌پرداخت با چک",
            PaidAt = now.AddDays(-20),
            Purpose = PaymentPurpose.Prepayment,
            MethodType = PaymentMethodType.Cheque,
            ChequeStatus = ChequeStatus.AtBank,
            ChequeNumber = "12345678",
            ChequeDueDate = DateOnly.FromDateTime(now.AddDays(10)),
            ChequeBankName = "بانک ملی"
        });

        db.ContractDocuments.Add(new ContractDocument
        {
            RequestId = reqSettled.Id,
            Title = "قرارداد تسهیلات دیجیتال — تسویه",
            FileUrl = "/contracts/demo-settled-signed.pdf",
            FileSizeBytes = 52_000,
            IsElectronicallySigned = true,
            SignatureProvider = "امضای الکترونیک دولتی (نمونه)",
            SignatureTrackingCode = "ESIGN-SET-14030115",
            SignedAtUtc = reqSettled.ContractedAt,
            SignerNationalId = customer.NationalId,
            SignerFullName = $"{customer.FirstName} {customer.LastName}"
        });

        // —— ۳) درخواست در مرحله اعتبارسنجی با استعلام قرمز ——
        var reqCredit = new FacilityRequest
        {
            RequestNumber = "14030920-201",
            CustomerId = customer.Id,
            SelectedPlanId = planCarUsed.Id,
            ProductCategoryId = carCat?.Id,
            Status = RequestStatus.CreditChecking,
            WizardStep = "Inquiry",
            RequestedAmount = 2_500_000_000,
            FacilityAmountRial = 2_500_000_000,
            GoodsAmountRial = 5_000_000_000,
            GoodsAmountIsApproximate = true,
            InstallmentsAreApproximate = true,
            InstallmentCount = 24,
            InterestRate = 23,
            SubmittedAt = now.AddDays(-2),
            CreatedAt = now.AddDays(-2),
            Notes = "استعلام درجه اعتباری خارج از محدوده بسته خودرو"
        };
        db.FacilityRequests.Add(reqCredit);
        await db.SaveChangesAsync();

        db.RequestItems.Add(new RequestItem
        {
            RequestId = reqCredit.Id,
            Title = "پژو ۲۰۷ (اعلامی مالک — حدودی)",
            Description = "ثبت کالای خودرو؛ منتظر تأیید کارشناس",
            UnitPrice = 5_000_000_000,
            Quantity = 1,
            IsApproximate = true
        });

        // استعلام‌ها: چند سبز + یک قرمز (رتبه پایین) + یک سفید
        var inqDate = now.AddHours(-6);
        db.PersonInquiries.AddRange(
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqIdentity.Id,
                RequestId = reqCredit.Id,
                InquiryDate = inqDate,
                ExpiresAt = inqDate.AddMinutes(inqIdentity.ValidityMinutes),
                ResultJson = """{"matched":true,"fullName":"علی رضایی"}""",
                NormalizedJson = """{"matched":true,"fullName":"علی رضایی"}""",
                DisplayText = "تأیید هویت",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqCredit.Id,
                RequestId = reqCredit.Id,
                InquiryDate = inqDate,
                ExpiresAt = inqDate.AddMinutes(inqCredit.ValidityMinutes),
                ResultJson = """{"grade":"D"}""",
                NormalizedJson = """{"grade":"D"}""",
                DisplayText = "رتبه D — خارج از محدوده بسته خودرو (حداقل B+)",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.OutOfRange // قرمز
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqBounced.Id,
                RequestId = reqCredit.Id,
                InquiryDate = inqDate,
                ExpiresAt = inqDate.AddMinutes(inqBounced.ValidityMinutes),
                ResultJson = """{"hasBounced":false,"count":0}""",
                NormalizedJson = """{"hasBounced":false,"count":0}""",
                DisplayText = "بدون چک برگشتی",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqInternal.Id,
                RequestId = reqCredit.Id,
                InquiryDate = inqDate,
                ExpiresAt = inqDate.AddMinutes(60),
                ResultJson = "{}",
                NormalizedJson = "{}",
                DisplayText = "خطا در ارتباط با سامانه لیزینگ",
                IsSuccessful = false,
                ErrorMessage = "Timeout",
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.NoResult // زرد
            }
        );

        // —— ۴) درخواست در مرحله تضامین (چک صیادی + راهنما) ——
        var reqCollateral = new FacilityRequest
        {
            RequestNumber = "14030922-202",
            CustomerId = customer.Id,
            SelectedPlanId = planHome.Id,
            ProductCategoryId = homeCat?.Id,
            Status = RequestStatus.PendingGuarantor,
            WizardStep = "Collateral",
            RequestedAmount = 120_000_000,
            FacilityAmountRial = 120_000_000,
            CartTotalRial = 170_000_000,
            RemainingPayableRial = 50_000_000,
            InstallmentCount = 18,
            InterestRate = 26,
            SubmittedAt = now.AddDays(-1),
            CreatedAt = now.AddDays(-1),
            Notes = "منتظر آپلود تصویر چک صیادی"
        };
        db.FacilityRequests.Add(reqCollateral);
        await db.SaveChangesAsync();

        db.RequestItems.Add(new RequestItem
        {
            RequestId = reqCollateral.Id,
            Title = "جاروبرقی رباتیک شیائومی",
            UnitPrice = 329_990_000,
            Quantity = 1
        });

        // استعلام‌های سبز کامل برای این درخواست
        db.PersonInquiries.AddRange(
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqIdentity.Id,
                RequestId = reqCollateral.Id,
                InquiryDate = now.AddDays(-1),
                ExpiresAt = now.AddDays(1),
                ResultJson = """{"matched":true}""",
                NormalizedJson = """{"matched":true}""",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange,
                ReusedFromCache = true
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqShahkar.Id,
                RequestId = reqCollateral.Id,
                InquiryDate = now.AddDays(-1),
                ExpiresAt = now.AddDays(1),
                ResultJson = """{"matched":true}""",
                NormalizedJson = """{"matched":true}""",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange,
                ReusedFromCache = true
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqFacilities.Id,
                RequestId = reqCollateral.Id,
                InquiryDate = now.AddDays(-1),
                ExpiresAt = now.AddHours(12),
                ResultJson = """{"OverdueCount":0,"OverdueAmount":0}""",
                NormalizedJson = """{"OverdueCount":0,"OverdueAmount":0}""",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange
            },
            new PersonInquiry
            {
                PersonId = customer.Id,
                InquiryDefinitionId = inqCredit.Id,
                RequestId = reqCollateral.Id,
                InquiryDate = now.AddDays(-1),
                ExpiresAt = now.AddHours(12),
                ResultJson = """{"grade":"B+"}""",
                NormalizedJson = """{"grade":"B+"}""",
                IsSuccessful = true,
                IsPaid = true,
                ComplianceStatus = InquiryComplianceStatus.InRange
            }
        );

        db.RequestCollaterals.Add(new RequestCollateral
        {
            RequestId = reqCollateral.Id,
            CollateralType = "چک صیادی",
            Title = "چک صیادی — در انتظار آپلود تصویر",
            GroupCode = "A",
            Weight = 1,
            EstimatedValue = 120_000_000,
            Status = "Pending",
            DetailsJson = """{"guidanceKey":"cheque-sayadi","hint":"قبل از ارسال اصل چک، تصویر چک را بارگذاری کنید. تاریخ، مبلغ به عدد و حروف، و در وجه شرکت را مطابق نمونه پر کنید."}"""
        });

        // اقساط حدودی برای درخواست تضامین
        foreach (var inst in BuildPmtSchedule(reqCollateral.Id, 120_000_000m, 26m, 18, today.AddMonths(1)))
            db.Installments.Add(inst);

        // —— ۵) درخواست خودرو با فرم ثبت کالای مالک (Draft / ثبت کالا) ——
        var reqVehicle = new FacilityRequest
        {
            RequestNumber = "14030925-203",
            CustomerId = customer.Id,
            SelectedPlanId = planCarUsed.Id,
            ProductCategoryId = carCat?.Id,
            Status = RequestStatus.Draft,
            WizardStep = "GoodsRegistration",
            GoodsAmountRial = 4_800_000_000,
            GoodsAmountIsApproximate = true,
            InstallmentsAreApproximate = true,
            RequestedAmount = 2_400_000_000,
            FacilityAmountRial = 2_400_000_000,
            InstallmentCount = 36,
            InterestRate = 23,
            Notes = "ثبت مشخصات خودرو سواری توسط مشتری — منتظر بررسی کارشناس"
        };
        db.FacilityRequests.Add(reqVehicle);
        await db.SaveChangesAsync();

        db.RequestItems.Add(new RequestItem
        {
            RequestId = reqVehicle.Id,
            Title = "دنا پلاس توربو — مدل ۱۴۰۲",
            Description = """{"brand":"ایران‌خودرو","model":"دنا پلاس توربو","year":1402,"color":"سفید","chassis":"IR1234567890XYZ","ownerName":"علی رضایی","ownerMobile":"09123456789","ownerPriceRial":4800000000,"city":"تهران","notes":"کارکرد ۴۵ هزار کیلومتر"}""",
            UnitPrice = 4_800_000_000,
            Quantity = 1,
            IsApproximate = true
        });

        // لاگ وضعیت‌ها
        db.RequestStatusLogs.AddRange(
            new RequestStatusLog { RequestId = reqActive.Id, FromStatus = RequestStatus.Approved, ToStatus = RequestStatus.Active, Description = "انعقاد قرارداد", ChangedBy = "System" },
            new RequestStatusLog { RequestId = reqSettled.Id, FromStatus = RequestStatus.Active, ToStatus = RequestStatus.Settled, Description = "تسویه کامل اقساط", ChangedBy = "System" },
            new RequestStatusLog { RequestId = reqCredit.Id, FromStatus = RequestStatus.Draft, ToStatus = RequestStatus.CreditChecking, Description = "ورود به اعتبارسنجی", ChangedBy = "Customer" },
            new RequestStatusLog { RequestId = reqCollateral.Id, FromStatus = RequestStatus.CreditChecking, ToStatus = RequestStatus.PendingGuarantor, Description = "ورود به مرحله تضامین", ChangedBy = "Customer" }
        );

        // —— قالب قرارداد پیش‌فرض ——
        if (!await db.ContractTemplates.AnyAsync())
        {
            db.ContractTemplates.Add(new ContractTemplate
            {
                Code = "DEFAULT",
                Title = "قرارداد تسهیلات کالایی راهکار",
                PlanId = planHome.Id,
                BodyTemplate = @"
<div style='font-family:Tahoma;direction:rtl;line-height:1.9;padding:24px'>
  <h2 style='text-align:center;color:#be123c'>قرارداد تسهیلات</h2>
  <p>این قرارداد بین شرکت <strong>راهکار</strong> (تسهیلات‌دهنده) و آقای/خانم
  <strong>{{CustomerName}}</strong> به شماره ملی <strong>{{NationalId}}</strong>
  و موبایل <strong>{{Mobile}}</strong> منعقد می‌گردد.</p>
  <p>شماره درخواست: <strong>{{RequestNumber}}</strong><br/>
  طرح تسهیلات: <strong>{{PlanTitle}}</strong><br/>
  مبلغ تسهیلات: <strong>{{FacilityAmount}}</strong> ریال<br/>
  تعداد اقساط: <strong>{{InstallmentCount}}</strong> · نرخ سود: <strong>{{InterestRate}}</strong>٪</p>
  <p>مشتری متعهد است اقساط را در سررسیدهای مقرر پرداخت نماید. این نسخه با امضای الکترونیک
  به شماره پیگیری <strong>{{SignatureCode}}</strong> معتبر است.</p>
  <p style='margin-top:48px'>تاریخ قرارداد: {{ContractDate}}</p>
  <p>امضا الکترونیک مشتری: ........................</p>
</div>"
            });
            db.ContractTemplates.Add(new ContractTemplate
            {
                Code = "CAR-DEFAULT",
                Title = "قرارداد تسهیلات خودرو",
                PlanId = planCarUsed.Id,
                BodyTemplate = @"
<div style='font-family:Tahoma;direction:rtl;line-height:1.9;padding:24px'>
  <h2 style='text-align:center'>قرارداد تسهیلات خودرو</h2>
  <p>مشتری <strong>{{CustomerName}}</strong> (کدملی {{NationalId}}) طبق طرح
  <strong>{{PlanTitle}}</strong> مبلغ <strong>{{FacilityAmount}}</strong> ریال تسهیلات دریافت می‌کند.</p>
  <p>شماره درخواست {{RequestNumber}} · اقساط {{InstallmentCount}} ماهه با نرخ {{InterestRate}}٪</p>
  <p>امضای الکترونیک: {{SignatureCode}} · تاریخ: {{ContractDate}}</p>
</div>"
            });
        }

        // —— پیام‌های داشبورد ——
        db.CustomerMessages.AddRange(
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqActive.Id,
                MessageType = "InstallmentDue",
                Title = "سررسید قسط ۵ قرارداد ۱۴۰۳۰۸۰۱-۱۰۱",
                Body = "قسط شماره ۵ قرارداد لوازم خانگی سررسید شده است. از منوی پرداخت‌ها می‌توانید تسویه کنید.",
                ActionUrl = "/payments",
                CreatedAt = now.AddHours(-5)
            },
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqActive.Id,
                MessageType = "RequestStatus",
                Title = "قرارداد شما فعال شد",
                Body = "قرارداد تسهیلات لوازم خانگی منعقد و جدول اقساط در داشبورد قابل مشاهده است. فایل PDF امضاشده از جزئیات درخواست قابل دانلود است.",
                ActionUrl = $"/request/{reqActive.Id}",
                IsRead = true,
                ReadAt = now.AddMonths(-4).AddDays(4),
                CreatedAt = reqActive.ContractedAt ?? now.AddMonths(-4)
            },
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqSettled.Id,
                MessageType = "RequestStatus",
                Title = "تسویه کامل قرارداد",
                Body = "تمام اقساط قرارداد دیجیتال پرداخت و وضعیت به «تسویه شده» تغییر یافت.",
                ActionUrl = $"/request/{reqSettled.Id}",
                IsRead = true,
                CreatedAt = now.AddMonths(-4)
            },
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqCredit.Id,
                MessageType = "RequestStatus",
                Title = "نتیجه استعلام خارج از محدوده",
                Body = "درجه اعتباری (D) با حداقل موردنیاز بسته خودرو (B+) مطابقت ندارد. لطفاً طرح دیگری انتخاب کنید یا پس از بهبود رتبه مجدداً اقدام نمایید.",
                ActionUrl = $"/request/{reqCredit.Id}",
                CreatedAt = now.AddHours(-5)
            },
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqCollateral.Id,
                MessageType = "RequestStatus",
                Title = "تکمیل تضامین — چک صیادی",
                Body = "لطفاً تصویر چک صیادی را مطابق راهنمای پر کردن در مرحله تضامین بارگذاری کنید.",
                ActionUrl = $"/request/{reqCollateral.Id}",
                CreatedAt = now.AddHours(-20)
            },
            new CustomerMessage
            {
                PersonId = customer.Id,
                RequestId = reqVehicle.Id,
                MessageType = "System",
                Title = "ثبت کالای خودرو",
                Body = "مشخصات خودرو سواری ثبت شد. پس از تأیید کارشناس، مبالغ اقساط از حالت حدودی خارج می‌شوند.",
                ActionUrl = $"/request/{reqVehicle.Id}",
                CreatedAt = now.AddHours(-2)
            }
        );

        await db.SaveChangesAsync();
        logger.LogInformation(
            "Demo scenario seeded: Active={A}, Settled={S}, CreditRed={C}, Collateral={G}, VehicleGoods={V}",
            reqActive.RequestNumber, reqSettled.RequestNumber, reqCredit.RequestNumber,
            reqCollateral.RequestNumber, reqVehicle.RequestNumber);
    }

    /// <summary>جدول اقساط ساده بر اساس نرخ سالانه و تعداد (تقریب PMT)</summary>
    private static List<Installment> BuildPmtSchedule(
        Guid requestId, decimal principal, decimal annualRatePercent, int count, DateOnly firstDue)
    {
        var list = new List<Installment>();
        if (count <= 0) return list;
        var monthlyRate = annualRatePercent / 100m / 12m;
        decimal pmt;
        if (monthlyRate == 0)
            pmt = Math.Round(principal / count, 0);
        else
        {
            var factor = (decimal)Math.Pow(1 + (double)monthlyRate, count);
            pmt = Math.Round(principal * monthlyRate * factor / (factor - 1), 0);
        }

        var remaining = principal;
        for (var i = 1; i <= count; i++)
        {
            var interest = Math.Round(remaining * monthlyRate, 0);
            var prin = pmt - interest;
            if (i == count) prin = remaining;
            remaining -= prin;
            list.Add(new Installment
            {
                RequestId = requestId,
                InstallmentNumber = i,
                DueDate = firstDue.AddMonths(i - 1),
                PrincipalAmount = prin,
                InterestAmount = interest,
                TotalAmount = prin + interest,
                Status = InstallmentStatus.Pending
            });
        }
        return list;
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
