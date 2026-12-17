using System;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FriendPeanut.IntegrationTests.Manufacturing;

public class SortingAtomicPostingTests : IClassFixture<IntegrationTestWebApplicationFactory>
{
    private readonly IntegrationTestWebApplicationFactory _factory;

    public SortingAtomicPostingTests(IntegrationTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostSortingOrderAtomic_ShouldCreateStockDocumentsAndUpdateStatus_InSameTransaction()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        
        // Ensure clean state
        dbContext.Database.EnsureDeleted();
        dbContext.Database.EnsureCreated();

        var warehouseId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        
        var order = new ProductionOrder
        {
            Id = orderId,
            OrderNumber = "SO-2026-001",
            WarehouseId = warehouseId,
            Status = ProductionOrderStatus.Completed,
            OrderDate = DateOnly.FromDateTime(DateTime.UtcNow)
        };
        
        order.Inputs.Add(new ProductionInput { ItemId = Guid.NewGuid(), Quantity = 100m });
        order.Outputs.Add(new ProductionOutput { ItemId = Guid.NewGuid(), Quantity = 85m });
        
        dbContext.ProductionOrders.Add(order);
        await dbContext.SaveChangesAsync();

        var handler = new PostSortingOrderAtomicHandler(dbContext);
        var command = new PostSortingOrderAtomicCommand(orderId);

        // Act
        var result = await handler.HandleAsync(command, default);

        // Assert
        Assert.True(result.IsSuccess);
        
        var updatedOrder = await dbContext.ProductionOrders.FindAsync(orderId);
        Assert.Equal(ProductionOrderStatus.Posted, updatedOrder.Status);
        Assert.NotNull(updatedOrder.PostedAt);

        var issueDoc = await dbContext.StockDocuments.FirstOrDefaultAsync(x => x.ReferenceId == orderId && x.DocumentType == StockDocumentType.Issue);
        var receiptDoc = await dbContext.StockDocuments.FirstOrDefaultAsync(x => x.ReferenceId == orderId && x.DocumentType == StockDocumentType.Receipt);

        Assert.NotNull(issueDoc);
        Assert.NotNull(receiptDoc);
        Assert.Equal(DocumentStatus.Posted, issueDoc.Status);
        Assert.Equal(DocumentStatus.Posted, receiptDoc.Status);
    }
}
