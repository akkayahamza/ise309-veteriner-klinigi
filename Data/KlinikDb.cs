using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public sealed class KlinikDb(DbContextOptions<KlinikDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<Muayene> Muayeneler => Set<Muayene>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<KlinikSaatleri> KlinikSaatleri => Set<KlinikSaatleri>();
    public DbSet<HekimProfili> HekimProfilleri => Set<HekimProfili>();
    public DbSet<HekimHizmeti> HekimHizmetleri => Set<HekimHizmeti>();
    public DbSet<HekimSaati> HekimSaatleri => Set<HekimSaati>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<HekimProfili>().HasKey(x=>x.VeterinerId);
        b.Entity<HekimHizmeti>().HasKey(x=>new {x.VeterinerId,x.HizmetId});
        b.Entity<HekimSaati>().HasKey(x=>new {x.VeterinerId,x.Gun});
        b.Entity<AsiKaydi>().HasOne(x=>x.EvcilHayvan).WithMany(x=>x.Asilar).HasForeignKey(x=>x.EvcilHayvanId);
        b.Entity<Randevu>().HasOne<Hizmet>().WithMany().HasForeignKey(x=>x.HizmetId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<EvcilHayvan>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.SahipId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x => x.Veteriner).WithMany().HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x => x.EvcilHayvan).WithMany(x => x.Randevular).HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasIndex(x => new { x.VeterinerId, x.RandevuTarihi }).IsUnique().HasFilter("\"Durum\" <> 2");
        b.Entity<Randevu>().HasIndex(x => new { x.EvcilHayvanId, x.RandevuTarihi }).IsUnique().HasFilter("\"Durum\" <> 2");
        b.Entity<Randevu>().Property(x => x.Durum).IsConcurrencyToken();
        b.Entity<Muayene>().HasOne(x => x.Randevu).WithOne(x => x.Muayene).HasForeignKey<Muayene>(x => x.RandevuId).OnDelete(DeleteBehavior.Restrict);
    }
}
