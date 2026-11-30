using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class PraesentationTests
{
    [Fact]
    public void Gueltige_Praesentation_hat_keine_Fehler()
    {
        var praesentation = new Praesentation { Titel = "Bienen in der Stadt", Beschreibung = "Beobachtungen", Beginn = DateTime.Now.AddDays(7), RaumId = 1 };

        var fehler = Hilfe.Pruefen(praesentation);

        Assert.Empty(fehler);
    }

    [Fact]
    public void Titel_fehlt()
    {
        var praesentation = new Praesentation { Titel = "", Beginn = DateTime.Now.AddDays(7), RaumId = 1 };

        var fehler = Hilfe.Pruefen(praesentation);

        Assert.Contains("Bitte einen Titel eingeben.", fehler);
    }

    [Fact]
    public void Titel_mit_201_Zeichen_ist_zu_lang()
    {
        var praesentation = new Praesentation { Titel = new string('T', 201), Beginn = DateTime.Now.AddDays(7), RaumId = 1 };

        var fehler = Hilfe.Pruefen(praesentation);

        Assert.Contains("Der Titel darf maximal 200 Zeichen lang sein.", fehler);
    }

    [Fact]
    public void Beschreibung_mit_2001_Zeichen_ist_zu_lang()
    {
        var praesentation = new Praesentation { Titel = "Bienen", Beschreibung = new string('B', 2001), Beginn = DateTime.Now.AddDays(7), RaumId = 1 };

        var fehler = Hilfe.Pruefen(praesentation);

        Assert.Contains("Die Beschreibung darf maximal 2000 Zeichen lang sein.", fehler);
    }
}
