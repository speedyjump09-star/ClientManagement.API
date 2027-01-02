using ClientManagement.API.DTOs;
using ClientManagement.API.Models;

namespace ClientManagement.API.Repositories;

public interface IClientRepository
{
    Task<PagedResult<ClientReadDto>> GetPagedAsync(ClientQuery query);
    Task<Client?> GetByIdAsync(int id);
    Task AddAsync(Client client);
    Task SaveChangesAsync();
}
