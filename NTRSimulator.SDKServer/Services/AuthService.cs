using NTRSimulator.Common.Manager;
using NTRSimulator.Database.Entities;
using NTRSimulator.Database.Services;
using NTRSimulator.SDKServer.Models;
using Serilog;
using System;
using System.Security.Cryptography;
using System.Text;

namespace NTRSimulator.SDKServer.Services
{
    public interface IAuthService
    {
        AutoLoginDto EmailLogin(string email, string password);

        AutoLoginDto? AutoLogin(string accessToken);

        AccountInfoDto? GetAccountInfo(string accessToken);
    }

    public class AuthService(IAccountService accountService) : IAuthService
    {
        public AutoLoginDto EmailLogin(string email, string password)
        {
            var account = accountService.GetByEmail(email);

            if (account is null)
            {
                account = CreateAccount(email, password, isGuest: false);
            }
            else
            {
                if (account.PasswordHash != HashPassword(password))
                {
                    return new AutoLoginDto
                    {
                        Code = 10004,
                        Msg = "Incorrect password",
                    };
                }

                accountService.UpdateLastLogin(account, DateTime.UtcNow);
            }

            var accessToken = PlayerSessionManager.Instance.CreateSession(account.Uid, account.IsGuest);
            return BuildLoginDto(account, accessToken);
        }

        public AutoLoginDto? AutoLogin(string accessToken)
        {
            var session = PlayerSessionManager.Instance.GetSession(accessToken);
            if (session is not null)
            {
                var live = accountService.GetByUid(session.Uid);
                if (live is null)
                    return null;

                accountService.UpdateLastLogin(live, DateTime.UtcNow);
                return BuildLoginDto(live, accessToken);
            }

            // Sessions are in-memory and tokens are re-signed per process start, so any token
            // carried over from the official server or a previous run lands here. Accept it and
            // map it to a persistent local account so the client leaves its auto-login retry loop.
            var account = GetOrCreateLocalAccount();
            var freshToken = PlayerSessionManager.Instance.CreateSession(account.Uid, account.IsGuest);
            return BuildLoginDto(account, freshToken);
        }

        public AccountInfoDto? GetAccountInfo(string accessToken)
        {
            var session = PlayerSessionManager.Instance.GetSession(accessToken);
            AccountEntity account;
            if (session is not null)
            {
                var live = accountService.GetByUid(session.Uid);
                if (live is null)
                    return null;

                account = live;
            }
            else
            {
                account = GetOrCreateLocalAccount();
            }

            return new AccountInfoDto
            {
                Code = 0,
                Msg = "OK",
                Data = new AccountInfoDto.DataDto
                {
                    Uid = (int)account.Uid,
                    Account = account.Email,
                    IsReal = 1,
                    IsGuest = account.IsGuest ? 1 : 0,
                    IsActivation = 1,
                    IsAdult = 1,
                    UnfreezeTime = 0,
                    Age = 18,
                    IdCards = string.Empty,
                    IdName = string.Empty,
                    CssToken = accessToken,
                    IsNeedSetPasswd = false,
                    UcAccountToken = accessToken,
                },
            };
        }

        private AccountEntity CreateAccount(string email, string password, bool isGuest)
        {
            var now = DateTime.UtcNow;
            return accountService.CreateAccount(email, HashPassword(password), isGuest, now);
        }

        private AccountEntity GetOrCreateLocalAccount()
        {
            // The official access token changes on every client launch, so the fallback account
            // must be fixed to keep inventory and progress stable across logins.
            const string localAccountKey = "local:default";

            var account = accountService.GetByEmail(localAccountKey);
            if (account is not null)
            {
                accountService.UpdateLastLogin(account, DateTime.UtcNow);
                return account;
            }

            Log.Information("Creating local SDK account {AccountKey}.", localAccountKey);
            return CreateAccount(localAccountKey, Guid.NewGuid().ToString(), isGuest: false);
        }

        private static AutoLoginDto BuildLoginDto(AccountEntity account, string accessToken)
        {
            return new AutoLoginDto
            {
                Code = 0,
                Msg = "OK",
                Data = new AutoLoginDto.DataDto
                {
                    AccessToken = accessToken,
                    IsReal = 1,
                    IsGuest = account.IsGuest ? 1 : 0,
                    IsActivation = 1,
                    IsAdult = 1,
                    UnfreezeTime = 0,
                    Age = 18,
                    Pi = string.Empty,
                    IsNeedSetPasswd = false,
                    UcAccountToken = accessToken,
                    Uid = (int)account.Uid,
                },
            };
        }

        private static string HashPassword(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
