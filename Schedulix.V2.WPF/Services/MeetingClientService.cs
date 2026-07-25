using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.WPF.Services
{
    public class MeetingClientService
    {
        private TcpClient? _client;
        private NetworkStream? _stream;
        private readonly SemaphoreSlim _lock = new(1, 1);

        // Không còn public ConnectAsync() độc lập để ViewModel gọi tùy tiện nữa
        private async Task EnsureConnectedAsync()
        {
            if (_client != null && _client.Connected && _stream != null) return;

            _client?.Dispose();
            _client = new TcpClient();
            await _client.ConnectAsync("127.0.0.1", 5000);
            _stream = _client.GetStream();
        }

        public async Task<string> SendRequestAsync(string command, string jsonData)
        {
            await _lock.WaitAsync();
            try
            {
                await EnsureConnectedAsync();

                var packet = new TcpPacket(command, jsonData);
                byte[] jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(packet));
                byte[] lengthBytes = BitConverter.GetBytes(jsonBytes.Length);

                byte[] finalPayload = new byte[lengthBytes.Length + jsonBytes.Length];
                Buffer.BlockCopy(lengthBytes, 0, finalPayload, 0, lengthBytes.Length);
                Buffer.BlockCopy(jsonBytes, 0, finalPayload, lengthBytes.Length, jsonBytes.Length);

                await _stream!.WriteAsync(finalPayload, 0, finalPayload.Length);

                byte[] lengthBuffer = new byte[4];
                await _stream.ReadExactlyAsync(lengthBuffer, 0, 4);
                int resLength = BitConverter.ToInt32(lengthBuffer, 0);

                byte[] dataBuffer = new byte[resLength];
                await _stream.ReadExactlyAsync(dataBuffer, 0, resLength);

                return Encoding.UTF8.GetString(dataBuffer);
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}
