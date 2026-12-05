namespace Burse.Application.DTOs;

public sealed record TraderDto(
    string Id,
    string Name,
    decimal Money);
