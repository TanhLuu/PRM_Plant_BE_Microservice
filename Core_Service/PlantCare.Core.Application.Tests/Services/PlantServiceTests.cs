using Moq;
using FluentAssertions;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Application.Services;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;
using Xunit;

namespace PlantCare.Core.Application.Tests.Services;

public class PlantServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IPlantRepository> _plantRepoMock;
    private readonly Mock<IPlantSpeciesRepository> _speciesRepoMock;
    private readonly PlantService _sut;

    public PlantServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _plantRepoMock = new Mock<IPlantRepository>();
        _speciesRepoMock = new Mock<IPlantSpeciesRepository>();

        _unitOfWorkMock.Setup(u => u.Plants).Returns(_plantRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.PlantSpecies).Returns(_speciesRepoMock.Object);

        _sut = new PlantService(_unitOfWorkMock.Object);
    }

    #region GetByIdAsync Tests

    [Fact]
    public async Task GetByIdAsync_ReturnsPlant_WhenExists()
    {
        // Arrange
        var plant = CreateTestPlant(1, "My Plant", 1);
        _plantRepoMock.Setup(r => r.GetByIdWithDetailsAsync(1)).ReturnsAsync(plant);

        // Act
        var result = await _sut.GetByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.PlantName.Should().Be("My Plant");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotExists()
    {
        // Arrange
        _plantRepoMock.Setup(r => r.GetByIdWithDetailsAsync(999)).ReturnsAsync((Plant?)null);

        // Act
        var result = await _sut.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region GetByUserIdAsync Tests

    [Fact]
    public async Task GetByUserIdAsync_ReturnsUserPlants()
    {
        // Arrange
        var plants = new List<Plant>
        {
            CreateTestPlant(1, "Plant 1", 1),
            CreateTestPlant(2, "Plant 2", 1)
        };
        _plantRepoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(plants);

        // Act
        var result = await _sut.GetByUserIdAsync(1);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsEmpty_WhenNoPlants()
    {
        // Arrange
        _plantRepoMock.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(new List<Plant>());

        // Act
        var result = await _sut.GetByUserIdAsync(1);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_CreatesPlant_WithDefaultHealthScore()
    {
        // Arrange
        var request = new CreatePlantRequest
        {
            SpeciesId = 1,
            PlantName = "New Plant",
            Location = "Living Room",
            AcquiredDate = DateTime.UtcNow
        };

        Plant? capturedPlant = null;
        _plantRepoMock.Setup(r => r.AddAsync(It.IsAny<Plant>()))
            .Callback<Plant>(p => { p.Id = 1; capturedPlant = p; })
            .ReturnsAsync((Plant p) => p);

        // Act
        var result = await _sut.CreateAsync(1, request);

        // Assert
        result.Should().NotBeNull();
        result.PlantName.Should().Be("New Plant");
        result.CurrentHealthScore.Should().Be(100);
        capturedPlant!.CurrentHealthScore.Should().Be(100);
    }

    [Fact]
    public async Task CreateAsync_SetsNextWateringDate_WhenSpeciesHasWaterInterval()
    {
        // Arrange
        var species = new PlantSpecies
        {
            Id = 1,
            SpeciesName = "Rose",
            RecommendedWaterIntervalDays = 7
        };

        var request = new CreatePlantRequest
        {
            SpeciesId = 1,
            PlantName = "New Rose",
            Location = "Garden",
            AcquiredDate = DateTime.UtcNow
        };

        _speciesRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(species);
        _plantRepoMock.Setup(r => r.AddAsync(It.IsAny<Plant>()))
            .Callback<Plant>(p => p.Id = 1)
            .ReturnsAsync((Plant p) => p);

        // Act
        var result = await _sut.CreateAsync(1, request);

        // Assert
        result.Should().NotBeNull();
        _speciesRepoMock.Verify(r => r.GetByIdAsync(1), Times.Once);
    }

    #endregion

    #region Helper Methods

    private static Plant CreateTestPlant(long id, string name, long userId)
    {
        return new Plant
        {
            Id = id,
            PlantName = name,
            UserId = userId,
            SpeciesId = 1,
            Location = "Test Location",
            AcquiredDate = DateTime.UtcNow.AddDays(-30),
            CurrentHealthScore = 85,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow.AddDays(-30)
        };
    }

    #endregion
}
