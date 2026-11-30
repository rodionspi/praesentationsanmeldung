using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using praesentationsanmeldung.Auth;
using praesentationsanmeldung.Controllers;
using praesentationsanmeldung.Data;
using praesentationsanmeldung.Models;

namespace praesentationsanmeldung.Tests;

public class AccountControllerTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly AccountController _controller;
    private readonly AnmeldungMerker _merker;

    public AccountControllerTests()
    {
        _db = TestDatenbank.Leer();
        _controller = new AccountController(_db);
        _merker = Hilfe.LoginVorbereiten(_controller);

        var admin = new Admin { Benutzername = "admin" };
        admin.PasswortHash = new PasswordHasher<Admin>().HashPassword(admin, "Admin-1234");
        _db.Admins.Add(admin);

        var lena = new G3Sus { Vorname = "Lena", Nachname = "Müller", Klasse = "G3a", Email = "lena.mueller@example.com" };
        lena.PasswortHash = new PasswordHasher<G3Sus>().HashPassword(lena, "Test-1234");
        _db.G3Sus.Add(lena);

        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
    }

    [Fact]
    public async Task Admin_Login_mit_richtigem_Passwort()
    {
        var ergebnis = await _controller.Login("admin", "Admin-1234");

        var weiterleitung = Assert.IsType<LocalRedirectResult>(ergebnis);
        Assert.Equal("/", weiterleitung.Url);
        Assert.NotNull(_merker.Angemeldet);
        Assert.True(_merker.Angemeldet.IsInRole(Rollen.Admin));
    }

    [Fact]
    public async Task Login_mit_falschem_Passwort()
    {
        var ergebnis = await _controller.Login("admin", "falsch123");

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Benutzername oder Passwort falsch.", Hilfe.Fehler(_controller));
        Assert.Null(_merker.Angemeldet);
    }

    [Fact]
    public async Task G3SuS_Login_mit_Email()
    {
        var ergebnis = await _controller.Login("lena.mueller@example.com", "Test-1234");

        Assert.IsType<LocalRedirectResult>(ergebnis);
        Assert.NotNull(_merker.Angemeldet);
        Assert.True(_merker.Angemeldet.IsInRole(Rollen.G3SuS));
    }

    [Fact]
    public async Task Login_mit_unbekannter_Email()
    {
        var ergebnis = await _controller.Login("niemand@example.com", "Test-1234");

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Benutzername oder Passwort falsch.", Hilfe.Fehler(_controller));
        Assert.Null(_merker.Angemeldet);
    }

    [Fact]
    public async Task Login_ohne_Eingaben()
    {
        var ergebnis = await _controller.Login("", "");

        Assert.IsType<ViewResult>(ergebnis);
        Assert.Contains("Bitte Benutzername und Passwort eingeben.", Hilfe.Fehler(_controller));
    }
}
