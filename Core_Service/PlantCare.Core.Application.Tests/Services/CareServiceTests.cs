using PlantCare.Shared.Common;
using Moq;
using FluentAssertions;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Application.Services;
using PlantCare.Core.Domain.Entities;
using PlantCare.Core.Domain.Interfaces;
using PlantCare.Shared.Domain.Enums;
using Xunit;

namespace PlantCare.Core.Application.Tests.Services;

public class CareServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICareLogRepository> _careLogRepoMock;
    private readonly Mock<IPlantRepository> _plantRepoMock;
    private readonly Mock<IPlantSpeciesRepository> _speciesRepoMock = new();
    private readonly CareService _sut;

    public CareServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _careLogRepoMock = new Mock<ICareLogRepository>();
        _plantRepoMock = new Mock<IPlantRepository>();

        _unitOfWorkMock.Setup(u => u.CareLogs).Returns(_careLogRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Plants).Returns(_plantRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.PlantSpecies).Returns(_speciesRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Consultations).Returns(new Mock<IConsultationRepository>().Object);

        _sut = new CareService(_unitOfWorkMock.Object);
    }

    #region LogCareActionAsync Tests

    [Fact]
    public async Task LogCareActionAsync_CreatesCareLog_ForWatering()
    {
        // Arrange
        var plant = CreateTestPlant(1, "My Plant", 1);
        var request = new CreateCareLogRequest
        {
            ActionType = CareActionType.Watering,
            Notes = "Watered thoroughly"
        };

        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(plant);
        _careLogRepoMock.Setup(r => r.AddAsync(It.IsAny<CareLog>()))
            .Callback<CareLog>(c => c.Id = 1)
            .ReturnsAsync((CareLog c) => c);

        // Act
        var result = await _sut.LogCareActionAsync(1, 1, request);

        // Assert
        result.Should().NotBeNull();
        result.ActionType.Should().Be(CareActionType.Watering.ToString());
        result.Notes.Should().Be("Watered thoroughly");
    }

    [Fact]
    public async Task LogCareActionAsync_ThrowsException_WhenPlantNotFound()
    {
        // Arrange
        var request = new CreateCareLogRequest
        {
            ActionType = CareActionType.Watering
        };

        _plantRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Plant?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.LogCareActionAsync(1, 999, request));
    }

    [Fact]
    public async Task LogCareActionAsync_ThrowsNotFound_ForAnotherUsersPlant()
    {
        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CreateTestPlant(1, "My Plant", userId: 1));

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.LogCareActionAsync(
            2, 1, new CreateCareLogRequest { ActionType = CareActionType.Watering }));

        _careLogRepoMock.Verify(r => r.AddAsync(It.IsAny<CareLog>()), Times.Never);
    }

    [Fact]
    public async Task LogCareActionAsync_SchedulesNextWatering_FromSpecies()
    {
        var plant = CreateTestPlant(1, "My Plant", 1);
        var wateredAt = new DateTime(2026, 7, 1, 8, 0, 0, DateTimeKind.Utc);
        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(plant);
        _speciesRepoMock.Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new PlantSpecies { Id = 1, RecommendedWaterIntervalDays = 7 });
        _careLogRepoMock.Setup(r => r.AddAsync(It.IsAny<CareLog>())).ReturnsAsync((CareLog c) => c);

        await _sut.LogCareActionAsync(1, 1, new CreateCareLogRequest
        {
            ActionType = CareActionType.Watering,
            ActionDate = wateredAt
        });

        plant.NextWateringAt.Should().Be(wateredAt.AddDays(7));
    }

    #endregion

    #region GetPlantCareLogsAsync Tests

    [Fact]
    public async Task GetPlantCareLogsAsync_ReturnsCareLogs_ForPlant()
    {
        // Arrange
        var careLogs = new List<CareLog>
        {
            CreateTestCareLog(1, 1, CareActionType.Watering),
            CreateTestCareLog(2, 1, CareActionType.Fertilizing)
        };

        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CreateTestPlant(1, "My Plant", 1));
        _careLogRepoMock.Setup(r => r.GetByPlantIdAsync(1)).ReturnsAsync(careLogs);

        // Act
        var result = await _sut.GetPlantCareLogsAsync(1, 1);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetPlantCareLogsAsync_ReturnsEmpty_WhenNoLogs()
    {
        // Arrange
        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(CreateTestPlant(1, "My Plant", 1));
        _careLogRepoMock.Setup(r => r.GetByPlantIdAsync(1)).ReturnsAsync(new List<CareLog>());

        // Act
        var result = await _sut.GetPlantCareLogsAsync(1, 1);

        // Assert
        result.Should().BeEmpty();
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
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static CareLog CreateTestCareLog(long id, long plantId, CareActionType actionType)
    {
        return new CareLog
        {
            Id = id,
            PlantId = plantId,
            ActionType = actionType,
            ActionDate = DateTime.UtcNow,
            Notes = "Test care log",
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
