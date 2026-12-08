namespace Rahkar.Application.Interfaces;

public interface IAuthService
{
    /// <summary>
    /// ارسال کد OTP به شماره موبایل
    /// </summary>
    Task<(bool Success, string Message)> SendOtpAsync(string mobileNumber, CancellationToken ct = default);

    /// <summary>
    /// تأیید OTP و ورود
    /// </summary>
    Task<(bool Success, string? Token, string Message)> VerifyOtpAsync(string mobileNumber, string otpCode, bool rememberMe = false, CancellationToken ct = default);

    /// <summary>
    /// ورود با موبایل و رمز عبور
    /// </summary>
    Task<(bool Success, string? Token, string Message)> LoginWithPasswordAsync(string mobileNumber, string password, bool rememberMe = false, CancellationToken ct = default);

    /// <summary>
    /// تغییر رمز عبور
    /// </summary>
    Task<(bool Success, string Message)> ChangePasswordAsync(Guid personId, string oldPassword, string newPassword, CancellationToken ct = default);

    /// <summary>
    /// خروج
    /// </summary>
    Task LogoutAsync(CancellationToken ct = default);
}
