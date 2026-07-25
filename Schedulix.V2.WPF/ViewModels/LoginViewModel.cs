using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.Windows.Controls;
using System.Text.Json;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;
using Schedulix.V2.WPF.Services;

namespace Schedulix.V2.WPF.ViewModels;

// Bắt buộc phải có chữ 'partial' và kế thừa ObservableObject
public partial class LoginViewModel : ObservableObject
{
    private readonly MeetingClientService _tcpService = new();

    // Thẻ này tự động sinh ra thuộc tính public string Username { get; set; } gắn với UI
    [ObservableProperty]
    private string _username = string.Empty;

    // Thẻ này tự động sinh ra thuộc tính public ICommand LoginCommand { get; } cho nút bấm
    [RelayCommand]
    public async Task LoginAsync(object parameter)
    {
        // Trong WPF, PasswordBox không cho Binding trực tiếp vì lý do bảo mật, 
        // nên ta sẽ truyền nó từ giao diện xuống qua tham số (parameter)
        var passwordBox = parameter as PasswordBox;
        string password = passwordBox?.Password ?? "";

        if (string.IsNullOrWhiteSpace(_username) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Vui lòng nhập Username và Password!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {

            // 2. Gói dữ liệu
            var loginReq = new LoginRequest(_username, password);
            string jsonReq = JsonSerializer.Serialize(loginReq);

            // 3. Bắn qua TCP và hứng JSON trả về
            string jsonRes = await _tcpService.SendRequestAsync(CommandConstants.Login, jsonReq);

            // 4. Bóc tách kết quả
            var responsePacket = JsonSerializer.Deserialize<TcpPacket>(jsonRes);
            var loginRes = JsonSerializer.Deserialize<LoginResponse>(responsePacket!.Data);

            if (loginRes != null && loginRes.Success)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var dashboard = new DashboardWindow
                    {
                        DataContext = new DashboardViewModel(loginRes.UserId ?? 0)
                    };
                    dashboard.Show();
                    Application.Current.MainWindow?.Close();
                });
            }
            else
            {
                MessageBox.Show(loginRes?.Message ?? "Sai tài khoản!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể kết nối Server: {ex.Message}", "Lỗi mạng", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}