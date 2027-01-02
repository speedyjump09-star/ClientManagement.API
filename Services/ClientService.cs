using AutoMapper;
using ClientManagement.API.DTOs;
using ClientManagement.API.ErrorHandling;
using ClientManagement.API.Models;
using ClientManagement.API.Repositories;

namespace ClientManagement.API.Services;

public class ClientService : IClientService
{
    private readonly IClientRepository _repo;
    private readonly IMapper _mapper;
    private readonly IFileStorageService _files;
    private readonly TimeProvider _time;

    public ClientService(
        IClientRepository repo,
        IMapper mapper,
        IFileStorageService files,
        TimeProvider time)
    {
        _repo = repo;
        _mapper = mapper;
        _files = files;
        _time = time;
    }

    public Task<PagedResult<ClientReadDto>> GetPagedAsync(ClientQuery query)
        => _repo.GetPagedAsync(query);

    public async Task<ClientReadDto> GetByIdAsync(int id)
    {
        var client = await _repo.GetByIdAsync(id)
            ?? throw new NotFoundException("Client not found");

        return _mapper.Map<ClientReadDto>(client);
    }

    public async Task<ClientReadDto> CreateAsync(ClientCreateDto dto)
    {
        var client = _mapper.Map<Client>(dto);
        client.RegistrationDate = _time.GetUtcNow().UtcDateTime;

        await _repo.AddAsync(client);
        await _repo.SaveChangesAsync();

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

        var client = await _repo.GetByIdAsync(id);
        if (client is null)
            return null;

        var newFileName = await _files.SaveAsync(file);
        var oldFileName = client.ContractFileName;

        client.ContractFileName = newFileName;
        client.ContractOriginalName = Path.GetFileName(file.FileName);
        await _repo.SaveChangesAsync();

        if (!string.IsNullOrEmpty(oldFileName))
            _files.Delete(oldFileName);

        return true;
    }

    public async Task<(string Path, string OriginalName)?> GetContractAsync(int id)
    {
        var client = await _repo.GetByIdAsync(id);
        if (client is null || string.IsNullOrEmpty(client.ContractFileName))
            return null;

        var path = _files.GetPath(client.ContractFileName);
        if (!File.Exists(path))
            return null;

        return (path, client.ContractOriginalName ?? "contract.pdf");
    }

    public async Task<bool> DeleteContractAsync(int id)
    {
        var client = await _repo.GetByIdAsync(id);
        if (client is null || string.IsNullOrEmpty(client.ContractFileName))
            return false;

        var oldFileName = client.ContractFileName;
        client.ContractFileName = null;
        client.ContractOriginalName = null;
        await _repo.SaveChangesAsync();

        _files.Delete(oldFileName);
        return true;
    }
}
