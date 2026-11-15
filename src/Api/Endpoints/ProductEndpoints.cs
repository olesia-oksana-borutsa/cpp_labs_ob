using System.Security.Cryptography;
using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        // 1. GET
        group.MapGet("/", (ICatalogStore store, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null) =>
        {
            var query = store.List().AsEnumerable();
            
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            var total = query.Count();
            var items = query.Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.ToDto()).ToList();

            return TypedResults.Ok(new { items, total });
        });

        // 2. GET за ID
        group.MapGet("/{id}", Results<Ok<ProductDto>, NotFound> (string id, ICatalogStore store) =>
            store.GetById(id) is { } found ? TypedResults.Ok(found.ToDto()) : TypedResults.NotFound());


// POST (Створення) + 2 дод. Фільтр валідації
group.MapPost("/", Results<Created<ProductDto>, ValidationProblem> (SaveProductRequest request, ICatalogStore store) =>
{
    var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
    var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
    
    store.Add(created);
    return TypedResults.Created($"/api/products/{created.Id}", created.ToDto());
}) .AddEndpointFilter<ValidationFilter<SaveProductRequest>>()
;



// PUT (Оновлення) + 2 дод. Фільтр валідації
group.MapPut("/{id}", Results<Ok<ProductDto>, NotFound, ValidationProblem> (string id, SaveProductRequest request, ICatalogStore store) =>
{
    if (store.GetById(id) is null) return TypedResults.NotFound();

    var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
    store.Update(replacement);
    
    return TypedResults.Ok(replacement.ToDto());
}).AddEndpointFilter<ValidationFilter<SaveProductRequest>>();



        // 5. DELETE
        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, ICatalogStore store) =>
            store.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound());
    }
}