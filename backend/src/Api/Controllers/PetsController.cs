using DevMania.Api.Security;
using DevMania.Application.Common;
using DevMania.Application.Features.Pets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pets")]
[Produces("application/json")]
public sealed class PetsController(PetService pets) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Pets do jogador, com fome e felicidade de agora (caem 2 por hora).")]
    [ProducesResponseType<IReadOnlyList<PetDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<PetDto>> List(CancellationToken cancellationToken) => pets.ListAsync(User.GetUserId(), cancellationToken);

    [HttpPut("{itemId:int}/name")]
    [EndpointSummary("Dá ou troca o apelido do pet (1 a 20 caracteres).")]
    [ProducesResponseType<PetDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<PetDto> Rename(int itemId, PetRenameRequest request, CancellationToken cancellationToken) =>
        pets.RenameAsync(User.GetUserId(), itemId, request.Name, cancellationToken);

    [HttpPost("{itemId:int}/care")]
    [EndpointSummary("Cuida do pet: Feed (+40 de fome, 5 de ouro) ou Play (+30 de felicidade, uma vez por hora).")]
    [ProducesResponseType<PetCareResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<PetCareResultDto> Care(int itemId, PetCareRequest request, CancellationToken cancellationToken) =>
        pets.CareAsync(User.GetUserId(), itemId, request.Action
            ?? throw AppException.Validation("invalid_action", "Escolha Feed (alimentar) ou Play (brincar)."), cancellationToken);
}
