namespace ShopNest.Api.Models;

public class CartItem
{
    public int Id { get; set; }

    // Cart relationship
    public int CartId { get; set; }
    public Cart? Cart { get; set; }

    // Product relationship
    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
}