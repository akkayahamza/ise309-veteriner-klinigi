using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace VeterinerKlinigi.Data;

[DbContext(typeof(KlinikDb))]
[Migration("20261217000000_IlkKlinik")]
public sealed class IlkKlinik : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetRoles" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetRoles" PRIMARY KEY,
            "Name" TEXT NULL,
            "NormalizedName" TEXT NULL,
            "ConcurrencyStamp" TEXT NULL
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetUsers" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetUsers" PRIMARY KEY,
            "UserName" TEXT NULL,
            "NormalizedUserName" TEXT NULL,
            "Email" TEXT NULL,
            "NormalizedEmail" TEXT NULL,
            "EmailConfirmed" INTEGER NOT NULL,
            "PasswordHash" TEXT NULL,
            "SecurityStamp" TEXT NULL,
            "ConcurrencyStamp" TEXT NULL,
            "PhoneNumber" TEXT NULL,
            "PhoneNumberConfirmed" INTEGER NOT NULL,
            "TwoFactorEnabled" INTEGER NOT NULL,
            "LockoutEnd" TEXT NULL,
            "LockoutEnabled" INTEGER NOT NULL,
            "AccessFailedCount" INTEGER NOT NULL
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetRoleClaims" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY AUTOINCREMENT,
            "RoleId" TEXT NOT NULL,
            "ClaimType" TEXT NULL,
            "ClaimValue" TEXT NULL,
            CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetUserClaims" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY AUTOINCREMENT,
            "UserId" TEXT NOT NULL,
            "ClaimType" TEXT NULL,
            "ClaimValue" TEXT NULL,
            CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetUserLogins" (
            "LoginProvider" TEXT NOT NULL,
            "ProviderKey" TEXT NOT NULL,
            "ProviderDisplayName" TEXT NULL,
            "UserId" TEXT NOT NULL,
            CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
            CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetUserRoles" (
            "UserId" TEXT NOT NULL,
            "RoleId" TEXT NOT NULL,
            CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
            CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "AspNetUserTokens" (
            "UserId" TEXT NOT NULL,
            "LoginProvider" TEXT NOT NULL,
            "Name" TEXT NOT NULL,
            "Value" TEXT NULL,
            CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
            CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "EvcilHayvanlar" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_EvcilHayvanlar" PRIMARY KEY AUTOINCREMENT,
            "SahipId" TEXT NOT NULL,
            "Ad" TEXT NOT NULL,
            "Tur" TEXT NOT NULL,
            "DogumTarihi" TEXT NULL,
            CONSTRAINT "FK_EvcilHayvanlar_AspNetUsers_SahipId" FOREIGN KEY ("SahipId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "Randevular" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Randevular" PRIMARY KEY AUTOINCREMENT,
            "EvcilHayvanId" INTEGER NOT NULL,
            "VeterinerId" TEXT NOT NULL,
            "RandevuTarihi" TEXT NOT NULL,
            "Durum" INTEGER NOT NULL,
            CONSTRAINT "FK_Randevular_AspNetUsers_VeterinerId" FOREIGN KEY ("VeterinerId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
            CONSTRAINT "FK_Randevular_EvcilHayvanlar_EvcilHayvanId" FOREIGN KEY ("EvcilHayvanId") REFERENCES "EvcilHayvanlar" ("Id") ON DELETE RESTRICT
        )
        """);
        migrationBuilder.Sql("""
        CREATE TABLE IF NOT EXISTS "Muayeneler" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Muayeneler" PRIMARY KEY AUTOINCREMENT,
            "RandevuId" INTEGER NOT NULL,
            "Tani" TEXT NOT NULL,
            "Notlar" TEXT NULL,
            "KayitUtc" TEXT NOT NULL,
            CONSTRAINT "FK_Muayeneler_Randevular_RandevuId" FOREIGN KEY ("RandevuId") REFERENCES "Randevular" ("Id") ON DELETE RESTRICT
        )
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId")
        """);
        migrationBuilder.Sql("""
        CREATE UNIQUE INDEX IF NOT EXISTS "RoleNameIndex" ON "AspNetRoles" ("NormalizedName")
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId")
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId")
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId")
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "EmailIndex" ON "AspNetUsers" ("NormalizedEmail")
        """);
        migrationBuilder.Sql("""
        CREATE UNIQUE INDEX IF NOT EXISTS "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName")
        """);
        migrationBuilder.Sql("""
        CREATE INDEX IF NOT EXISTS "IX_EvcilHayvanlar_SahipId" ON "EvcilHayvanlar" ("SahipId")
        """);
        migrationBuilder.Sql("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Muayeneler_RandevuId" ON "Muayeneler" ("RandevuId")
        """);
        migrationBuilder.Sql("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Randevular_EvcilHayvanId_RandevuTarihi" ON "Randevular" ("EvcilHayvanId", "RandevuTarihi") WHERE "Durum" <> 2
        """);
        migrationBuilder.Sql("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Randevular_VeterinerId_RandevuTarihi" ON "Randevular" ("VeterinerId", "RandevuTarihi") WHERE "Durum" <> 2
        """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Klinik kayıtları için yedekten dönün.");
}
