using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

public interface IAdminUserRepository
{
    AdminUser? FindByUsername(string username);
    IReadOnlyList<AdminUser> GetAll();
    void Upsert(AdminUser user);
}
