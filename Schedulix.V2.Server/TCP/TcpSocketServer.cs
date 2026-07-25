using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Schedulix.V2.Shared.Protocol;

namespace Schedulix.V2.Server.TCP
{
    public class TcpSocketServer
    {
        //port
        private readonly int _port = 5000;
        private readonly TcpListener _listener;
        public TcpSocketServer() 
        {  
            _listener = new TcpListener(IPAddress.Any, _port);
        }

        public async Task StartAsync()
        {
            _listener.Start();
            Console.WriteLine($"Server dang nghe tu cong{_port}");
            while ( true )
            {
                TcpClient client = await _listener.AcceptTcpClientAsync();
                Console.WriteLine($"Co mot client vua ket noi: {client.Client.RemoteEndPoint}");
                _ = HandleClientAsync(client);
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            PacketDispatcher dispatcher = new PacketDispatcher();
            dispatcher.RegisterHandler(CommandConstants.Login, new Features.LoginHandler());
            dispatcher.RegisterHandler(CommandConstants.CreateMeeting, new Features.CreateMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.PublishVoting, new Features.PublishVotingHandler());
            dispatcher.RegisterHandler(CommandConstants.SubmitVote, new Features.SubmitVoteHandler());
            dispatcher.RegisterHandler(CommandConstants.CloseVoting, new Features.CloseVotingHandler());
            dispatcher.RegisterHandler(CommandConstants.ConfirmMeeting, new Features.ConfirmMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.CancelMeeting, new Features.CancelMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.RescheduleMeeting, new Features.RescheduleMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.CompleteMeeting, new Features.CompleteMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.ArchiveMeeting, new Features.ArchiveMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.Ping, new Features.HeartbeatHandler());
            dispatcher.RegisterHandler(CommandConstants.GetMeetings, new Features.GetMeetingsHandler());
            dispatcher.RegisterHandler(CommandConstants.GetMeetingSlots, new Features.GetMeetingSlotsHandler());
            dispatcher.RegisterHandler(CommandConstants.RevertToDraft, new Features.RevertToDraftHandler());
            dispatcher.RegisterHandler(CommandConstants.GetMeetingLogs, new Features.GetMeetingLogsHandler());
            dispatcher.RegisterHandler(CommandConstants.UpdateMeeting, new Features.UpdateMeetingHandler());
            dispatcher.RegisterHandler(CommandConstants.GetMeetingProposals, new Features.GetMeetingProposalsHandler());
            //khoi tao pheu nha dlieu cho client
            ReceiveBuffer buffer = new ReceiveBuffer();
            //mo ong de hung dl chay toi
            NetworkStream stream = client.GetStream();
            //tao byte[] lam xo hung nuoc
            byte[] data = new byte[1024];
            try
            {
                while(true)
                {
                    int bytesRead = await stream.ReadAsync(data, 0, data.Length);
                    //doc 0 byte la client ngat ket noi
                    if(bytesRead == 0)
                    {
                        Console.WriteLine($"Client {client.Client.RemoteEndPoint} da ngat ket noi");
                        break;
                    }
                    //nhoi mnag byte vua hung dc vao pheu buffer
                    buffer.Append(data, bytesRead);
                    //ktra pheu da nhan dc goi tin hoan chinh chua
                    TcpPacket? packet = buffer.ExtractPacket();
                    if (packet != null)
                    {
                        Console.WriteLine($"Da nhan duoc Command: {packet.Command}");
                        await dispatcher.DispatchAsync(packet, stream); // Gọi Dispatcher
                    }
                }
            }
            catch(Exception e)
            {
                Console.WriteLine(e.Message);
            }
            finally
            {
                client.Close();
            }
        }
    }
}
