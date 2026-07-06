namespace TransportationManagementSystem.Blazor.Core.DTOs
{
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public List<ValidationError> Errors { get; set; } = new();
    }
}
