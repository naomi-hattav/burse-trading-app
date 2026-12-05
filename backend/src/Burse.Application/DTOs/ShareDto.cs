namespace Burse.Application.DTOs;

public sealed record ShareDto(
    string Id,
    string Name,
    decimal CurrentPrice,
    int TotalAmount);
