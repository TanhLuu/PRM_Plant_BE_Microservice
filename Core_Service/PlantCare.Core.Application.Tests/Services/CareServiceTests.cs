using Moq;
using FluentAssertions;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using PlantCare.Core.Application.Services;
using PlantCare.Core.Domain.Entities;
using PlantCare.Shared.Domain.Enums;
using Xunit;

namespace PlantCare.Core.Application.Tests.Services;

public class CareServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICareLogRepository> _careLogRepoMock;
    private readonly Mock<IPlantRepository> _plantRepoMock;
    private readonly CareService _sut;

    public CareServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _careLogRepoMock = new Mock<ICareLogRepository>();
        _plantRepoMock = new Mock<IPlantRepository>();

        _unitOfWorkMock.Setup(u => u.CareLogs).Returns(_careLogRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Plants).Returns(_plantRepoMock.Object);

        _sut = new CareService(_unitOfWorkMock.Object);
    }

    #region RecordCareActionAsync Tests

    [Fact]
    public async Task RecordCareActionAsync_CreatesCareLog_ForWatering()
    {
        // Arrange
        var plant = CreateTestPlant(1, "My Plant", 1);
        var request = new RecordCareLogRequest
        {
            CareType = CareType.Watering,
            Notes = "Watered thoroughly"
        };

        _plantRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(plant);
        _careLogRepoMock.Setup(r => r.AddAsync(It.IsAny<CareLog>()))
            .Callback<CareLog>(c => c.Id = 1)
            .ReturnsAsync((CareLog c) => c);

        // Act
        var result = await _sut.RecordCareActionAsync(1, 1, request);

        // Assert
        result.Should().NotBeNull();
        result.CareType.Should().Be(CareType.Watering);
        result.Notes.Should().Be("Watered thoroughly");
    }

    [Fact]
    public async Task RecordCareActionAsync_ThrowsException_WhenPlantNotFound()
    {
        // Arrange
        var request = new RecordCareLogRequest
        {
            CareType = CareType.Watering
        };

        _plantRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Plant?)null);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.RecordCareActionAsync(999, 1, request));
    }

    #endregion

    #region GetCareHistoryAsync Tests

    [Fact]
    public async Task GetCareHistoryAsync_ReturnsCareLogs_ForPlant()
    {
        // Arrange
        var careLogs = new List<CareLog>
        {
            CreateTestCareLog(1, 1, CareType.Watering),
            CreateTestCareLog(2, 1, CareType.Fertilizing)
        };

        _careLogRepoMock.Setup(r => r.GetByPlantIdAsync(1)).ReturnsAsync(careLogs);

        // Act
        var result = await _sut.GetCareHistoryAsync(1);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetCareHistoryAsync_ReturnsEmpty_WhenNoLogs()
    {
        // Arrange
        _careLogRepoMock.Setup(r => r.GetByPlantIdAsync(1)).ReturnsAsync(new List<CareLog>());

        // Act
        var result = await _sut.GetCareHistoryAsync(1);

        // Assert
        result.Should().BeEmpty();
    }

    #endregion

    #region GetRecentCareLogsAsync Tests

    [Fact]
    public async Task GetRecentCareLogsAsync_ReturnsLogsWithinDays()
    {
        // Arrange
        var careLogs = new List<CareLog>
        {
            CreateTestCareLog(1, 1, CareType.Watering)
        };

        _careLogRepoMock.Setup(r => r.GetRecentByPlantIdAsync(1, 7)).ReturnsAsync(careLogs);

        // Act
        var result = await _sut.GetRecentCareLogsAsync(1, 7);

        // Assert
        result.Should().HaveCount(1);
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
            CurrentHealthScore = 85,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static CareLog CreateTestCareLog(long id, long plantId, CareType careType)
    {
        return new CareLog
        {
            Id = id,
            PlantId = plantId,
            CareType = careType,
            PerformedAt = DateTime.UtcNow,
            PerformedByUserId = 1,
            Notes = "Test care log",
            CreatedAt = DateTime.UtcNow
        };
    }

    #endregion
}
