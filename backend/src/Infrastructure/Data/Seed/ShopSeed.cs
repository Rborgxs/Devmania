using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

/// <summary>
/// Os 17 itens do protótipo da loja (front, services/shop.ts), com o slot e a raridade de cada um.
/// Comum, Incomum e Rara custam o preço do protótipo em ouro; Épica, Lendária e Mítica custam o
/// mesmo valor ÷ 10 em joias (Apêndice A.8). Armaduras e roupas dividem o slot Torso. A arte
/// (AssetUrl) chega com o avatar em camadas, na fase 5.
/// </summary>
public static class ShopSeed
{
    /// <summary>Ordem de desenho das camadas do avatar (seção 13.3): de trás para a frente.</summary>
    public static int LayerOf(ItemSlot slot) => slot switch
    {
        ItemSlot.Back => 10,
        ItemSlot.Feet => 20,
        ItemSlot.Torso => 30,
        ItemSlot.Head => 40,
        ItemSlot.Weapon => 50,
        _ => 0 // pets são um sprite à parte, sem camadas
    };

    public static readonly Item[] All =
    [
        Skin(1, "Espada Flamejante", "Uma lâmina forjada nas chamas do compilador.", ItemSlot.Weapon, ItemRarity.Epic, 45),
        Skin(2, "Martelo do Refactor", "Esmaga código legado com um golpe.", ItemSlot.Weapon, ItemRarity.Rare, 280),
        Skin(3, "Cajado do Debugger", "Revela bugs ocultos no reino.", ItemSlot.Weapon, ItemRarity.Legendary, 90),
        Skin(4, "Arco da Precisão", "Acerta o alvo com exatidão de tipo.", ItemSlot.Weapon, ItemRarity.Common, 90),
        Skin(5, "Elmo do Arquiteto", "Protege contra más decisões de design.", ItemSlot.Head, ItemRarity.Uncommon, 150),
        Skin(6, "Armadura de Testes", "Blinda contra regressões inesperadas.", ItemSlot.Torso, ItemRarity.Rare, 320),
        Skin(7, "Capa do Deploy Noturno", "Invisível durante deploys arriscados.", ItemSlot.Back, ItemRarity.Epic, 50),
        Skin(8, "Botas do Hot Reload", "Move-se rápido entre arquivos.", ItemSlot.Feet, ItemRarity.Common, 70),
        Pet(9, "Dragão Bebê", "Um companheiro lendário que cospe stack traces.", ItemRarity.Mythic, 200),
        Pet(10, "Lobo Sentinela", "Vigia seu código enquanto você dorme.", ItemRarity.Rare, 350),
        Pet(11, "Raposa Ágil", "Rápida como um algoritmo otimizado.", ItemRarity.Uncommon, 200),
        Pet(12, "Coruja Arcana", "Sábia em todas as linguagens.", ItemRarity.Epic, 60),
        Pet(13, "Golem de Pedra", "Construído com blocos de código robusto.", ItemRarity.Legendary, 85),
        Skin(14, "Manto do Mago Sênior", "Aumenta sua sabedoria aparente em code review.", ItemSlot.Torso, ItemRarity.Rare, 180),
        Skin(15, "Túnica do Merge Tranquilo", "Veste-se para produção sem conflitos.", ItemSlot.Torso, ItemRarity.Epic, 40),
        Skin(16, "Colete do Deploy de Sexta", "Para quem tem coragem questionável.", ItemSlot.Torso, ItemRarity.Common, 50),
        Skin(17, "Vestes do Código Limpo", "Um brilho que só aparece em código bem formatado.", ItemSlot.Torso, ItemRarity.Mythic, 150),

        // Os 10 pets da fase 5c (seção 13.4: 15 no total). Comuns a raros em ouro; épicos para cima em joias.
        Pet(18, "Gato do Terminal", "Dorme em cima do teclado nas horas mais erradas.", ItemRarity.Common, 120),
        Pet(19, "Sapo Compilador", "Coaxa a cada build que passa.", ItemRarity.Common, 90),
        Pet(20, "Coelho Ligeiro", "Pula de branch em branch sem conflito.", ItemRarity.Common, 110),
        Pet(21, "Tartaruga Paciente", "Espera o deploy terminar sem reclamar.", ItemRarity.Uncommon, 180),
        Pet(22, "Corvo Mensageiro", "Leva seus commits até o servidor mais distante.", ItemRarity.Uncommon, 220),
        Pet(23, "Morcego Noturno", "Só aparece depois da meia-noite, como os melhores bugs.", ItemRarity.Rare, 300),
        Pet(24, "Slime de Cache", "Guarda tudo o que você já viu, mesmo o que devia esquecer.", ItemRarity.Rare, 260),
        Pet(25, "Grifo Guardião", "Protege a branch principal de pushes apressados.", ItemRarity.Epic, 70),
        Pet(26, "Fênix do Rollback", "Renasce das cinzas de qualquer deploy.", ItemRarity.Legendary, 95),
        Pet(27, "Unicórnio de Código", "Dizem que só aparece para quem escreve testes.", ItemRarity.Mythic, 180)
    ];

    private static Item Skin(int id, string name, string description, ItemSlot slot, ItemRarity rarity, int price) =>
        Item.Create(id, name, description, ItemType.Skin, slot, rarity, price, LayerOf(slot));

    private static Item Pet(int id, string name, string description, ItemRarity rarity, int price) =>
        Item.Create(id, name, description, ItemType.Pet, ItemSlot.Pet, rarity, price, LayerOf(ItemSlot.Pet));
}
