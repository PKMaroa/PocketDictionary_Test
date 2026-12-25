using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PocketCards;
using PocketCards.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<CardCatalog>();
builder.Services.AddScoped<CardImages>();
builder.Services.AddScoped<CardTexts>();
builder.Services.AddScoped<IDeckStorage, LocalDeckStorage>();

await builder.Build().RunAsync();
