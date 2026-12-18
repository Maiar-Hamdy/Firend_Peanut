using System;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Services;
using Xunit;
using FluentAssertions;

namespace FriendPeanut.Application.Tests.Domain.Services;

public class UnitConversionServiceTests
{
    private readonly UnitConversionService _service = new();

    [Fact]
    public void Convert_WhenSameUnit_ShouldReturnSameQuantity()
    {
        var kgUnit = new Unit(Guid.NewGuid(), "KG", "كيلوجرام", "MASS");
        var source = new Quantity(100m, "KG");

        var result = _service.Convert(source, kgUnit, kgUnit);

        result.Value.Should().Be(100m);
        result.UnitCode.Should().Be("KG");
    }

    [Fact]
    public void Convert_KgToTon_ShouldDivideBy1000()
    {
        var kgUnit = new Unit(Guid.NewGuid(), "KG", "كيلوجرام", "MASS", 1m);
        var tonUnit = new Unit(Guid.NewGuid(), "TON", "طن", "MASS", 1000m);
        var source = new Quantity(5000m, "KG");

        var result = _service.Convert(source, kgUnit, tonUnit);

        result.Value.Should().Be(5m);
        result.UnitCode.Should().Be("TON");
    }

    [Fact]
    public void Convert_WhenDifferentDimensions_ShouldThrow()
    {
        var kgUnit = new Unit(Guid.NewGuid(), "KG", "كيلوجرام", "MASS");
        var ltrUnit = new Unit(Guid.NewGuid(), "LTR", "لتر", "VOLUME");
        var source = new Quantity(100m, "KG");

        var act = () => _service.Convert(source, kgUnit, ltrUnit);

        act.Should().Throw<Exception>().WithMessage("*different dimensions*");
    }
}
