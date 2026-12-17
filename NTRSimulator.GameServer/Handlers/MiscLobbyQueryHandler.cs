using NTRSimulator.Common.Networking;
using NTRSimulator.Common.Packets;
using NTRSimulator.Common.Proto;
using NTRSimulator.Common.Protocol;

namespace NTRSimulator.GameServer.Handlers
{
    // These queries arrive while the client brings up the dorm lobby and were previously
    // dropped ("No handler ... packet dropped"), leaving the client's loading queue waiting.
    public sealed class MiscLobbyQueryHandler : IPacketHandler
    {
        [PacketHandler(MsgId.MsgCsAfkAssistantInfo, MsgId.MsgScAfkAssistantInfo)]
        public void HandleAfkAssistantInfo(CS_AfkAssistantInfo request, Connection connection)
        {
            // A fresh account has no AFK-assistant progress; an empty payload is the sane default.
            connection.Send(new SC_AfkAssistantInfo
            {
                Data = new LBMHFNEHFCP(),
            });
        }

        [PacketHandler(MsgId.MsgCsQueryNameCardGameplayOptions, MsgId.MsgScQueryNameCardGameplayOptions)]
        public void HandleQueryNameCardGameplayOptions(CS_QueryNameCardGameplayOptions request, Connection connection)
        {
            connection.Send(new SC_QueryNameCardGameplayOptions());
        }
    }
}
