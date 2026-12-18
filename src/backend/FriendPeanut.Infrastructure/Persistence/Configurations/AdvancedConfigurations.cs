using FriendPeanut.Domain.Finance.Advanced;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class AssetRegisterConfiguration : IEntityTypeConfiguration<AssetRegister>
{
    public void Configure(EntityTypeBuilder<AssetRegister> builder)
    {
        builder.ToTable("finance_asset_registers");
        builder.Property(a => a.AssetTag).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AcquisitionCost).HasColumnType("decimal(18,4)");
        builder.HasIndex(a => a.AssetTag).IsUnique();
    }
}

public class PartnerCapitalMovementConfiguration : IEntityTypeConfiguration<PartnerCapitalMovement>
{
    public void Configure(EntityTypeBuilder<PartnerCapitalMovement> builder)
    {
        builder.ToTable("finance_partner_capital_movements");
        builder.Property(m => m.Amount).HasColumnType("decimal(18,4)");
        builder.Property(m => m.MovementType).HasMaxLength(30).IsRequired();
    }
}

public class ExportJobConfiguration : IEntityTypeConfiguration<ExportJob>
{
    public void Configure(EntityTypeBuilder<ExportJob> builder)
    {
        builder.ToTable("report_export_jobs");
        builder.Property(j => j.ReportType).HasMaxLength(100).IsRequired();
        builder.Property(j => j.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(j => j.OwnerUserId);
    }
}

public class AiConversationConfiguration : IEntityTypeConfiguration<AiConversation>
{
    public void Configure(EntityTypeBuilder<AiConversation> builder)
    {
        builder.ToTable("ai_conversations");
        builder.HasIndex(c => c.OwnerUserId);
        builder.OwnsMany(c => c.Messages, mb => {
            mb.ToTable("ai_messages");
            mb.Property(m => m.Role).HasMaxLength(20).IsRequired();
            mb.Property(m => m.Content).IsRequired();
        });
    }
}
