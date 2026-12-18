namespace VeterinerKlinigi.Models;

public sealed record RandevuDto(int Id, string Hayvan, DateTime RandevuTarihi,
    string Durum, string HizmetAdi, int SureDakika, decimal Ucret);
