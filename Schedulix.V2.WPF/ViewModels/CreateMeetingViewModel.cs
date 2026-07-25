using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;
using Schedulix.V2.WPF.Services;

namespace Schedulix.V2.WPF.ViewModels
{
    public partial class CreateMeetingViewModel : ObservableObject
    {
        private readonly MeetingClientService _tcpService = new();
        private readonly int _ownerId;
        private readonly int? _editingMeetingId; // null = Tạo mới, có giá trị = đang Sửa Draft

        [ObservableProperty] private string _title = string.Empty;
        [ObservableProperty] private string _description = string.Empty;
        [ObservableProperty] private string _location = string.Empty;
        [ObservableProperty] private int _meetingDuration = 60;

        [ObservableProperty] private DateTime _deadlineDate = DateTime.Now.AddDays(3);
        [ObservableProperty] private string _deadlineTimeStr = "17:00";

        // Biến để chọn Ngày/Giờ nạp vào danh sách
        [ObservableProperty] private DateTime _newSlotDate = DateTime.Now.AddDays(1);
        [ObservableProperty] private string _newSlotTimeStr = "08:00";

        // DANH SÁCH CÁC KHUNG GIỜ SẼ ĐƯỢC BẦU CHỌN
        [ObservableProperty] private ObservableCollection<DateTime> _candidateSlots = [];

        // Đổi tiêu đề cửa sổ / chữ trên nút Lưu tùy theo Tạo mới hay Sửa
        [ObservableProperty] private string _windowTitle = "Tạo cuộc họp mới";
        [ObservableProperty] private string _saveButtonText = "TẠO CUỘC HỌP";

        // Constructor TẠO MỚI (giữ nguyên hành vi cũ)
        public CreateMeetingViewModel(int ownerId)
        {
            _ownerId = ownerId;
            _editingMeetingId = null;
        }

        // Constructor SỬA DRAFT (dùng lại đúng màn hình này)
        public CreateMeetingViewModel(int ownerId, int meetingIdToEdit)
        {
            _ownerId = ownerId;
            _editingMeetingId = meetingIdToEdit;
            _windowTitle = "Sửa cuộc họp (Bản nháp)";
            _saveButtonText = "LƯU THAY ĐỔI";
            _ = LoadForEditAsync();
        }

        private async Task LoadForEditAsync()
        {
            try
            {
                var request = new GetMeetingSlotsRequest(_editingMeetingId!.Value);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.GetMeetingSlots, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<GetMeetingSlotsResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        Title = response.MeetingTitle ?? string.Empty;
                        Description = response.MeetingDescription ?? string.Empty;
                        Location = response.Location ?? string.Empty;
                        MeetingDuration = response.Duration ?? 60;

                        if (response.VotingDeadline.HasValue)
                        {
                            DeadlineDate = response.VotingDeadline.Value.Date;
                            DeadlineTimeStr = response.VotingDeadline.Value.ToString("HH:mm");
                        }

                        _candidateSlots.Clear();
                        if (response.Slots != null)
                        {
                            foreach (var slot in response.Slots) _candidateSlots.Add(slot);
                        }
                    });
                }
                else
                {
                    MessageBox.Show(response?.Message ?? "Không tải được dữ liệu cuộc họp để sửa.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi mạng");
            }
        }

        [RelayCommand]
        public void AddSlot()
        {
            string timeStr = _newSlotTimeStr.Trim();

            // HỖ TRỢ NHẬP NHANH: Nếu chỉ gõ "13" hoặc "8", tự động đổi thành "13:00" hoặc "08:00"
            if (!timeStr.Contains(':') && int.TryParse(timeStr, out int hour))
            {
                timeStr = $"{hour:D2}:00";
            }

            if (TimeSpan.TryParse(timeStr, out TimeSpan time))
            {
                // Chống nhập sai giờ (VD: nhập 25:00)
                if (time.Days > 0 || time.Hours >= 24)
                {
                    MessageBox.Show("Giờ không hợp lệ! Vui lòng nhập từ 00:00 đến 23:59.", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var newSlot = _newSlotDate.Date + time;

                if (!_candidateSlots.Contains(newSlot))
                {
                    _candidateSlots.Add(newSlot);

                    // Tự động làm đẹp lại ô nhập liệu trên màn hình (Gõ 13 -> biến thành 13:00)
                    NewSlotTimeStr = timeStr;
                }
                else
                {
                    MessageBox.Show("Khung giờ này đã được thêm rồi!", "Chú ý");
                }
            }
            else
            {
                MessageBox.Show("Vui lòng nhập đúng định dạng giờ (VD: 08:30 hoặc 13)", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        [RelayCommand]
        public void RemoveSlot(DateTime slot)
        {
            _candidateSlots.Remove(slot); // Xóa khỏi danh sách UI
        }

        [RelayCommand]
        public async Task SaveMeetingAsync(Window currentWindow)
        {
            if (string.IsNullOrWhiteSpace(_title))
            {
                MessageBox.Show("Vui lòng nhập Tiêu đề cuộc họp!", "Cảnh báo");
                return;
            }

            if (_candidateSlots.Count == 0)
            {
                MessageBox.Show("Vui lòng thêm ít nhất 1 Khung giờ để mọi người biểu quyết!", "Cảnh báo");
                return;
            }

            if (!TimeSpan.TryParse(_deadlineTimeStr, out TimeSpan deadlineTime)) return;
            var deadlineDateTime = _deadlineDate.Date + deadlineTime;

            try
            {
                if (_editingMeetingId.HasValue)
                {
                    // ---- CHẾ ĐỘ SỬA DRAFT ----
                    var updateRequest = new UpdateMeetingRequest(
                        _editingMeetingId.Value, _ownerId, _title, _description, _meetingDuration, _location,
                        _candidateSlots.ToList(), deadlineDateTime
                    );

                    string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.UpdateMeeting, JsonSerializer.Serialize(updateRequest));
                    var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                    var response = JsonSerializer.Deserialize<UpdateMeetingResponse>(packet!.Data);

                    if (response != null && response.Success)
                    {
                        MessageBox.Show("Cập nhật cuộc họp thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        currentWindow.Close();
                    }
                    else
                    {
                        MessageBox.Show(response?.Message ?? "Không thể cập nhật cuộc họp.", "Không thể cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else
                {
                    // ---- CHẾ ĐỘ TẠO MỚI (giữ nguyên như cũ) ----
                    var request = new CreateMeetingRequest(
                        _ownerId, _title, _description, _meetingDuration, _location,
                        _candidateSlots.ToList(), deadlineDateTime
                    );

                    string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.CreateMeeting, JsonSerializer.Serialize(request));
                    var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                    var response = JsonSerializer.Deserialize<CreateMeetingResponse>(packet!.Data);

                    if (response != null && response.Success)
                    {
                        MessageBox.Show("Tạo cuộc họp thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        currentWindow.Close();
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi"); }
        }
    }
}