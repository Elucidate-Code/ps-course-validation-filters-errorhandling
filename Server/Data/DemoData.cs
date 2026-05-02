namespace ErrorHandlingDemo.Server.Data;

/// <summary>
/// Shared demo data for seeding the database
/// Matches the users and products defined in the Client
/// </summary>
public static class DemoData
{
    public static List<DemoUser> Users { get; } = new()
    {
        new DemoUser { Id = 1, Name = "Sarah Johnson", Email = "sarah.johnson@globomantics.com" },
        new DemoUser { Id = 2, Name = "Michael Williams", Email = "michael.williams@globomantics.com" },
        new DemoUser { Id = 3, Name = "Emily Brown", Email = "emily.brown@globomantics.com" }
    };

    public static List<DemoProduct> Products { get; } = new()
    {
        new DemoProduct { Id = 1, Name = "Standard Widget", Price = 29.99m },
        new DemoProduct { Id = 2, Name = "Premium Widget", Price = 49.99m },
        new DemoProduct { Id = 3, Name = "Industrial Gadget", Price = 199.99m },
        new DemoProduct { Id = 4, Name = "Home Automation Kit", Price = 149.99m },
        new DemoProduct { Id = 5, Name = "Smart Sensor Pack", Price = 79.99m },
        new DemoProduct { Id = 6, Name = "Networking Module", Price = 89.99m },
        new DemoProduct { Id = 7, Name = "Power Supply Unit", Price = 59.99m },
        new DemoProduct { Id = 8, Name = "Control Panel Pro", Price = 299.99m },
        new DemoProduct { Id = 9, Name = "Connectivity Hub", Price = 119.99m },
        new DemoProduct { Id = 10, Name = "Maintenance Toolkit", Price = 69.99m }
    };
}

public class DemoUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public class DemoProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
