using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class Service
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }
    public string? Images { get; set; }

    public decimal Price { get; set; }

    public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
