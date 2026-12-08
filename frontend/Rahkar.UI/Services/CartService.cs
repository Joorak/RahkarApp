using System.Text.Json;
using Microsoft.JSInterop;

namespace Rahkar.UI.Services;

/// <summary>
/// سبد خرید کلاینتی با ماندگاری در localStorage (بدون نیاز به لاگین).
/// </summary>
public class CartService
{
    private const string StorageKey = "rahkar.cart.v1";
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly List<(ProductItem Product, int Qty)> _items = new();
    private readonly IJSRuntime _js;
    private bool _loaded;

    public CartService(IJSRuntime js) => _js = js;

    public event Action? Changed;
    public IReadOnlyList<(ProductItem Product, int Qty)> Items => _items;
    public int Count => _items.Sum(x => x.Qty);
    public long TotalToman => _items.Sum(x => x.Product.FinalPriceToman * x.Qty);

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (string.IsNullOrWhiteSpace(json)) return;
            var rows = JsonSerializer.Deserialize<List<CartRow>>(json, JsonOpts);
            if (rows is null) return;
            _items.Clear();
            foreach (var r in rows)
            {
                var p = new ProductItem(
                    r.Id, r.CategoryCode, r.Title, r.ModelYear, r.Color, r.PriceToman,
                    r.ImageUrls ?? Array.Empty<string>(), r.ExternalUrl, r.Brand,
                    r.IsAmazing, r.IsForYou, r.IsClearance, r.DiscountPercent);
                _items.Add((p, Math.Max(1, r.Qty)));
            }
            Changed?.Invoke();
        }
        catch { /* SSR / private mode */ }
    }

    public void Add(ProductItem p)
    {
        var i = _items.FindIndex(x => x.Product.Id == p.Id);
        if (i >= 0) _items[i] = (p, _items[i].Qty + 1);
        else _items.Add((p, 1));
        Changed?.Invoke();
        _ = PersistAsync();
    }

    public void Clear()
    {
        _items.Clear();
        Changed?.Invoke();
        _ = PersistAsync();
    }

    private async Task PersistAsync()
    {
        try
        {
            var rows = _items.Select(x => new CartRow(
                x.Product.Id, x.Product.CategoryCode, x.Product.Title, x.Product.ModelYear,
                x.Product.Color, x.Product.PriceToman, x.Product.ImageUrls, x.Product.ExternalUrl,
                x.Product.Brand, x.Product.IsAmazing, x.Product.IsForYou, x.Product.IsClearance,
                x.Product.DiscountPercent, x.Qty)).ToList();
            var json = JsonSerializer.Serialize(rows, JsonOpts);
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch { }
    }

    private sealed record CartRow(
        Guid Id, string CategoryCode, string Title, string? ModelYear, string? Color,
        long PriceToman, string[]? ImageUrls, string? ExternalUrl, string? Brand,
        bool IsAmazing, bool IsForYou, bool IsClearance, int DiscountPercent, int Qty);
}
