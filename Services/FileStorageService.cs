namespace ClientManagement.API.Services;

public class FileStorageService : IFileStorageService
{
    private readonly string _folder;

    public FileStorageService(IWebHostEnvironment env)
    {
        _folder = Path.Combine(env.ContentRootPath, "Uploads");
        Directory.CreateDirectory(_folder);
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{ext}";

        await using var stream = File.Create(GetPath(fileName));
        await file.CopyToAsync(stream);

        return fileName;
    }

    public string GetPath(string fileName) => Path.Combine(_folder, fileName);

    public void Delete(string fileName)
    {
        var path = GetPath(fileName);
        if (File.Exists(path))
            File.Delete(path);
    }
}
