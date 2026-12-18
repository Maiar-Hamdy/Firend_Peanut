using System;
using System.Linq;
using FriendPeanut.Domain.Events;
using FriendPeanut.Domain.Inventory;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Domain.Inventory;

public class StockBalanceTests
{
    [Fact]
    public void AddQuantity_WhenPositive_ShouldIncreaseBalance()
    {
        var balance = new StockBalance(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 100m);

        balance.AddQuantity(50m, Guid.NewGuid(), "Receipt");

        balance.OnHandQuantity.Value.Should().Be(150m);
        balance.DomainEvents.Should().HaveCount(1);
        balance.DomainEvents.First().Should().BeOfType<StockBalanceChangedEvent>();
    }

    [Fact]
    public void DeductQuantity_WhenSufficientStock_ShouldDecreaseBalance()
    {
        var balance = new StockBalance(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 100m);

        balance.DeductQuantity(30m, Guid.NewGuid(), "Issue");

        balance.OnHandQuantity.Value.Should().Be(70m);
    }

    [Fact]
    public void DeductQuantity_WhenInsufficientStock_ShouldThrow()
    {
        var balance = new StockBalance(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 100m);

        var act = () => balance.DeductQuantity(150m, Guid.NewGuid(), "Issue");

        act.Should().Throw<Exception>().WithMessage("*negative balance*");
    }

    [Fact]
    public void ReserveQuantity_WhenAvailable_ShouldIncreaseReserved()
    {
        var balance = new StockBalance(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 100m);

        balance.ReserveQuantity(30m);

        balance.ReservedQuantity.Value.Should().Be(30m);
        balance.AvailableQuantity.Value.Should().Be(70m);
    }

    [Fact]
    public void ReserveQuantity_WhenExceedsAvailable_ShouldThrow()
    {
        var balance = new StockBalance(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 100m);
        balance.ReserveQuantity(80m);

        var act = () => balance.ReserveQuantity(30m);

        act.Should().Throw<Exception>().WithMessage("*only*available*");
    }
}




