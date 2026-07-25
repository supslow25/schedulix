using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Infrastructure.Persistence.Entities;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features
{
    public class PublishVotingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<PublishVotingRequest>(jsonPayload);
            PublishVotingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // Tìm cuộc họp trong CSDL
                var meeting = db.Meetings.FirstOrDefault(m => m.MeetingId == request!.MeetingId);

                if (meeting == null)
                {
                    responseData = new PublishVotingResponse(false, "Khong tim thay cuoc hop.", null);
                }
                else if (meeting.OwnerId != request!.UserId)
                {
                    responseData = new PublishVotingResponse(false, "Ban khong co quyen phat hanh cuoc hop nay.", null);
                }
                else if (meeting.StateId != 1) // Kiểm tra Rule: Chỉ Draft (1) mới được Publish
                {
                    responseData = new PublishVotingResponse(false, "Chi cuoc hop o trang thai Draft moi duoc phat hanh.", null);
                }
                else
                {
                    // 1. Chuyển trạng thái sang Voting (2)
                    meeting.StateId = 2;
                    meeting.UpdatedDate = DateTime.Now;

                    // 2. Ghi lịch sử thao tác vào AuditLog
                    var audit = new AuditLog
                    {
                        MeetingId = meeting.MeetingId,
                        OldState = "Draft",
                        NewState = "Voting",
                        Action = "Publish Voting",
                        PerformedBy = request.UserId,
                        CreatedDate = DateTime.Now
                    };
                    db.AuditLogs.Add(audit);

                    string publicUrl = $"https://localhost:7118/home/vote?meetingid={meeting.MeetingId}";

                    // Lưu toàn bộ thay đổi vào CSDL
                    await db.SaveChangesAsync();

                    responseData = new PublishVotingResponse(true, "Phat hanh thanh cong!", publicUrl);
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da chuyen sang trang thai VOTING. Link: {publicUrl}");
                }
            }
            catch (Exception ex)
            {
                responseData = new PublishVotingResponse(false, $"Loi DB: {ex.Message}", null);
                Console.WriteLine($"=> [ERROR] Loi khi Publish: {ex.Message}");
            }

            // Đóng gói trả về Client
            var responsePacket = new TcpPacket("PUBLISH_VOTING_RESULT", JsonSerializer.Serialize(responseData));
            string jsonResponse = JsonSerializer.Serialize(responsePacket);
            byte[] responseBytes = Encoding.UTF8.GetBytes(jsonResponse);
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
