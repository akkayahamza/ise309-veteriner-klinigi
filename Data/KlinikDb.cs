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
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<EvcilHayvan>().HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.SahipId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x => x.Veteriner).WithMany().HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(x => x.EvcilHayvan).WithMany(x => x.Randevular).HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasIndex(x => new { x.VeterinerId, x.RandevuTarihi }).IsUnique().HasFilter("\"Durum\" <> 2");
        b.Entity<Randevu>().HasIndex(x => new { x.EvcilHayvanId, x.RandevuTarihi }).IsUnique().HasFilter("\"Durum\" <> 2");
        b.Entity<Randevu>().Property(x => x.Durum).IsConcurrencyToken();
        b.Entity<Muayene>().HasOne(x => x.Randevu).WithOne(x => x.Muayene).HasForeignKey<Muayene>(x => x.RandevuId).OnDelete(DeleteBehavior.Restrict);
    }
}
