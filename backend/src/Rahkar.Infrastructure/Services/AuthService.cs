using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Rahkar.Application.Interfaces;
using Rahkar.Domain.Entities;
using Rahkar.Domain.Enums;
using Rahkar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Rahkar.Infrastructure.Services;

/// <summary>
/// احراز هویت OTP. ثبت‌نام و ورود یکپارچه است:
/// هر شماره موبایل معتبر می‌تواند OTP بگیرد؛ در verify اگر Person نباشد ساخته می‌شود.
/// کاربر Seed (09123456789) فقط داده نمونه است، نه محدودیت ورود.
/// </summary>
public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _db;
    private readonly ITokenService _tokenService;
    private static readonly ConcurrentDictionary<string, (string Code, DateTime Expires)> _otpStore = new();
    private static readonly ConcurrentDictionary<string, string> _passwordStore = new();

    public AuthService(ApplicationDbContext db, ITokenService tokenService)
    {
        _db = db;
        _tokenService = tokenService;
    }

    public Task<(bool Success, string Message)> SendOtpAsync(string mobileNumber, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber) || mobileNumber.Length < 10)
            return Task.FromResult((false, "شماره موبایل نامعتبر است"));

        var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        _otpStore[mobileNumber] = (code, DateTime.UtcNow.AddMinutes(5));
        Console.WriteLine($"[OTP] {mobileNumber} => {code}");
        return Task.FromResult((true, "کد تأیید ارسال شد"));
    }

    public async Task<(bool Success, string? Token, string Message)> VerifyOtpAsync(
        string mobileNumber, string otpCode, bool rememberMe = false, CancellationToken ct = default)
    {
        if (!_otpStore.TryGetValue(mobileNumber, out var entry) || entry.Expires < DateTime.UtcNow)
            return (false, null, "کد منقضی شده یا نامعتبر است");

        if (entry.Code != otpCode)
            return (false, null, "کد تأیید اشتباه است");

        _otpStore.TryRemove(mobileNumber, out _);

        var person = await _db.Persons.FirstOrDefaultAsync(p => p.MobileNumber == mobileNumber, ct);
        if (person is null)
        {
            person = new Person
            {
                MobileNumber = mobileNumber,
                FirstName = "کاربر",
                NationalId = "",
                Roles = PersonRole.Customer,
                Type = PersonType.Natural
            };
            _db.Persons.Add(person);
            await _db.SaveChangesAsync(ct);
        }

        var token = _tokenService.GenerateToken(person, rememberMe);
        return (true, token, "ورود موفق");
    }

    public async Task<(bool Success, string? Token, string Message)> LoginWithPasswordAsync(
        string mobileNumber, string password, bool rememberMe = false, CancellationToken ct = default)
    {
        var person = await _db.Persons.FirstOrDefaultAsync(p => p.MobileNumber == mobileNumber, ct);
        if (person is null)
            return (false, null, "کاربری با این شماره یافت نشد");

        if (!_passwordStore.TryGetValue(mobileNumber, out var hash) || hash != HashPassword(password))
            return (false, null, "رمز عبور اشتباه است");

        var token = _tokenService.GenerateToken(person, rememberMe);
        return (true, token, "ورود موفق");
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(
        Guid personId, string oldPassword, string newPassword, CancellationToken ct = default)
    {
        var person = await _db.Persons.FirstOrDefaultAsync(p => p.Id == personId, ct);
        if (person is null)
            return (false, "کاربر یافت نشد");

        if (_passwordStore.TryGetValue(person.MobileNumber, out var currentHash) &&
            currentHash != HashPassword(oldPassword))
            return (false, "رمز عبور فعلی اشتباه است");

        _passwordStore[person.MobileNumber] = HashPassword(newPassword);
        return (true, "رمز عبور با موفقیت تغییر کرد");
    }

    public Task LogoutAsync(CancellationToken ct = default) => Task.CompletedTask;

    private static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password + "RahkarSalt"));
        return Convert.ToHexString(bytes);
    }
}
