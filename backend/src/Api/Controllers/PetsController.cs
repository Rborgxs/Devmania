using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Features.Pets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>Veterinário (seção 13.4): os pets do jogador, com fome e felicidade, e o cuidado.</summary>
[ApiController]
[Authorize]
[Route("api/v1/pets")]
[Produces("application/json")]
public sealed class PetsController(PetService pets) : ControllerBase
{
    /// <summary>Pets do jogador, com fome e felicidade de agora (caem 2 por hora).</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PetDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<PetDto>> List(CancellationToken cancellationToken) => pets.ListAsync(User.GetUserId(), cancellationToken);

    /// <summary>
    /// Cuida do pet: <c>Feed</c> (+40 de fome, 5 de ouro) ou <c>Play</c> (+30 de felicidade, uma vez por hora).
    /// Erros: <c>pet_not_owned</c> (404), <c>insufficient_funds</c> (422), <c>pet_tired</c> (422).
    /// </summary>
    [HttpPost("{itemId:int}/care")]
    [ProducesResponseType<PetCareResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<PetCareResultDto> Care(int itemId, PetCareRequest request, CancellationToken cancellationToken) =>
        pets.CareAsync(User.GetUserId(), itemId, request.Action
            ?? throw AppException.Validation("invalid_action", "Escolha Feed (alimentar) ou Play (brincar)."), cancellationToken);
}
