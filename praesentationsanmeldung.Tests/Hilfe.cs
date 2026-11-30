using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace praesentationsanmeldung.Tests;

public static class Hilfe
{
    public static void Vorbereiten(Controller controller, ClaimsPrincipal? benutzer = null)
    {
        var httpContext = new DefaultHttpContext();

        if (benutzer != null)
        {
            httpContext.User = benutzer;
        }

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new TempDataSpeicher());
    }

    public static AnmeldungMerker LoginVorbereiten(Controller controller)
    {
        Vorbereiten(controller);

        var merker = new AnmeldungMerker();
        controller.HttpContext.RequestServices = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(merker)
            .BuildServiceProvider();

        return merker;
    }

    public static ClaimsPrincipal Benutzer(int id, string rolle)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, id.ToString()),
            new Claim(ClaimTypes.Role, rolle)
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    public static List<string> Fehler(Controller controller)
    {
        return controller.ModelState.Values
            .SelectMany(eintrag => eintrag.Errors)
            .Select(fehler => fehler.ErrorMessage)
            .ToList();
    }

    public static List<string> Pruefen(object modell)
    {
        var ergebnisse = new List<ValidationResult>();
        Validator.TryValidateObject(modell, new ValidationContext(modell), ergebnisse, true);
        return ergebnisse.Select(ergebnis => ergebnis.ErrorMessage ?? "").ToList();
    }

    public static IFormFile Datei(string dateiname, params string[] zeilen)
    {
        return Datei(dateiname, Encoding.UTF8.GetBytes(string.Join("\n", zeilen)));
    }

    public static IFormFile Testdatei(string dateiname)
    {
        return Datei(dateiname, File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "testdaten", dateiname)));
    }

    public static IFormFile Datei(string dateiname, byte[] inhalt)
    {
        return new FormFile(new MemoryStream(inhalt), 0, inhalt.Length, "datei", dateiname);
    }
}

public class TempDataSpeicher : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context)
    {
        return new Dictionary<string, object>();
    }

    public void SaveTempData(HttpContext context, IDictionary<string, object> values)
    {
    }
}

public class AnmeldungMerker : IAuthenticationService
{
    public ClaimsPrincipal? Angemeldet { get; private set; }

    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
    {
        Angemeldet = principal;
        return Task.CompletedTask;
    }

    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        Angemeldet = null;
        return Task.CompletedTask;
    }

    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme)
    {
        return Task.FromResult(AuthenticateResult.NoResult());
    }

    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        return Task.CompletedTask;
    }

    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        return Task.CompletedTask;
    }
}
