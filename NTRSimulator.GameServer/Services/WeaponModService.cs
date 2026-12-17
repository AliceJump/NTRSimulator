using NTRSimulator.Common.Table;
using NTRSimulator.Database.Entities;
using NTRSimulator.Database.Repositories;
using NTRSimulator.Database.Services;

namespace NTRSimulator.GameServer.Services
{
    public sealed class WeaponModService(
        IWeaponModRepository weaponModRepository,
        IAccountService accountService,
        ITableService tableService) : IWeaponModService
    {
        public void AddAllWeaponMods(uint accountUid)
        {
            var account = accountService.GetByUid(accountUid)
                ?? throw new InvalidOperationException($"Account with uid '{accountUid}' was not found.");
            List<WeaponModData> modData = tableService.GetTable<WeaponModData>();
            var existingModIds = new HashSet<uint>(account.WeaponMods.Select(m => m.WeaponModId));

            var newMods = modData
                .Where(d => d.Id != 0 && !existingModIds.Contains(d.Id))
                .Select(d => new WeaponModEntity
                {
                    WeaponModId = d.Id,
                    Uid = GenerateUid(),
                    Level = 0,
                    Field5 = 0,
                    Field6 = 0,
                    Field7 = 0,
                })
                .ToList();

            account.AddWeaponMods(newMods);
            weaponModRepository.SaveChanges();
        }

        public WeaponModEntity[] GetPlayerWeaponMods(uint accountUid)
        {
            var account = accountService.GetByUid(accountUid)
                ?? throw new InvalidOperationException($"Account with uid '{accountUid}' was not found.");
            return account.WeaponMods.ToArray();
        }

        public void AddWeaponMod(uint accountUid, WeaponModEntity weaponMod)
        {
            var account = accountService.GetByUid(accountUid)
                ?? throw new InvalidOperationException($"Account with uid '{accountUid}' was not found.");
            account.WeaponMods.Add(weaponMod);
            weaponModRepository.SaveChanges();
        }

        public bool RemoveWeaponMod(uint accountUid, WeaponModEntity weaponMod)
        {
            var account = accountService.GetByUid(accountUid)
                ?? throw new InvalidOperationException($"Account with uid '{accountUid}' was not found.");
            if (!account.WeaponMods.Remove(weaponMod))
                return false;

            weaponModRepository.SaveChanges();
            return true;
        }

        // Uid carries a global unique index and must stay valid across server restarts,
        // so a random 64-bit id is used instead of a process-local counter. The top bit is
        // cleared because the column is stored as bigint.
        private static ulong GenerateUid()
        {
            Span<byte> bytes = stackalloc byte[8];
            System.Security.Cryptography.RandomNumberGenerator.Fill(bytes);
            ulong value = BitConverter.ToUInt64(bytes) & 0x7FFF_FFFF_FFFF_FFFF;
            return value == 0 ? 1 : value;
        }
    }

    public interface IWeaponModService : IGameService
    {
        WeaponModEntity[] GetPlayerWeaponMods(uint accountUid);
        void AddWeaponMod(uint accountUid, WeaponModEntity weaponMod);
        bool RemoveWeaponMod(uint accountUid, WeaponModEntity weaponMod);
        void AddAllWeaponMods(uint accountUid);
    }
}
