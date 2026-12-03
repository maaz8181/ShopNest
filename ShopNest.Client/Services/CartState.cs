using System.Net.Http.Json;
using ShopNest.Client.Models;

namespace ShopNest.Client.Services;

public class CartState
{
    private readonly HttpClient _http;
    public int Count { get; private set; }

    public CartState(HttpClient http)
    {
        _http = http;
    }

    public event Action? OnChange;

    public async Task Refresh()
    {
        var response = await _http.GetAsync("api/cart");

        if (response.IsSuccessStatusCode)
        {
            var items = await response.Content.ReadFromJsonAsync<List<CartItemDto>>() ?? new();
            Count = items.Sum(i => i.Quantity);
        }
        else
        {
            Count = 0;
        }

        OnChange?.Invoke();
    }

    public void Clear()
    {
        Count = 0;
        OnChange?.Invoke();
    }
}