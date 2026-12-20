using System;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Domain.Finance;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance;

public class FinanceLifecycleDoubleEntryTests
{
    [Fact]
    public async Task PostCashDocument_WithCounterparty_CreatesBothDebitAndCreditBalanceEffects()
    {
        var cashRepo = new Mock<ICashDocumentRepository>();
        var cashAcctId = Guid.NewGuid();
        var offsetAcctId = Guid.NewGuid();
        var doc = new CashDocument(
            Guid.NewGuid(), "RCPT-01", CashDocumentType.Receipt,
            cashAcctId, null, offsetAcctId, 500m, "EGP",
            DateTime.UtcNow, Guid.NewGuid(), "Customer receipt");
        doc.Approve();

        cashRepo.Setup(r => r.GetByIdAsync(doc.Id, It.IsAny<CancellationToken>())).ReturnsAsync(doc);
        cashRepo.Setup(r => r.GetAccountAsync(cashAcctId, It.IsAny<CancellationToken>())).ReturnsAsync((Account)null!);

        await new PostCashDocumentHandler(cashRepo.Object).HandleAsync(doc.Id, CancellationToken.None);

        doc.Status.Should().Be(CashDocumentStatus.Posted);
        cashRepo.Verify(r => r.AddBalanceEffectAsync(It.Is<BalanceEffect>(e => e.AccountId == cashAcctId && e.EffectType == "Debit" && e.Amount == 500m), It.IsAny<CancellationToken>()), Times.Once);
        cashRepo.Verify(r => r.AddBalanceEffectAsync(It.Is<BalanceEffect>(e => e.AccountId == offsetAcctId && e.EffectType == "Credit" && e.Amount == 500m), It.IsAny<CancellationToken>()), Times.Once);
        cashRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReverseJournal_WhenPosted_PostsOffsettingBalanceEffects()
    {
        var journalRepo = new Mock<IJournalLifecycleRepository>();
        var debitAcct = Guid.NewGuid();
        var creditAcct = Guid.NewGuid();
        var original = new JournalEntry(
            Guid.NewGuid(), "JRN-01", DateTime.UtcNow, Guid.NewGuid(), "Original entry", null);
        original.AddLine(debitAcct, 300m, 0m, "Cash");
        original.AddLine(creditAcct, 0m, 300m, "Revenue");
        original.Submit();
        original.Approve();
        original.Post();

        journalRepo.Setup(r => r.GetByIdAsync(original.Id, It.IsAny<CancellationToken>())).ReturnsAsync(original);

        var dto = await new ReverseJournalHandler(journalRepo.Object).HandleAsync(original.Id, CancellationToken.None);

        dto.ReferenceNumber.Should().Be("REV-JRN-01");
        dto.TotalDebit.Should().Be(300m);
        dto.TotalCredit.Should().Be(300m);
        journalRepo.Verify(r => r.AddBalanceEffectAsync(It.Is<BalanceEffect>(e => e.AccountId == debitAcct && e.EffectType == "Credit" && e.Amount == 300m), It.IsAny<CancellationToken>()), Times.Once);
        journalRepo.Verify(r => r.AddBalanceEffectAsync(It.Is<BalanceEffect>(e => e.AccountId == creditAcct && e.EffectType == "Debit" && e.Amount == 300m), It.IsAny<CancellationToken>()), Times.Once);
        journalRepo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
