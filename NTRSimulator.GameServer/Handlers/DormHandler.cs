using NTRSimulator.Common.Networking;
using NTRSimulator.Common.Proto;

namespace NTRSimulator.GameServer.Handlers
{
    public sealed class DormHandler : DormHandlerBase
    {
        public override void HandleDormInfo(CS_DormInfo request, Connection connection)
        {
            // Upstream hardcodes a fully furnished dorm with character skin ids captured from an
            // old account; those asset bundles are missing from current client catalogs and crash
            // the 3D dorm lobby (InvalidKeyException + null-texture NRE storm). A fresh account
            // legitimately has an empty dorm, so send that instead.
            connection.Send(new SC_DormInfo { });
        }

        public override void HandleGetDormFormationInfo(CS_GetDormFormationInfo request, Connection connection)
        {
            connection.Send(new SC_GetDormFormationInfo
            {
                AHFNBKINDGB = { },
            });
        }

        public override void HandleEnterDorm(CS_EnterDorm request, Connection connection)
        {
            connection.Send(new SC_EnterDorm
            {
                GunId = request.GunId,
            });
        }

        public override void HandleDormSkinChange(CS_DormSkinChange request, Connection connection)
        {
            connection.Send(new SC_DormSkinChange()
            {
                GunId = request.GunId,
                CostumeId = request.CostumeId
            });
        }

    }
}
