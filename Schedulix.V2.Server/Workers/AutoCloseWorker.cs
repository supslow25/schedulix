using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Infrastructure.Persistence.Entities;
using Schedulix.V2.Server.Features;

namespace Schedulix.V2.Server.Workers
{
    public class AutoCloseWorker
    {
        // Chu ky quet toi da (fallback) - dung de van kip phat hien cac cuoc hop
        // MOI duoc Publish (StateId chuyen sang Voting) trong luc worker dang ngu.
        private static readonly TimeSpan MaxScanInterval = TimeSpan.FromSeconds(60);

        // Khoang ngu toi thieu, tranh vong lap quet lien tuc (busy loop) khi deadline la "ngay bay gio".
        private static readonly TimeSpan MinScanInterval = TimeSpan.FromSeconds(1);

        public async Task StartAsync()
        {
            Console.WriteLine("=> [WORKER] AutoCloseWorker da khoi dong.");

            while (true)
            {
                TimeSpan nextDelay = MaxScanInterval;

                try
                {
                    await ScanAndCloseExpiredMeetingsAsync();

                    // Sau khi da chot het cac cuoc hop qua han, tinh xem deadline GAN NHAT
                    // sap toi (trong cac cuoc hop dang Voting) con bao lau, de ngu dung khoang do
                    // thay vi ngu co dinh 60s. Nho vay cuoc hop se duoc chot gan sat voi
                    // gio deadline that su, khong bi tre toi ~1 phut nhu truoc.
                    nextDelay = await ComputeNextDelayAsync();
                }
                catch (Exception ex)
                {
                    // Loi o day chi la loi ha tang (VD: mat ket noi DB).
                    // Loi rieng cua tung meeting da duoc bat va cach ly ben trong ScanAndCloseExpiredMeetingsAsync.
                    Console.WriteLine($"[WORKER ERROR]: {ex.Message}");
                }

                await Task.Delay(nextDelay);
            }
        }

        private async Task<TimeSpan> ComputeNextDelayAsync()
        {
            using var db = new SchedulixDbContext();

            var nearestDeadline = await db.Meetings
                .Where(m => m.StateId == 2 && m.VotingDeadline != null)
                .Select(m => m.VotingDeadline)
                .OrderBy(d => d)
                .FirstOrDefaultAsync();

            // Khong co cuoc hop nao dang Voting co deadline -> ngu toi da, chi de "canh chung"
            // truong hop co cuoc hop moi vua duoc Publish.
            if (nearestDeadline == null)
            {
                return MaxScanInterval;
            }

            var remaining = nearestDeadline.Value - DateTime.Now;

            if (remaining <= TimeSpan.Zero)
            {
                // Deadline da qua nhung chua kip chot (hiem, VD vua bi loi/concurrency o luot truoc).
                // Ngu toi thieu roi thu lai ngay o luot quet ke tiep.
                return MinScanInterval;
            }

            // Khong ngu qua lau (van phai "thuc day" dinh ky de phat hien cuoc hop moi Publish),
            // va khong ngu qua ngan (tranh busy loop).
            if (remaining > MaxScanInterval)
            {
                return MaxScanInterval;
            }

            return remaining < MinScanInterval ? MinScanInterval : remaining;
        }

        private async Task ScanAndCloseExpiredMeetingsAsync()
        {
            using var db = new SchedulixDbContext();

            // Tim cac cuoc hop dang Voting (2) va da qua han Deadline
            var expiredMeetingIds = await db.Meetings
                .Where(m => m.StateId == 2 && m.VotingDeadline != null && m.VotingDeadline < DateTime.Now)
                .Select(m => m.MeetingId)
                .ToListAsync();

            foreach (var meetingId in expiredMeetingIds)
            {
                // Moi meeting xu ly va bat loi rieng:
                // neu meeting nay loi (du lieu bat thuong, bi Owner CloseVoting tay cung luc, v.v.)
                // thi khong lam anh huong den cac meeting con lai trong cung luot quet.
                try
                {
                    await CloseSingleMeetingAsync(meetingId);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Meeting da bi thay doi trang thai boi thao tac khac (VD: Owner vua bam Chot khao sat
                    // tay dung luc worker cung dang xu ly). RowVersion mismatch -> day la tinh huong hop le,
                    // khong phai loi he thong, nen chi log thong tin roi bo qua.
                    Console.WriteLine($"=> [WORKER] Cuoc hop {meetingId} da duoc chot boi thao tac khac truoc do, bo qua.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"=> [WORKER ERROR] Loi khi tu dong chot Cuoc hop {meetingId}: {ex.Message}");
                    await LogSystemErrorAsync(meetingId, ex);
                }
            }
        }

        private async Task CloseSingleMeetingAsync(int meetingId)
        {
            using var db = new SchedulixDbContext();

            var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == meetingId);

            // Kiem tra lai trang thai (co the meeting da bi doi trang thai giua luc lay danh sach
            // va luc xu ly toi day).
            if (meeting == null || meeting.StateId != 2)
            {
                return;
            }

            Console.WriteLine($"=> [WORKER] Phat hien Cuoc hop {meeting.MeetingId} da het han. Dang tu dong chot khao sat...");

            // Dong binh chon, chuyen sang Pending va tinh Top de xuat lich
            // (Logic dung chung voi CloseVotingHandler, xem SchedulingEngine.cs)
            await SchedulingEngine.CloseVotingAndComputeProposalsAsync(db, meeting, performedBy: 0, auditAction: "Auto Close Voting");

            // SaveChangesAsync se tu nem DbUpdateConcurrencyException neu RowVersion cua meeting
            // da bi thay doi boi giao dich khac (VD: CloseVotingHandler) truoc do.
            await db.SaveChangesAsync();

            Console.WriteLine($"=> [WORKER] Da tu dong chot lich cho Cuoc hop {meeting.MeetingId} thanh cong.");
        }

        private async Task LogSystemErrorAsync(int meetingId, Exception ex)
        {
            try
            {
                using var db = new SchedulixDbContext();
                db.SystemLogs.Add(new SystemLog
                {
                    Level = "ERROR",
                    Message = $"AutoCloseWorker loi khi xu ly Cuoc hop {meetingId}",
                    Exception = ex.Message,
                    StackTrace = ex.StackTrace,
                    CreatedDate = DateTime.Now,
                    MachineName = Environment.MachineName,
                    ServiceName = "AutoCloseWorker"
                });
                await db.SaveChangesAsync();
            }
            catch
            {
                // Neu ghi log cung loi (VD: mat ket noi DB) thi bo qua, tranh worker bi crash chi vi logging.
            }
        }
    }
}