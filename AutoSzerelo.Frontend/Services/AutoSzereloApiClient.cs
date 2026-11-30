using System.Net.Http.Json;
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

    public async Task<Guid> AddUgyfelAsync(AddUgyfelRequest request)
    {
        using var response = await httpClient.PostAsJsonAsync("Ugyfel", request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AddUgyfelResponse>();
        return (result ?? throw new InvalidDataException("Az API nem adott vissza választ a létrehozáshoz.")).Id;
    }

    public async Task UpdateUgyfelAsync(Guid id, UpdateUgyfelRequest request)
    {
        using var response = await httpClient.PutAsJsonAsync($"Ugyfel/{id}", request);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteUgyfelAsync(Guid id)
    {
        using var response = await httpClient.DeleteAsync($"Ugyfel/{id}");
        response.EnsureSuccessStatusCode();
    }
}