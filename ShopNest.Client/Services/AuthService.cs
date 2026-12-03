using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using ShopNest.Client.Models;

namespace ShopNest.Client.Services;

public class AuthService
{
    private const string TokenKey = "authToken";
    private readonly HttpClient _http;
    private readonly IJSRuntime _js;

    public AuthService(HttpClient httpClient, IJSRuntime js)
    {
        _http = httpClient;
        _js = js;
    }

    // Method for login and saves the returned JWT token to localStorage.
    public async Task<string?> Login(LoginDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", dto);

        if (!response.IsSuccessStatusCode)
            return "Invalid email or password.";

        // Read JWT response || ReadFromJsonAsync<LoginResponse>() converts this JSON into C# object.
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (result is null || string.IsNullOrEmpty(result.Token))
            return "Login failed. Please try again.";

        await _js.InvokeVoidAsync("localStorage.setItem", TokenKey, result.Token);
        
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);

        return null;
    }

    // Method for register new users details .
    public async Task<string?> Register(RegisterDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register", dto);
        if (response.IsSuccessStatusCode)
            return null;

        var text = await response.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(text) ? "Registration failed." : text.Trim('"');
    }

    // Removes the token from localStorage and clears the auth header.
    public async Task Logout()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        _http.DefaultRequestHeaders.Authorization = null;
    }

    // Retrieves token
    public async Task<string?> GetToken()
    {
        return await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
    }

    // Restores the saved token on startup and attaches it to the HTTP client.
    public async Task Initialize()
    {
        var token = await GetToken();

        if (!string.IsNullOrWhiteSpace(token))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }
}