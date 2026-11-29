using AutoSzerelo.Api;
using AutoSzerelo.Api.Models;
using AutoSzerelo.Api.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AutoSzerelo.Tests.Repositories;

public class UgyfelRepositoryUnitTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly UgyfelRepository _repository;

    public UgyfelRepositoryUnitTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
        _repository = new UgyfelRepository(_context);
    }

    [Fact]
    public async Task ExistingUgyfelek_GetUgyfelekAsync_ReturnsAllUgyfelekWithoutTracking()
    {
        // Arrange
        var first = CreateUgyfel("Kiss János", "kiss@example.com");
        var second = CreateUgyfel("Nagy Anna", "nagy@example.com");
        await SeedAsync(first, second);

        // Act
        var result = await _repository.GetUgyfelekAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, u => u.Id == first.Id);
        Assert.Contains(result, u => u.Id == second.Id);
        Assert.Empty(_context.ChangeTracker.Entries());
    }

    [Fact]
    public async Task ExistingUgyfel_GetUgyfelAsync_ReturnsTrackedUgyfel()
    {
        // Arrange
        var ugyfel = CreateUgyfel("Kiss János", "kiss@example.com");
        await SeedAsync(ugyfel);

        // Act
        var result = await _repository.GetUgyfelAsync(ugyfel.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ugyfel.Id, result.Id);
        Assert.Equal(ugyfel.Nev, result.Nev);
        Assert.Equal(ugyfel.Lakcim, result.Lakcim);
        Assert.Equal(ugyfel.Email, result.Email);
        Assert.Single(_context.ChangeTracker.Entries<Ugyfel>());
    }

    [Fact]
    public async Task MissingUgyfel_GetUgyfelAsync_ReturnsNull()
    {
        // Arrange
        var missingId = Guid.NewGuid();

        // Act
        var result = await _repository.GetUgyfelAsync(missingId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task NewUgyfel_AddUgyfelAndSaveChangesAsync_PersistsUgyfel()
    {
        // Arrange
        var ugyfel = CreateUgyfel("Kiss János", "kiss@example.com");

        // Act
        _repository.AddUgyfel(ugyfel);
        await _repository.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // Assert
        var persisted = await _context.Ugyfelek.SingleAsync();
        Assert.Equal(ugyfel.Id, persisted.Id);
        Assert.Equal(ugyfel.Nev, persisted.Nev);
        Assert.Equal(ugyfel.Lakcim, persisted.Lakcim);
        Assert.Equal(ugyfel.Email, persisted.Email);
    }

    [Fact]
    public async Task ExistingUgyfel_DeleteUgyfelAndSaveChangesAsync_RemovesOnlyRequestedUgyfel()
    {
        // Arrange
        var ugyfelToDelete = CreateUgyfel("Kiss János", "kiss@example.com");
        var remainingUgyfel = CreateUgyfel("Nagy Anna", "nagy@example.com");
        await SeedAsync(ugyfelToDelete, remainingUgyfel);
        var trackedUgyfel = await _repository.GetUgyfelAsync(ugyfelToDelete.Id);

        // Act
        _repository.DeleteUgyfel(trackedUgyfel);
        await _repository.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // Assert
        var remaining = await _context.Ugyfelek.SingleAsync();
        Assert.Equal(remainingUgyfel.Id, remaining.Id);
    }

    private async Task SeedAsync(params Ugyfel[] ugyfelek)
    {
        _context.Ugyfelek.AddRange(ugyfelek);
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

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}