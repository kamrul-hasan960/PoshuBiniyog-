using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Net;
using System.Net.Http.Json;

namespace PoshuBiniyog.Web.Services;

public sealed class ApiService
{
    private readonly IHttpClientFactory _factory;
    private readonly AuthenticationStateProvider _auth;
    private readonly NavigationManager _navigation;

    public ApiService(
        IHttpClientFactory factory,
        AuthenticationStateProvider auth,
        NavigationManager navigation)
    {
        _factory = factory;
        _auth = auth;
        _navigation = navigation;
    }

    public async Task<HttpClient> CreateAsync()
    {
        var client = _factory.CreateClient("PoshuBiniyogAPI");

        var authState =
            await _auth.GetAuthenticationStateAsync();

        var ticket = authState.User
            .FindFirst("api_ticket")?.Value;

        if (!string.IsNullOrWhiteSpace(ticket))
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                "Cookie",
                "PoshuBiniyogAuth=" + ticket
            );
        }

        return client;
    }

    private async Task<T?> SendAsync<T>(
        HttpMethod method,
        string url,
        object? data = null)
    {
        using var client = await CreateAsync();

        using var request = new HttpRequestMessage(method, url);

        if (data != null)
            request.Content = JsonContent.Create(data);

        using var response = await client.SendAsync(request);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _navigation.NavigateTo(
                "/login?status=expired",
                true
            );

            return default;
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new UnauthorizedAccessException(
                "You do not have permission."
            );

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ErrorAsync(response)
            );

        if (response.StatusCode == HttpStatusCode.NoContent ||
            response.Content.Headers.ContentLength == 0)
            return default;

        return await response.Content.ReadFromJsonAsync<T>();
    }

    // GET LIST
    public Task<List<T>?> GetAsync<T>(string url)
    {
        return SendAsync<List<T>>(HttpMethod.Get, url);
    }

    // GET SINGLE
    public Task<T?> GetSingleAsync<T>(string url)
    {
        return SendAsync<T>(HttpMethod.Get, url);
    }

    // POST
    public Task<T?> PostAsync<T>(string url, T data)
    {
        return SendAsync<T>(HttpMethod.Post, url, data);
    }

    // POST WITH DIFFERENT REQUEST/RESPONSE TYPES
    public Task<TResponse?> PostAsync<TRequest, TResponse>(
        string url,
        TRequest data)
    {
        return SendAsync<TResponse>(
            HttpMethod.Post,
            url,
            data
        );
    }

    // PUT
    public Task<T?> PutAsync<T>(string url, object data)
    {
        return SendAsync<T>(HttpMethod.Put, url, data);
    }

    // DELETE
    public Task<T?> DeleteAsync<T>(string url)
    {
        return SendAsync<T>(HttpMethod.Delete, url);
    }

    // DELETE WITHOUT RESPONSE BODY
    public async Task DeleteAsync(string url)
    {
        using var client = await CreateAsync();

        using var response = await client.DeleteAsync(url);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _navigation.NavigateTo(
                "/login?status=expired",
                true
            );

            return;
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
            throw new UnauthorizedAccessException(
                "You do not have permission."
            );

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ErrorAsync(response)
            );
    }

    // POST RESPONSE
    public async Task<HttpResponseMessage> PostResponseAsync<T>(
        string url,
        T data)
    {
        using var client = await CreateAsync();

        // PostAsJsonAsync uses ResponseContentRead by default, so the
        // response body is buffered before the client is disposed.
        return await client.PostAsJsonAsync(url, data);
    }

    // ERROR MESSAGE
    public static async Task<string> ErrorAsync(
        HttpResponseMessage response)
    {
        var message = await response.Content.ReadAsStringAsync();

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return "Session expired. Please login again.";

        if (response.StatusCode == HttpStatusCode.Forbidden)
            return "You do not have permission.";

        if (!string.IsNullOrWhiteSpace(message))
            return message;

        return "Unable to complete request. Please try again.";
    }
}