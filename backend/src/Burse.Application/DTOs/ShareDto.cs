namespace Burse.Application.DTOs;

public record ShareDto(
    string Id,
    string Name,
    decimal CurrentPrice,
    int TotalAmount);
