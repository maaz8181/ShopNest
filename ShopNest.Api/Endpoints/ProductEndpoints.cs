using Microsoft.EntityFrameworkCore;
using ShopNest.Api.Data;
using ShopNest.Api.Dtos;
using ShopNest.Api.Models;

namespace ShopNest.Api.Endpoints;

public static class ProductEndpoints
{
    public static RouteGroupBuilder MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/products");

        // GET all : /api/products
        group.MapGet("/", async (AppDbContext db) =>
        {
            var products = await db.Products
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    ImageUrl = p.ImageUrl,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category!.Name
                })
                .ToListAsync();

            return Results.Ok(products);
        });

        // GET by id : /api/products/1
        group.MapGet("/{id:int}", async (int id, AppDbContext db) =>
        {
            var product = await db.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product is null)
                return Results.NotFound("Product not found");

            return Results.Ok(new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                ImageUrl = product.ImageUrl,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name
            });
        });

        // POST : /api/products
        group.MapPost("/", async (ProductDto dto, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Results.BadRequest("Name is required");

            if (dto.Price <= 0)
                return Results.BadRequest("Price must be greater than 0");

            if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
                return Results.BadRequest("Category does not exist");

            var product = new Product
            {
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                Stock = dto.Stock,
                ImageUrl = dto.ImageUrl,
                CategoryId = dto.CategoryId
            };

            db.Products.Add(product);
            await db.SaveChangesAsync();

            dto.Id = product.Id;
            return Results.Created($"/api/products/{product.Id}", dto);
        }).RequireAuthorization("AdminOnly");

        // PUT : /api/products/1
        group.MapPut("/{id:int}", async (int id, ProductDto dto, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Results.BadRequest("Name is required");

            if (dto.Price <= 0)
                return Results.BadRequest("Price must be greater than 0");

            if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
                return Results.BadRequest("Category does not exist");

            var product = await db.Products.FindAsync(id);
            if (product is null)
                return Results.NotFound("Product not found");

            product.Name = dto.Name;
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.Stock = dto.Stock;
            product.ImageUrl = dto.ImageUrl;
            product.CategoryId = dto.CategoryId;
            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        // DELETE : /api/products/1
        group.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
        {
            var product = await db.Products.FindAsync(id);
            if (product is null)
                return Results.NotFound("Product not found");

            db.Products.Remove(product);
            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");


        // POST upload image: /api/products/{id}/image
        group.MapPost("/{id:int}/image", async (int id, IFormFile file, AppDbContext db, IWebHostEnvironment env) =>
        {
            // 1. Check whether product exists
            var product = await db.Products.FindAsync(id);
            if (product is null)
                return Results.NotFound();

            // 2. Check whether file was provided
            if (file.Length == 0)
                return Results.BadRequest("Please select an image");

            // 3. Validate file extension
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(ext))
                return Results.BadRequest("Only jpg, png or webp images are allowed");

            // 4. Validate file size (maximum 2 MB)
            if (file.Length > 2 * 1024 * 1024)
                return Results.BadRequest("Image must be under 2 MB");

            // 5. Create upload directory
            var folder = Path.Combine(env.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);

            // 6. Generate unique file name
            // var fileName = Guid.NewGuid() + ext;
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(folder, fileName);

            // 7. Save image
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // 8. Save image URL in database
            product.ImageUrl = $"/images/products/{fileName}";
            await db.SaveChangesAsync();

            return Results.Ok(new
            {
                Message = "Image uploaded successfully",
                imageUrl = product.ImageUrl
            });

        }).RequireAuthorization("AdminOnly").DisableAntiforgery();

        return group;
    }
}