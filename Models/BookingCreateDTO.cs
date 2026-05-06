namespace CRMS.Api.Models;

public class BookingCreateDto
{
    public int CustomerId { get; set; }
    public int CarId { get; set; }

    public DateTime PickupDate { get; set; }
    public DateTime ReturnDate { get; set; }

    public decimal TotalAmount { get; set; }
}
