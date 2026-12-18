using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

/// <summary>
/// AGR-LABOR: Tracks labor hours/costs for agricultural operations.
/// Links contractor work to specific stages and stock movements.
/// 
/// RED LINE: Stage corrections must not trigger duplicate expense/payment.
/// </summary>
public class LaborRecord : AggregateRoot
{
    public Guid? ContractorId { get; private set; }
    public Guid AgriStageId { get; private set; }
    public Guid? TripId { get; private set; }
    public DateTime WorkDate { get; private set; }
    public decimal HoursWorked { get; private set; }
    public decimal HourlyRate { get; private set; }
    public decimal TotalCost { get; private set; }
    public string? Description { get; private set; }
    public bool IsPaid { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string? PaymentReference { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public bool IsReversed { get; private set; }
    
    public virtual Contractor? Contractor { get; private set; }
    public virtual AgriStage AgriStage { get; private set; } = null!;
    public virtual Trip? Trip { get; private set; }
    
    private LaborRecord() { } // EF Core
    
    public LaborRecord(
        Guid? contractorId,
        Guid agriStageId,
        Guid? tripId,
        DateTime workDate,
        decimal hoursWorked,
        decimal hourlyRate,
        string? description)
    {
        if (hoursWorked <= 0)
            throw new ArgumentException("Hours worked must be positive", nameof(hoursWorked));
        if (hourlyRate < 0)
            throw new ArgumentException("Hourly rate cannot be negative", nameof(hourlyRate));
        
        ContractorId = contractorId;
        AgriStageId = agriStageId;
        TripId = tripId;
        WorkDate = workDate;
        HoursWorked = hoursWorked;
        HourlyRate = hourlyRate;
        TotalCost = hoursWorked * hourlyRate;
        Description = description;
        IsPaid = false;
        IsReversed = false;
    }
    
    public void MarkAsPaid(string paymentReference)
    {
        if (IsPaid)
            throw new InvalidOperationException("Labor record is already paid");
        
        if (IsReversed)
            throw new InvalidOperationException("Cannot pay a reversed labor record");
        
        IsPaid = true;
        PaidAt = DateTime.UtcNow;
        PaymentReference = paymentReference;
    }
    
    public void Reverse()
    {
        if (IsReversed)
            throw new InvalidOperationException("Labor record is already reversed");
        
        if (IsPaid)
            throw new InvalidOperationException("Cannot reverse a paid labor record - reverse payment first");
        
        IsReversed = true;
    }
}