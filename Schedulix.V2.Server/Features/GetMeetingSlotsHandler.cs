using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features;

public class GetMeetingSlotsHandler : ICommandHandler
{
    public async Task HandleAsync(string jsonPayload, NetworkStream stream)
    {
        var request = JsonSerializer.Deserialize<GetMeetingSlotsRequest>(jsonPayload);
        GetMeetingSlotsResponse responseData;

        try
        {
            using var db = new SchedulixDbContext();
            var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

            if (meeting == null)
            {
                responseData = new GetMeetingSlotsResponse(false, "Không tìm thấy cuộc họp.", null, null, null, null);
            }
            else
            {
                // BỐC CÁC KHUNG GIỜ TỪ BẢNG TimeSlots LÊN
                var slots = await db.TimeSlots
                    .Where(s => s.MeetingId == meeting.MeetingId)
                    .OrderBy(s => s.StartTime)
                    .Select(s => s.StartTime)
                    .ToListAsync();

                // Xác định tên trạng thái (Draft, Voting, Confirmed...)
                var stateName = db.MeetingStates
                    .Where(st => st.StateId == meeting.StateId)
                    .Select(st => st.StateName)
                    .FirstOrDefault() ?? "Draft";

                responseData = new GetMeetingSlotsResponse(
    true, "Thành công", slots,
    meeting.Title, meeting.Description, stateName,
    meeting.CandidateStartDate, // giữ nguyên fix ConfirmedTime từ lần trước
    meeting.Duration,
    meeting.Location,
    meeting.VotingDeadline
);
            }
        }
        catch (Exception ex)
        {
            responseData = new GetMeetingSlotsResponse(false, $"Lỗi: {ex.Message}", null, null, null, null);
        }

        var responsePacket = new TcpPacket("GET_MEETING_SLOTS_RESULT", JsonSerializer.Serialize(responseData));
        byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
        byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);
        await stream.WriteAsync(lengthBytes);
        await stream.WriteAsync(responseBytes);
    }
}