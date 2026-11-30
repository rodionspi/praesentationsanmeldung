using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using praesentationsanmeldung.Auth;
using praesentationsanmeldung.Controllers;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class AnmeldungControllerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly DateTime _morgen = DateTime.Today.AddDays(1).AddHours(8);

    public AnmeldungControllerTests()
    {
        _db = TestDatenbank.Leer();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private AnmeldungController ControllerFuer(G3Sus g3Sus, AppDbContext? db = null)
    {
        var einstellungen = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["MaxEintragungen"] = "2" })
            .Build();

        var controller = new AnmeldungController(db ?? _db, einstellungen);
        Hilfe.Vorbereiten(controller, Hilfe.Benutzer(g3Sus.Id, Rollen.G3SuS));
        return controller;
    }

    private Praesentation PraesentationAnlegen(string titel, DateTime beginn, int kapazitaet = 28)
    {
        var raum = new Raum { Bezeichnung = "Raum für " + titel, Kapazitaet = kapazitaet };
        var praesentation = new Praesentation { Titel = titel, Beginn = beginn, Raum = raum };
        _db.Praesentationen.Add(praesentation);
        _db.SaveChanges();
        return praesentation;
    }

    private G3Sus G3SusAnlegen(string vorname)
    {
        var g3Sus = new G3Sus { Vorname = vorname, Nachname = "Test", Klasse = "G3a", Email = $"{vorname.ToLower()}@example.com", PasswortHash = "x" };
        _db.G3Sus.Add(g3Sus);
        _db.SaveChanges();
        return g3Sus;
    }

    private void EintragungAnlegen(G3Sus g3Sus, Praesentation praesentation)
    {
        _db.Eintragungen.Add(new Eintragung { G3SusId = g3Sus.Id, PraesentationId = praesentation.Id, EingetragenAm = DateTime.Now });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Eintragen_bei_freiem_Platz()
    {
        var lena = G3SusAnlegen("Lena");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen);
        var controller = ControllerFuer(lena);

        var ergebnis = await controller.Eintragen(praesentation.Id);

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal("Du bist für «Bienen in der Stadt» eingetragen.", controller.TempData["Meldung"]);
        Assert.True(await _db.Eintragungen.AnyAsync(e => e.G3SusId == lena.Id && e.PraesentationId == praesentation.Id));
    }

    [Fact]
    public async Task Eintragen_ohne_Mailserver_meldet_dass_keine_Bestaetigungsmail_kommt()
    {
        var lena = G3SusAnlegen("Lena");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen);
        var controller = ControllerFuer(lena);

        await controller.Eintragen(praesentation.Id);

        Assert.Equal("Der Mailversand ist nicht eingerichtet, darum kommt keine Bestätigungsmail.", controller.TempData["Fehler"]);
    }

    [Fact]
    public async Task Eintragen_wenn_die_Praesentation_voll_ist()
    {
        var lena = G3SusAnlegen("Lena");
        var noah = G3SusAnlegen("Noah");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen, kapazitaet: 1);
        EintragungAnlegen(lena, praesentation);
        var controller = ControllerFuer(noah);

        await controller.Eintragen(praesentation.Id);

        Assert.Equal("Diese Präsentation ist leider schon voll.", controller.TempData["Fehler"]);
        Assert.Equal(1, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Dritte_Eintragung_wird_abgelehnt()
    {
        var lena = G3SusAnlegen("Lena");
        EintragungAnlegen(lena, PraesentationAnlegen("Erste", _morgen));
        EintragungAnlegen(lena, PraesentationAnlegen("Zweite", _morgen.AddHours(1)));
        var dritte = PraesentationAnlegen("Dritte", _morgen.AddHours(2));
        var controller = ControllerFuer(lena);

        await controller.Eintragen(dritte.Id);

        Assert.Equal("Du hast schon die maximale Anzahl von 2 Eintragungen erreicht.", controller.TempData["Fehler"]);
        Assert.Equal(2, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Zwei_Praesentationen_zur_gleichen_Zeit_werden_abgelehnt()
    {
        var lena = G3SusAnlegen("Lena");
        EintragungAnlegen(lena, PraesentationAnlegen("Erste", _morgen));
        var gleicheZeit = PraesentationAnlegen("Zweite", _morgen);
        var controller = ControllerFuer(lena);

        await controller.Eintragen(gleicheZeit.Id);

        Assert.Equal("Du bist zur gleichen Zeit schon für eine andere Präsentation eingetragen.", controller.TempData["Fehler"]);
        Assert.Equal(1, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Gleiche_Praesentation_zweimal_wird_abgelehnt()
    {
        var lena = G3SusAnlegen("Lena");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen);
        EintragungAnlegen(lena, praesentation);
        var controller = ControllerFuer(lena);

        await controller.Eintragen(praesentation.Id);

        Assert.Equal("Du bist für diese Präsentation schon eingetragen.", controller.TempData["Fehler"]);
        Assert.Equal(1, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Eintragen_wenn_die_Praesentation_schon_begonnen_hat()
    {
        var lena = G3SusAnlegen("Lena");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", DateTime.Now.AddHours(-1));
        var controller = ControllerFuer(lena);

        await controller.Eintragen(praesentation.Id);

        Assert.Equal("Diese Präsentation hat schon begonnen.", controller.TempData["Fehler"]);
        Assert.Equal(0, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Eintragen_bei_unbekannter_Praesentation()
    {
        var lena = G3SusAnlegen("Lena");
        var controller = ControllerFuer(lena);

        var ergebnis = await controller.Eintragen(-1);

        Assert.IsType<NotFoundResult>(ergebnis);
    }

    [Fact]
    public async Task Gleichzeitig_auf_den_letzten_Platz_ergibt_nur_eine_Eintragung()
    {
        var lena = G3SusAnlegen("Lena");
        var noah = G3SusAnlegen("Noah");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen, kapazitaet: 1);
        using var dbLena = TestDatenbank.Oeffnen();
        using var dbNoah = TestDatenbank.Oeffnen();
        var controllerLena = ControllerFuer(lena, dbLena);
        var controllerNoah = ControllerFuer(noah, dbNoah);

        await Task.WhenAll(controllerLena.Eintragen(praesentation.Id), controllerNoah.Eintragen(praesentation.Id));

        Assert.Equal(1, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Austragen()
    {
        var lena = G3SusAnlegen("Lena");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen);
        EintragungAnlegen(lena, praesentation);
        var eintragung = await _db.Eintragungen.SingleAsync();
        var controller = ControllerFuer(lena);

        await controller.Austragen(eintragung.Id);

        Assert.Equal("Du wurdest ausgetragen.", controller.TempData["Meldung"]);
        Assert.Equal(0, await _db.Eintragungen.CountAsync());
    }

    [Fact]
    public async Task Fremde_Eintragung_kann_nicht_ausgetragen_werden()
    {
        var lena = G3SusAnlegen("Lena");
        var noah = G3SusAnlegen("Noah");
        var praesentation = PraesentationAnlegen("Bienen in der Stadt", _morgen);
        EintragungAnlegen(lena, praesentation);
        var eintragung = await _db.Eintragungen.SingleAsync();
        var controller = ControllerFuer(noah);

        await controller.Austragen(eintragung.Id);

        Assert.Equal(1, await _db.Eintragungen.CountAsync());
    }
}
