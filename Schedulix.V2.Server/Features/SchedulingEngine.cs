using System;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Infrastructure.Persistence.Entities;

namespace Schedulix.V2.Server.Features
{
    /// <summary>
    /// Logic dung chung cho viec "dong binh chon va tinh lich" - duoc goi tu ca
    /// CloseVotingHandler (Owner bam tay) lan AutoCloseWorker (tu dong khi het han),
    /// de tranh code bi trung lap va de sua 1 cho la ca hai cung duoc cap nhat.
    /// </summary>
    public static class SchedulingEngine
    {
        /// <summary>
        /// Chuyen meeting sang Pending, ghi AuditLog, tinh diem tung khung gio dua tren
        /// phieu bau va tao ScheduleProposal (Top 3). KHONG tu goi SaveChangesAsync -
        /// caller chiu trach nhiem goi SaveChangesAsync sau khi muon gop chung voi cac
        /// thay doi khac trong cung 1 transaction.
        /// </summary>
        public static async Task<List<ScheduleProposal>> CloseVotingAndComputeProposalsAsync(
            SchedulixDbContext db, Meeting meeting, int performedBy, string auditAction)
        {
            meeting.StateId = 3; // Pending
            meeting.UpdatedDate = DateTime.Now;

            db.AuditLogs.Add(new AuditLog
            {
                MeetingId = meeting.MeetingId,
                OldState = "Voting",
                NewState = "Pending",
                Action = auditAction,
                PerformedBy = performedBy,
                CreatedDate = DateTime.Now
            });

            // Tinh tong diem cho tung khung gio dua tren phieu bau da co
            var voteDetails = await db.VoteDetails
                .Include(vd => vd.Slot)
                .Where(vd => vd.Slot.MeetingId == meeting.MeetingId)
                .ToListAsync();

            var slotScores = voteDetails
                .GroupBy(vd => vd.Slot)
                .Select(g => new { Slot = g.Key, TotalScore = g.Sum(vd => vd.Availability) })
                .OrderByDescending(x => x.TotalScore)
                .Take(3)
                .ToList();

            var proposals = new List<ScheduleProposal>();
            int currentRank = 1;

            if (slotScores.Count > 0)
            {
                foreach (var item in slotScores)
                {
                    var proposal = new ScheduleProposal
                    {
                        MeetingId = meeting.MeetingId,
                        StartTime = item.Slot.StartTime,
                        EndTime = item.Slot.EndTime,
                        TotalScore = item.TotalScore,
                        Rank = currentRank,
                        CreatedDate = DateTime.Now
                    };
                    db.ScheduleProposals.Add(proposal);
                    proposals.Add(proposal);
                    currentRank++;
                }
            }
            else
            {
                // FALLBACK QUAN TRONG: khong co phieu bau nao (VD chua ai vote, hoac het han
                // truoc khi co nguoi vote). Neu de trong thi Owner se bi ket lai o man hinh
                // Pending khong co gi de chon (chi con nut "Huy cuoc hop"), du cuoc hop van
                // co khung gio ung vien hop le. Nen fallback lay thang danh sach khung gio
                // ung vien (diem = 0) lam de xuat, de Owner luon co it nhat 1 lua chon.
                var fallbackSlots = await db.TimeSlots
                    .Where(s => s.MeetingId == meeting.MeetingId)
                    .OrderBy(s => s.StartTime)
                    .Take(3)
                    .ToListAsync();

                foreach (var slot in fallbackSlots)
                {
                    var proposal = new ScheduleProposal
                    {
                        MeetingId = meeting.MeetingId,
                        StartTime = slot.StartTime,
                        EndTime = slot.EndTime,
                        TotalScore = 0,
                        Rank = currentRank,
                        CreatedDate = DateTime.Now
                    };
                    db.ScheduleProposals.Add(proposal);
                    proposals.Add(proposal);
                    currentRank++;
                }
            }

            return proposals;
        }
    }
}