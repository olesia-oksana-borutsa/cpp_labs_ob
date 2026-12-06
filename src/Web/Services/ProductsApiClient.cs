using System.Net;
using System.Text.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class ProductsApiClient(HttpClient http)
{
    // 3!!! (лаб. 13)
    private const string BaseRoute = "api/v1/products";

    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    public async Task<List<ProductModel>> ListAsync(
        string? search = null,
        string sortBy = "sku",
        bool desc = false,
        CancellationToken ct = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(search))
            query.Add($"q={Uri.EscapeDataString(search.Trim())}");
        if (!string.IsNullOrWhiteSpace(sortBy))
            query.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        if (desc)
            query.Add("desc=true");
        // 3!!! (лаб. 13)
        var url = query.Count > 0 ? $"{BaseRoute}?{string.Join("&", query)}" : BaseRoute;
        var json = await http.GetFromJsonAsync<JsonElement>(url, ct);

        if (json.ValueKind == JsonValueKind.Array)
            return json.Deserialize<List<ProductModel>>(JsonOpts) ?? [];

        if (json.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in json.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Array)
                    return prop.Value.Deserialize<List<ProductModel>>(JsonOpts) ?? [];
            }
        }

        return [];
    }

    public async Task<(bool Ok, ProductModel? Item, string? Error)> FindAsync(string id, CancellationToken ct = default)
    {
        try
        {
            // 3!!! (лаб. 13)
            using var response = await http.GetAsync($"{BaseRoute}/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return (false, null, problem?.Detail ?? problem?.Title ?? "Товар не знайдено (404) — можливо, його вже видалили.");
            }

            if (!response.IsSuccessStatusCode)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return (false, null, problem?.Detail ?? problem?.Title ?? $"Сервер повернув помилку {(int)response.StatusCode}.");
            }

            var item = await response.Content.ReadFromJsonAsync<ProductModel>(ct);
            return (true, item, null);
        }
        catch (HttpRequestException)
        {
            return (false, null, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    // 3!!! (лаб. 13)
    public Task<ApiResult> CreateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, BaseRoute, m, ct);

    // 3!!! (лаб. 13)
    public Task<ApiResult> UpdateAsync(ProductModel m, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"{BaseRoute}/{m.Id}", m, ct);

    public async Task<ApiResult> DeleteAsync(string id, CancellationToken ct = default)
    {
        try
        {
            // 3!!! (лаб. 13)
            using var response = await http.DeleteAsync($"{BaseRoute}/{id}", ct);
            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return new ApiResult(false, problem?.Detail ?? problem?.Title ?? "Товар уже видалено (404).");
            }

            var error = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
            return new ApiResult(false, error?.Detail ?? error?.Title ?? $"Помилка видалення: {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(model)
            };
            using var response = await http.SendAsync(request, ct);

            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                var notFoundProblem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return new ApiResult(false, notFoundProblem?.Detail ?? notFoundProblem?.Title ?? "Запис не знайдено (404) — можливо, його вже видалили.");
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var conflict = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return new ApiResult(false, conflict?.Detail ?? conflict?.Title ?? "Конфлікт даних (409): такий артикул вже існує.");
            }

            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                var error = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(ct);
                return new ApiResult(false, error?.Detail ?? error?.Title ?? $"Сервер повернув помилку {(int)response.StatusCode}.");
            }

            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemResponse>(ct);
            return new ApiResult(
                false,
                problem?.Title ?? "Дані не пройшли перевірку.",
                problem?.Errors);
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }
}
