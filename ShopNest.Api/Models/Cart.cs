namespace ShopNest.Api.Models;

public class Cart
{
    public int Id { get; set; }

    // User who owns this cart
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Products inside this cart
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}