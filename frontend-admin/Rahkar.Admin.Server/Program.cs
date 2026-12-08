using Rahkar.Admin.UI;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
var api = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5080";
builder.Services.AddRahkarAdminUi(api);
var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");
app.Run();
