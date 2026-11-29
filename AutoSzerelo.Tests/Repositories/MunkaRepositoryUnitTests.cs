using AutoSzerelo.Api;
using AutoSzerelo.Api.Models;
using AutoSzerelo.Api.Repositories;
using AutoSzerelo.Contracts.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AutoSzerelo.Tests.Repositories;

public class MunkaRepositoryUnitTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly MunkaRepository _repository;

    public MunkaRepositoryUnitTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new MunkaRepository(_context);
    }

    [Fact]
    public async Task ExistingMunkak_GetMunkakAsync_ReturnsAllMunkakWithUgyfelWithoutTracking()
    {
        // Arrange
        var firstUgyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        var secondUgyfel = CreateUgyfel("Nagy Anna", "nagy@example.com");
        var firstMunka = CreateMunka(firstUgyfel.Id, "ABC-123");
        var secondMunka = CreateMunka(secondUgyfel.Id, "XYZ-987");
        await SeedAsync(new[] { firstUgyfel, secondUgyfel }, new[] { firstMunka, secondMunka });

        // Act
        var result = await _repository.GetMunkakAsync();

        // Assert
        Assert.Equal(2, result.Count);
        var loadedFirst = Assert.Single(result, m => m.Id == firstMunka.Id);
        Assert.NotNull(loadedFirst.Ugyfel);
        Assert.Equal(firstUgyfel.Nev, loadedFirst.Ugyfel.Nev);
        Assert.Empty(_context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ExistingMunka_GetMunkaAsync_ReturnsTrackedMunkaWithUgyfel()
    {
        // Arrange
        var ugyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        var munka = CreateMunka(ugyfel.Id, "ABC-123");
        await SeedAsync(new[] { ugyfel }, new[] { munka });

        // Act
        var result = await _repository.GetMunkaAsync(munka.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(munka.Id, result.Id);
        Assert.NotNull(result.Ugyfel);
        Assert.Equal(ugyfel.Id, result.Ugyfel.Id);
        Assert.Equal(ugyfel.Nev, result.Ugyfel.Nev);
        Assert.Single(_context.ChangeTracker.Entries<Munka>());
    }

    [Fact]
    public async Task MissingMunka_GetMunkaAsync_ReturnsNull()
    {
        // Arrange
        var missingId = Guid.NewGuid();

        // Act
        var result = await _repository.GetMunkaAsync(missingId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task AssignedAndUnrelatedMunkak_GetUgyfelMunkaiAsync_ReturnsOnlyAssignedMunkakWithUgyfelWithoutTracking()
    {
        // Arrange
        var targetUgyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        var otherUgyfel = CreateUgyfel("Nagy Anna", "nagy@example.com");
        var firstTargetMunka = CreateMunka(targetUgyfel.Id, "ABC-111");
        var secondTargetMunka = CreateMunka(targetUgyfel.Id, "ABC-222");
        var unrelatedMunka = CreateMunka(otherUgyfel.Id, "XYZ-999");
        await SeedAsync(
            new[] { targetUgyfel, otherUgyfel },
            new[] { firstTargetMunka, secondTargetMunka, unrelatedMunka });

        // Act
        var result = await _repository.GetUgyfelMunkaiAsync(targetUgyfel.Id);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, munka =>
        {
            Assert.Equal(targetUgyfel.Id, munka.UgyfelId);
            Assert.NotNull(munka.Ugyfel);
            Assert.Equal(targetUgyfel.Nev, munka.Ugyfel.Nev);
        });
        Assert.DoesNotContain(result, munka => munka.Id == unrelatedMunka.Id);
        Assert.Empty(_context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task NewMunka_AddMunkaAndSaveChangesAsync_PersistsMunka()
    {
        // Arrange
        var ugyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        await SeedAsync(new[] { ugyfel }, Array.Empty<Munka>());
        var munka = CreateMunka(ugyfel.Id, "ABC-123");

        // Act
        _repository.AddMunka(munka);
        await _repository.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // Assert
        var persisted = await _context.Munkak.SingleAsync();
        Assert.Equal(munka.Id, persisted.Id);
        Assert.Equal(munka.UgyfelId, persisted.UgyfelId);
        Assert.Equal(munka.Rendszam, persisted.Rendszam);
        Assert.Equal(munka.GyartasiEv, persisted.GyartasiEv);
        Assert.Equal(munka.Kategoria, persisted.Kategoria);
        Assert.Equal(munka.HibaLeiras, persisted.HibaLeiras);
        Assert.Equal(munka.HibaSulyossag, persisted.HibaSulyossag);
        Assert.Equal(munka.JavitasiNaplo, persisted.JavitasiNaplo);
        Assert.Equal(munka.Allapot, persisted.Allapot);
    }

    [Fact]
    public async Task ExistingMunka_DeleteMunkaAndSaveChangesAsync_RemovesOnlyRequestedMunkaAndPreservesUgyfel()
    {
        // Arrange
        var ugyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        var munkaToDelete = CreateMunka(ugyfel.Id, "ABC-123");
        var remainingMunka = CreateMunka(ugyfel.Id, "XYZ-987");
        await SeedAsync(new[] { ugyfel }, new[] { munkaToDelete, remainingMunka });
        var trackedMunka = await _repository.GetMunkaAsync(munkaToDelete.Id);

        // Act
        _repository.DeleteMunka(trackedMunka);
        await _repository.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // Assert
        var persistedMunka = await _context.Munkak.SingleAsync();
        Assert.Equal(remainingMunka.Id, persistedMunka.Id);
        var persistedUgyfel = await _context.Ugyfelek.SingleAsync();
        Assert.Equal(ugyfel.Id, persistedUgyfel.Id);
    }

    private async Task SeedAsync(IEnumerable<Ugyfel> ugyfelek, IEnumerable<Munka> munkak)
    {
        _context.Ugyfelek.AddRange(ugyfelek);
        _context.Munkak.AddRange(munkak);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    private static Ugyfel CreateUgyfel(string nev, string email)
    {
        return new Ugyfel
        {
            Id = Guid.NewGuid(),
            Nev = nev,
            Lakcim = "4028 Debrecen, Ótemető u. 2-4.",
            Email = email,
        };
    }

    private static Munka CreateMunka(Guid ugyfelId, string rendszam)
    {
        return new Munka
        {
            Id = Guid.NewGuid(),
            UgyfelId = ugyfelId,
            Rendszam = rendszam,
            GyartasiEv = 2018,
            Kategoria = MunkaKategoria.Motor,
            HibaLeiras = "Olajfolyás a szelepfedélnél",
            HibaSulyossag = 5,
            JavitasiNaplo = string.Empty,
            Allapot = MunkaAllapot.FelvettMunka,
        };
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}