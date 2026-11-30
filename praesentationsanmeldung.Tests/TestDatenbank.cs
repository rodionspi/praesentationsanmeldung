using Microsoft.EntityFrameworkCore;
using praesentationsanmeldung.Data;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace praesentationsanmeldung.Tests;

public static class TestDatenbank
{
    private const string Verbindung = @"Server=localhost\SQLEXPRESS;Database=Praesentationsanmeldung_Test;Trusted_Connection=True;TrustServerCertificate=True;";

    private static bool _erstellt;

    public static AppDbContext Oeffnen()
    {
        var optionen = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(Verbindung)
            .Options;

        return new AppDbContext(optionen);
    }

    public static AppDbContext Leer()
    {
        var db = Oeffnen();

        if (!_erstellt)
        {
            db.Database.EnsureDeleted();
            db.Database.EnsureCreated();
            _erstellt = true;
        }

        db.Eintragungen.ExecuteDelete();
        db.Praesentationen.ExecuteDelete();
        db.G3Sus.ExecuteDelete();
        db.Raeume.ExecuteDelete();
        db.Admins.ExecuteDelete();

        return db;
    }
}
