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
    public class SubmitVoteHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<SubmitVoteRequest>(jsonPayload);
            SubmitVoteResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                var meeting = db.Meetings.FirstOrDefault(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.StateId != 2)
                {
                    responseData = new SubmitVoteResponse(false, "Cuộc họp không tồn tại hoặc đã đóng bình chọn.");
                }
                else
                {
                    // ==========================================
                    // KIỂM TRA CHỐNG SPAM (1 NGƯỜI VOTE 1 LẦN)
                    // ==========================================
                    Participant? existingParticipant = null;

                    if (!string.IsNullOrWhiteSpace(request.ParticipantEmail))
                    {
                        existingParticipant = db.Participants.FirstOrDefault(p => p.Email == request.ParticipantEmail);
                    }
                    else
                    {
                        existingParticipant = db.Participants.FirstOrDefault(p => p.Name == request.ParticipantName);
                    }

                    if (existingParticipant != null)
                    {
                        bool hasVoted = db.MeetingParticipants.Any(mp => mp.MeetingId == meeting.MeetingId && mp.ParticipantId == existingParticipant.ParticipantId);

                        if (hasVoted)
                        {
                            responseData = new SubmitVoteResponse(false, $"Bạn ({request.ParticipantName}) đã tham gia bình chọn cho lịch này rồi! Không thể gửi thêm.");
                            goto SendResponse;
                        }
                    }

                    // ==========================================
                    // LƯU VÀO DATABASE
                    // ==========================================
                    var participant = existingParticipant ?? new Participant { Name = request!.ParticipantName, Email = request.ParticipantEmail, CreatedDate = DateTime.Now };
                    if (existingParticipant == null)
                    {
                        db.Participants.Add(participant);
                        await db.SaveChangesAsync();
                    }

                    db.MeetingParticipants.Add(new MeetingParticipant { MeetingId = meeting.MeetingId, ParticipantId = participant.ParticipantId, Role = "Voter", JoinedDate = DateTime.Now });

                    var vote = new Vote { MeetingId = meeting.MeetingId, ParticipantId = participant.ParticipantId, SubmittedTime = DateTime.Now };
                    db.Votes.Add(vote);
                    await db.SaveChangesAsync();

                    var dbSlots = db.TimeSlots.Where(s => s.MeetingId == meeting.MeetingId).ToList();

                    foreach (var selectionTime in request.SelectedSlots)
                    {
                        var matchedSlot = dbSlots.FirstOrDefault(s => s.StartTime == selectionTime);
                        if (matchedSlot != null)
                        {
                            db.VoteDetails.Add(new VoteDetail { VoteId = vote.VoteId, SlotId = matchedSlot.SlotId, Availability = 1 });
                        }
                    }

                    await db.SaveChangesAsync();
                    db.AuditLogs.Add(new AuditLog
                    {
                        MeetingId = meeting.MeetingId,
                        OldState = "Voting",
                        NewState = "Voting",
                        Action = $"Participant '{participant.Name}' đã gửi bình chọn",
                        PerformedBy = 0,
                        CreatedDate = DateTime.Now
                    });
                    await db.SaveChangesAsync();

                    // ==========================================
                    // GỬI EMAIL XÁC NHẬN BÌNH CHỌN (CHẠY NGẦM)
                    // ==========================================
                    if (!string.IsNullOrWhiteSpace(request.ParticipantEmail))
                    {
                        var emailService = new Services.EmailService();
                        string subject = $"[Schedulix] Đã ghi nhận bình chọn: {meeting.Title}";
                        string body = $@"
                            <h3>Chào {request.ParticipantName},</h3>
                            <p>Hệ thống đã ghi nhận thành công các khung giờ bạn chọn cho cuộc họp <b>{meeting.Title}</b>.</p>
                            <p>Chủ tọa sẽ chốt lịch tối ưu nhất và thông báo lại cho bạn sau.</p>
                            <br/><p>Trân trọng,<br/>Schedulix System</p>";

                        // Dùng '_' để bắn tiến trình ra background, không block TCP connection
                        _ = emailService.SendEmailAsync(request.ParticipantEmail, subject, body);
                    }

                    responseData = new SubmitVoteResponse(true, "Cảm ơn bạn đã gửi bình chọn thành công!");
                    Console.WriteLine($"=> [SYSTEM] {participant.Name} vừa gửi bình chọn cho Cuộc họp ID {meeting.MeetingId}");
                }
            }
            catch (Exception ex)
            {
                responseData = new SubmitVoteResponse(false, $"Lỗi hệ thống: {ex.Message}");
            }

        SendResponse:
            var responsePacket = new TcpPacket("SUBMIT_VOTE_RESULT", JsonSerializer.Serialize(responseData));
            string jsonResponse = JsonSerializer.Serialize(responsePacket);
            byte[] responseBytes = Encoding.UTF8.GetBytes(jsonResponse);
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}