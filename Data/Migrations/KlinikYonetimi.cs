using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace VeterinerKlinigi.Data;

[DbContext(typeof(KlinikDb))]
[Migration("20261218000000_KlinikYonetimi")]
public sealed class KlinikYonetimi : Migration
{
    protected override void Up(MigrationBuilder b)
    {
        b.Sql("""
        CREATE TABLE Hizmetler (Id INTEGER PRIMARY KEY AUTOINCREMENT, Ad TEXT NOT NULL, Sure INTEGER NOT NULL, Ucret TEXT NOT NULL);
        CREATE TABLE KlinikSaatleri (Id INTEGER PRIMARY KEY, Baslangic INTEGER NOT NULL, Bitis INTEGER NOT NULL);
        CREATE TABLE HekimProfilleri (VeterinerId TEXT PRIMARY KEY REFERENCES AspNetUsers(Id) ON DELETE CASCADE, Ad TEXT NOT NULL, Uzmanlik TEXT NOT NULL);
        CREATE TABLE HekimHizmetleri (VeterinerId TEXT REFERENCES AspNetUsers(Id) ON DELETE CASCADE, HizmetId INTEGER REFERENCES Hizmetler(Id) ON DELETE CASCADE, PRIMARY KEY (VeterinerId,HizmetId));
        CREATE TABLE HekimSaatleri (VeterinerId TEXT REFERENCES AspNetUsers(Id) ON DELETE CASCADE, Gun INTEGER NOT NULL, Baslangic INTEGER NOT NULL, Bitis INTEGER NOT NULL, PRIMARY KEY (VeterinerId,Gun));
        CREATE TABLE AsiKayitlari (Id INTEGER PRIMARY KEY AUTOINCREMENT, EvcilHayvanId INTEGER NOT NULL REFERENCES EvcilHayvanlar(Id) ON DELETE CASCADE, Ad TEXT NOT NULL, YapildigiTarih TEXT NOT NULL, SonrakiDoz TEXT NULL);
        CREATE INDEX IX_AsiKayitlari_EvcilHayvanId ON AsiKayitlari(EvcilHayvanId);
        INSERT INTO Hizmetler (Ad,Sure,Ucret) VALUES ('Genel muayene',30,'0');
        INSERT INTO KlinikSaatleri (Id,Baslangic,Bitis) VALUES (1,540,1020);
        ALTER TABLE EvcilHayvanlar ADD COLUMN Irk TEXT NULL;
        ALTER TABLE EvcilHayvanlar ADD COLUMN Kilo REAL NULL;
        ALTER TABLE Randevular ADD COLUMN HizmetId INTEGER NULL REFERENCES Hizmetler(Id) ON DELETE SET NULL;
        ALTER TABLE Randevular ADD COLUMN HizmetAdi TEXT NOT NULL DEFAULT 'Genel muayene';
        ALTER TABLE Randevular ADD COLUMN SureDakika INTEGER NOT NULL DEFAULT 30;
        ALTER TABLE Randevular ADD COLUMN Ucret TEXT NOT NULL DEFAULT '0';
        """);
    }
    protected override void Down(MigrationBuilder b) =>
        throw new NotSupportedException("Klinik kayıtları için yedekten dönün.");
}
