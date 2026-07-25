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
    public class UpdateMeetingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<UpdateMeetingRequest>(jsonPayload);
            UpdateMeetingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // Include TimeSlots để EF Core tự động tracking việc xóa
                var meeting = await db.Meetings
                    .Include(m => m.TimeSlots)
                    .FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId)
                {
                    responseData = new UpdateMeetingResponse(false, "Bạn không có quyền sửa cuộc họp này.");
                }
                else if (meeting.StateId != 1) // CHỐT CHẶN: chỉ Draft (1) mới được sửa
                {
                    responseData = new UpdateMeetingResponse(false, "Chỉ có thể sửa cuộc họp khi đang ở trạng thái Bản nháp.");
                }
                else if (request.CandidateStartTimes == null || request.CandidateStartTimes.Count == 0)
                {
                    responseData = new UpdateMeetingResponse(false, "Cần ít nhất 1 khung giờ đề xuất.");
                }
                else
                {
                    // 1. Cập nhật thông tin cơ bản
                    meeting.Title = request.Title;
                    meeting.Description = request.Description;
                    meeting.Duration = request.Duration;
                    meeting.Location = request.Location;
                    meeting.VotingDeadline = request.VotingDeadline;
                    meeting.UpdatedDate = DateTime.Now;

                    // 2. DỌN DẸP DỮ LIỆU CŨ TRƯỚC KHI XÓA TIMESLOTS (FIX LỖI KHÓA NGOẠI)
                    if (meeting.TimeSlots != null && meeting.TimeSlots.Any())
                    {
                        var oldSlotIds = meeting.TimeSlots.Select(ts => ts.SlotId).ToList();

                        // Xóa các chi tiết bình chọn (VoteDetail) dính líu đến các Slot cũ
                        var oldVoteDetails = await db.VoteDetails.Where(vd => oldSlotIds.Contains(vd.SlotId)).ToListAsync();
                        if (oldVoteDetails.Any())
                        {
                            db.VoteDetails.RemoveRange(oldVoteDetails);
                        }

                        // Xóa các bảng xếp hạng/đề xuất (Proposals) cũ nếu có
                        var oldProposals = await db.ScheduleProposals.Where(p => p.MeetingId == meeting.MeetingId).ToListAsync();
                        if (oldProposals.Any())
                        {
                            db.ScheduleProposals.RemoveRange(oldProposals);
                        }

                        // Xóa phiếu bầu (Votes) của cuộc họp này
                        var oldVotes = await db.Votes.Where(v => v.MeetingId == meeting.MeetingId).ToListAsync();
                        if (oldVotes.Any())
                        {
                            db.Votes.RemoveRange(oldVotes);
                        }

                        // Bây giờ mới Xóa TimeSlots cũ một cách an toàn
                        db.TimeSlots.RemoveRange(meeting.TimeSlots);
                    }

                    // 3. Thêm danh sách TimeSlots mới
                    var newSlots = request.CandidateStartTimes.Select(startTime => new TimeSlot
                    {
                        MeetingId = meeting.MeetingId,
                        StartTime = startTime,
                        EndTime = startTime.AddMinutes(request.Duration)
                    }).ToList();

                    db.TimeSlots.AddRange(newSlots);

                    // 4. Ghi lịch sử AuditLog
                    db.AuditLogs.Add(new AuditLog
                    {
                        MeetingId = meeting.MeetingId,
                        OldState = "Draft",
                        NewState = "Draft",
                        Action = "Chỉnh sửa thông tin bản nháp",
                        PerformedBy = request.UserId,
                        CreatedDate = DateTime.Now
                    });

                    // 5. Lưu toàn bộ xuống DB
                    await db.SaveChangesAsync();

                    responseData = new UpdateMeetingResponse(true, "Cập nhật cuộc họp thành công!");
                }
            }
            catch (DbUpdateException dbEx)
            {
                // Bắt lỗi DbUpdateException để lấy lỗi nguyên thủy từ SQL Server
                string exactError = dbEx.InnerException != null ? dbEx.InnerException.Message : dbEx.Message;
                responseData = new UpdateMeetingResponse(false, $"Lỗi CSDL: {exactError}");
                Console.WriteLine($"=> [DB ERROR] Lỗi khi cập nhật Meeting: {exactError}");
            }
            catch (Exception ex)
            {
                responseData = new UpdateMeetingResponse(false, $"Lỗi hệ thống: {ex.Message}");
            }

            var responsePacket = new TcpPacket("UPDATE_MEETING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}