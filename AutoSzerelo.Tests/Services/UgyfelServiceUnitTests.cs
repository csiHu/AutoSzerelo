using AutoSzerelo.Api.Exceptions;
using AutoSzerelo.Api.Models;
using AutoSzerelo.Api.Repositories;
using AutoSzerelo.Api.Services;

namespace AutoSzerelo.Tests.Services;

public class UgyfelServiceUnitTests
{
    private readonly IUgyfelRepository _mockedUgyfelRepository = Substitute.For<IUgyfelRepository>();
    private readonly UgyfelService _service;

    public UgyfelServiceUnitTests()
    {
        _service = new UgyfelService(_mockedUgyfelRepository);
    }

    [Fact]
    public void NullRepository_CreateUgyfelService_ThrowsArgumentNullException()
    {
        // Arrange
        IUgyfelRepository ugyfelRepository = null!;

        // Act
        var caughtException = Record.Exception(() => new UgyfelService(ugyfelRepository));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("ugyfelRepository", exception.ParamName);
    }

    [Fact]
    public async Task UgyfelekExist_GetUgyfelekAsync_ReturnsUgyfelekFromRepository()
    {
        // Arrange
        var ugyfelek = new List<Ugyfel>
        {
            new() { Id = Guid.NewGuid(), Nev = "Kiss János", Lakcim = "Debrecen", Email = "kiss@example.com" },
            new() { Id = Guid.NewGuid(), Nev = "Nagy Anna", Lakcim = "Budapest", Email = "nagy@example.com" },
        };
        _mockedUgyfelRepository.GetUgyfelekAsync().Returns(ugyfelek);

        // Act
        var result = await _service.GetUgyfelekAsync();

        // Assert
        Assert.Same(ugyfelek, result);
        await _mockedUgyfelRepository.Received(1).GetUgyfelekAsync();
    }

    [Fact]
    public async Task EmptyId_GetUgyfelAsync_ThrowsArgumentExceptionWithoutAccessingRepository()
    {
        // Arrange
        var id = Guid.Empty;

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.GetUgyfelAsync(id));

        // Assert
        var exception = Assert.IsType<ArgumentException>(caughtException);
        Assert.Equal("id", exception.ParamName);
        Assert.StartsWith("Ugyfel ID cannot be empty.", exception.Message);
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task ValidId_GetUgyfelAsync_ReturnsUgyfelFromRepository()
    {
        // Arrange
        var ugyfel = new Ugyfel
        {
            Id = Guid.NewGuid(),
            Nev = "Kiss János",
            Lakcim = "4028 Debrecen, Ótemető u. 2-4.",
            Email = "kiss.janos@example.com",
        };
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfel.Id).Returns(ugyfel);

        // Act
        var result = await _service.GetUgyfelAsync(ugyfel.Id);

        // Assert
        Assert.Same(ugyfel, result);
        await _mockedUgyfelRepository.Received(1).GetUgyfelAsync(ugyfel.Id);
    }

    [Fact]
    public async Task NullUgyfel_AddUgyfelAsync_ThrowsArgumentNullExceptionWithoutAccessingRepository()
    {
        // Arrange
        Ugyfel ugyfel = null!;

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.AddUgyfelAsync(ugyfel));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("ugyfel", exception.ParamName);
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task UgyfelWithoutId_AddUgyfelAsync_GeneratesIdAndSavesUgyfel()
    {
        // Arrange
        var ugyfel = new Ugyfel
        {
            Nev = "Kiss János",
            Lakcim = "4028 Debrecen, Ótemető u. 2-4.",
            Email = "kiss.janos@example.com",
        };

        // Act
        var id = await _service.AddUgyfelAsync(ugyfel);

        // Assert
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(id, ugyfel.Id);
        _mockedUgyfelRepository.Received(1).AddUgyfel(ugyfel);
        await _mockedUgyfelRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task NullUgyfel_UpdateUgyfelAsync_ThrowsArgumentNullExceptionWithoutAccessingRepository()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.UpdateUgyfelAsync(id, null!));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("ugyfel", exception.ParamName);
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task MissingUgyfel_UpdateUgyfelAsync_ThrowsEntityNotFoundExceptionWithoutSaving()
    {
        // Arrange
        var id = Guid.NewGuid();
        var update = new Ugyfel { Nev = "Új Név", Lakcim = "Új Cím", Email = "uj@example.com" };
        _mockedUgyfelRepository.GetUgyfelAsync(id).Returns(Task.FromResult<Ugyfel>(null!));

        // Act
        var caughtException = await Record.ExceptionAsync(() => _service.UpdateUgyfelAsync(id, update));

        // Assert
        var exception = Assert.IsType<EntityNotFoundException>(caughtException);
        Assert.Contains(id.ToString(), exception.Message);
        await _mockedUgyfelRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task ExistingUgyfel_UpdateUgyfelAsync_UpdatesFieldsAndSaves()
    {
        // Arrange
        var ugyfel = new Ugyfel
        {
            Id = Guid.NewGuid(),
            Nev = "Régi Név",
            Lakcim = "Régi Cím",
            Email = "regi@example.com",
        };
        var update = new Ugyfel
        {
            Nev = "Új Név",
            Lakcim = "Új Cím",
            Email = "uj@example.com",
        };
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfel.Id).Returns(ugyfel);

        // Act
        await _service.UpdateUgyfelAsync(ugyfel.Id, update);

        // Assert
        Assert.Equal(update.Nev, ugyfel.Nev);
        Assert.Equal(update.Lakcim, ugyfel.Lakcim);
        Assert.Equal(update.Email, ugyfel.Email);
        await _mockedUgyfelRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task MissingUgyfel_DeleteUgyfelAsync_ThrowsEntityNotFoundExceptionWithoutDeletingOrSaving()
    {
        // Arrange
        var id = Guid.NewGuid();
        _mockedUgyfelRepository.GetUgyfelAsync(id).Returns(Task.FromResult<Ugyfel>(null!));

        // Act
        var caughtException = await Record.ExceptionAsync(() => _service.DeleteUgyfelAsync(id));

        // Assert
        var exception = Assert.IsType<EntityNotFoundException>(caughtException);
        Assert.Contains(id.ToString(), exception.Message);
        _mockedUgyfelRepository.DidNotReceive().DeleteUgyfel(Arg.Any<Ugyfel>());
        await _mockedUgyfelRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task ExistingUgyfel_DeleteUgyfelAsync_DeletesUgyfelAndSaves()
    {
        // Arrange
        var ugyfel = new Ugyfel
        {
            Id = Guid.NewGuid(),
            Nev = "Kiss János",
            Lakcim = "Debrecen",
            Email = "kiss@example.com",
        };
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfel.Id).Returns(ugyfel);

        // Act
        await _service.DeleteUgyfelAsync(ugyfel.Id);

        // Assert
        _mockedUgyfelRepository.Received(1).DeleteUgyfel(ugyfel);
        await _mockedUgyfelRepository.Received(1).SaveChangesAsync();
    }
}