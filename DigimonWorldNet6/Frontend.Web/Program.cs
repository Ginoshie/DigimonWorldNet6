using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

WebAssemblyHost host = builder.Build();

await TamerStorage.LoadAsync(host.Services.GetRequiredService<IJSRuntime>());

await host.RunAsync();