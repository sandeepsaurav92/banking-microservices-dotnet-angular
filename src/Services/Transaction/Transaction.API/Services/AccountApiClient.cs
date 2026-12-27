using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Common;

namespace Transaction.API.Services;

public record BeneficiarySnapshot(Guid Id, Guid OwnerUserId, string Name,
    Guid DestinationAccountId);
public record AccountSnapshot(Guid Id, Guid OwnerUserId, decimal Balance, string Status);

/// <summary>
/// Typed HttpClient for the Account service. Resilience (Polly retry with
/// exponential backoff + jitter, circuit breaker, timeout) is configured in
/// Program.cs, so transient network faults do not fail money movements.
/// The correlation id is forwarded so logs join up across services.
/// </summary>
public sealed class AccountApiClient(HttpClient http, IHttpContextAccessor accessor)
{
    private HttpRequestMessage NewRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        var correlationId = accessor.HttpContext?.Items["X-Correlation-ID"]?.ToString();
        if (!string.IsNullOrWhiteSpace(correlationId))
            request.Headers.Add("X-Correlation-ID", correlationId);
        return request;
    }

    public async Task<AccountSnapshot> GetAccountAsync(Guid accountId, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Get, $"api/internal/accounts/{accountId}");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new NotFoundException("Account");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountSnapshot>(ct))!;
    }

    public async Task<BeneficiarySnapshot> GetBeneficiaryAsync(
        Guid beneficiaryId, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Get,
            $"api/internal/accounts/beneficiaries/{beneficiaryId}");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new NotFoundException("Beneficiary");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BeneficiarySnapshot>(ct))!;
    }

    public async Task<AccountSnapshot> AdjustBalanceAsync(
        Guid accountId, decimal amount, CancellationToken ct)
    {
        using var request = NewRequest(HttpMethod.Post,
            $"api/internal/accounts/{accountId}/adjust-balance");
        request.Content = JsonContent.Create(new { Amount = amount, AllowOverdraft = false });
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest)
            throw new BadRequestException("Insufficient balance or account not active.");
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new NotFoundException("Account");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountSnapshot>(ct))!;
    }
}
