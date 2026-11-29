using System.Text.Json;
using Core.Dto;

namespace Core.Import;

[Obsolete("Замінено актуальною реалізацією у пізніших лабораторних роботах. Лишається для зворотної сумісності.")]
public static class ProductJsonImporter
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static ImportResult<object> Load(string path)
    {
        if (!File.Exists(path))
        {
            return new ImportResult<object>([], [$"Файл не знайдено: {path}"]);
        }

        try
        {
            string json = File.ReadAllText(path);
            var products = JsonSerializer.Deserialize<List<ProductDto>>(json, ReadOptions);

            if (products == null)
            {
                return new ImportResult<object>([], ["JSON файл порожній або має невірну структуру"]);
            }

            var items = new List<object>();
            var errors = new List<string>();

            for (int i = 0; i < products.Count; i++)
            {
                var p = products[i];
                int itemNumber = i + 1;

                if (string.IsNullOrWhiteSpace(p.Sku) || string.IsNullOrWhiteSpace(p.Name))
                {
                    errors.Add($"об'єкт {itemNumber} (ID: {p.Id ?? "не вказано"}): SKU або назва товару порожні");
                }
                else if (p.Quantity < 0)
                {
                    errors.Add($"об'єкт {itemNumber} (ID: {p.Id}): кількість не може бути від'ємною");
                }
                else
                {
                    items.Add(p);
                }
            }

            return new ImportResult<object>(items, errors);
        }
        catch (JsonException jex)
        {
            return new ImportResult<object>([], [$"Помилка синтаксису JSON: {jex.Message}"]);
        }
        catch (Exception ex)
        {
            return new ImportResult<object>([], [$"Помилка читання JSON файлу: {ex.Message}"]);
        }
    }
}
