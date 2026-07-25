using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features
{
    public class GetMeetingLogsHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<GetMeetingLogsRequest>(jsonPayload);
            GetMeetingLogsResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // Lấy danh sách log và sắp xếp mới nhất lên đầu
                var logs = await db.AuditLogs
                    .Where(log => log.MeetingId == request!.MeetingId)
                    .OrderByDescending(log => log.CreatedDate)
                    .Select(log => new AuditLogDto(
                        log.Action,
                        log.OldState,
                        log.NewState,
                        log.CreatedDate
                    ))
                    .ToListAsync();

                responseData = new GetMeetingLogsResponse(true, "Thành công", logs);
            }
            catch (Exception ex)
            {
                responseData = new GetMeetingLogsResponse(false, $"Lỗi: {ex.Message}", null);
            }

            var responsePacket = new TcpPacket("GET_MEETING_LOGS_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}