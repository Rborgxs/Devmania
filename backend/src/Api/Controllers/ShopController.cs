using DevMania.Api.Security;
using DevMania.Application.Dtos;
using DevMania.Application.Features.Shop;
using DevMania.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DevMania.Api.Controllers;

/// <summary>
/// Loja da Oficina e inventário (seção 6). Comum, Incomum e Rara custam ouro; Épica, Lendária e
/// Mítica custam joias. Toda compra passa pelo livro-razão numa transação.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1")]
[Produces("application/json")]
public sealed class ShopController(ShopService shop) : ControllerBase
{
    /// <summary>Itens à venda, com filtros opcionais por tipo e slot, e o que o jogador já tem ou equipou.</summary>
    [HttpGet("shop/items")]
    [ProducesResponseType<IReadOnlyList<ShopItemDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<ShopItemDto>> Items([FromQuery] ItemType? type, [FromQuery] ItemSlot? slot, CancellationToken cancellationToken) =>
        shop.ListAsync(User.GetUserId(), type, slot, cancellationToken);

    /// <summary>
    /// Compra o item. Devolve o item e os saldos novos. Erros: <c>item_owned</c> (409),
    /// <c>insufficient_funds</c> (422), <c>item_not_found</c> (404), <c>concurrency_conflict</c> (409).
    /// </summary>
    [HttpPost("shop/items/{itemId:int}/purchase")]
    [ProducesResponseType<PurchaseResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public Task<PurchaseResultDto> Purchase(int itemId, CancellationToken cancellationToken) =>
        shop.PurchaseAsync(User.GetUserId(), itemId, cancellationToken);

    /// <summary>Itens do jogador e o que está equipado em cada slot.</summary>
    [HttpGet("inventory")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    public Task<InventoryDto> Inventory(CancellationToken cancellationToken) =>
        shop.InventoryAsync(User.GetUserId(), cancellationToken);

    /// <summary>Equipa um item do inventário no slot dele. Erros: <c>item_not_owned</c> (409), <c>wrong_slot</c> (400).</summary>
    [HttpPut("inventory/equipment/{slot}")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<InventoryDto> Equip(ItemSlot slot, EquipRequest request, CancellationToken cancellationToken) =>
        shop.EquipAsync(User.GetUserId(), slot, request.ItemId!.Value, cancellationToken);

    /// <summary>Deixa o slot vazio.</summary>
    [HttpDelete("inventory/equipment/{slot}")]
    [ProducesResponseType<InventoryDto>(StatusCodes.Status200OK)]
    public Task<InventoryDto> Unequip(ItemSlot slot, CancellationToken cancellationToken) =>
        shop.UnequipAsync(User.GetUserId(), slot, cancellationToken);
}
