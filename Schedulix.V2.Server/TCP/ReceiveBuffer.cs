using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.TCP
{
    public class ReceiveBuffer
    {
        private readonly List<byte> _buffer = [];
        //pheu hung du lieu Tcp do vao
        public void Append(byte[] data, int bytesRead)
        {
            //nhat byte cho vao bo dem
            for(int i = 0; i < bytesRead; i++)
            {
                _buffer.Add(data[i]);
            }
        }
        //ktra va rut goi tin ra neu da du du lieu
        public TcpPacket? ExtractPacket()
        {
            //1. co it nhat 4 byte de chua con sos thong bao do dai goi tin
            if(_buffer.Count < 4) return null;
            //doc 4 byte dau de biet goi tin dai bao nhieu
            int payloadLength = BitConverter.ToInt32(_buffer.ToArray(), 0);
            //2. ktra bo dem da gom du sluong byte can thiet hay chua
            if (_buffer.Count < 4 + payloadLength) return null;
            //du thi trich xuat chuoi JSON ra
            string jsonPayload = Encoding.UTF8.GetString(_buffer.ToArray(), 4, payloadLength);
            //xoa dl da doc xong khoi bo dem
            _buffer.RemoveRange(0, 4 + payloadLength);
            //chuyen Json nguoc lai thnah TcpPaket
            return JsonSerializer.Deserialize<TcpPacket>(jsonPayload);
        }
    }
}
