namespace Rahkar.UI.Services;

/// <summary>
/// وضعیت احراز هویت کلاینت. نشست در localStorage نگه‌داری می‌شود تا با باز شدن زبانه/بستن مرورگر
/// (تا زمان انقضا یا خروج صریح) حفظ شود.
/// </summary>
public class AuthState
{
    public const string StorageKey = "rahkar_auth_v1";
    /// <summary>نشست عادی — ۷ روز (بین زبانه‌ها و مراجعات کوتاه‌مدت).</summary>
    public static readonly TimeSpan SessionDuration = TimeSpan.FromDays(7);
    /// <summary>با «مرا به خاطر بسپار» — ۳۰ روز.</summary>
    public static readonly TimeSpan RememberDuration = TimeSpan.FromDays(30);

    public string? Token { get; private set; }
    public string? DisplayName { get; private set; }
    public string? Mobile { get; private set; }
    public Guid? PersonId { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    /// <summary>پس از خواندن/پاک‌سازی localStorage در اولین رندر true می‌شود.</summary>
    public bool IsHydrated { get; private set; }
    public bool IsAuthenticated =>
        IsHydrated && !string.IsNullOrEmpty(Token) && (ExpiresAt is null || ExpiresAt > DateTimeOffset.UtcNow);

    public event Action? Changed;

    public void MarkHydrated()
    {
        if (IsHydrated) return;
        IsHydrated = true;
        Changed?.Invoke();
    }

    public void SetSession(string token, string? mobile = null, string? displayName = null, Guid? personId = null, bool remember = false)
    {
        Token = token;
        Mobile = mobile;
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? mobile : displayName;
        PersonId = personId ?? TryParsePersonId(token);
        ExpiresAt = DateTimeOffset.UtcNow.Add(remember ? RememberDuration : SessionDuration);
        IsHydrated = true;
        Changed?.Invoke();
    }

    public void Restore(string token, string? mobile, string? displayName, Guid? personId, DateTimeOffset expiresAt)
    {
        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            Clear(invoke: false);
            IsHydrated = true;
            Changed?.Invoke();
            return;
        }
        Token = token;
        Mobile = mobile;
        DisplayName = displayName ?? mobile;
        PersonId = personId ?? TryParsePersonId(token);
        ExpiresAt = expiresAt;
        IsHydrated = true;
        Changed?.Invoke();
    }

    public void UpdateDisplayName(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
            DisplayName = name;
        Changed?.Invoke();
    }

    public void Clear(bool invoke = true)
    {
        Token = null;
        DisplayName = null;
        Mobile = null;
        PersonId = null;
        ExpiresAt = null;
        if (invoke) Changed?.Invoke();
    }

    private static Guid? TryParsePersonId(string jwt)
    {
        try
        {
            var parts = jwt.Split('.');
            if (parts.Length < 2) return null;
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            switch (payload.Length % 4) { case 2: payload += "=="; break; case 3: payload += "="; break; }
            var json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("sub", out var sub) && Guid.TryParse(sub.GetString(), out var id))
                return id;
            if (doc.RootElement.TryGetProperty("personId", out var pid) && Guid.TryParse(pid.GetString(), out var id2))
                return id2;
        }
        catch { }
        return null;
    }

    public sealed class StoredSession
    {
        public string? Token { get; set; }
        public string? Mobile { get; set; }
        public string? DisplayName { get; set; }
        public Guid? PersonId { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
    }
}
