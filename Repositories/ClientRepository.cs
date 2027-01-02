using AutoMapper;
using AutoMapper.QueryableExtensions;
using ClientManagement.API.Data;
using ClientManagement.API.DTOs;
using ClientManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace ClientManagement.API.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly AppDbContext _db;
    private readonly IMapper _mapper;

    public ClientRepository(AppDbContext db, IMapper mapper)
    {
        _db = db;
        _mapper = mapper;
    }

    public async Task<PagedResult<ClientReadDto>> GetPagedAsync(ClientQuery query)
    {
        var page = query.Page;
        var pageSize = query.PageSize;

        IQueryable<Client> clients = _db.Clients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            clients = clients.Where(c =>
                c.FullName.Contains(search) ||
                c.Email.Contains(search));
        }

        if (query.RegisteredFrom.HasValue)
            clients = clients.Where(c => c.RegistrationDate >= query.RegisteredFrom.Value);

        if (query.RegisteredTo.HasValue)
        {
            var toExclusive = query.RegisteredTo.Value.Date.AddDays(1);
            clients = clients.Where(c => c.RegistrationDate < toExclusive);
        }

        var desc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);

        var sorted = query.SortBy?.ToLower() switch
        {
            "fullname" => desc ? clients.OrderByDescending(c => c.FullName) : clients.OrderBy(c => c.FullName),
            "email" => desc ? clients.OrderByDescending(c => c.Email) : clients.OrderBy(c => c.Email),
            "registrationdate" => desc ? clients.OrderByDescending(c => c.RegistrationDate) : clients.OrderBy(c => c.RegistrationDate),
            _ => desc ? clients.OrderByDescending(c => c.Id) : clients.OrderBy(c => c.Id)
        };

        var totalCount = await clients.CountAsync();

        var items = await sorted
            .ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ProjectTo<ClientReadDto>(_mapper.ConfigurationProvider)
            .ToListAsync();

        return new PagedResult<ClientReadDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public Task<Client?> GetByIdAsync(int id)
        => _db.Clients.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => _db.Clients.AnyAsync(c => c.Email == email, ct);

    public async Task AddAsync(Client client)
        => await _db.Clients.AddAsync(client);

    public Task SaveChangesAsync()
        => _db.SaveChangesAsync();
}
