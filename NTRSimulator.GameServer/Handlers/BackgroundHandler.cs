using NTRSimulator.Common.Networking;
using NTRSimulator.Common.Proto;
using NTRSimulator.GameServer.Services;

namespace NTRSimulator.GameServer.Handlers
{
    public sealed class BackgroundHandler(IBackgroundService backgroundService) : BackgroundHandlerBase
    {
        public override void HandleBackgroundInfo(CS_BackgroundInfo request, Connection connection)
        {
            // Upstream hardcodes background 3056 (a Springfield-skin event background), which is
            // missing from many clients' addressable catalogs and crashes the dorm lobby with an
            // InvalidKeyException + null-texture NRE storm. 1001 is the core default 3D lobby
            // background ("Img_CommandCenterBgPic_3D_1") and always resolves.
            uint backgroundId = 1001;
            var stored = connection.Account?.BackgroundId;
            if (stored > 0)
                backgroundId = stored.Value;
            connection.Send(new SC_BackgroundInfo { Background = backgroundId });
        }

        public override void HandleBackgroundChange(CS_BackgroundChange request, Connection connection)
        {
            if (connection.Account == null) return;

            if (request.BackGround != 0)
                backgroundService.SetCurrentBackground(connection.Account.Uid, request.BackGround);

            connection.Send(new SC_BackgroundChange());
        }
    }
}
