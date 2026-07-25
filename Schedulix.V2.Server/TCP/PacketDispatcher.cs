using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.TCP
{
    public interface ICommandHandler
    {
        Task HandleAsync(string jsonPayload, NetworkStream stream);
    }
    public class PacketDispatcher
    {
        //dictionary store ten lenh-ng xu ly tuong ung
        private readonly Dictionary<string, ICommandHandler> _handlers = new();
        public void RegisterHandler(string command, ICommandHandler handler)
        {
            _handlers[command] = handler; 
        }
        public async Task DispatchAsync(TcpPacket packet, NetworkStream stream)
        {
            //chuyen lenh thnah chu hoa
            if(_handlers.TryGetValue(packet.Command.ToUpper(), out var handler))
            {
                await handler.HandleAsync(packet.Data, stream);
            }
            else
            {
                Console.WriteLine($"ko tim thay handler cho {packet.Command}");
            }
        }
    }
}
