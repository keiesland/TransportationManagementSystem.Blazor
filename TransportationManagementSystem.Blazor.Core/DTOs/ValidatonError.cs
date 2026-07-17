namespace TransportationManagementSystem.Blazor.Core.DTOs
{
    public class ValidationError
    {
        public string Driver { get; set; }
        public DateTime TripDate { get; set; }
        public string Message { get; set; }
    }
}
