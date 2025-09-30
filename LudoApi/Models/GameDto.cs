namespace LudoApi.Models;

public record GameDto(
    Guid Id,
    IEnumerable<string> NickNames,
    int PlayerCount
    );