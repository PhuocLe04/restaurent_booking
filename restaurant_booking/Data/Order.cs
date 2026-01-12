using restaurant_booking.data;
using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class Order
{
    public int Id { get; set; }

    public int ReservationId { get; set; }

    public int MenuItemId { get; set; }

    public int Quantity { get; set; }

    public decimal TotalPrice { get; set; }

    public string? Status { get; set; }

    public virtual MenuItem MenuItem { get; set; } = null!;

    public virtual Reservation Reservation { get; set; } = null!;
}
