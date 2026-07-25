using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Schedulix.V2.Shared.Protocol
{
    public record TcpPacket(string Command, string Data);
}
