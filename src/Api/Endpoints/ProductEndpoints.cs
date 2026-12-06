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
        // 3!!! (лаб. 13)
        var group = app.MapGroup("/api/v1/products").WithTags("Products");

        // 1. GET (з пагінацією, пошуком search/q та сортуванням sortBy/desc)
        group.MapGet("/", (
            ICatalogStore store,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null,
            [FromQuery] string? q = null,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool desc = false) =>
        {
            var query = store.List().AsEnumerable();

            var term = !string.IsNullOrWhiteSpace(q) ? q : search;
            if (!string.IsNullOrWhiteSpace(term))
            {
                var trimmed = term.Trim();
                query = query.Where(p =>
                    p.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(trimmed, StringComparison.OrdinalIgnoreCase));
            }

            query = (sortBy?.ToLowerInvariant()) switch
            {
                "name" => desc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
                "quantity" => desc ? query.OrderByDescending(p => p.Quantity) : query.OrderBy(p => p.Quantity),
                _ => desc ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku)
            };

            var total = query.Count();
            var items = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => p.ToDto())
                .ToList();

            return TypedResults.Ok(new { items, total });
        });

        // 2. GET за ID
        group.MapGet("/{id}", Results<Ok<ProductDto>, ProblemHttpResult> (string id, ICatalogStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToDto())
                : TypedResults.Problem(statusCode: 404, title: "Item not found", detail: $"Id {id}"));

        // 3. POST (Створення)
        group.MapPost("/", Results<Created<ProductDto>, ValidationProblem> (SaveProductRequest request, ICatalogStore store) =>
        {
            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);

            store.Add(created);
            // 3!!! (лаб. 13)
            return TypedResults.Created($"/api/v1/products/{created.Id}", created.ToDto());
        }).AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // 4. PUT (Оновлення)
        group.MapPut("/{id}", Results<Ok<ProductDto>, ProblemHttpResult, ValidationProblem> (string id, SaveProductRequest request, ICatalogStore store) =>
        {
            if (store.GetById(id) is null)
            {
                return TypedResults.Problem(statusCode: 404, title: "Item not found", detail: $"Id {id}");
            }

            var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
            store.Update(replacement);

            return TypedResults.Ok(replacement.ToDto());
        }).AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // 5. DELETE
        group.MapDelete("/{id}", Results<NoContent, ProblemHttpResult> (string id, ICatalogStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.Problem(statusCode: 404, title: "Item not found", detail: $"Id {id}"));
    }
}
