using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ShopNest.Api.Data;
using ShopNest.Api.Dtos;
using ShopNest.Api.Models;

namespace ShopNest.Api.Endpoints;

public static class CartEndpoints
{
    public static RouteGroupBuilder MapCartEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/cart").RequireAuthorization();

        // GET my cart: /api/cart
        group.MapGet("/", async (ClaimsPrincipal user, AppDbContext db) =>
        {
            // Get logged-in customer's ID from JWT
            var userId = GetUserId(user);

            var items = await db.CartItems
                .Where(ci => ci.Cart!.UserId == userId)
                .OrderBy(ci => ci.Id)
                .Select(ci => new CartItemDto
                {
                    Id = ci.Id,
                    ProductId = ci.ProductId,
                    Quantity = ci.Quantity,
                    ProductName = ci.Product!.Name,
                    Price = ci.Product.Price,
                    ImageUrl = ci.Product.ImageUrl,
                    Stock = ci.Product.Stock
                })
                .ToListAsync();

            return Results.Ok(items);
        });

        // POST add to cart: /api/cart
        group.MapPost("/", async (CartItemDto dto, ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = GetUserId(user);

            if (dto.Quantity < 1)
                return Results.BadRequest("Quantity must be at least 1");

            var product = await db.Products.FindAsync(dto.ProductId);

            if (product is null)
                return Results.NotFound("Product not found");

            // find the user's cart, or create it the first time
            var cart = await db.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart is null)
            {
                cart = new Cart { UserId = userId };
                db.Carts.Add(cart);
                await db.SaveChangesAsync();
            }

            // Check if product already exists in cart
            var item = await db.CartItems
                .FirstOrDefaultAsync(ci => ci.CartId == cart.Id && ci.ProductId == dto.ProductId);

            var newQuantity = (item?.Quantity ?? 0) + dto.Quantity;

            if (newQuantity > product.Stock)
                return Results.BadRequest($"Only {product.Stock} in stock");

            if (item is null)
            {
                db.CartItems.Add(new CartItem
                {
                    CartId = cart.Id,
                    ProductId = dto.ProductId,
                    Quantity = newQuantity
                });
            }
            else
            {
                item.Quantity = newQuantity;
            }

            await db.SaveChangesAsync();
            return Results.Ok("Added to cart");

        });

        // PUT change quantity: /api/cart/{id}  
        group.MapPut("/{id:int}", async (int id, CartItemDto dto, ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = GetUserId(user);

            var item = await db.CartItems
                .Include(ci => ci.Product)
                .FirstOrDefaultAsync(ci => ci.Id == id && ci.Cart!.UserId == userId);

            if (item is null)
                return Results.NotFound("Cart item not found");

            if (dto.Quantity < 1 || dto.Quantity > item.Product!.Stock)
                return Results.BadRequest("Invalid quantity or insufficient stock");

            item.Quantity = dto.Quantity;

            await db.SaveChangesAsync();

            return Results.Ok("Quantity updated");
        });

        // DELETE remove one item: /api/cart/{id}
        group.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = GetUserId(user);

            var item = await db.CartItems
                .FirstOrDefaultAsync(ci => ci.Id == id && ci.Cart!.UserId == userId);

            if (item is null)
                return Results.NotFound("Cart item not found");

            db.CartItems.Remove(item);
            await db.SaveChangesAsync();
            return Results.Ok("Product removed");
        });

        // DELETE clear the whole cart: /api/cart
        group.MapDelete("/", async (ClaimsPrincipal user, AppDbContext db) =>
        {
            var userId = GetUserId(user);

            var items = await db.CartItems
                .Where(ci => ci.Cart!.UserId == userId)
                .ToListAsync();

            db.CartItems.RemoveRange(items);
            await db.SaveChangesAsync();
            return Results.Ok("Cart cleared");
        });

        return group;
    }

    // Get logged-in user's ID from JWT
    private static string GetUserId(ClaimsPrincipal user)
    {
        return user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue("sub") ?? "";
    }
}