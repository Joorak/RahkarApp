using System.Text.Json;
using Microsoft.JSInterop;

namespace Rahkar.UI.Services;

public sealed class WizardProgress
{
    public int Step { get; set; } = 1;
    public int CreditPhase { get; set; }
    public string? CategoryCode { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? PlanId { get; set; }
}

public class WizardProgressService(IJSRuntime js)
{
    private static readonly JsonSerializerOptions Opts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static string Key(Guid requestId) => $"rahkar.wizard.{requestId:N}";

    public async Task SaveAsync(Guid requestId, WizardProgress progress)
    {
        if (requestId == Guid.Empty) return;
        try
        {
            var json = JsonSerializer.Serialize(progress, Opts);
            await js.InvokeVoidAsync("localStorage.setItem", Key(requestId), json);
        }
        catch { /* ignore SSR / private mode */ }
    }

    public async Task<WizardProgress?> LoadAsync(Guid requestId)
    {
        if (requestId == Guid.Empty) return null;
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", Key(requestId));
            if (string.IsNullOrEmpty(json)) return null;
            return JsonSerializer.Deserialize<WizardProgress>(json, Opts);
        }
        catch { return null; }
    }
}
