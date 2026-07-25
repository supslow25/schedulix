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
    public class CompleteMeetingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<CompleteMeetingRequest>(jsonPayload);
            CompleteMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new CompleteMeetingResponse(false, "Ban khong co quyen thao tac.");
                }
                else if (meeting.StateId != 4) // Rule: Chỉ Confirmed (4) mới được Complete
                {
                    responseData = new CompleteMeetingResponse(false, "Chi cuoc hop da chot lich moi duoc danh dau hoan thanh.");
                }
                else
                {
                    meeting.StateId = 7; // Completed
                    meeting.UpdatedDate = DateTime.Now;

                    db.AuditLogs.Add(new AuditLog { MeetingId = meeting.MeetingId, OldState = "Confirmed", NewState = "Completed", Action = "Complete Meeting", PerformedBy = request.UserId, CreatedDate = DateTime.Now });
                    await db.SaveChangesAsync();

                    responseData = new CompleteMeetingResponse(true, "Cuoc hop da dien ra thanh cong!");
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da HOAN THANH.");
                }
            }
            catch (Exception ex)
            {
                responseData = new CompleteMeetingResponse(false, $"Loi: {ex.Message}");
            }

            var responsePacket = new TcpPacket("COMPLETE_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);
            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
