using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using praesentationsanmeldung.Auth;
using praesentationsanmeldung.Controllers;

namespace praesentationsanmeldung.Tests;

public class BerechtigungTests
{
    [Theory]
    [InlineData(typeof(RaeumeController))]
    [InlineData(typeof(PraesentationenController))]
    [InlineData(typeof(ImportController))]
    [InlineData(typeof(UebersichtController))]
    public void Adminseiten_sind_nur_fuer_Admins(Type controller)
    {
        var attribut = controller.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribut);
        Assert.Equal(Rollen.Admin, attribut.Roles);
    }

    [Fact]
    public void Eintragen_ist_nur_fuer_G3SuS()
    {
        var attribut = typeof(AnmeldungController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribut);
        Assert.Equal(Rollen.G3SuS, attribut.Roles);
    }
}
