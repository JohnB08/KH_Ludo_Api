using LudoCore.Enums;

namespace LudoCore.Models.Records;

public record Player(Guid Id, string NickName, PlayerColor Color, bool Ready = false);