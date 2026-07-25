using System;
using System.Collections.ObjectModel;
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
    public partial class MeetingDetailViewModel : ObservableObject
    {
        private const string VotingSiteBaseUrl = "http://localhost:7118";
        private readonly MeetingClientService _tcpService = new();
        private readonly int _currentUserId;

        [ObservableProperty] private MeetingDto _meetingInfo;
        [ObservableProperty] private string _publicUrl = "Chưa phát hành";

        // --- CÁC BIẾN QUẢN LÝ TRẠNG THÁI HIỂN THỊ UI ---
        [ObservableProperty] private bool _isDraft;
        [ObservableProperty] private bool _isVoting;
        [ObservableProperty] private bool _isPending;
        [ObservableProperty] private bool _isConfirmed;
        [ObservableProperty] private bool _isCompleted;
        [ObservableProperty] private bool _isArchived;
        [ObservableProperty] private bool _isRescheduled;
        [ObservableProperty] private bool _isCancelled;

        // --- CÁC BIẾN CHO KHUNG GIỜ ĐÃ CHỐT ---
        [ObservableProperty] private bool _showConfirmedTime;
        [ObservableProperty] private string _confirmedTimeText = "";

        [ObservableProperty] private ObservableCollection<ProposalDto> _proposals = [];
        [ObservableProperty] private ObservableCollection<DateTime> _candidateSlots = [];
        [ObservableProperty] private ObservableCollection<AuditLogDto> _meetingLogs = [];

        public MeetingDetailViewModel(MeetingDto meeting, int currentUserId)
        {
            _meetingInfo = meeting;
            _currentUserId = currentUserId;

            // FIX LỖI LINK: Nếu cuộc họp đang ở trạng thái Voting thì phục hồi lại Link
            if (_meetingInfo.StateName == "Voting")
            {
                _publicUrl = BuildVotingUrl();
            }

            UpdateUIStates();
            _ = LoadSlotsAsync();
            _ = LoadLogsAsync();
            _ = LoadProposalsAsync(); // <-- GỌI HÀM LẤY BẢNG XẾP HẠNG KHI MỞ CHI TIẾT
        }

        private void UpdateUIStates()
        {
            IsDraft = _meetingInfo.StateName == "Draft";
            IsVoting = _meetingInfo.StateName == "Voting";
            IsPending = _meetingInfo.StateName == "Pending";
            IsConfirmed = _meetingInfo.StateName == "Confirmed";
            IsRescheduled = _meetingInfo.StateName == "Rescheduled";
            IsCancelled = _meetingInfo.StateName == "Cancelled";
            IsCompleted = _meetingInfo.StateName == "Completed";
            IsArchived = _meetingInfo.StateName == "Archived";

            // Khung giờ chốt sẽ hiện khi cuộc họp đã Chốt, Đã hoàn thành hoặc Đã lưu trữ
            ShowConfirmedTime = IsConfirmed || IsCompleted || IsArchived;

            if (ShowConfirmedTime && string.IsNullOrEmpty(ConfirmedTimeText))
            {
                ConfirmedTimeText = "Đang tải giờ chốt...";
            }
        }

        // --- HÀM MỚI: LẤY DỮ LIỆU BẢNG XẾP HẠNG TỪ SERVER ---
        private async Task LoadProposalsAsync()
        {
            // Chỉ cần lấy bảng xếp hạng nếu cuộc họp đang chờ chốt hoặc đã chốt
            if (!IsPending && !IsConfirmed) return;

            try
            {
                var request = new GetMeetingProposalsRequest(_meetingInfo.MeetingId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.GetMeetingProposals, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<GetMeetingProposalsResponse>(packet!.Data);

                if (response != null && response.Success && response.Proposals != null)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _proposals.Clear();
                        foreach (var p in response.Proposals)
                        {
                            _proposals.Add(p);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadProposals Exception]: {ex.Message} \n {ex.StackTrace}");
            }
        }

        [RelayCommand]
        public async Task PublishVotingAsync()
        {
            var confirm = MessageBox.Show($"Phát hành khảo sát cho:\n'{_meetingInfo.Title}'?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var request = new PublishVotingRequest(_meetingInfo.MeetingId, _currentUserId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.PublishVoting, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<PublishVotingResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    _publicUrl = BuildVotingUrl();
                    _meetingInfo = _meetingInfo with { StateName = "Voting" };

                    OnPropertyChanged(nameof(PublicUrl));
                    OnPropertyChanged(nameof(MeetingInfo));
                    UpdateUIStates();
                    _ = LoadLogsAsync(); // <-- Nạp lại Log sau khi Phát hành
                    MessageBox.Show("Đã phát hành khảo sát!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(response?.Message ?? "Không thể phát hành khảo sát.", "Không thể phát hành", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi mạng"); }
        }

        [RelayCommand]
        public async Task CloseVotingAsync()
        {
            var confirm = MessageBox.Show("Đóng bình chọn và yêu cầu Server tính toán lịch tối ưu nhất?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var request = new CloseVotingRequest(_meetingInfo.MeetingId, _currentUserId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.CloseVoting, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<CloseVotingResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    _meetingInfo = _meetingInfo with { StateName = "Pending" };
                    OnPropertyChanged(nameof(MeetingInfo));
                    UpdateUIStates();
                    _ = LoadLogsAsync(); // <-- Nạp lại Log sau khi Đóng bình chọn

                    _proposals.Clear();
                    if (response.TopProposals != null)
                    {
                        foreach (var p in response.TopProposals) _proposals.Add(p);
                    }

                    if (_proposals.Count == 0)
                    {
                        MessageBox.Show("Bình chọn đã đóng, nhưng chưa có đề xuất nào để chốt.", "Chưa có kết quả", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    MessageBox.Show(response?.Message ?? "Không thể đóng bình chọn.", "Không thể đóng bình chọn", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi mạng"); }
        }

        [RelayCommand]
        public async Task ConfirmMeetingAsync(int rank)
        {
            var confirm = MessageBox.Show($"Bạn muốn chốt lịch họp theo Đề xuất Hạng {rank}?", "Xác nhận chốt lịch", MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var request = new ConfirmMeetingRequest(_meetingInfo.MeetingId, rank, _currentUserId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.ConfirmMeeting, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<ConfirmMeetingResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    _meetingInfo = _meetingInfo with { StateName = "Confirmed" };
                    OnPropertyChanged(nameof(MeetingInfo));
                    UpdateUIStates();

                    // Tải lại API để lấy giờ vừa chốt và nạp lại log
                    _ = LoadSlotsAsync();
                    _ = LoadLogsAsync(); // <-- Nạp lại Log sau khi Chốt lịch

                    MessageBox.Show("Cuộc họp đã được CHỐT LỊCH chính thức!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(response?.Message ?? "Không thể chốt lịch.", "Không thể chốt lịch", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Lỗi mạng"); }
        }

        // --- HÀM XỬ LÝ TRẠNG THÁI CUỐI VÒNG ĐỜI ---
        [RelayCommand]
        public async Task RescheduleAsync() => await SendStateChangeRequestAsync(CommandConstants.RescheduleMeeting, new RescheduleMeetingRequest(_meetingInfo.MeetingId, _currentUserId), "Rescheduled");

        [RelayCommand]
        public async Task CompleteAsync() => await SendStateChangeRequestAsync(CommandConstants.CompleteMeeting, new CompleteMeetingRequest(_meetingInfo.MeetingId, _currentUserId), "Completed");

        [RelayCommand]
        public async Task ArchiveAsync() => await SendStateChangeRequestAsync(CommandConstants.ArchiveMeeting, new ArchiveMeetingRequest(_meetingInfo.MeetingId, _currentUserId), "Archived");

        [RelayCommand]
        public async Task RevertToDraftAsync() => await SendStateChangeRequestAsync("REVERT_TO_DRAFT", new RevertToDraftRequest(_meetingInfo.MeetingId, _currentUserId), "Draft");

        [RelayCommand]
        public async Task CancelMeetingAsync()
        {
            var confirm = MessageBox.Show("Bạn có chắc chắn muốn HỦY cuộc họp này không?", "Xác nhận hủy", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;

            await SendStateChangeRequestAsync("CANCEL_MEETING", new CancelMeetingRequest(_meetingInfo.MeetingId, _currentUserId), "Cancelled");
        }

        private async Task SendStateChangeRequestAsync(string command, object requestObj, string newStateName)
        {
            try
            {
                string jsonRes = await _tcpService.SendRequestAsync(command, JsonSerializer.Serialize(requestObj));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                if (packet is null || !TryReadOperationResult(packet.Data, out var success, out var message))
                {
                    MessageBox.Show("Máy chủ trả về dữ liệu không hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!success)
                {
                    MessageBox.Show(message ?? "Thao tác không được chấp nhận.", "Không thể thực hiện", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _meetingInfo = _meetingInfo with { StateName = newStateName };
                OnPropertyChanged(nameof(MeetingInfo));
                UpdateUIStates();
                _ = LoadLogsAsync(); // <-- Nạp lại Log sau khi Hoãn/Hoàn thành/Lưu trữ/Hủy

                MessageBox.Show("Thao tác thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}");
            }
        }

        private string BuildVotingUrl() => $"https://localhost:7118/Home/Vote?meetingid={_meetingInfo.MeetingId}";

        private static bool TryReadOperationResult(string json, out bool success, out string? message)
        {
            success = false;
            message = null;

            try
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;
                if (!root.TryGetProperty("Success", out var successProperty) || successProperty.ValueKind is not JsonValueKind.True and not JsonValueKind.False)
                {
                    return false;
                }

                success = successProperty.GetBoolean();
                if (root.TryGetProperty("Message", out var messageProperty) && messageProperty.ValueKind == JsonValueKind.String)
                {
                    message = messageProperty.GetString();
                }

                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private async Task LoadSlotsAsync()
        {
            try
            {
                var request = new GetMeetingSlotsRequest(_meetingInfo.MeetingId);
                string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.GetMeetingSlots, JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<GetMeetingSlotsResponse>(packet!.Data);

                if (response != null && response.Success)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (response.Slots != null)
                        {
                            _candidateSlots.Clear();
                            foreach (var slot in response.Slots) _candidateSlots.Add(slot);
                        }

                        if (!string.IsNullOrEmpty(response.MeetingTitle) && response.MeetingTitle != _meetingInfo.Title)
                        {
                            _meetingInfo = _meetingInfo with { Title = response.MeetingTitle };
                            OnPropertyChanged(nameof(MeetingInfo));
                        }

                        if (response.ConfirmedTime.HasValue)
                            ConfirmedTimeText = response.ConfirmedTime.Value.ToString("dd/MM/yyyy HH:mm");
                        else if (ShowConfirmedTime)
                            ConfirmedTimeText = "Chưa có giờ chốt.";
                    });
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[LoadSlots Error]: {response?.Message}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LoadSlots Exception]: {ex.Message} \n {ex.StackTrace}");
            }
        }

        private async Task LoadLogsAsync()
        {
            try
            {
                var request = new GetMeetingLogsRequest(_meetingInfo.MeetingId);
                string jsonRes = await _tcpService.SendRequestAsync("GET_MEETING_LOGS", JsonSerializer.Serialize(request));

                var packet = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
                var response = JsonSerializer.Deserialize<GetMeetingLogsResponse>(packet!.Data);

                if (response != null && response.Success && response.Logs != null)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _meetingLogs.Clear();
                        foreach (var log in response.Logs)
                        {
                            _meetingLogs.Add(log);
                        }
                    });
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"[LoadLogs Error]: {response?.Message}");
                }
            }
            catch (Exception ex)
            {                        
                System.Diagnostics.Debug.WriteLine($"[LoadLogs Exception]: {ex.Message} \n {ex.StackTrace}");
            }
        }

        [RelayCommand]
        public void EditMeeting()
        {
            var editWindow = new CreateMeetingWindow
            {
                DataContext = new CreateMeetingViewModel(_currentUserId, _meetingInfo.MeetingId)
            };
            editWindow.ShowDialog();

            // Sau khi đóng cửa sổ Sửa, tải lại toàn bộ dữ liệu mới nhất
            _ = LoadSlotsAsync();
            _ = LoadLogsAsync();
            _ = LoadProposalsAsync();
        }
    }
}