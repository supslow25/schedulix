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
    public class CloseVotingHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            var request = JsonSerializer.Deserialize<CloseVotingRequest>(jsonPayload);
            CloseVotingResponse responseData;

            try
            {
                using var db = new SchedulixDbContext();

                // 1. Kiểm tra quyền và trạng thái (Phải là Voting - 2)
                var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.MeetingId == request!.MeetingId);

                if (meeting == null || meeting.OwnerId != request!.UserId || meeting.StateId != 2)
                {
                    responseData = new CloseVotingResponse(false, "Thao tac khong hop le hoac sai trang thai.", null);
                }
                else
                {
                    // 2 + 3. Dong binh chon, chuyen sang Pending va tinh Top de xuat lich
                    // (Logic dung chung voi AutoCloseWorker, xem SchedulingEngine.cs)
                    var proposalEntities = await SchedulingEngine.CloseVotingAndComputeProposalsAsync(
                        db, meeting, request.UserId, "Close Voting & Calculate Schedule");

                    await db.SaveChangesAsync(); // Lưu một lần duy nhất tất cả thay đổi

                    // Đóng gói lại thành DTO để trả về cho Client hiển thị
                    var proposals = proposalEntities
                        .Select(p => new ProposalDto(p.Rank, p.StartTime, p.EndTime, p.TotalScore))
                        .ToList();

                    responseData = new CloseVotingResponse(true, "Dong binh chon va Tinh toan lich thanh cong!", proposals);
                    Console.WriteLine($"=> [SYSTEM] Cuoc hop ID {meeting.MeetingId} da chot Top {proposals.Count} lich hop tot nhat.");
                }
            }
            catch (Exception ex)
            {
                responseData = new CloseVotingResponse(false, $"Loi he thong: {ex.Message}", null);
                Console.WriteLine($"=> [ERROR] Loi Close Voting: {ex.Message}");
            }

            // Đóng gói trả về Client
            var responsePacket = new TcpPacket("CLOSE_VOTING_RESULT", JsonSerializer.Serialize(responseData));
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}