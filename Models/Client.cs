namespace ClientManagement.API.Models;

public class Client
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime RegistrationDate { get; set; }
    public string? ContractFileName { get; set; }
    public string? ContractOriginalName { get; set; }
}
