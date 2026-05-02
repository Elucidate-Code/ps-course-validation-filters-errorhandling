namespace ErrorHandlingDemo.Client.Services;

public static class ProductService
{
    public static List<Product> AvailableProducts { get; } = new()
    {
        new Product { Id = 1, Name = "Standard Widget", Price = 29.99m },
        new Product { Id = 2, Name = "Premium Widget", Price = 49.99m },
        new Product { Id = 3, Name = "Industrial Gadget", Price = 199.99m },
        new Product { Id = 4, Name = "Home Automation Kit", Price = 149.99m },
        new Product { Id = 5, Name = "Smart Sensor Pack", Price = 79.99m },
        new Product { Id = 6, Name = "Networking Module", Price = 89.99m },
        new Product { Id = 7, Name = "Power Supply Unit", Price = 59.99m },
        new Product { Id = 8, Name = "Control Panel Pro", Price = 299.99m },
        new Product { Id = 9, Name = "Connectivity Hub", Price = 119.99m },
        new Product { Id = 10, Name = "Maintenance Toolkit", Price = 69.99m }
    };
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}
