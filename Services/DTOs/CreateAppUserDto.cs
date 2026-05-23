namespace WeighBridge.Services.DTOs
{
    public class CreateAppUserDto
    {
        public string OperatorId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = "Agent";
        public string WeighBridgeId { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}