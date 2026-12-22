using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Shop;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DevMania.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class ShopController(ShopService shop) : ControllerBase
{
    [HttpGet("shop/items")]
    [EndpointSummary("Itens à venda, com filtros opcionais por tipo e slot, e o que o jogador já tem ou equipou.")]
    [ProducesResponseType<IReadOnlyList<ShopItemDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ShopItemDto>> Items([FromQuery] ItemType? type, [FromQuery] ItemSlot? slot, CancellationToken cancellationToken) =>
        shop.ListAsync(User.GetUserId(), type, slot, cancellationToken);

    [HttpPost("shop/items/{itemId:int}/purchase")]
    [EndpointSummary("Compra o item. Para pet, o corpo pode trazer o apelido (1 a 20 caracteres).")]
    [ProducesResponseType<PurchaseResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<PurchaseResultDto> Purchase(int itemId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PurchaseRequest? request,
        CancellationToken cancellationToken) =>
        shop.PurchaseAsync(User.GetUserId(), itemId, request?.Nickname, cancellationToken);

    [HttpGet("inventory")]
    [EndpointSummary("Itens do jogador e o que está equipado em cada slot.")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    public Task<InventoryDto> Inventory(CancellationToken cancellationToken) =>
        shop.InventoryAsync(User.GetUserId(), cancellationToken);

    [HttpPut("inventory/equipment/{slot}")]
    [EndpointSummary("Equipa um item do inventário no slot dele.")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<InventoryDto> Equip(ItemSlot slot, EquipRequest request, CancellationToken cancellationToken) =>
        shop.EquipAsync(User.GetUserId(), slot, request.ItemId!.Value, cancellationToken);

    [HttpDelete("inventory/equipment/{slot}")]
    [EndpointSummary("Deixa o slot vazio.")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    public Task<InventoryDto> Unequip(ItemSlot slot, CancellationToken cancellationToken) =>
        shop.UnequipAsync(User.GetUserId(), slot, cancellationToken);
}
