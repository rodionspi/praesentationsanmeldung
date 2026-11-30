using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using praesentationsanmeldung.Controllers;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class ImportControllerTests : IDisposable
{
    private const string G3SusKopfzeile = "Vorname;Nachname;Klasse;Email;Passwort";

    private readonly AppDbContext _db;
    private readonly ImportController _controller;

    public ImportControllerTests()
    {
        _db = TestDatenbank.Leer();
        _controller = new ImportController(_db);
        Hilfe.Vorbereiten(_controller);
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private void RaeumeAnlegen(params string[] bezeichnungen)
    {
        foreach (var bezeichnung in bezeichnungen)
        {
            _db.Raeume.Add(new Raum { Bezeichnung = bezeichnung, Kapazitaet = 28 });
        }

        _db.SaveChanges();
    }

    [Fact]
    public async Task G3Sus_Import_mit_gueltiger_Datei()
    {
        var ergebnis = await _controller.G3SusImportieren(Hilfe.Testdatei("g3sus_ok.csv"));

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal("8 G3Sus importiert.", _controller.TempData["Meldung"]);
        Assert.Equal(8, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task G3Sus_Import_speichert_Passwoerter_nur_als_Hash()
    {
        await _controller.G3SusImportieren(Hilfe.Testdatei("g3sus_ok.csv"));

        var hasher = new PasswordHasher<G3Sus>();
        var alle = await _db.G3Sus.ToListAsync();
        Assert.NotEmpty(alle);
        foreach (var g3Sus in alle)
        {
            Assert.NotEqual("Test-1234", g3Sus.PasswortHash);
            Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(g3Sus, g3Sus.PasswortHash, "Test-1234"));
        }
    }

    [Fact]
    public async Task G3Sus_Import_mit_fehlerhafter_Datei_meldet_Zeilennummern_und_importiert_nichts()
    {
        var ergebnis = await _controller.G3SusImportieren(Hilfe.Testdatei("g3sus_fehler.csv"));

        var fehler = Hilfe.Fehler(_controller);
        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Zeile 3: Vorname fehlt", fehler);
        Assert.Contains("Zeile 4: E-Mail 'tim.zuercher-example.com' ist ungültig.", fehler);
        Assert.Contains("Zeile 5: E-Mail 'anna.graf@example.com' gibt es schon.", fehler);
        Assert.Contains("Zeile 5: Das Passwort muss mindestens 8 Zeichen lang sein.", fehler);
        Assert.Contains("Zeile 6: 5 Spalten erwartet, aber 2 gefunden", fehler);
        Assert.DoesNotContain(fehler, f => f.StartsWith("Zeile 2:"));
        Assert.Equal(0, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task G3Sus_Import_mit_Email_die_es_schon_gibt()
    {
        _db.G3Sus.Add(new G3Sus { Vorname = "Lena", Nachname = "Müller", Klasse = "G3a", Email = "lena.mueller@example.com", PasswortHash = "x" });
        _db.SaveChanges();
        var datei = Hilfe.Datei("g3sus.csv", G3SusKopfzeile, "Lena;Müller;G3a;LENA.MUELLER@example.com;Test-1234");

        await _controller.G3SusImportieren(datei);

        Assert.Contains("Zeile 2: E-Mail 'LENA.MUELLER@example.com' gibt es schon.", Hilfe.Fehler(_controller));
        Assert.Equal(1, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task Import_ohne_Datei()
    {
        var ergebnis = await _controller.G3SusImportieren(null);

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Bitte CSV-Datei auswählen.", Hilfe.Fehler(_controller));
    }

    [Fact]
    public async Task Import_einer_txt_Datei_wird_abgelehnt()
    {
        var datei = Hilfe.Datei("notizen.txt", G3SusKopfzeile, "Lena;Müller;G3a;lena.mueller@example.com;Test-1234");

        var ergebnis = await _controller.G3SusImportieren(datei);

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Es sind nur CSV-Dateien erlaubt", Hilfe.Fehler(_controller));
        Assert.Equal(0, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task Import_mit_falscher_Kopfzeile()
    {
        var datei = Hilfe.Datei("g3sus.csv", "Name;Klasse", "Lena;G3a");

        await _controller.G3SusImportieren(datei);

        Assert.Contains($"Zeile 1: Die Kopfzeile muss '{G3SusKopfzeile}' sein.", Hilfe.Fehler(_controller));
        Assert.Equal(0, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task Import_einer_Datei_die_nicht_UTF8_ist()
    {
        var inhalt = Encoding.Latin1.GetBytes(G3SusKopfzeile + "\nLena;Müller;G3a;lena.mueller@example.com;Test-1234");

        await _controller.G3SusImportieren(Hilfe.Datei("g3sus.csv", inhalt));

        Assert.Contains("Zeile 2: Ungültige Zeichen. Bitte die Datei als \"CSV UTF-8\" speichern.", Hilfe.Fehler(_controller));
        Assert.Equal(0, await _db.G3Sus.CountAsync());
    }

    [Fact]
    public async Task Praesentationen_Import_mit_gueltiger_Datei()
    {
        RaeumeAnlegen("A101", "B201");

        var ergebnis = await _controller.PraesentationenImportieren(Hilfe.Testdatei("praesentationen_ok.csv"));

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal("2 Präsentationen importiert.", _controller.TempData["Meldung"]);
        Assert.Equal(2, await _db.Praesentationen.CountAsync());
    }

    [Fact]
    public async Task Praesentationen_Import_mit_fehlerhafter_Datei_importiert_nichts()
    {
        RaeumeAnlegen("A101");

        var ergebnis = await _controller.PraesentationenImportieren(Hilfe.Testdatei("praesentationen_fehler.csv"));

        var fehler = Hilfe.Fehler(_controller);
        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Zeile 2: Beginn '32.11.2026 10:00' ist ungültig. Beispiel: 12.11.2026 08:00", fehler);
        Assert.Contains("Zeile 3: Raum 'Z999' gibt es nicht", fehler);
        Assert.Equal(0, await _db.Praesentationen.CountAsync());
    }
}
