using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class Table
{
    public int Id { get; set; }

    public string TableNumber { get; set; } = null!;

    public int Capacity { get; set; }

    public string? Status { get; set; }

    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
