namespace PlantCare.Core.Domain.Entities;

public class Symptom
{
    public int Id { get; set; }
    public string SymptomName { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    public virtual ICollection<PlantSymptom> PlantSymptoms { get; set; } = new List<PlantSymptom>();
}
