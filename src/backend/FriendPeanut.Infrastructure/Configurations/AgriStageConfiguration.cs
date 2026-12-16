using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Agriculture;

namespace FriendPeanut.Infrastructure.Configurations;

public class AgriStageConfiguration : BaseEntityConfiguration<AgriStage>
{
    public override void Configure(EntityTypeBuilder<AgriStage> builder)
    {
        base.Configure(builder);
        builder.ToTable("agri_stages", "friend_peanut");

        builder.Property(s => s.NameAr).HasMaxLength(160).HasColumnName("name_ar");
        builder.Property(s => s.SequenceNo).HasColumnName("sequence_no");
        
        builder.HasIndex(s => new { s.WorkUnitId, s.SequenceNo }).IsUnique();
    }
}
