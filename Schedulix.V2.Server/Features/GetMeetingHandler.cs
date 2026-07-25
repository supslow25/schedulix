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
    public class GetMeetingsHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<GetMeetingsRequest>(jsonPayload);
            GetMeetingsResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // Lấy danh sách cuộc họp của Owner này, sắp xếp mới nhất lên đầu
                // Note: Join luôn với bảng MeetingState để lấy tên trạng thái (StateName) thay vì con số
                var meetings = await db.Meetings
                    .Where(m => m.OwnerId == request!.OwnerId)
                    .OrderByDescending(m => m.CreatedDate)
                    .Select(m => new MeetingDto(
                        m.MeetingId,
                        m.Title,
                        m.State.StateName, // Trỏ sang bảng State để lấy tên
                        m.CreatedDate
                    ))
                    .ToListAsync();

                responseData = new GetMeetingsResponse(true, "Thành công", meetings);
            }
            catch (Exception ex)
            {
                responseData = new GetMeetingsResponse(false, $"Lỗi: {ex.Message}", null);
            }

            var responsePacket = new TcpPacket("GET_MEETINGS_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
