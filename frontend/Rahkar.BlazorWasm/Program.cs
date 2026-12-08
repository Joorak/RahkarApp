using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Rahkar.BlazorWasm;
using Rahkar.UI;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBase = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5080";
builder.Services.AddRahkarUi(apiBase);
builder.Services.AddBootstrapBlazor();

await builder.Build().RunAsync();
