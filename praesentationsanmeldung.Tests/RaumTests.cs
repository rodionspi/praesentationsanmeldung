using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class RaumTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public void Kapazitaet_von_1_bis_1000_ist_gueltig(int kapazitaet)
    {
        var raum = new Raum { Bezeichnung = "A101", Kapazitaet = kapazitaet };

        var fehler = Hilfe.Pruefen(raum);

        Assert.Empty(fehler);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1001)]
    public void Kapazitaet_ausserhalb_von_1_bis_1000_ist_ungueltig(int kapazitaet)
    {
        var raum = new Raum { Bezeichnung = "A101", Kapazitaet = kapazitaet };

        var fehler = Hilfe.Pruefen(raum);

        Assert.Contains("Bitte eine Zahl von 1 bis 1000 eingeben.", fehler);
    }

    [Fact]
    public void Bezeichnung_fehlt()
    {
        var raum = new Raum { Bezeichnung = "", Kapazitaet = 20 };

        var fehler = Hilfe.Pruefen(raum);

        Assert.Contains("Bitte eine Bezeichnung eingeben.", fehler);
    }

    [Fact]
    public void Bezeichnung_mit_51_Zeichen_ist_zu_lang()
    {
        var raum = new Raum { Bezeichnung = new string('A', 51), Kapazitaet = 20 };

        var fehler = Hilfe.Pruefen(raum);

        Assert.Contains("Die Bezeichnung darf maximal 50 Zeichen lang sein.", fehler);
    }
}
