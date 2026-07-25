using System;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Infrastructure.Persistence.Entities;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features
{
    public class RevertToDraftHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<RevertToDraftRequest>(jsonPayload);
            RevertToDraftResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);


                if (meeting != null && meeting.OwnerId == request!.UserId)
                {
                    meeting.StateId = 1; // 1 = Trạng thái Draft
                    meeting.UpdatedDate = DateTime.Now;

                    db.AuditLogs.Add(new AuditLog { MeetingId = meeting.MeetingId, OldState = "Rescheduled", NewState = "Draft", Action = "Revert to Draft", PerformedBy = request.UserId, CreatedDate = DateTime.Now });
                    await db.SaveChangesAsync();

                    responseData = new RevertToDraftResponse(true, "Đã khôi phục về bản nháp. Bạn có thể thêm lịch mới.");
                }
                else responseData = new RevertToDraftResponse(false, "Không tìm thấy cuộc họp hoặc không có quyền.");
            }
            catch (Exception ex) { responseData = new RevertToDraftResponse(false, ex.Message); }

            var packet = new TcpPacket("REVERT_TO_DRAFT_RESULT", JsonSerializer.Serialize(responseData));
            await stream.WriteAsync(BitConverter.GetBytes(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(packet)).Length));
            await stream.WriteAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(packet)));
        }
    }
}