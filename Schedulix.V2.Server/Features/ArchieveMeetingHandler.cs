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
    public class ArchiveMeetingHandler : ICommandHandler                
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<ArchiveMeetingRequest>(jsonPayload);
            ArchiveMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new ArchiveMeetingResponse(false, "Ban khong co quyen thao tac.");
                }
                else if (meeting.StateId != 7 && meeting.StateId != 6) // Rule: Chỉ Completed (7) hoặc Cancelled (6)
                {
                    responseData = new ArchiveMeetingResponse(false, "Chi cuoc hop da hoan thanh hoac bi huy moi duoc luu tru.");
                }
                else
                {
                    string oldState = meeting.StateId == 7 ? "Completed" : "Cancelled";
                    meeting.StateId = 8; // Archived
                    meeting.UpdatedDate = DateTime.Now;

                    db.AuditLogs.Add(new AuditLog { MeetingId = meeting.MeetingId, OldState = oldState, NewState = "Archived", Action = "Archive Meeting", PerformedBy = request.UserId, CreatedDate = DateTime.Now });
                    await db.SaveChangesAsync();

                    responseData = new ArchiveMeetingResponse(true, "Da luu tru cuoc hop vao kho (Read Only).");
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da duoc LUU TRU.");
                }
            }
            catch (Exception ex)
            {
                responseData = new ArchiveMeetingResponse(false, $"Loi: {ex.Message}");
            }

            var responsePacket = new TcpPacket("ARCHIVE_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);
            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
