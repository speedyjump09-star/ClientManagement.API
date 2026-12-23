using AutoMapper;
using AutoMapper.QueryableExtensions;
using ClientManagement.API.Data;
using ClientManagement.API.DTOs;
using ClientManagement.API.ErrorHandling;
using ClientManagement.API.Models;
using Microsoft.EntityFrameworkCore;

namespace ClientManagement.API.Services;

public class ClientService : IClientService
{
    private readonly AppDbContext _db;
    private readonly IMapper _mapper;
    private readonly IFileStorageService _files;

    public ClientService(AppDbContext db, IMapper mapper, IFileStorageService files)
    {
        _db = db;
        _mapper = mapper;
        _files = files;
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
        {
            clients = clients.Where(c => c.RegistrationDate >= query.RegisteredFrom.Value);
        }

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

    public async Task<ClientReadDto> GetByIdAsync(int id)
    {
        var client = await _db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException("Client not found");

        return _mapper.Map<ClientReadDto>(client);
    }

    public async Task<ClientReadDto> CreateAsync(ClientCreateDto dto)
    {
        var client = _mapper.Map<Client>(dto);
        client.RegistrationDate = DateTime.UtcNow;

        _db.Clients.Add(client);
        await _db.SaveChangesAsync();

        return _mapper.Map<ClientReadDto>(client);
    }

    public async Task<bool?> UploadContractAsync(int id, IFormFile file)
    {
        if (file is null || file.Length == 0 || file.Length > 5 * 1024 * 1024)
            return false;

        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            return false;

        var header = new byte[4];
        using (var stream = file.OpenReadStream())
        {
            var read = stream.ReadAtLeast(header, 4, throwOnEndOfStream: false);
            var isPdf = read == 4 && header.SequenceEqual("%PDF"u8.ToArray());
            if (!isPdf)
                return false;
        }

        var client = await _db.Clients.FindAsync(id);
        if (client is null)
            return null;

        var newFileName = await _files.SaveAsync(file);
        var oldFileName = client.ContractFileName;

        client.ContractFileName = newFileName;
        client.ContractOriginalName = Path.GetFileName(file.FileName);
        await _db.SaveChangesAsync();

        if (!string.IsNullOrEmpty(oldFileName))
            _files.Delete(oldFileName);

        return true;
    }

    public async Task<(string Path, string OriginalName)?> GetContractAsync(int id)
    {
        var client = await _db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (client is null || string.IsNullOrEmpty(client.ContractFileName))
            return null;

        var path = _files.GetPath(client.ContractFileName);
        if (!File.Exists(path))
            return null;

        return (path, client.ContractOriginalName ?? "contract.pdf");
    }

    public async Task<bool> DeleteContractAsync(int id)
    {
        var client = await _db.Clients.FindAsync(id);
        if (client is null || string.IsNullOrEmpty(client.ContractFileName))
            return false;

        var oldFileName = client.ContractFileName;
        client.ContractFileName = null;
        client.ContractOriginalName = null;
        await _db.SaveChangesAsync();

        _files.Delete(oldFileName);
        return true;
    }
}
