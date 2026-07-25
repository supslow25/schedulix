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
    public class CancelMeetingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<CancelMeetingRequest>(jsonPayload);
            CancelMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new CancelMeetingResponse(false, "Ban khong co quyen huy cuoc hop nay.");
                }
                // Không cho phép hủy nếu đã Hoàn thành (7) hoặc Đã lưu trữ (8)
                else if (meeting.StateId == 8 || meeting.StateId == 6 
                    || meeting.StateId == 7
                    )
                {
                    responseData = new CancelMeetingResponse(false, "Khong the huy cuoc hop o trang thai hien tai.");
                }
                else
                {
                    string oldState = meeting.StateId.ToString(); // Thực tế nên join bảng MeetingState để lấy tên

                    // Chuyển sang trạng thái Cancelled (6)
                    meeting.StateId = 6;
                    meeting.UpdatedDate = DateTime.Now;

                    db.AuditLogs.Add(new AuditLog
                    {
                        MeetingId = meeting.MeetingId,
                        OldState = oldState,
                        NewState = "Cancelled",
                        Action = "Cancel Meeting",
                        PerformedBy = request.UserId,
                        CreatedDate = DateTime.Now
                    });

                    await db.SaveChangesAsync();
                    // ==========================================
                    // GỬI EMAIL THÔNG BÁO HỦY CUỘC HỌP (CHẠY NGẦM)
                    // ==========================================

                    var participants = await db.MeetingParticipants
                        .Where(mp => mp.MeetingId == meeting.MeetingId)
                        .Include(mp => mp.Participant)
                        .ToListAsync();

                    var emailService = new Services.EmailService();

                    foreach (var item in participants)
                    {
                        if (string.IsNullOrWhiteSpace(item.Participant.Email))
                            continue;

                        string subject = $"[Schedulix] Cuộc họp đã bị hủy: {meeting.Title}";

                        string body = $@"
        <h3>Xin chào {item.Participant.Name},</h3>

        <p>Chúng tôi xin thông báo cuộc họp <b>{meeting.Title}</b> đã được người tạo hủy.</p>

        <table border='1' cellpadding='6' cellspacing='0'>
            <tr>
                <td><b>Tiêu đề</b></td>
                <td>{meeting.Title}</td>
            </tr>
            <tr>
                <td><b>Địa điểm</b></td>
                <td>{meeting.Location}</td>
            </tr>
            <tr>
                <td><b>Thời lượng</b></td>
                <td>{meeting.Duration} phút</td>
            </tr>
            <tr>
                <td><b>Thời gian dự kiến</b></td>
                <td>{meeting.CandidateStartDate:dd/MM/yyyy HH:mm}
                    -
                    {meeting.CandidateEndDate:dd/MM/yyyy HH:mm}
                </td>
            </tr>
        </table>

        <br/>

        <p>Cuộc họp sẽ không diễn ra theo kế hoạch.</p>

        <p>Xin cảm ơn bạn đã quan tâm.</p>

        <br/>

        <p>Trân trọng,<br/>Schedulix System</p>";

                        
                        await emailService.SendEmailAsync(
                            item.Participant.Email,
                            subject,
                            body);
                    }
                    responseData = new CancelMeetingResponse(true, "Da huy cuoc hop thanh cong.");
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da bi HUY.");
                }
            }
            catch (Exception ex)
            {
                responseData = new CancelMeetingResponse(false, $"Loi he thong: {ex.Message}");
            }

            var responsePacket = new TcpPacket("CANCEL_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
