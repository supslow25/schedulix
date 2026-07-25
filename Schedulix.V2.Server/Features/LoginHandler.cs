using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Schedulix.V2.Infrastructure.Persistence.DbContext;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.DTOs;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features
{
    public class LoginHandler:ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            //dich chuoi json thanh dto loginrequest
            var request = JsonSerializer.Deserialize<LoginRequest>(jsonPayload);
            LoginResponse responseData;
            //mo ketnoi db va ktra
            using(var db = new SchedulixDbContext())
            {
                var user = db.UserAccounts.FirstOrDefault(u => u.Username == request.Username && u.PasswordHash == request.Password);
                if(user != null)
                {
                    //cap token bang cguoi ngau nhien(GUID)
                    string token = Guid.NewGuid().ToString();
                    responseData = new LoginResponse(true, "Dang nhap thanh cong", token, user.UserId);
                    Console.WriteLine($"{user.Username} da dang nhap thanh cong");
                }
                else
                {
                    responseData = new LoginResponse(false, "Sai username hoac mat khau", null, null);
                    Console.WriteLine("Dang nhap that bai");
                }
            }
            //dong goi ket qua thanh TcpPacket gui nguoc cho Client
            var responsePacket = new TcpPacket("LOGIN_RESULT", JsonSerializer.Serialize(responseData));
            string jsonResponse = JsonSerializer.Serialize(responsePacket);
            byte[] responseBytes = Encoding.UTF8.GetBytes(jsonResponse);
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);
            //gui di
            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);
        }
    }
}
