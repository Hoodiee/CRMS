namespace CRMS.Api.Models;

public class BookingResponseDto
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public int CarId { get; set; }
    public string CarName { get; set; } = string.Empty;

    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = string.Empty;

    public int? ApprovedById { get; set; }
    public string? ApprovedByName { get; set; }

    public DateTime CreatedAt { get; set; }
}
