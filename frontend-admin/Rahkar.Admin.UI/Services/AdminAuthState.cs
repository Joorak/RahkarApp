namespace Rahkar.Admin.UI.Services;

public class AdminAuthState
{
    public string? Token { get; private set; }
    public string? Mobile { get; private set; }
    public string? DisplayName { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(Token);
    public event Action? Changed;

    public void SetSession(string token, string mobile, string? name = null)
    {
        Token = token;
        Mobile = mobile;
        DisplayName = name ?? mobile;
        Changed?.Invoke();
    }

    public void Clear()
    {
        Token = null;
        Mobile = null;
        DisplayName = null;
        Changed?.Invoke();
    }
}
