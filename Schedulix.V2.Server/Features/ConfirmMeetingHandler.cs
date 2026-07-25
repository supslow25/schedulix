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
    public class ConfirmMeetingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<ConfirmMeetingRequest>(jsonPayload);
            ConfirmMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new ConfirmMeetingResponse(false, "Ban khong co quyen chot lich cuoc hop nay.");
                }
                else if (meeting.StateId != 3)
                {
                    responseData = new ConfirmMeetingResponse(false, "Cuoc hop chua o trang thai cho chot lich.");
                }
                else
                {
                    var selectedProposal = await db.ScheduleProposals
                        .FirstOrDefaultAsync(p => p.Rank == request.ProposalId && p.MeetingId == meeting.MeetingId);

                    if (selectedProposal == null)
                    {
                        responseData = new ConfirmMeetingResponse(false, "Lich de xuat khong ton tai.");
                    }
                    else
                    {
                        meeting.StateId = 4;
                        meeting.UpdatedDate = DateTime.Now;
                        meeting.CandidateStartDate = selectedProposal.StartTime;
                        meeting.CandidateEndDate = selectedProposal.EndTime;

                        db.AuditLogs.Add(new AuditLog
                        {
                            MeetingId = meeting.MeetingId,
                            OldState = "Pending",
                            NewState = "Confirmed",
                            Action = "Confirm Meeting Schedule",
                            PerformedBy = request.UserId,
                            CreatedDate = DateTime.Now
                        });

                        await db.SaveChangesAsync();

                        // ==========================================
                        // 1. GỬI EMAIL CHỐT LỊCH (Gửi ngay lập tức)
                        // ==========================================
                        var participantEmails = await db.MeetingParticipants
                            .Where(mp => mp.MeetingId == meeting.MeetingId)
                            .Join(db.Participants, mp => mp.ParticipantId, p => p.ParticipantId, (mp, p) => p.Email)
                            .Where(email => !string.IsNullOrEmpty(email))
                            .Distinct()
                            .ToListAsync();


                        var emailService = new Services.EmailService();

                        if (participantEmails.Any())
                        {
                            string subject = $"[Schedulix] THƯ MỜI HỌP: {meeting.Title}";
                            string body = $@"
                                <h3>Chào bạn,</h3>
                                <p>Cuộc họp <b>{meeting.Title}</b> đã được chốt lịch chính thức.</p>
                                <ul>
                                    <li><b>Thời gian bắt đầu:</b> {meeting.CandidateStartDate:HH:mm dd/MM/yyyy}</li>
                                    <li><b>Thời gian kết thúc:</b> {meeting.CandidateEndDate:HH:mm dd/MM/yyyy}</li>
                                    <li><b>Địa điểm/Link:</b> {meeting.Location}</li>
                                </ul>
                                <p>Vui lòng sắp xếp thời gian tham dự đúng giờ. Xin cảm ơn!</p>";

                            foreach (var email in participantEmails)
                            {
                                _ = emailService.SendEmailAsync(email, subject, body);
                            }
                        }

                        
                        if (meeting.CandidateStartDate.HasValue && participantEmails.Any())
                        {
                            // Tính xem từ bây giờ đến lúc họp là bao nhiêu phút
                            var timeUntilMeeting = meeting.CandidateStartDate.Value - DateTime.Now;

                            // Trừ đi 30 phút để ra thời điểm cần nhắc nhở
                            var timeUntilReminder = timeUntilMeeting - TimeSpan.FromMinutes(30);

                            // Nếu cuộc họp diễn ra sau hơn 30 phút nữa, thì mới đặt báo thức
                            if (timeUntilReminder > TimeSpan.Zero)
                            {
                                // Lệnh đếm ngược ngầm, không làm treo Server
                                _ = Task.Delay(timeUntilReminder).ContinueWith(async _ =>
                                {
                                    string remSubject = $"[Schedulix] NHẮC NHỞ: Cuộc họp '{meeting.Title}' sắp bắt đầu!";
                                    string remBody = $@"
                                        <h3>Xin chào,</h3>
                                        <p>Cuộc họp <b>{meeting.Title}</b> sẽ diễn ra vào lúc <b>{meeting.CandidateStartDate.Value:HH:mm}</b>.</p>
                                        <p><b>Địa điểm / Link:</b> {meeting.Location}</p>
                                        <p>Hãy chuẩn bị tham gia nhé!</p>";

                                    foreach (var email in participantEmails)
                                    {
                                        await emailService.SendEmailAsync(email, remSubject, remBody);
                                    }
                                    Console.WriteLine($"=> [SYSTEM] Đã gửi email nhắc nhở cho cuộc họp ID {meeting.MeetingId}!");
                                });

                                Console.WriteLine($"=> [SYSTEM] Đã đặt báo thức nhắc nhở cuộc họp ID {meeting.MeetingId} sau {Math.Round(timeUntilReminder.TotalMinutes)} phút nữa.");
                            }
                        }
                        // ==========================================

                        responseData = new ConfirmMeetingResponse(true, $"Chốt lịch thành công! Thời gian: {selectedProposal.StartTime} - {selectedProposal.EndTime}");
                        Console.WriteLine($"=> [SYSTEM] Cuộc họp ID {meeting.MeetingId} đã CHỐT LỊCH.");
                    }
                }
            }
            catch (Exception ex)
            {
                responseData = new ConfirmMeetingResponse(false, $"Lỗi hệ thống: {ex.Message}");
            }

            var responsePacket = new TcpPacket("CONFIRM_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}