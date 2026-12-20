using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using FluentAssertions;
using System;
using System.Collections.Generic;
using Xunit;

namespace FriendPeanut.Application.Tests.Features.Finance.Journals;

public class JournalLifecycleTests
{
    [Fact]
    public void JournalEntry_ValidateBalanced_WhenDebitsEqualCredits_ShouldPass()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-001",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test journal");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit line");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit line");

        // Act & Assert
        var act = () => journal.ValidateBalanced();
        act.Should().NotThrow();
    }

    [Fact]
    public void JournalEntry_ValidateBalanced_WhenUnbalanced_ShouldThrow()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-002",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Unbalanced journal");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit line");
        journal.AddLine(Guid.NewGuid(), 0m, 50m, "Credit line");

        // Act & Assert
        var act = () => journal.ValidateBalanced();
        act.Should().Throw<DomainException>()
            .WithMessage("*unbalanced*");
    }

    [Fact]
    public void JournalEntry_AddLine_WhenBothDebitAndCredit_ShouldThrow()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-003",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Invalid line");

        // Act & Assert
        var act = () => journal.AddLine(Guid.NewGuid(), 100m, 50m, "Both debit and credit");
        act.Should().Throw<DomainException>()
            .WithMessage("*cannot have both*");
    }

    [Fact]
    public void JournalEntry_AddLine_WhenZeroDebitAndCredit_ShouldThrow()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-004",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Zero line");

        // Act & Assert
        var act = () => journal.AddLine(Guid.NewGuid(), 0m, 0m, "Zero debit and credit");
        act.Should().Throw<DomainException>()
            .WithMessage("*must have either*");
    }

    [Fact]
    public void JournalEntry_Submit_WhenDraft_ShouldTransitionToSubmitted()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-005",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test submit");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit");

        // Act
        journal.Submit();

        // Assert
        journal.Status.Should().Be(JournalStatus.Submitted);
    }

    [Fact]
    public void JournalEntry_Approve_WhenSubmitted_ShouldTransitionToApproved()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-006",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test approve");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit");
        journal.Submit();

        // Act
        journal.Approve();

        // Assert
        journal.Status.Should().Be(JournalStatus.Approved);
    }

    [Fact]
    public void JournalEntry_Post_WhenApproved_ShouldTransitionToPosted()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-007",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test post");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit");
        journal.Submit();
        journal.Approve();

        // Act
        journal.Post();

        // Assert
        journal.Status.Should().Be(JournalStatus.Posted);
    }

    [Fact]
    public void JournalEntry_Reverse_WhenPosted_ShouldTransitionToReversed()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-008",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test reverse");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit");
        journal.Submit();
        journal.Approve();
        journal.Post();

        var reversalId = Guid.NewGuid();

        // Act
        journal.Reverse(reversalId);

        // Assert
        journal.Status.Should().Be(JournalStatus.Reversed);
        journal.ReversesJournalId.Should().Be(reversalId);
    }

    [Fact]
    public void JournalEntry_Reverse_WhenAlreadyReversed_ShouldThrow()
    {
        // Arrange
        var journal = new JournalEntry(
            Guid.NewGuid(),
            "J-009",
            DateTime.UtcNow,
            Guid.NewGuid(),
            "Test double reverse");

        journal.AddLine(Guid.NewGuid(), 100m, 0m, "Debit");
        journal.AddLine(Guid.NewGuid(), 0m, 100m, "Credit");
        journal.Submit();
        journal.Approve();
        journal.Post();
        journal.Reverse(Guid.NewGuid());

        // Act & Assert
        var act = () => journal.Reverse(Guid.NewGuid());
        act.Should().Throw<DomainException>()
            .WithMessage("*Only posted journals can be reversed*");
    }

    [Fact]
    public void AccountingPeriod_EnsureOpenForMutation_WhenClosed_ShouldThrow()
    {
        // Arrange
        var period = new AccountingPeriod(
            "Jan 2026",
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 31));

        period.Close();

        // Act & Assert
        var act = () => period.EnsureOpenForMutation(new DateTime(2026, 1, 15));
        act.Should().Throw<DomainException>()
            .WithMessage("*closed*");
    }

    [Fact]
    public void AccountingPeriod_EnsureOpenForMutation_WhenDateOutsidePeriod_ShouldThrow()
    {
        // Arrange
        var period = new AccountingPeriod(
            "Jan 2026",
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 31));

        // Act & Assert
        var act = () => period.EnsureOpenForMutation(new DateTime(2026, 2, 15));
        act.Should().Throw<DomainException>()
            .WithMessage("*outside the active period*");
    }

    [Fact]
    public void AccountingPeriod_EnsureOpenForMutation_WhenOpenAndDateInRange_ShouldPass()
    {
        // Arrange
        var period = new AccountingPeriod(
            "Jan 2026",
            new DateTime(2026, 1, 1),
            new DateTime(2026, 1, 31));

        // Act & Assert
        var act = () => period.EnsureOpenForMutation(new DateTime(2026, 1, 15));
        act.Should().NotThrow();
    }
}

