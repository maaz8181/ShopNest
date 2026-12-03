using System.ComponentModel.DataAnnotations;

namespace ShopNest.Api.Dtos;

public class CartItemDto
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;

    // filled by the API when returning the cart
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string? ImageUrl { get; set; }
    public int Stock { get; set; }
}