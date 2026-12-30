using ClientManagement.API.DTOs;
using ClientManagement.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;

namespace ClientManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly IClientService _service;

    public ClientsController(IClientService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] ClientQuery query,
        [FromServices] IValidator<ClientQuery> validator)
    {
        await validator.ValidateAndThrowAsync(query);
        return Ok(await _service.GetPagedAsync(query));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
        => Ok(await _service.GetByIdAsync(id));

    [HttpGet("slow")]
    [RequestTimeout(2000)]
    public async Task<IActionResult> Slow(CancellationToken ct)
    {
        await Task.Delay(5000, ct);
        return Ok("done");
    }

    [HttpGet("boom")]
    public IActionResult Boom()
        => throw new InvalidOperationException("boom: test error");

    [HttpPost]
    public async Task<IActionResult> Create(
        ClientCreateDto dto,
        [FromServices] IValidator<ClientCreateDto> validator)
    {
        await validator.ValidateAndThrowAsync(dto);

        var created = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/contract")]
    public async Task<IActionResult> UploadContract(int id, IFormFile file)
    {
        var result = await _service.UploadContractAsync(id, file);
        if (result is null) return NotFound("Client not found");
        if (result == false) return BadRequest("Invalid PDF file");

        return NoContent();
    }

    [HttpGet("{id:int}/contract")]
    public async Task<IActionResult> DownloadContract(int id)
    {
        var contract = await _service.GetContractAsync(id);
        if (contract is null) return NotFound("Contract not found");

        return PhysicalFile(contract.Value.Path, "application/pdf", contract.Value.OriginalName);
    }

    [HttpDelete("{id:int}/contract")]
    public async Task<IActionResult> DeleteContract(int id)
    {
        var deleted = await _service.DeleteContractAsync(id);
        if (!deleted) return NotFound("Contract not found");

        return NoContent();
    }
}
