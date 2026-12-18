using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Infrastructure.Configurations;

public abstract class BaseEntityConfiguration<T> : IEntityTypeConfiguration<T> where T : Entity
{
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Version)
               .IsConcurrencyToken()
               .HasColumnName("version");
        
        // Enforce RESTRICT on deletes to protect historical integrity
        var navigations = builder.Metadata.GetNavigations();
        foreach (var navigation in navigations)
        {
            if (navigation.IsOnDependent)
            {
                navigation.ForeignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
