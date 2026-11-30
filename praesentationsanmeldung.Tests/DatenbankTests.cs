using Microsoft.EntityFrameworkCore;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class DatenbankTests : IDisposable
{
    private readonly AppDbContext _db;

    public DatenbankTests()
    {
        _db = TestDatenbank.Leer();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private G3Sus NeuerG3Sus(string email)
    {
        return new G3Sus { Vorname = "Lena", Nachname = "Müller", Klasse = "G3a", Email = email, PasswortHash = "x" };
    }

    [Fact]
    public void Raum_mit_Kapazitaet_0_wird_abgelehnt()
    {
        _db.Raeume.Add(new Raum { Bezeichnung = "C302", Kapazitaet = 0 });

        Assert.Throws<DbUpdateException>(() => _db.SaveChanges());
    }

    [Fact]
    public void Gleiche_Raumbezeichnung_zweimal_wird_abgelehnt()
    {
        _db.Raeume.Add(new Raum { Bezeichnung = "A101", Kapazitaet = 28 });
        _db.Raeume.Add(new Raum { Bezeichnung = "A101", Kapazitaet = 30 });

        Assert.Throws<DbUpdateException>(() => _db.SaveChanges());
    }

    [Fact]
    public void Gleiche_Email_zweimal_wird_abgelehnt()
    {
        _db.G3Sus.Add(NeuerG3Sus("lena.mueller@example.com"));
        _db.G3Sus.Add(NeuerG3Sus("lena.mueller@example.com"));

        Assert.Throws<DbUpdateException>(() => _db.SaveChanges());
    }

    [Fact]
    public void Gleiche_Eintragung_zweimal_wird_abgelehnt()
    {
        var lena = NeuerG3Sus("lena.mueller@example.com");
        var praesentation = new Praesentation { Titel = "Bienen", Beginn = DateTime.Now.AddDays(7), Raum = new Raum { Bezeichnung = "A101", Kapazitaet = 28 } };
        _db.Eintragungen.Add(new Eintragung { G3Sus = lena, Praesentation = praesentation, EingetragenAm = DateTime.Now });
        _db.Eintragungen.Add(new Eintragung { G3Sus = lena, Praesentation = praesentation, EingetragenAm = DateTime.Now });

        Assert.Throws<DbUpdateException>(() => _db.SaveChanges());
    }

    [Fact]
    public void Raum_mit_Praesentationen_kann_nicht_geloescht_werden()
    {
        var raum = new Raum { Bezeichnung = "A101", Kapazitaet = 28 };
        _db.Praesentationen.Add(new Praesentation { Titel = "Bienen", Beginn = DateTime.Now.AddDays(7), Raum = raum });
        _db.SaveChanges();

        using var andereVerbindung = TestDatenbank.Oeffnen();
        andereVerbindung.Raeume.Remove(andereVerbindung.Raeume.Single(r => r.Id == raum.Id));

        Assert.Throws<DbUpdateException>(() => andereVerbindung.SaveChanges());
    }
}
