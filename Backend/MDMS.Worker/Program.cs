using MDMS.Application;
using MDMS.Infrastructure;
using MDMS.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<MeterCommandWorker>();

var host = builder.Build();
await host.RunAsync();
