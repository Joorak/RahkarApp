namespace Rahkar.Admin.UI.Services;

/// <summary>پارامترهای قابل پیکربندی پنل ادمین (از appsettings / localStorage)</summary>
public class AdminSettings
{
    public string ApiBaseUrl { get; set; } = "http://localhost:5080";
    public int OtpResendSeconds { get; set; } = 120;
    public int ReservationHoldDays { get; set; } = 3;
    public string DefaultCurrency { get; set; } = "IRR";
    public string DisplayUnit { get; set; } = "Toman"; // Toman | Rial
    public int PageSize { get; set; } = 20;
    public bool EnableExcelImport { get; set; } = true;
}
