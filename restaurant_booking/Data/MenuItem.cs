using System;
using System.Collections.Generic;

namespace restaurant_booking.data;

public partial class MenuItem
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? Category { get; set; }

    public bool? Available { get; set; }
    public string? Image { get; set; }

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
