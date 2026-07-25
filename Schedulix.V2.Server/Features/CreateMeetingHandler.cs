using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Infrastructure.Persistence.Entities;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features;

public class CreateMeetingHandler : ICommandHandler
{
    public async Task HandleAsync(string jsonPayload, NetworkStream stream)
    {
        var request = JsonSerializer.Deserialize<CreateMeetingRequest>(jsonPayload);
        CreateMeetingResponse responseData;

        try
        {
            using var db = new SchedulixDbContext();

            // 1. Tạo Meeting
            var meeting = new Meeting
            {
                OwnerId = request!.OwnerId,
                Title = request.Title,
                Description = request.Description,
                Duration = request.Duration,
                Location = request.Location,
                VotingDeadline = request.VotingDeadline,
                StateId = 1, // Draft
                CreatedDate = DateTime.Now,
                UpdatedDate = DateTime.Now
            };

            db.Meetings.Add(meeting);
            // PHẢI LƯU NGAY BƯỚC NÀY ĐỂ EF CORE SINH RA SỐ `MeetingId` THẬT
            await db.SaveChangesAsync();

            // 2. Thêm các khung giờ (TimeSlots)
            foreach (var startTime in request.CandidateStartTimes)
            {
                db.TimeSlots.Add(new TimeSlot
                {
                    MeetingId = meeting.MeetingId, // Lúc này MeetingId đã có số thật
                    StartTime = startTime,
                    EndTime = startTime.AddMinutes(request.Duration)
                });
            }

            // 3. Ghi Log khởi tạo (Chỉ giữ lại 1 cái này thôi)
            db.AuditLogs.Add(new AuditLog
            {
                MeetingId = meeting.MeetingId,
                OldState = "None",
                NewState = "Draft",
                Action = "Khởi tạo bản nháp",
                PerformedBy = request.OwnerId,
                CreatedDate = DateTime.Now
            });

            // Lưu đồng loạt cả Slot và Log
            await db.SaveChangesAsync();

            responseData = new CreateMeetingResponse(true, "Tạo cuộc họp và khung giờ thành công!", meeting.MeetingId, "Draft");
        }
        catch (Exception ex)
        {
            responseData = new CreateMeetingResponse(false, $"Lỗi hệ thống: {ex.Message}", null, null);
        }

        var responsePacket = new TcpPacket("CREATE_MEETING_RESULT", JsonSerializer.Serialize(responseData));
        byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
        byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);
        await stream.WriteAsync(lengthBytes);
        await stream.WriteAsync(responseBytes);
    }
}