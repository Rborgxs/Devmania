using System.ComponentModel.DataAnnotations;
using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Application.Dtos;

public sealed record MasterTraitDto(string Icon, string Label);

public sealed record MasterDto(int Id, string Name, string Title, string Description, string ImageUrl, IReadOnlyList<MasterTraitDto> Traits)
{
    public static MasterDto From(Master master) => new(
        master.Id, master.Name, master.Title, master.Description, master.ImageUrl,
        master.Traits.Select(t => new MasterTraitDto(t.Icon, t.Label)).ToList());
}

/// <summary>Liga do jogador; <see cref="League"/> é nulo até terminar a colocação.</summary>
public sealed record PlayerLeagueDto(League? League, int? Division, bool PlacementDone, bool RatingVisible);

/// <summary>
/// Ratings por modo e o geral. Nas ligas da base o rating fica oculto (seção 5.1), então os
/// valores vêm nulos e só <see cref="PlayerMeResponse.League"/> indica isso.
/// </summary>
public sealed record PlayerRatingsDto(int? Fit, int? Fix, int? Style, double? Overall);

public sealed record PlayerMeResponse(
    Guid UserId,
    string UserName,
    string Email,
    string DisplayName,
    string? Bio,
    ProgrammingLanguage PreferredLanguage,
    MasterDto? Master,
    int Gold,
    int Jewels,
    PlayerLeagueDto League,
    PlayerRatingsDto Ratings);

/// <summary>Campos nulos ficam como estão.</summary>
public sealed record UpdatePlayerRequest
{
    [MaxLength(40, ErrorMessage = "O nome de exibição pode ter no máximo 40 caracteres.")]
    public string? DisplayName { get; init; }

    [MaxLength(280, ErrorMessage = "A bio pode ter no máximo 280 caracteres.")]
    public string? Bio { get; init; }

    public ProgrammingLanguage? PreferredLanguage { get; init; }

    public int? MasterId { get; init; }
}
