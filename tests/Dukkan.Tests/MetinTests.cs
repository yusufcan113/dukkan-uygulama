using Dukkan;

public class MetinTests
{
    [Theory]
    [InlineData("ışık", "ISIK")]
    [InlineData("Işık", "ISIK")]
    [InlineData("işık", "ISIK")]
    [InlineData("istanbul", "ISTANBUL")]
    [InlineData("  rose  leğen ", "ROSE LEGEN")]
    [InlineData("çömüş", "COMUS")]
    public void Normalize_turkce_buyuk_harf_ve_bosluk(string girdi, string beklenen)
        => Assert.Equal(beklenen, Metin.Normalize(girdi));

    [Fact]
    public void Normalize_i_ve_I_yazimlari_eslesir()
        => Assert.Equal(Metin.Normalize("IŞIK"), Metin.Normalize("işık"));

    [Fact]
    public void LikeKacis_joker_karakterleri_kacirir()
        => Assert.Equal(@"\%50 A\_B \\", Metin.LikeKacis(@"%50 A_B \"));

    [Fact]
    public void SemaOlustur_iki_kez_calisinca_hata_vermez()
    {
        using var c = Db.Ac("Data Source=:memory:");
        Db.SemaOlustur(c);
        Db.SemaOlustur(c);
    }
}
