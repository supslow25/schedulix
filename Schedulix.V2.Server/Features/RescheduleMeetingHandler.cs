using System;
using System.Collections.Generic;
using System.Linq;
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
    public class RescheduleMeetingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<RescheduleMeetingRequest>(jsonPayload);
            RescheduleMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new RescheduleMeetingResponse(false, "Ban khong co quyen doi lich cuoc hop nay.");
                }
                // Chỉ cho phép dời lịch khi đang Pending (3) hoặc Confirmed (4)
                else if (meeting.StateId != 3 && meeting.StateId != 4)
                {
                    responseData = new RescheduleMeetingResponse(false, "Chi the doi lich khi cuoc hop dang cho chot hoac da chot.");
                }
                else
                {
                    string oldState = meeting.StateId == 3 ? "Pending" : "Confirmed";

                    // Chuyển sang trạng thái Rescheduled (5)
                    meeting.StateId = 5;
                    meeting.UpdatedDate = DateTime.Now;

                    db.AuditLogs.Add(new AuditLog
                    {
                        MeetingId = meeting.MeetingId,
                        OldState = oldState,
                        NewState = "Rescheduled",
                        Action = "Reschedule Meeting",
                        PerformedBy = request.UserId,
                        CreatedDate = DateTime.Now
                    });

                    await db.SaveChangesAsync();

                    responseData = new RescheduleMeetingResponse(true, "Da doi lich. Vui long cap nhat thoi gian va phat hanh lai.");
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da duoc DOI LICH (Rescheduled).");
                }
            }
            catch (Exception ex)
            {
                responseData = new RescheduleMeetingResponse(false, $"Loi he thong: {ex.Message}");
            }

            var responsePacket = new TcpPacket("RESCHEDULE_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
