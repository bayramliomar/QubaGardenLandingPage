using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QubaGarden.Domain.Chat;
using QubaGarden.Infrastructure.Content;

namespace QubaGarden.Infrastructure.Persistence.Configurations;

internal sealed class ChatConfiguration :
    IEntityTypeConfiguration<Conversation>, IEntityTypeConfiguration<ChatMessage>, IEntityTypeConfiguration<AssistantNotes>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("chat_conversations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.StartedAt).HasColumnName("started_at").IsRequired();
        builder.Property(c => c.Address).HasColumnName("address").HasMaxLength(45);
        builder.Property(c => c.Cost).HasColumnName("cost").HasPrecision(10, 6).IsRequired();
        builder.HasMany(c => c.Messages).WithOne().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.StartedAt).HasDatabaseName("ix_chat_conversations_started_at");
    }

    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("chat_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(m => m.ConversationId).HasColumnName("conversation_id").IsRequired();
        builder.Property(m => m.IsGuest).HasColumnName("is_guest").IsRequired();
        builder.Property(m => m.Text).HasColumnName("message").IsRequired();
        builder.Property(m => m.SentAt).HasColumnName("sent_at").IsRequired();
        builder.HasIndex(m => m.ConversationId).HasDatabaseName("ix_chat_messages_conversation");
        builder.HasIndex(m => m.SentAt).HasDatabaseName("ix_chat_messages_sent_at");
    }

    public void Configure(EntityTypeBuilder<AssistantNotes> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("assistant_notes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(n => n.Text).HasColumnName("notes").HasMaxLength(AssistantNotes.MaxLength).IsRequired();
        builder.Property(n => n.Version).HasColumnName("version").IsConcurrencyToken().IsRequired();
        builder.Property(n => n.UpdatedAt).HasColumnName("updated_at").IsRequired();
        builder.HasData(DefaultSiteContent.Notes);
    }
}
