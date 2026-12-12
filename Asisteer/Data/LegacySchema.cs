using Microsoft.EntityFrameworkCore;

namespace Asisteer.Data;

/// <summary>
/// EF Core migration'larından önce kurulmuş veritabanları için geçiş. Eskiden tablolar EnsureCreated ile kurulup
/// sonradan eklenen sütunlar açılışta elle yazılmış SQL ile ekleniyordu. Migration geçmişi olmayan ama tabloları
/// olan bir veritabanında bu SQL bir kez daha çalışır (hepsi "IF NOT EXISTS"), şema "Baslangic" migration'ının
/// hâline gelir ve geçmişe o migration yazılır. Sonrasını Database.MigrateAsync yürütür.
/// </summary>
public static class LegacySchema
{
    public const string BaselineMigration = "20261212163107_Baslangic";

    public static async Task PrepareAsync(AppDbContext db)
    {
        var hasUsers = await ScalarAsync(db, """SELECT to_regclass('public."Users"') IS NOT NULL""");
        var hasHistory = await ScalarAsync(db, """SELECT to_regclass('public."__EFMigrationsHistory"') IS NOT NULL""");
        if (!hasUsers || hasHistory) return;

        // EnsureCreated mevcut tabloya yeni sütun eklemez.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "DepartmentCustom" character varying(120);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "Username" character varying(24);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "PasswordHash" character varying(500);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "GoogleSubject" character varying(128);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ALTER COLUMN "Email" DROP NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "Users"
            SET "Username" = 'kullanici_' || substr(replace("Id"::text, '-', ''), 1, 12)
            WHERE "Username" IS NULL OR btrim("Username") = '';
            """);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ALTER COLUMN "Username" SET NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_Username" ON "Users" ("Username");""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_GoogleSubject" ON "Users" ("GoogleSubject") WHERE "GoogleSubject" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "Department" character varying(120) NOT NULL DEFAULT '';""");
        // Akademisyenin tek bağlantı alanı (ORCID/kurum sayfası) satır başına bir adres tutan bağlantı listesine taşındı.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "Links" character varying(1000);""");
        await db.Database.ExecuteSqlRawAsync("""UPDATE "MentorProfiles" SET "Links" = "ProfileUrl" WHERE "Links" IS NULL AND "ProfileUrl" IS NOT NULL AND "ProfileUrl" <> '';""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "ContactEmail" character varying(254);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "GithubUrl" character varying(300);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "OtherLinks" character varying(1000);""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "ListingSummaries" (
                "StudentId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "ListingId" uuid NOT NULL REFERENCES "Listings" ("Id") ON DELETE CASCADE,
                "Text" character varying(2000) NOT NULL,
                "MentorText" character varying(2000) NOT NULL DEFAULT '',
                "CreatedAt" timestamp with time zone NOT NULL,
                PRIMARY KEY ("StudentId", "ListingId")
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "StudentCvs" (
                "UserId" uuid NOT NULL PRIMARY KEY REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "FileName" character varying(120) NOT NULL,
                "Content" bytea NOT NULL,
                "UploadedAt" timestamp with time zone NOT NULL
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""DROP TABLE IF EXISTS "LoginTokens";""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "ListingSummaries" ADD COLUMN IF NOT EXISTS "MentorText" character varying(2000) NOT NULL DEFAULT '';""");
        // Yapay zekâ ile işleme için açık rıza. Mevcut öğrencilerde boş başlar: onay verene kadar model çağrılmaz.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LlmConsentAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "VerifiedEmail" character varying(254);""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "EmailVerifiedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_VerifiedEmail" ON "Users" ("VerifiedEmail") WHERE "VerifiedEmail" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "EmailVerifications" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "UserId" uuid NOT NULL REFERENCES "Users" ("Id") ON DELETE CASCADE,
                "Email" character varying(254) NOT NULL,
                "TokenHash" character varying(64) NOT NULL,
                "ExpiresAt" timestamp with time zone NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                "ConsumedAt" timestamp with time zone
            );
            """);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_EmailVerifications_TokenHash" ON "EmailVerifications" ("TokenHash");""");
        await db.Database.ExecuteSqlRawAsync("""CREATE INDEX IF NOT EXISTS "IX_EmailVerifications_UserId" ON "EmailVerifications" ("UserId");""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "StudentProfiles" ADD COLUMN IF NOT EXISTS "WizardStep" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "WizardStep" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MentorProfiles" ADD COLUMN IF NOT EXISTS "PublishedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""UPDATE "MentorProfiles" SET "PublishedAt" = "UpdatedAt" WHERE "PublishedAt" IS NULL AND "WizardStep" = 0;""");
        // Hesap e-postası, bildirim tercihi, oturum damgası, giriş kilidi ve hesap silme.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "AccountEmailConfirmedAt" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "NotifyByEmail" boolean NOT NULL DEFAULT TRUE;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "SecurityStamp" character varying(64) NOT NULL DEFAULT '';""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "FailedLogins" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LockedUntil" timestamp with time zone;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "DeletedAt" timestamp with time zone;""");
        // Google'dan gelen adres Google tarafından doğrulanmıştır.
        await db.Database.ExecuteSqlRawAsync("""UPDATE "Users" SET "AccountEmailConfirmedAt" = "CreatedAt" WHERE "AccountEmailConfirmedAt" IS NULL AND "GoogleSubject" IS NOT NULL AND "Email" IS NOT NULL;""");
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "EmailVerifications" ADD COLUMN IF NOT EXISTS "Purpose" integer NOT NULL DEFAULT 0;""");
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "DataProtectionKeys" (
                "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                "FriendlyName" character varying(200) NOT NULL,
                "Xml" text NOT NULL
            );
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL PRIMARY KEY,
                "ProductVersion" character varying(32) NOT NULL
            );
            """);
        await db.Database.ExecuteSqlRawAsync(
            """INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion") VALUES ({0}, '10.0.4') ON CONFLICT DO NOTHING;""",
            BaselineMigration);
    }

    private static async Task<bool> ScalarAsync(AppDbContext db, string sql)
    {
        var conn = db.Database.GetDbConnection();
        var opened = conn.State != System.Data.ConnectionState.Open;
        if (opened) await conn.OpenAsync();
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return await cmd.ExecuteScalarAsync() is true;
        }
        finally
        {
            if (opened) await conn.CloseAsync();
        }
    }
}
