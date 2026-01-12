using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class Reservation
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public int? TableId { get; set; }

    public int? ServiceId { get; set; }

    public DateTime ReservationTime { get; set; }

    public int NumGuests { get; set; }

    public string? Status { get; set; }

    public string? SpecialRequest { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual Service? Service { get; set; }

    public virtual Table? Table { get; set; }

    public virtual User? User { get; set; }
}
