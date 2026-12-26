using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TicketSales.Blazor;
using TicketSales.Blazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// HttpClient для запросов к GraphQL-серверу (адрес задаётся в wwwroot/appsettings.json)
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddScoped<GraphQlClient>();
builder.Services.AddScoped<TicketSalesService>();
builder.Services.AddSingleton<TicketSubscriptionService>();

await builder.Build().RunAsync();
