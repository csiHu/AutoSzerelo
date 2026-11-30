using System.Net.Http.Json;
using System.Text.Json;
using AutoSzerelo.Contracts.Munkak;
using AutoSzerelo.Contracts.Ugyfelek;

namespace AutoSzerelo.Frontend.Services;

public sealed class AutoSzereloApiClient(HttpClient httpClient)
{
    public Uri BaseAddress => httpClient.BaseAddress!;

    public async Task<IReadOnlyList<UgyfelDto>> GetUgyfelekAsync()
    {
        var response = await httpClient.GetFromJsonAsync<GetUgyfelekResponse>("Ugyfel");
        return response?.Ugyfelek ?? throw new InvalidDataException("Az API nem adott vissza ügyféllistát.");
    }

    public async Task<IReadOnlyList<MunkaDto>> GetUgyfelMunkaiAsync(Guid ugyfelId)
    {
        var response = await httpClient.GetFromJsonAsync<GetMunkakResponse>($"Ugyfel/{ugyfelId}/munkak");
        return response?.Munkak ?? throw new InvalidDataException("Az API nem adott vissza munkalistát az ügyfélhez.");
    }

    public async Task<Guid> AddUgyfelAsync(AddUgyfelRequest request)
    {
        using var response = await httpClient.PostAsJsonAsync("Ugyfel", request);
        await EnsureSuccessOrThrowMessageAsync(response);

        var result = await response.Content.ReadFromJsonAsync<AddUgyfelResponse>();
        return (result ?? throw new InvalidDataException("Az API nem adott vissza választ a létrehozáshoz.")).Id;
    }

    public async Task UpdateUgyfelAsync(Guid id, UpdateUgyfelRequest request)
    {
        using var response = await httpClient.PutAsJsonAsync($"Ugyfel/{id}", request);
        await EnsureSuccessOrThrowMessageAsync(response);
    }

    public async Task DeleteUgyfelAsync(Guid id)
    {
        using var response = await httpClient.DeleteAsync($"Ugyfel/{id}");
        await EnsureSuccessOrThrowMessageAsync(response);
    }

    public async Task<IReadOnlyList<MunkaDto>> GetMunkakAsync()
    {
        var response = await httpClient.GetFromJsonAsync<GetMunkakResponse>("Munka");
        return response?.Munkak ?? throw new InvalidDataException("Az API nem adott vissza munkalistát.");
    }

    public async Task<Guid> AddMunkaAsync(AddMunkaRequest request)
    {
        using var response = await httpClient.PostAsJsonAsync("Munka", request);
        await EnsureSuccessOrThrowMessageAsync(response);

        var result = await response.Content.ReadFromJsonAsync<AddMunkaResponse>();
        return (result ?? throw new InvalidDataException("Az API nem adott vissza választ a létrehozáshoz.")).Id;
    }

    public async Task UpdateMunkaAsync(Guid id, UpdateMunkaRequest request)
    {
        using var response = await httpClient.PutAsJsonAsync($"Munka/{id}", request);
        await EnsureSuccessOrThrowMessageAsync(response);
    }

    public async Task DeleteMunkaAsync(Guid id)
    {
        using var response = await httpClient.DeleteAsync($"Munka/{id}");
        await EnsureSuccessOrThrowMessageAsync(response);
    }

    private static async Task EnsureSuccessOrThrowMessageAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var rawBody = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                {
                    throw new HttpRequestException(detail.GetString());
                }

                if (doc.RootElement.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    throw new HttpRequestException(title.GetString());
                }
            }
            catch (JsonException)
            {
                // Nem JSON formátumú hiba esetén marad az alap státuszkódos kivétel.
            }
        }

        response.EnsureSuccessStatusCode();
    }
}