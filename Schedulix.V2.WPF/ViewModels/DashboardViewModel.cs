using System;
using System.Collections.Generic;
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
    public partial class DashboardViewModel : ObservableObject
    {
        private readonly MeetingClientService _tcpService = new();
        private readonly int _currentUserId;

        // DANH SÁCH GỐC (Chứa tất cả cuộc họp kéo từ Server về)
        private List<MeetingDto> _allMeetings = new();

        // DANH SÁCH HIỂN THỊ LÊN UI (Sẽ bị thay đổi khi dùng bộ lọc)
        [ObservableProperty]
        private ObservableCollection<MeetingDto> _meetings = [];

        [ObservableProperty]
        private MeetingDto? _selectedMeeting;

        // --- CÁC BIẾN CHO BỘ LỌC DROPDOWN ---
        [ObservableProperty]
        private ObservableCollection<string> _availableStates = new ObservableCollection<string>
        {
            "Tất cả",         // Để xem toàn bộ
            "Draft",          // Nháp
            "Voting",         // Đang bình chọn
            "Pending",        // Chờ chốt lịch
            "Confirmed",      // Đã chốt
            "Rescheduled",    // Bị dời lịch
            "Completed",      // Đã hoàn thành
            "Archived",       // Đã lưu trữ
            "Cancelled"       // Đã hủy (Nếu bạn có dùng)
        };

        // Biến lưu trữ trạng thái đang được chọn (Mặc định chọn "Tất cả")
        [ObservableProperty]
        private string _selectedState = "Tất cả";

        // ĐÂY LÀ CÁCH CHUẨN: Hàm này sẽ tự động chạy ngầm mỗi khi _selectedState thay đổi giá trị
        partial void OnSelectedStateChanged(string value)
        {
            ApplyFilter();
        }
        // ------------------------------------

        public DashboardViewModel(int userId)
        {
            _currentUserId = userId;
            _ = LoadMeetingsAsync();
        }

        [RelayCommand]
        public async Task LoadMeetingsAsync()
        {
            try
            {
                
                var request = new GetMeetingsRequest(_currentUserId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.GetMeetings, JsonSerializer.Serialize(request));

                var responsePacket = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var result = JsonSerializer.Deserialize<GetMeetingsResponse>(responsePacket!.Data);

                if (result != null && result.Success && result.Meetings != null)
                {
                    // 1. Đổ dữ liệu vào Danh sách gốc
                    _allMeetings = result.Meetings;

                    // 2. Chạy bộ lọc để đổ ra Danh sách UI
                    ApplyFilter();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi tải danh sách: {ex.Message}");
            }
        }

        // Hàm xử lý logic Lọc
        private void ApplyFilter()
        {
            // BẮT BUỘC: Đẩy việc cập nhật UI vào luồng chính (Dispatcher) để tránh kẹt giao diện
            Application.Current.Dispatcher.Invoke(() =>
            {
                Meetings.Clear();

                // Nếu chọn "Tất cả" thì lấy list gốc, nếu không thì dùng LINQ (.Where) để lọc theo chữ
                var filteredList = SelectedState == "Tất cả"
                    ? _allMeetings
                    : _allMeetings.Where(m => m.StateName == SelectedState).ToList();

                foreach (var m in filteredList)
                {
                    Meetings.Add(m);
                }
            });
        }

        [RelayCommand]
        public void OpenCreateMeeting()
        {
            var createWindow = new CreateMeetingWindow
            {
                DataContext = new CreateMeetingViewModel(_currentUserId)
            };
            createWindow.ShowDialog();
            _ = LoadMeetingsAsync();
        }

        [RelayCommand]
        public void OpenMeetingDetail()
        {
            if (SelectedMeeting == null) return;

            var detailWindow = new MeetingDetailWindow
            {
                DataContext = new MeetingDetailViewModel(SelectedMeeting, _currentUserId)
            };
            detailWindow.ShowDialog();
            _ = LoadMeetingsAsync();
        }
    }
}