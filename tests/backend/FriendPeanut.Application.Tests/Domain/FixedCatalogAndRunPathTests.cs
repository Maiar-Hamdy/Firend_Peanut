using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using FriendPeanut.Application.Features.Manufacturing;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Repositories;
using Moq;
using Xunit;

namespace FriendPeanut.Application.Tests.Domain;

public class FixedCatalogAndRunPathTests
{
    [Fact]
    public void Catalog_has_six_warehouses_and_fifty_four_unique_items()
    {
        FixedCatalog.Warehouses.Select(w => w.Code).Should().BeEquivalentTo("RM", "MZ", "MK", "DS", "AW", "PK");
        FixedCatalog.Items.Should().HaveCount(54);
        FixedCatalog.Items.Select(i => i.Code).Should().OnlyHaveUniqueItems();
        FixedCatalog.Items.Select(i => i.WarehouseCode).Distinct().Should().OnlyContain(code => code != "AW");
    }

    [Fact]
    public void Retired_codes_are_not_in_the_catalog_and_are_flagged_retired()
    {
        FixedCatalog.RetiredCodes.Should().HaveCount(9);
        FixedCatalog.Items.Select(i => i.Code).Should().NotIntersectWith(FixedCatalog.RetiredCodes);
        FixedCatalog.IsRetired("MK-010").Should().BeTrue();
        FixedCatalog.IsRetired("MK-009").Should().BeFalse();
    }

    [Fact]
    public void Shell_and_red_shell_remain_distinct_identities()
    {
        FixedCatalog.FindItem("DS-017")!.NameAr.Should().Be("قشر");
        FixedCatalog.FindItem("MK-009")!.NameAr.Should().Be("قشر أحمر");
    }

    [Fact]
    public void Baseline_has_ten_sorting_five_peeling_and_six_cracking_runs()
    {
        FixedRunCatalog.All.Count(r => r.Factory == 1).Should().Be(10);
        FixedRunCatalog.All.Count(r => r.Factory == 2).Should().Be(5);
        FixedRunCatalog.All.Count(r => r.Factory == 3).Should().Be(6);
        FixedRunCatalog.All.Select(r => r.Code).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Every_run_references_only_approved_catalog_items_and_never_the_waste_item_as_an_output()
    {
        foreach (var run in FixedRunCatalog.All)
        {
            run.AllowedInputs.Concat(run.AllowedOutputs).Should().OnlyContain(code => FixedCatalog.FindItem(code) != null, run.Code);
            run.AllowedOutputs.Should().NotContain("MZ-012", "waste is received once from the difference, not as a user output");
        }
    }

    [Fact]
    public void Valid_peeling_path_passes()
    {
        RunPathValidator.Validate("f2-1", 2, ["DS-001", "DS-006"], ["MK-001", "MK-006"]).Should().BeEmpty();
    }

    [Fact]
    public void Wrong_factory_unknown_run_and_disallowed_items_are_rejected()
    {
        RunPathValidator.Validate("f2-1", 3, ["DS-001"], ["MK-001"]).Should().ContainSingle(e => e.Contains("factory"));
        RunPathValidator.Validate("nope", 2, ["DS-001"], ["MK-001"]).Should().ContainSingle(e => e.Contains("not an approved run"));
        RunPathValidator.Validate("f2-1", 2, ["DS-002"], ["MK-001"]).Should().ContainSingle(e => e.Contains("not an allowed input"));
        RunPathValidator.Validate("f2-1", 2, ["DS-001"], ["MK-002"]).Should().ContainSingle(e => e.Contains("not an allowed output"));
    }

    [Fact]
    public void Resort_run_may_return_the_same_item_as_an_output()
    {
        RunPathValidator.Validate("f1-1113", 1, ["MZ-005"], ["MZ-005", "RM-005"]).Should().BeEmpty();
    }

    [Fact]
    public void External_runs_are_only_valid_for_external_production_and_never_for_company_stock()
    {
        RunPathValidator.Validate("f1-ex", 1, ["RM-001"], ["MZ-001"], requireExternalRun: true).Should().BeEmpty();
        RunPathValidator.Validate("f1-ex", 1, ["RM-001"], ["MZ-001"]).Should().ContainSingle(e => e.Contains("external-customer"));
        RunPathValidator.Validate("f1-aw", 1, ["RM-001"], ["MZ-001"], requireExternalRun: true).Should().ContainSingle(e => e.Contains("not an external"));
    }

    [Fact]
    public void Empty_inputs_or_outputs_are_rejected()
    {
        RunPathValidator.Validate("f2-1", 2, [], ["MK-001"]).Should().Contain(e => e.Contains("input"));
        RunPathValidator.Validate("f2-1", 2, ["DS-001"], []).Should().Contain(e => e.Contains("output"));
    }

    [Fact]
    public async Task Guard_requires_run_code_and_reports_unknown_items()
    {
        var master = new Mock<IMasterDataRepository>();
        var known = new Item(Guid.NewGuid(), "نمرة 1", "DS-001");
        master.Setup(m => m.GetItemByIdAsync(known.Id, It.IsAny<CancellationToken>())).ReturnsAsync(known);
        var guard = new RunPathGuard(master.Object);

        (await guard.ValidateAsync(null, 2, [known.Id], [known.Id], false, CancellationToken.None)).Should().Be("RunCode is required.");
        (await guard.ValidateAsync("f2-1", 2, [Guid.NewGuid()], [known.Id], false, CancellationToken.None)).Should().Be("One or more items do not exist.");
    }
}
