using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.Protocol;

Console.WriteLine("SERVER BAT DAU CHAY");

// Khoi tao va chay server that
TcpSocketServer server = new TcpSocketServer();
var autoCloseWorker = new Schedulix.V2.Server.Workers.AutoCloseWorker();
_ = autoCloseWorker.StartAsync();
_ = server.StartAsync();

// ============================================================
// KHU VUC TEST HARNESS (KHONG chay tu dong khi start server that)
// ------------------------------------------------------------
// Truoc day doan code ben duoi (gia lap client tu ban lenh CANCEL_MEETING
// cho MeetingId = 1) chay MOI LAN server khoi dong - kha nguy hiem vi no
// se tu dong thay doi du lieu that (VD: huy Cuoc hop ID 1) ma khong ai
// yeu cau, kho phat hien vi khong co canh bao gi.
//
// Gio chi chay khi ban chu dong bat co "--test" luc khoi dong, VD:
//   dotnet run --project Schedulix.V2.Server -- --test
// Neu khong truyen co nay, server se chi lang nghe binh thuong.
// ============================================================
bool isTestMode = args.Contains("--test");

if (isTestMode)
{
    await RunTestClientAsync();
}
else
{
    Console.WriteLine("Server dang chay o che do binh thuong (khong gui lenh test tu dong).");
}

// Giu tien trinh chay mai (server chay nen, khong tu thoat)
await Task.Delay(-1);

// ------------------------------------------------------------
// Ham gia lap 1 Client ket noi va gui 1 lenh mau de test thu cong.
// SUA doan "packet" ben trong de doi loai lenh muon test.
// ------------------------------------------------------------
async Task RunTestClientAsync()
{
    // Tam dung 1s de dam bao server da bat xong truoc khi tu ket noi vao chinh no
    await Task.Delay(1000);

    Console.WriteLine("[TEST MODE] Gia lap Client gui du lieu...");

    using TcpClient testClient = new TcpClient("127.0.0.1", 5000);
    using NetworkStream stream = testClient.GetStream();

    // 2. KHOI TAO REQUEST - doi lenh muon test o day
    //var loginReq = new Schedulix.V2.Shared.DTOs.LoginRequest("admin", "123456");
    //TcpPacket packet = new TcpPacket(CommandConstants.Login, JsonSerializer.Serialize(loginReq));

    //var createReq = new Schedulix.V2.Shared.DTOs.CreateMeetingRequest(
    //    OwnerId: 1,
    //    Title: "Họp triển khai dự án Schedulix",
    //    Description: "Bàn về kiến trúc TCP và WPF",
    //    Duration: 90,
    //    Location: "Google Meet",
    //    CandidateStartDate: DateTime.Now.AddDays(1),
    //    CandidateEndDate: DateTime.Now.AddDays(7),
    //    VotingDeadline: DateTime.Now.AddDays(3)
    //);
    //TcpPacket packet = new TcpPacket(CommandConstants.CreateMeeting, JsonSerializer.Serialize(createReq));

    //var publishReq = new Schedulix.V2.Shared.DTOs.PublishVotingRequest(MeetingId: 1, UserId: 1);
    //TcpPacket packet = new TcpPacket(CommandConstants.PublishVoting, JsonSerializer.Serialize(publishReq));

    //var selections = new List<Schedulix.V2.Shared.DTOs.VoteSelection>
    //{
    //    new Schedulix.V2.Shared.DTOs.VoteSelection(SlotId: 1, Availability: 2),
    //    new Schedulix.V2.Shared.DTOs.VoteSelection(SlotId: 2, Availability: 0)
    //};
    //var voteReq = new Schedulix.V2.Shared.DTOs.SubmitVoteRequest(
    //    MeetingId: 1,
    //    ParticipantName: "Nguyen Van A",
    //    ParticipantEmail: "nva@gmail.com",
    //    Selections: selections
    //);
    //TcpPacket packet = new TcpPacket(CommandConstants.SubmitVote, JsonSerializer.Serialize(voteReq));

    //var closeReq = new Schedulix.V2.Shared.DTOs.CloseVotingRequest(MeetingId: 1, UserId: 1);
    //TcpPacket packet = new TcpPacket(CommandConstants.CloseVoting, JsonSerializer.Serialize(closeReq));

    //var confirmReq = new Schedulix.V2.Shared.DTOs.ConfirmMeetingRequest(MeetingId: 1, ProposalId: 1, UserId: 1);
    //TcpPacket packet = new TcpPacket(CommandConstants.ConfirmMeeting, JsonSerializer.Serialize(confirmReq));

    var cancelReq = new Schedulix.V2.Shared.DTOs.CancelMeetingRequest(MeetingId: 1, UserId: 1);
    TcpPacket packet = new TcpPacket(CommandConstants.CancelMeeting, JsonSerializer.Serialize(cancelReq));

    // 3. XU LY BYTE VA GUI DI
    string jsonString = JsonSerializer.Serialize(packet);
    byte[] jsonBytes = Encoding.UTF8.GetBytes(jsonString);
    byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);

    byte[] finalPayload = new byte[lengthBytes.Length + jsonBytes.Length];
    Buffer.BlockCopy(lengthBytes, 0, finalPayload, 0, lengthBytes.Length);
    Buffer.BlockCopy(jsonBytes, 0, finalPayload, lengthBytes.Length, jsonBytes.Length);

    await stream.WriteAsync(finalPayload, 0, finalPayload.Length);
    Console.WriteLine("[TEST MODE] Client: Ban thanh cong 1 command, dang cho ket qua tu Server...");

    // 4. CHO DOC KET QUA SERVER TRA VE
    byte[] responseLengthBytes = new byte[4];
    await stream.ReadExactlyAsync(responseLengthBytes, 0, 4);
    int resLength = BitConverter.ToInt32(responseLengthBytes, 0);

    byte[] responseDataBytes = new byte[resLength];
    await stream.ReadExactlyAsync(responseDataBytes, 0, resLength);

    string responseJson = Encoding.UTF8.GetString(responseDataBytes);
    Console.WriteLine($"\n[TEST MODE] [Client nhan duoc]: {responseJson}");
}