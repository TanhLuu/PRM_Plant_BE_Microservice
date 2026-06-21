namespace PlantCare.Core.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalPlants { get; set; }
    public int HealthyPlants { get; set; }
    public int PlantsNeedingWater { get; set; }
    public int TotalConsultations { get; set; }
    public int PendingConsultations { get; set; }
    public int CompletedConsultations { get; set; }
    public int TotalCareActions { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalExperts { get; set; }
    public int TotalPlants { get; set; }
    public int TotalConsultations { get; set; }
    public int PendingConsultations { get; set; }
    public int CompletedConsultations { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}
