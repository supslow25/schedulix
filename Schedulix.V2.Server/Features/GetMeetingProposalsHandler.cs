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
    public class GetMeetingProposalsHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<GetMeetingProposalsRequest>(jsonPayload);
            GetMeetingProposalsResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // Truy vấn bảng Proposals (hoặc tên bảng tương ứng của bạn) dựa trên MeetingId
                var proposals = await db.ScheduleProposals
                    .Where(p => p.MeetingId == request!.MeetingId)
                    .OrderBy(p => p.Rank) // Sắp xếp theo thứ hạng từ cao xuống thấp
                    .Select(p => new ProposalDto(p.Rank, p.StartTime, p.EndTime, p.TotalScore))
                    .ToListAsync();

                responseData = new GetMeetingProposalsResponse(true, "Lấy bảng xếp hạng thành công", proposals);
            }
            catch (Exception ex)
            {
                responseData = new GetMeetingProposalsResponse(false, $"Lỗi hệ thống: {ex.Message}", null);
                Console.WriteLine($"=> [ERROR] Lỗi Get Meeting Proposals: {ex.Message}");
            }

            // Đóng gói và trả về Client
            var responsePacket = new TcpPacket("GET_MEETING_PROPOSALS_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}