using FriendPeanut.Application.Services;
using System;
using FriendPeanut.Application.Contracts.Platform;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Application.Ports.Inventory;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Infrastructure.Ai;
using FriendPeanut.Infrastructure.Idempotency;
using FriendPeanut.Infrastructure.Identity;
using FriendPeanut.Infrastructure.Inventory.Services;
using FriendPeanut.Infrastructure.Reporting;
using FriendPeanut.Application.Contracts.Finance;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Infrastructure.Common;
using FriendPeanut.Infrastructure.Finance;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FriendPeanut.Infrastructure;

public static class ServiceRegistrationExtensions
{
    public static IServiceCollection AddCompleteBackendServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddScoped<IStockRequestPort, RealStockRequestPort>();
        services.AddScoped<IFinanceParticipant, FinanceParticipant>();
        services.AddScoped<ITransactionManager, EfTransactionManager>();
        services.AddScoped<IAtomicPostingKernel, AtomicPostingKernel>();
        services.AddSingleton<ITotpService, Rfc6238TotpService>();
        services.AddSingleton<IPdfReportExportGenerator, PdfReportExportGenerator>();
        services.AddSingleton<IExcelReportExportGenerator, ExcelReportExportGenerator>();
        
        services.AddHttpClient<IAiModelGateway, OllamaChatClient>(client => 
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        });

        return services;
    }

    public static IApplicationBuilder UseIdempotency(this IApplicationBuilder app)
    {
        return app.UseMiddleware<IdempotencyMiddleware>();
    }
}




