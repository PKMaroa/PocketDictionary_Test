using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using PocketCards;
using PocketCards.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<UiText>();
builder.Services.AddScoped<CardCatalogs>();
// 덱 빌드처럼 Pocket 카드만 쓰는 곳은 CardCatalog를 바로 받습니다.
builder.Services.AddScoped(sp => sp.GetRequiredService<CardCatalogs>().Pocket);
builder.Services.AddScoped<CardImages>();
builder.Services.AddScoped<CardTexts>();
builder.Services.AddScoped<SiteLanguage>();
builder.Services.AddCascadingValue(sp => sp.GetRequiredService<SiteLanguage>().Source);
builder.Services.AddScoped<SiteEffects>();
builder.Services.AddCascadingValue(sp => sp.GetRequiredService<SiteEffects>().Source);
builder.Services.AddScoped<IDeckStorage, LocalDeckStorage>();

var host = builder.Build();
// 첫 화면부터 고른 언어와 효과 설정으로 보이도록 먼저 준비합니다.
await host.Services.GetRequiredService<SiteLanguage>().InitializeAsync();
await host.Services.GetRequiredService<SiteEffects>().InitializeAsync();
await host.RunAsync();
