namespace CRMS.Api.Models;

public class BookingUpdateDto
{
    public int CarId { get; set; }

    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = "Pending";

    public int? ApprovedById { get; set; }
}
