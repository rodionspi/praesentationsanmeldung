using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using praesentationsanmeldung.Controllers;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class RaeumeControllerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly RaeumeController _controller;

    public RaeumeControllerTests()
    {
        _db = TestDatenbank.Leer();
        _controller = new RaeumeController(_db);
        Hilfe.Vorbereiten(_controller);
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    private Raum RaumAnlegen(string bezeichnung)
    {
        var raum = new Raum { Bezeichnung = bezeichnung, Kapazitaet = 28 };
        _db.Raeume.Add(raum);
        _db.SaveChanges();
        return raum;
    }

    [Fact]
    public async Task Raum_erfassen()
    {
        var ergebnis = await _controller.Create(new Raum { Bezeichnung = "C301", Kapazitaet = 20 });

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.True(await _db.Raeume.AnyAsync(r => r.Bezeichnung == "C301" && r.Kapazitaet == 20));
    }

    [Fact]
    public async Task Raum_mit_vorhandener_Bezeichnung_wird_nicht_gespeichert()
    {
        RaumAnlegen("A101");

        var ergebnis = await _controller.Create(new Raum { Bezeichnung = "A101", Kapazitaet = 30 });

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Diese Bezeichnung gibt es schon.", Hilfe.Fehler(_controller));
        Assert.Equal(1, await _db.Raeume.CountAsync());
    }

    [Fact]
    public async Task Bearbeiten_mit_eigener_Bezeichnung_ist_erlaubt()
    {
        var raum = RaumAnlegen("A101");

        var ergebnis = await _controller.Edit(raum.Id, new Raum { Bezeichnung = "A101", Kapazitaet = 40 });

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal(40, (await _db.Raeume.AsNoTracking().SingleAsync()).Kapazitaet);
    }

    [Fact]
    public async Task Bearbeiten_auf_Bezeichnung_eines_anderen_Raums_wird_nicht_gespeichert()
    {
        RaumAnlegen("A101");
        var a102 = RaumAnlegen("A102");

        var ergebnis = await _controller.Edit(a102.Id, new Raum { Bezeichnung = "A101", Kapazitaet = 28 });

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Diese Bezeichnung gibt es schon.", Hilfe.Fehler(_controller));
        Assert.True(await _db.Raeume.AsNoTracking().AnyAsync(r => r.Id == a102.Id && r.Bezeichnung == "A102"));
    }

    [Fact]
    public async Task Raum_mit_Praesentationen_wird_nicht_geloescht()
    {
        var raum = RaumAnlegen("A101");
        _db.Praesentationen.Add(new Praesentation { Titel = "Bienen", Beginn = DateTime.Now.AddDays(7), RaumId = raum.Id });
        _db.SaveChanges();

        await _controller.Delete(raum.Id);

        Assert.Equal("Dieser Raum hat noch Präsentationen und kann nicht gelöscht werden.", _controller.TempData["Fehler"]);
        Assert.True(await _db.Raeume.AnyAsync(r => r.Id == raum.Id));
    }

    [Fact]
    public async Task Raum_ohne_Praesentationen_wird_geloescht()
    {
        var raum = RaumAnlegen("A101");

        await _controller.Delete(raum.Id);

        Assert.False(await _db.Raeume.AnyAsync(r => r.Id == raum.Id));
    }
}
