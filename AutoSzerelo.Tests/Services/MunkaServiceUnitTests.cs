using AutoSzerelo.Api.Exceptions;
using AutoSzerelo.Api.Models;
using AutoSzerelo.Api.Repositories;
using AutoSzerelo.Api.Services;
using AutoSzerelo.Contracts.Enums;

namespace AutoSzerelo.Tests.Services;

public class MunkaServiceUnitTests
{
    private readonly IMunkaRepository _mockedMunkaRepository = Substitute.For<IMunkaRepository>();
    private readonly IUgyfelRepository _mockedUgyfelRepository = Substitute.For<IUgyfelRepository>();
    private readonly MunkaService _service;

    public MunkaServiceUnitTests()
    {
        _service = new MunkaService(_mockedMunkaRepository, _mockedUgyfelRepository);
    }

    [Theory]
    [InlineData(true, "munkaRepository")]
    [InlineData(false, "ugyfelRepository")]
    public void NullRepository_CreateMunkaService_ThrowsArgumentNullException(
        bool nullMunkaRepository,
        string parameterName)
    {
        // Arrange
        var munkaRepository = nullMunkaRepository ? null : _mockedMunkaRepository;
        var ugyfelRepository = nullMunkaRepository ? _mockedUgyfelRepository : null;

        // Act
        var caughtException = Record.Exception(
            () => new MunkaService(munkaRepository!, ugyfelRepository!));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public async Task EmptyId_GetMunkaAsync_ThrowsArgumentExceptionWithoutAccessingRepositories()
    {
        // Arrange
        var id = Guid.Empty;

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.GetMunkaAsync(id));

        // Assert
        var exception = Assert.IsType<ArgumentException>(caughtException);
        Assert.Equal("id", exception.ParamName);
        Assert.StartsWith("Munka ID cannot be empty.", exception.Message);
        Assert.Empty(_mockedMunkaRepository.ReceivedCalls());
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task MissingUgyfel_GetUgyfelMunkaiAsync_ThrowsEntityNotFoundExceptionWithoutQueryingMunkak()
    {
        // Arrange
        var ugyfelId = Guid.NewGuid();
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfelId).Returns(Task.FromResult<Ugyfel>(null!));

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.GetUgyfelMunkaiAsync(ugyfelId));

        // Assert
        var exception = Assert.IsType<EntityNotFoundException>(caughtException);
        Assert.Contains(ugyfelId.ToString(), exception.Message);
        await _mockedMunkaRepository.DidNotReceive().GetUgyfelMunkaiAsync(Arg.Any<Guid>());
    }

    [Fact]
    public async Task NullMunka_AddMunkaAsync_ThrowsArgumentNullExceptionWithoutAccessingRepositories()
    {
        // Arrange
        Munka munka = null!;

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.AddMunkaAsync(munka));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("munka", exception.ParamName);
        Assert.Empty(_mockedMunkaRepository.ReceivedCalls());
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task MissingUgyfel_AddMunkaAsync_ThrowsEntityNotFoundExceptionWithoutSaving()
    {
        // Arrange
        var munka = CreateValidMunka();
        _mockedUgyfelRepository.GetUgyfelAsync(munka.UgyfelId).Returns(Task.FromResult<Ugyfel>(null!));

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.AddMunkaAsync(munka));

        // Assert
        var exception = Assert.IsType<EntityNotFoundException>(caughtException);
        Assert.Contains(munka.UgyfelId.ToString(), exception.Message);
        _mockedMunkaRepository.DidNotReceive().AddMunka(Arg.Any<Munka>());
        await _mockedMunkaRepository.DidNotReceive().SaveChangesAsync();
    }

    [Theory]
    [InlineData(MunkaAllapot.ElvegzesAlatt)]
    [InlineData(MunkaAllapot.Befejezett)]
    public async Task InvalidInitialState_AddMunkaAsync_ThrowsInvalidOperationExceptionWithoutSaving(
        MunkaAllapot initialAllapot)
    {
        // Arrange
        var munka = CreateValidMunka(allapot: initialAllapot);
        _mockedUgyfelRepository.GetUgyfelAsync(munka.UgyfelId)
            .Returns(new Ugyfel { Id = munka.UgyfelId });

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.AddMunkaAsync(munka));

        // Assert
        Assert.IsType<InvalidOperationException>(caughtException);
        _mockedMunkaRepository.DidNotReceive().AddMunka(Arg.Any<Munka>());
        await _mockedMunkaRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task ValidMunka_AddMunkaAsync_GeneratesIdAndSavesMunka()
    {
        // Arrange
        var munka = CreateValidMunka();
        _mockedUgyfelRepository.GetUgyfelAsync(munka.UgyfelId)
            .Returns(new Ugyfel { Id = munka.UgyfelId });

        // Act
        var id = await _service.AddMunkaAsync(munka);

        // Assert
        Assert.NotEqual(Guid.Empty, id);
        Assert.Equal(id, munka.Id);
        _mockedMunkaRepository.Received(1).AddMunka(munka);
        await _mockedMunkaRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task NullMunka_UpdateMunkaAsync_ThrowsArgumentNullExceptionWithoutAccessingRepositories()
    {
        // Arrange
        var munkaId = Guid.NewGuid();

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.UpdateMunkaAsync(munkaId, null!));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("munka", exception.ParamName);
        Assert.Empty(_mockedMunkaRepository.ReceivedCalls());
        Assert.Empty(_mockedUgyfelRepository.ReceivedCalls());
    }

    [Fact]
    public async Task FelvettToElvegzesAlatt_UpdateMunkaAsync_UpdatesFieldsAndSaves()
    {
        // Arrange
        var ugyfelId = Guid.NewGuid();
        var existing = CreateValidMunka(ugyfelId: ugyfelId, allapot: MunkaAllapot.FelvettMunka);
        existing.Id = Guid.NewGuid();
        var update = new Munka
        {
            UgyfelId = ugyfelId,
            Rendszam = "XYZ-987",
            GyartasiEv = 2020,
            Kategoria = MunkaKategoria.Futomu,
            HibaLeiras = "Lengéscsillapító csere",
            HibaSulyossag = 6,
            JavitasiNaplo = string.Empty,
            Allapot = MunkaAllapot.ElvegzesAlatt,
        };
        _mockedMunkaRepository.GetMunkaAsync(existing.Id).Returns(existing);
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfelId).Returns(new Ugyfel { Id = ugyfelId });

        // Act
        await _service.UpdateMunkaAsync(existing.Id, update);

        // Assert
        Assert.Equal(update.Rendszam, existing.Rendszam);
        Assert.Equal(update.GyartasiEv, existing.GyartasiEv);
        Assert.Equal(update.Kategoria, existing.Kategoria);
        Assert.Equal(update.HibaLeiras, existing.HibaLeiras);
        Assert.Equal(update.HibaSulyossag, existing.HibaSulyossag);
        Assert.Equal(MunkaAllapot.ElvegzesAlatt, existing.Allapot);
        await _mockedMunkaRepository.Received(1).SaveChangesAsync();
    }

    [Theory]
    [InlineData(MunkaAllapot.FelvettMunka, MunkaAllapot.Befejezett)]
    [InlineData(MunkaAllapot.ElvegzesAlatt, MunkaAllapot.FelvettMunka)]
    [InlineData(MunkaAllapot.Befejezett, MunkaAllapot.ElvegzesAlatt)]
    [InlineData(MunkaAllapot.Befejezett, MunkaAllapot.FelvettMunka)]
    public async Task InvalidStateTransition_UpdateMunkaAsync_ThrowsInvalidOperationExceptionWithoutSaving(
        MunkaAllapot currentAllapot,
        MunkaAllapot targetAllapot)
    {
        // Arrange
        var ugyfelId = Guid.NewGuid();
        var existing = CreateValidMunka(ugyfelId: ugyfelId, allapot: currentAllapot);
        existing.Id = Guid.NewGuid();
        var update = CreateValidMunka(ugyfelId: ugyfelId, allapot: targetAllapot);
        update.JavitasiNaplo = "Javítás elvégezve.";
        _mockedMunkaRepository.GetMunkaAsync(existing.Id).Returns(existing);
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfelId).Returns(new Ugyfel { Id = ugyfelId });

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.UpdateMunkaAsync(existing.Id, update));

        // Assert
        Assert.IsType<InvalidOperationException>(caughtException);
        await _mockedMunkaRepository.DidNotReceive().SaveChangesAsync();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ElvegzesAlattToBefejezettWithoutJavitasiNaplo_UpdateMunkaAsync_ThrowsInvalidOperationExceptionWithoutSaving(
        string javitasiNaplo)
    {
        // Arrange
        var ugyfelId = Guid.NewGuid();
        var existing = CreateValidMunka(ugyfelId: ugyfelId, allapot: MunkaAllapot.ElvegzesAlatt);
        existing.Id = Guid.NewGuid();
        var update = CreateValidMunka(ugyfelId: ugyfelId, allapot: MunkaAllapot.Befejezett);
        update.JavitasiNaplo = javitasiNaplo;
        _mockedMunkaRepository.GetMunkaAsync(existing.Id).Returns(existing);
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfelId).Returns(new Ugyfel { Id = ugyfelId });

        // Act
        var caughtException = await Record.ExceptionAsync(
            () => _service.UpdateMunkaAsync(existing.Id, update));

        // Assert
        Assert.IsType<InvalidOperationException>(caughtException);
        await _mockedMunkaRepository.DidNotReceive().SaveChangesAsync();
    }

    [Fact]
    public async Task ElvegzesAlattToBefejezettWithJavitasiNaplo_UpdateMunkaAsync_UpdatesAndSaves()
    {
        // Arrange
        var ugyfelId = Guid.NewGuid();
        var existing = CreateValidMunka(ugyfelId: ugyfelId, allapot: MunkaAllapot.ElvegzesAlatt);
        existing.Id = Guid.NewGuid();
        var update = CreateValidMunka(ugyfelId: ugyfelId, allapot: MunkaAllapot.Befejezett);
        update.JavitasiNaplo = "Vezérműlánc cserélve, próbaút rendben.";
        _mockedMunkaRepository.GetMunkaAsync(existing.Id).Returns(existing);
        _mockedUgyfelRepository.GetUgyfelAsync(ugyfelId).Returns(new Ugyfel { Id = ugyfelId });

        // Act
        await _service.UpdateMunkaAsync(existing.Id, update);

        // Assert
        Assert.Equal(MunkaAllapot.Befejezett, existing.Allapot);
        Assert.Equal(update.JavitasiNaplo, existing.JavitasiNaplo);
        await _mockedMunkaRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task ExistingMunka_DeleteMunkaAsync_DeletesMunkaAndSaves()
    {
        // Arrange
        var munka = CreateValidMunka();
        munka.Id = Guid.NewGuid();
        _mockedMunkaRepository.GetMunkaAsync(munka.Id).Returns(munka);

        // Act
        await _service.DeleteMunkaAsync(munka.Id);

        // Assert
        _mockedMunkaRepository.Received(1).DeleteMunka(munka);
        await _mockedMunkaRepository.Received(1).SaveChangesAsync();
    }

    [Fact]
    public async Task MixedStatusMunkak_GetAktivMunkakSzamaAsync_CountsOnlyNonBefejezett()
    {
        // Arrange
        var munkak = new List<Munka>
        {
            CreateValidMunka(allapot: MunkaAllapot.FelvettMunka),
            CreateValidMunka(allapot: MunkaAllapot.ElvegzesAlatt),
            CreateValidMunka(allapot: MunkaAllapot.Befejezett),
            CreateValidMunka(allapot: MunkaAllapot.Befejezett),
        };
        _mockedMunkaRepository.GetMunkakAsync().Returns(munkak);

        // Act
        var count = await _service.GetAktivMunkakSzamaAsync();

        // Assert
        Assert.Equal(2, count);
    }

    [Fact]
    public void NullMunka_CalculateBecsultMunkaora_ThrowsArgumentNullException()
    {
        // Arrange
        Munka munka = null!;

        // Act
        var caughtException = Record.Exception(
            () => _service.CalculateBecsultMunkaora(munka, 1));

        // Assert
        var exception = Assert.IsType<ArgumentNullException>(caughtException);
        Assert.Equal("munka", exception.ParamName);
    }

    [Fact]
    public void BefejezettMunka_CalculateBecsultMunkaora_ReturnsZero()
    {
        // Arrange
        var munka = CreateValidMunka(allapot: MunkaAllapot.Befejezett);
        munka.Kategoria = MunkaKategoria.Motor;
        munka.HibaSulyossag = 10;

        // Act
        var result = _service.CalculateBecsultMunkaora(munka, 10);

        // Assert
        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData(MunkaKategoria.Karosszeria, 3.0)]
    [InlineData(MunkaKategoria.Motor, 8.0)]
    [InlineData(MunkaKategoria.Futomu, 6.0)]
    [InlineData(MunkaKategoria.Fekberendezes, 4.0)]
    public void DifferentCategories_CalculateBecsultMunkaora_AppliesCategoryBaseHours(
        MunkaKategoria kategoria,
        double expectedHours)
    {
        // Arrange: kor = 6 év (szorzó: 1.0), súlyosság = 10 (szorzó: 1.0), aktív munka = 1 (szorzó: 1.0)
        var munka = new Munka
        {
            Kategoria = kategoria,
            GyartasiEv = DateTime.Now.Year - 6,
            HibaSulyossag = 10,
            Allapot = MunkaAllapot.FelvettMunka,
        };

        // Act
        var result = _service.CalculateBecsultMunkaora(munka, 1);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(0, 2.0)]
    [InlineData(5, 2.0)]
    [InlineData(6, 4.0)]
    [InlineData(10, 4.0)]
    [InlineData(11, 6.0)]
    [InlineData(20, 6.0)]
    [InlineData(21, 8.0)]
    public void DifferentVehicleAges_CalculateBecsultMunkaora_AppliesAgeMultiplier(
        int ageInYears,
        double expectedHours)
    {
        // Arrange: Fekberendezes = 4.0 óra, súlyosság = 10 (1.0), aktív munka = 1 (1.0)
        var munka = new Munka
        {
            Kategoria = MunkaKategoria.Fekberendezes,
            GyartasiEv = DateTime.Now.Year - ageInYears,
            HibaSulyossag = 10,
            Allapot = MunkaAllapot.FelvettMunka,
        };

        // Act
        var result = _service.CalculateBecsultMunkaora(munka, 1);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    [Theory]
    [InlineData(1, 2.0)]
    [InlineData(2, 2.0)]
    [InlineData(3, 4.0)]
    [InlineData(4, 4.0)]
    [InlineData(5, 6.0)]
    [InlineData(7, 6.0)]
    [InlineData(8, 8.0)]
    [InlineData(9, 8.0)]
    [InlineData(10, 10.0)]
    public void DifferentSeverityLevels_CalculateBecsultMunkaora_AppliesSeverityMultiplier(
        int hibaSulyossag,
        double expectedHours)
    {
        // Arrange: alapóra = 10.0 (Motor 8.0 * kor 10 év 1.0 * súlyosság * leterheltség 4 munka 1.25 helyett -> Fekberendezes 4.0 * 1.0 = 4.0, helyette: Motor 8.0 * kor 6 év (1.0) = 8.0 -> 8 * 0.2 = 1.6, inkább: 10.0-s alapért Fekberendezes (4.0) * kor 15 év (1.5) = 6.0; legtisztább: Motor (8.0) * kor 6 év (1.0) = 8.0 -> módosítva lent)
        var munka = new Munka
        {
            Kategoria = MunkaKategoria.Motor,
            GyartasiEv = DateTime.Now.Year - 6,
            HibaSulyossag = hibaSulyossag,
            Allapot = MunkaAllapot.FelvettMunka,
        };

        // Act
        var result = _service.CalculateBecsultMunkaora(munka, 1);

        // Assert (Motor 8.0 * kor 1.0 * súlyosság szorzó * leterheltség 1.0)
        Assert.Equal(Math.Round(expectedHours * 0.8, 2), result);
    }

    [Theory]
    [InlineData(0, 4.0)]
    [InlineData(2, 4.0)]
    [InlineData(3, 4.8)]
    [InlineData(5, 4.8)]
    [InlineData(6, 5.6)]
    [InlineData(7, 5.6)]
    [InlineData(8, 8.0)]
    [InlineData(12, 8.0)]
    public void DifferentActiveWorkloadCounts_CalculateBecsultMunkaora_AppliesWorkloadMultiplier(
        int aktivMunkakSzama,
        double expectedHours)
    {
        // Arrange: Fekberendezes (4.0) * kor 6 év (1.0) * súlyosság 10 (1.0) * leterheltség
        var munka = new Munka
        {
            Kategoria = MunkaKategoria.Fekberendezes,
            GyartasiEv = DateTime.Now.Year - 6,
            HibaSulyossag = 10,
            Allapot = MunkaAllapot.FelvettMunka,
        };

        // Act
        var result = _service.CalculateBecsultMunkaora(munka, aktivMunkakSzama);

        // Assert
        Assert.Equal(expectedHours, result);
    }

    private static Munka CreateValidMunka(
        Guid? ugyfelId = null,
        MunkaAllapot allapot = MunkaAllapot.FelvettMunka)
    {
        return new Munka
        {
            UgyfelId = ugyfelId ?? Guid.NewGuid(),
            Rendszam = "ABC-123",
            GyartasiEv = DateTime.Now.Year - 6,
            Kategoria = MunkaKategoria.Motor,
            HibaLeiras = "Vezérműlánc csörgés",
            HibaSulyossag = 8,
            JavitasiNaplo = string.Empty,
            Allapot = allapot,
        };
    }
}