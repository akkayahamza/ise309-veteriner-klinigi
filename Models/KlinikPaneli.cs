namespace VeterinerKlinigi.Models;

public sealed record SiradakiRandevu(string Hayvan, DateTime Zaman);
public sealed record KlinikPaneli(bool HayvaniVar, SiradakiRandevu? Siradaki);
