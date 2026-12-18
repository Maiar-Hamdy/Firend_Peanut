using FriendPeanut.Application.Features.Reports;
using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FriendPeanut.Infrastructure;

public static class FinanceServiceRegistration
{
    public static IServiceCollection AddFinanceServices(this IServiceCollection services)
    {
        services.AddScoped<IPartyRepository, PartyRepository>();
        services.AddScoped<IJournalRepository, JournalRepository>();
        services.AddScoped<ICashDocumentRepository, CashDocumentRepository>();
        services.AddScoped<CreatePartyHandler>();
        services.AddScoped<CreateJournalHandler>();
        services.AddScoped<CreateCashDocumentHandler>();
                services.AddScoped<ITradeDocumentRepository, TradeDocumentRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<CreateTradeDocumentHandler>();
        services.AddScoped<AllocateSettlementHandler>();
                // Sprint 4 Additions
        services.AddScoped<IExportJobRepository, ExportJobRepository>();
        services.AddScoped<IAiConversationRepository, AiConversationRepository>();
        services.AddScoped<RequestExportHandler>();
        services.AddScoped<StartAiConversationHandler>();
        return services;
    }
}



