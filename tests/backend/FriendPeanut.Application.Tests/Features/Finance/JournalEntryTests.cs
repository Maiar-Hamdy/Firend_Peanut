using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance;

public class JournalEntryTests
{
    [Fact]
    public void ValidateBalanced_WhenDebitsEqualCredits_DoesNotThrow()
    {
        var journal = new JournalEntry(Guid.NewGuid(), "J-001", DateTime.UtcNow, Guid.NewGuid(), "Test");
        journal.AddLine(Guid.NewGuid(), 100m, 0m);
        journal.AddLine(Guid.NewGuid(), 0m, 100m);
        var act = () => journal.ValidateBalanced();
        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateBalanced_WhenUnbalanced_ThrowsDomainException()
    {
        var journal = new JournalEntry(Guid.NewGuid(), "J-002", DateTime.UtcNow, Guid.NewGuid(), "Unbalanced");
        journal.AddLine(Guid.NewGuid(), 100m, 0m);
        journal.AddLine(Guid.NewGuid(), 0m, 50m);
        var act = () => journal.ValidateBalanced();
        act.Should().Throw<DomainException>().WithMessage("*unbalanced*");
    }

    [Fact]
    public void AddLine_WhenBothDebitAndCreditSet_ThrowsDomainException()
    {
        var journal = new JournalEntry(Guid.NewGuid(), "J-003", DateTime.UtcNow, Guid.NewGuid(), "Invalid");
        var act = () => journal.AddLine(Guid.NewGuid(), 100m, 100m);
        act.Should().Throw<DomainException>().WithMessage("*cannot have both*");
    }
}
