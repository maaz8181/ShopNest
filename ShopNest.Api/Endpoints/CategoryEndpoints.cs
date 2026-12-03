using Microsoft.EntityFrameworkCore;
using ShopNest.Api.Data;
using ShopNest.Api.Dtos;
using ShopNest.Api.Models;

namespace ShopNest.Api.Endpoints;

public static class CategoryEndpoints
{
    public static RouteGroupBuilder MapCategoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/categories");

        // GET all : /api/categories
        group.MapGet("/", async (AppDbContext db) =>
        {
            var categories = await db.Categories
                .Select(c => new CategoryDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description
                })
                .ToListAsync();

            return Results.Ok(categories);
        });

        // GET by id : /api/categories/1
        group.MapGet("/{id:int}", async (int id, AppDbContext db) =>
        {
            var category = await db.Categories.FindAsync(id);
            if (category is null)
                return Results.NotFound("Category not found");

            return Results.Ok(new CategoryDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            });
        });

        // POST : /api/categories
        group.MapPost("/", async (CategoryDto dto, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Results.BadRequest("Name is required");

            var category = new Category
            {
                Name = dto.Name,
                Description = dto.Description
            };

            db.Categories.Add(category);
            await db.SaveChangesAsync();

            dto.Id = category.Id;
            return Results.Created($"/api/categories/{category.Id}", dto);
        }).RequireAuthorization("AdminOnly"); 

        // PUT : /api/categories/1
        group.MapPut("/{id:int}", async (int id, CategoryDto dto, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return Results.BadRequest("Name is required");

            var category = await db.Categories.FindAsync(id);
            if (category is null)
                return Results.NotFound("Category not found");

            category.Name = dto.Name;
            category.Description = dto.Description;
            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        // DELETE : /api/categories/1
        group.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
        {
            var category = await db.Categories.FindAsync(id);
            if (category is null)
                return Results.NotFound("Category not found");

            bool hasProducts = await db.Products.AnyAsync(p => p.CategoryId == id);
            if (hasProducts)
                return Results.Conflict("Cannot delete category with associated products");

            db.Categories.Remove(category);
            await db.SaveChangesAsync();

            return Results.NoContent();
        }).RequireAuthorization("AdminOnly");

        return group;
    }
}