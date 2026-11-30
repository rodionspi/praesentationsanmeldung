using Microsoft.AspNetCore.Mvc;
using praesentationsanmeldung.Auth;
using praesentationsanmeldung.Controllers;

namespace praesentationsanmeldung.Tests;

public class HomeControllerTests
{
    [Fact]
    public void Admin_kommt_zur_Uebersicht()
    {
        var controller = new HomeController();
        Hilfe.Vorbereiten(controller, Hilfe.Benutzer(1, Rollen.Admin));

        var ergebnis = controller.Index();

        var weiterleitung = Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal("Uebersicht", weiterleitung.ControllerName);
    }

    [Fact]
    public void G3SuS_kommt_zu_den_Praesentationen()
    {
        var controller = new HomeController();
        Hilfe.Vorbereiten(controller, Hilfe.Benutzer(1, Rollen.G3SuS));

        var ergebnis = controller.Index();

        var weiterleitung = Assert.IsType<RedirectToActionResult>(ergebnis);
        Assert.Equal("Anmeldung", weiterleitung.ControllerName);
    }
}
