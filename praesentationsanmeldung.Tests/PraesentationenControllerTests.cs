using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using praesentationsanmeldung.Controllers;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class PraesentationenControllerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly PraesentationenController _controller;
    private readonly Raum _raum;

    public PraesentationenControllerTests()
    {
        _db = TestDatenbank.Leer();
        _controller = new PraesentationenController(_db);
        Hilfe.Vorbereiten(_controller);

        _raum = new Raum { Bezeichnung = "B201", Kapazitaet = 24 };
        _db.Raeume.Add(_raum);
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    [Fact]
    public async Task Praesentation_in_der_Zukunft_wird_gespeichert()
    {
        var praesentation = new Praesentation { Titel = "Test-Präsentation", Beginn = DateTime.Now.AddDays(7), RaumId = _raum.Id };

        var ergebnis = await _controller.Create(praesentation);

        Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal(1, await _db.Praesentationen.CountAsync());
    }

    [Fact]
    public async Task Praesentation_mit_Beginn_in_der_Vergangenheit_wird_nicht_gespeichert()
    {
        var praesentation = new Praesentation { Titel = "Test-Präsentation", Beginn = DateTime.Now.AddDays(-1), RaumId = _raum.Id };

        var ergebnis = await _controller.Create(praesentation);

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Der Beginn muss in der Zukunft liegen.", Hilfe.Fehler(_controller));
        Assert.Equal(0, await _db.Praesentationen.CountAsync());
    }

    [Fact]
    public async Task Praesentation_ohne_gueltigen_Raum_wird_nicht_gespeichert()
    {
        var praesentation = new Praesentation { Titel = "Test-Präsentation", Beginn = DateTime.Now.AddDays(7), RaumId = -1 };

        var ergebnis = await _controller.Create(praesentation);

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Bitte einen Raum auswählen.", Hilfe.Fehler(_controller));
        Assert.Equal(0, await _db.Praesentationen.CountAsync());
    }
}
