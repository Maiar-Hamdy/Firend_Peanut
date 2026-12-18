using FriendPeanut.Application.Features.Ai.Tools;
using Microsoft.AspNetCore.Http;
using FriendPeanut.Application.Features.Finance.Accounts;
using FriendPeanut.Application.Features.Finance.Capital;
using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Application.Features.Finance.Expenses;
using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Application.Features.Finance.OpeningBalances;
using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Infrastructure.Ai;
using FriendPeanut.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FriendPeanut.Infrastructure;

public static class FinanceServiceRegistration
{
    public static IServiceCollection AddFinanceServices(this IServiceCollection services)
    {
        // Repositories
        services.AddScoped<IPartyRepository, PartyRepository>();
        services.AddScoped<ICashDocumentRepository, CashDocumentRepository>();
        services.AddScoped<ICashDocumentSettlementRepository, CashDocumentRepository>();
        services.AddScoped<IJournalRepository, JournalRepository>();
        services.AddScoped<IJournalLifecycleRepository, JournalRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IPeriodRepository, AccountingPeriodRepository>();
        services.AddScoped<IOpeningBalanceRepository, OpeningBalanceRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ICapitalMovementRepository, CapitalMovementRepository>();
        services.AddScoped<ITradeDocumentRepository, TradeDocumentRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();

        // Party handlers
        services.AddScoped<CreatePartyHandler>();

        // Cash Document handlers
        services.AddScoped<CreateCashDocumentHandler>();
        services.AddScoped<ApproveCashDocumentHandler>();
        services.AddScoped<PostCashDocumentHandler>();
        services.AddScoped<CancelCashDocumentHandler>();

        // Journal handlers
        services.AddScoped<CreateJournalHandler>();
        services.AddScoped<ApproveJournalHandler>();
        services.AddScoped<PostJournalHandler>();
        services.AddScoped<ReverseJournalHandler>();

        // Account/Period handlers
        services.AddScoped<CreateAccountHandler>();
        services.AddScoped<ClosePeriodHandler>();

        // Opening Balance handlers
        services.AddScoped<ReviewOpeningBalanceHandler>();
        services.AddScoped<ApproveOpeningBalanceHandler>();
        services.AddScoped<PostOpeningBalanceHandler>();

        // Expense handlers
        services.AddScoped<RecordExpenseHandler>();

        // Capital handlers
        services.AddScoped<RecordCapitalMovementHandler>();

        // Trade handlers
        services.AddScoped<CreateTradeDocumentHandler>();
        services.AddScoped<PostTradeDocumentHandler>();
        services.AddScoped<AllocateSettlementHandler>();

        // AI Gateway stub
        services.AddSingleton<IAiModelGateway, StubAiModelGateway>();

                services.AddScoped<AddTradeLineHandler>();
        services.AddScoped<ApproveTradeDocumentHandler>();
        services.AddScoped<ProcessTradeReturnHandler>();
        services.AddScoped<IStockRequestPort, StubStockRequestPort>();
                services.AddScoped<IAiTool, GetPartySummaryTool>();
        services.AddScoped<IPartySummaryPort, StubPartySummaryPort>();
        return services;
    }
}



