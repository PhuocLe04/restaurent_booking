using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class Payment
{
    public int Id { get; set; }

    public int? ReservationId { get; set; }

    public int? UserId { get; set; }

    public decimal Amount { get; set; }

    public string? PaymentMethod { get; set; }

    public string? Status { get; set; }

    public string? TransactionId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Reservation? Reservation { get; set; }

    public virtual User? User { get; set; }
}
