using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Rahkar.Admin.UI;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
var api = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5080";
builder.Services.AddRahkarAdminUi(api);
await builder.Build().RunAsync();
