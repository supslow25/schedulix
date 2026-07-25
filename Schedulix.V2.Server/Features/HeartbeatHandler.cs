using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Schedulix.V2.Server.TCP;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.Features
{
    public class HeartbeatHandler : ICommandHandler
    {
        public async Task HandleAsync(string jsonPayload, NetworkStream stream)
        {
            // Khi nhận được PING, lập tức gói lại PONG và gửi về
            var responsePacket = new TcpPacket(CommandConstants.Pong, "{}");
            byte[] responseBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(responsePacket));
            byte[] lengthBytes = BitConverter.GetBytes(responseBytes.Length);

            await stream.WriteAsync(lengthBytes);
            await stream.WriteAsync(responseBytes);

            // (Trong hệ thống lớn, ở đây bạn sẽ Update trường LastHeartbeat vào bảng Session trong CSDL)
        }
    }
}
