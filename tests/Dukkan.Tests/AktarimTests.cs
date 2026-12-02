using Dukkan;

public class AktarimTests
{
    [Fact]
    public void SatirOku_alanlari_esler_kurusa_cevirir()
    {
        var (kod, u) = Aktarim.SatirOku("3564\t8699120035539\tROSE LEGEN 8NO\t180.00\t27.50\t18\t0");
        Assert.Equal(("3564", "8699120035539", "ROSE LEGEN 8NO", 18000L, 2750L, 18L, false),
                     (kod, u.Barkod, u.Ad, u.SatisKurus, u.AlisKurus, u.Stok, u.Pasif));
    }

    [Fact]
    public void SatirOku_bos_barkod_null_absurt_stok_ve_pasif()
    {
        var (_, u) = Aktarim.SatirOku("1\t\tKISKAÇLI TOKA\t0.00\t0.00\t-8699905590092\t1");
        Assert.Equal((null, -8699905590092L, true), (u.Barkod, u.Stok, u.Pasif));
    }

    [Fact]
    public void SatirOku_sutun_sayisi_yanlissa_hata()
        => Assert.Throws<FormatException>(() => Aktarim.SatirOku("1\t2\t3"));

    [Fact]
    public void Calistir_hedef_dosya_varsa_dokunmadan_durur()
    {
        var hedef = Path.GetTempFileName();
        File.WriteAllText(hedef, "canli");
        var tsv = Path.GetTempFileName();
        File.WriteAllText(tsv, "1\t1\tA\t1.00\t1.00\t1\t0\n");
        Assert.Equal(1, Aktarim.Calistir(["--aktar", tsv, hedef]));
        Assert.Equal("canli", File.ReadAllText(hedef));
    }
}
