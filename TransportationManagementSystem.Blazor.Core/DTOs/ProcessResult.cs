namespace TransportationManagementSystem.Blazor.Core.DTOs
{
    public class ProcessResult
    {
        public bool IsSuccess { get; private set; }
        public string? FileErrorMessage { get; private set; }
        public List<ValidationError>? ValidationErrors { get; private set; }
        public byte[]? ExportedFile { get; private set; }

        public static ProcessResult Success(byte[] file) => new() 
            { IsSuccess = true, ExportedFile = file };

        public static ProcessResult FileError(string message) => new()
            { IsSuccess = false, FileErrorMessage = message };

        public static ProcessResult ValidationFailed(List<ValidationError> errors) => new()
            { IsSuccess = false, ValidationErrors = errors };
    }
}
