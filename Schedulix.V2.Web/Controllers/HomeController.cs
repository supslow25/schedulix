using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;
using Schedulix.V2.Web.Services;

namespace Schedulix.V2.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly MeetingClientService _tcpService;

        public HomeController(MeetingClientService tcpService)
        {  
            _tcpService = tcpService;
        }

        // 1. TRANG CHỦ: Nơi người dùng nhập Mã cuộc họp nếu không có link trực tiếp
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult SearchMeeting(int meetingId)
        {
            // Chuyển hướng người dùng sang link /Home/Vote?meetingId={id}
            return RedirectToAction("Vote", new { meetingId = meetingId });
        }

        // 2. TRANG BÌNH CHỌN: Kiểm tra State và Cookie chống Spam
        [HttpGet]
        public async Task<IActionResult> Vote(int meetingId)
        {
            if (meetingId <= 0)
            {
                ViewBag.Message = "Mã cuộc họp không hợp lệ.";
                return View("MeetingClosed");
            }

            // CHỐNG SPAM: Kiểm tra xem trình duyệt này đã vote chưa?
            if (Request.Cookies.ContainsKey($"Voted_Meeting_{meetingId}"))
            {
                return RedirectToAction("Success", new { meetingId = meetingId });
            }

            try
            {
                

                var request = new GetMeetingSlotsRequest(meetingId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.GetMeetingSlots, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<GetMeetingSlotsResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    // CHỐT CHẶN TRẠNG THÁI: Chỉ cho phép vào khi StateName chính xác là "Voting"
                    if (response.StateName != "Voting")
                    {
                        ViewBag.Message = "Cuộc họp này hiện không mở bình chọn (có thể đã chốt lịch, hoàn thành hoặc bị hủy).";
                        return View("MeetingClosed");
                    }

                    ViewBag.MeetingId = meetingId;
                    return View(response);
                }

                ViewBag.Message = "Không tìm thấy cuộc họp hoặc đã có lỗi xảy ra.";
                return View("MeetingClosed");
            }
            catch (Exception)
            {
                ViewBag.Message = "Lỗi kết nối đến máy chủ. Vui lòng thử lại sau.";
                return View("MeetingClosed");
            }
        }

        // 3. XỬ LÝ LƯU VOTE VÀ GẮN COOKIE
        [HttpPost]
        public async Task<IActionResult> SubmitVoteApi([FromBody] SubmitVoteRequest request)
        {
            try
            {
                
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.SubmitVote, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<SubmitVoteResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    CookieOptions option = new CookieOptions { Expires = DateTime.Now.AddHours(0.5) };
                    Response.Cookies.Append($"Voted_Meeting_{request.MeetingId}", "true", option);
                }

                return Json(response);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // 4. TRANG THÀNH CÔNG
        [HttpGet]
        public IActionResult Success(int meetingId)
        {
            ViewBag.MeetingId = meetingId;
            return View();
        }
    }
}