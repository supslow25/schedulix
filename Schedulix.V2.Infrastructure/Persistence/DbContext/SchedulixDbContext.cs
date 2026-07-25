using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.Entities;

namespace Schedulix.V2.Infrastructure.Persistence.DbContext;

public partial class SchedulixDbContext
    : Microsoft.EntityFrameworkCore.DbContext
{
    public SchedulixDbContext()
    {
    }

    public SchedulixDbContext(
    Microsoft.EntityFrameworkCore.DbContextOptions<SchedulixDbContext> options)
    : base(options)
    {
    }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Meeting> Meetings { get; set; }

    public virtual DbSet<MeetingParticipant> MeetingParticipants { get; set; }

    public virtual DbSet<MeetingState> MeetingStates { get; set; }

    public virtual DbSet<Participant> Participants { get; set; }

    public virtual DbSet<ScheduleProposal> ScheduleProposals { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<SystemLog> SystemLogs { get; set; }

    public virtual DbSet<TimeSlot> TimeSlots { get; set; }

    public virtual DbSet<UserAccount> UserAccounts { get; set; }

    public virtual DbSet<Vote> Votes { get; set; }

    public virtual DbSet<VoteDetail> VoteDetails { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=SchedulixV2;Trusted_Connection=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditId).HasName("PK__AuditLog__A17F2398AD878C63");

            entity.ToTable("AuditLog");

            entity.Property(e => e.Action).HasMaxLength(100);
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.NewState).HasMaxLength(50);
            entity.Property(e => e.OldState).HasMaxLength(50);

            entity.HasOne(d => d.Meeting).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__AuditLog__Meetin__45F365D3");
        });

        modelBuilder.Entity<Meeting>(entity =>
        {
            entity.HasKey(e => e.MeetingId).HasName("PK__Meeting__E9F9E94CDC49FAB0");

            entity.ToTable("Meeting");

            entity.Property(e => e.CandidateEndDate).HasColumnType("datetime");
            entity.Property(e => e.CandidateStartDate).HasColumnType("datetime");
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Location).HasMaxLength(200);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedDate).HasColumnType("datetime");
            entity.Property(e => e.VotingDeadline).HasColumnType("datetime");

            entity.HasOne(d => d.Owner).WithMany(p => p.Meetings)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Meeting__OwnerId__2A4B4B5E");

            entity.HasOne(d => d.State).WithMany(p => p.Meetings)
                .HasForeignKey(d => d.StateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Meeting__StateId__2B3F6F97");
        });

        modelBuilder.Entity<MeetingParticipant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__MeetingP__3214EC0748C5CB33");

            entity.ToTable("MeetingParticipant");

            entity.Property(e => e.JoinedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Role).HasMaxLength(50);

            entity.HasOne(d => d.Meeting).WithMany(p => p.MeetingParticipants)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MeetingPa__Meeti__31EC6D26");

            entity.HasOne(d => d.Participant).WithMany(p => p.MeetingParticipants)
                .HasForeignKey(d => d.ParticipantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__MeetingPa__Parti__32E0915F");
        });

        modelBuilder.Entity<MeetingState>(entity =>
        {
            entity.HasKey(e => e.StateId).HasName("PK__MeetingS__C3BA3B3ACB9F0E8E");

            entity.ToTable("MeetingState");

            entity.Property(e => e.StateId).ValueGeneratedNever();
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.StateName).HasMaxLength(50);
        });

        modelBuilder.Entity<Participant>(entity =>
        {
            entity.HasKey(e => e.ParticipantId).HasName("PK__Particip__7227995E1F3B736E");

            entity.ToTable("Participant");

            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<ScheduleProposal>(entity =>
        {
            entity.HasKey(e => e.ProposalId).HasName("PK__Schedule__6F39E120770A8B56");

            entity.ToTable("ScheduleProposal");

            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.StartTime).HasColumnType("datetime");

            entity.HasOne(d => d.Meeting).WithMany(p => p.ScheduleProposals)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__ScheduleP__Meeti__4222D4EF");
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(e => e.SessionId).HasName("PK__Session__C9F4929070E893B9");

            entity.ToTable("Session");

            entity.Property(e => e.AccessToken).HasMaxLength(255);
            entity.Property(e => e.ClientType).HasMaxLength(20);
            entity.Property(e => e.CreatedTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.ExpiredTime).HasColumnType("datetime");
            entity.Property(e => e.LastHeartbeat).HasColumnType("datetime");
            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.User).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Session__UserId__49C3F6B7");
        });

        modelBuilder.Entity<SystemLog>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("PK__SystemLo__5E548648245D746C");

            entity.ToTable("SystemLog");

            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Level).HasMaxLength(20);
            entity.Property(e => e.MachineName).HasMaxLength(100);
            entity.Property(e => e.ServiceName).HasMaxLength(100);
        });

        modelBuilder.Entity<TimeSlot>(entity =>
        {
            entity.HasKey(e => e.SlotId).HasName("PK__TimeSlot__0A124AAF131152EE");

            entity.ToTable("TimeSlot");

            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.StartTime).HasColumnType("datetime");

            entity.HasOne(d => d.Meeting).WithMany(p => p.TimeSlots)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__TimeSlot__Meetin__3B75D760");
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__UserAcco__1788CC4C7BFC3888");

            entity.ToTable("UserAccount");

            entity.HasIndex(e => e.Username, "UQ__UserAcco__536C85E4031332B2").IsUnique();

            entity.Property(e => e.ConcurrencyToken).HasMaxLength(100);
            entity.Property(e => e.CreatedDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.DisplayName).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.LastLoginDate).HasColumnType("datetime");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.Username).HasMaxLength(50);
        });

        modelBuilder.Entity<Vote>(entity =>
        {
            entity.HasKey(e => e.VoteId).HasName("PK__Vote__52F015C2F6198C9F");

            entity.ToTable("Vote");

            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SubmittedTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.UpdatedTime).HasColumnType("datetime");

            entity.HasOne(d => d.Meeting).WithMany(p => p.Votes)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Vote__MeetingId__36B12243");

            entity.HasOne(d => d.Participant).WithMany(p => p.Votes)
                .HasForeignKey(d => d.ParticipantId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Vote__Participan__37A5467C");
        });

        modelBuilder.Entity<VoteDetail>(entity =>
        {
            entity.HasKey(e => e.VoteDetailId).HasName("PK__VoteDeta__B90F73B712AED04B");

            entity.ToTable("VoteDetail");

            entity.HasOne(d => d.Slot).WithMany(p => p.VoteDetails)
                .HasForeignKey(d => d.SlotId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__VoteDetai__SlotI__3F466844");

            entity.HasOne(d => d.Vote).WithMany(p => p.VoteDetails)
                .HasForeignKey(d => d.VoteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__VoteDetai__VoteI__3E52440B");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
