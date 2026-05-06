namespace CRMS.Api.Models;

public class Car
{
    public int Id { get; set; }
    public string Make { get; set; } = null!;
    public string Model { get; set; } = null!;
    public int Year { get; set; }
    public string Category { get; set; } = null!;
    public decimal DailyRate { get; set; }
    public string LicencePlate { get; set; } = null!;
    public string Colour { get; set; } = null!;
    public string Status { get; set; } = "Available";

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
