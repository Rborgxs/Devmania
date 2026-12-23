using DevMania.Domain.Entities;
using DevMania.Domain.Enums;

namespace DevMania.Infrastructure.Data.Seed;

public static class ShopSeed
{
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
        Skin(1, "Espada Flamejante", "Uma lâmina forjada nas chamas do compilador.", ItemSlot.Weapon, ItemRarity.Epic, 45).Retire(),
        Skin(2, "Martelo do Refactor", "Esmaga código legado com um golpe.", ItemSlot.Weapon, ItemRarity.Rare, 280).Retire(),
        Skin(3, "Cajado do Debugger", "Revela bugs ocultos no reino.", ItemSlot.Weapon, ItemRarity.Legendary, 90).Retire(),
        Skin(4, "Arco da Precisão", "Acerta o alvo com exatidão de tipo.", ItemSlot.Weapon, ItemRarity.Common, 90).Retire(),
        Skin(5, "Elmo do Arquiteto", "Protege contra más decisões de design.", ItemSlot.Head, ItemRarity.Uncommon, 150).Retire(),
        Skin(6, "Armadura de Testes", "Blinda contra regressões inesperadas.", ItemSlot.Torso, ItemRarity.Rare, 320).Retire(),
        Skin(7, "Capa do Deploy Noturno", "Invisível durante deploys arriscados.", ItemSlot.Back, ItemRarity.Epic, 50).Retire(),
        Skin(8, "Botas do Hot Reload", "Move-se rápido entre arquivos.", ItemSlot.Feet, ItemRarity.Common, 70).Retire(),
        Pet(9, "Dragão Bebê", "Um companheiro lendário que cospe stack traces.", ItemRarity.Mythic, 200).Retire(),
        Pet(10, "Lobo Sentinela", "Vigia seu código enquanto você dorme.", ItemRarity.Rare, 350).Retire(),
        Pet(11, "Raposa Ágil", "Rápida como um algoritmo otimizado.", ItemRarity.Uncommon, 200).Retire(),
        Pet(12, "Coruja Arcana", "Sábia em todas as linguagens.", ItemRarity.Epic, 60).Retire(),
        Pet(13, "Golem de Pedra", "Construído com blocos de código robusto.", ItemRarity.Legendary, 85).Retire(),
        Skin(14, "Manto do Mago Sênior", "Aumenta sua sabedoria aparente em code review.", ItemSlot.Torso, ItemRarity.Rare, 180).Retire(),
        Skin(15, "Túnica do Merge Tranquilo", "Veste-se para produção sem conflitos.", ItemSlot.Torso, ItemRarity.Epic, 40).Retire(),
        Skin(16, "Colete do Deploy de Sexta", "Para quem tem coragem questionável.", ItemSlot.Torso, ItemRarity.Common, 50).Retire(),
        Skin(17, "Vestes do Código Limpo", "Um brilho que só aparece em código bem formatado.", ItemSlot.Torso, ItemRarity.Mythic, 150).Retire(),

        Pet(18, "Gato do Terminal", "Dorme em cima do teclado nas horas mais erradas.", ItemRarity.Common, 120).Retire(),
        Pet(19, "Sapo Compilador", "Coaxa a cada build que passa.", ItemRarity.Common, 90).Retire(),
        Pet(20, "Coelho Ligeiro", "Pula de branch em branch sem conflito.", ItemRarity.Common, 110).Retire(),
        Pet(21, "Tartaruga Paciente", "Espera o deploy terminar sem reclamar.", ItemRarity.Uncommon, 180).Retire(),
        Pet(22, "Corvo Mensageiro", "Leva seus commits até o servidor mais distante.", ItemRarity.Uncommon, 220).Retire(),
        Pet(23, "Morcego Noturno", "Só aparece depois da meia-noite, como os melhores bugs.", ItemRarity.Rare, 300).Retire(),
        Pet(24, "Slime de Cache", "Guarda tudo o que você já viu, mesmo o que devia esquecer.", ItemRarity.Rare, 260).Retire(),
        Pet(25, "Grifo Guardião", "Protege a branch principal de pushes apressados.", ItemRarity.Epic, 70).Retire(),
        Pet(26, "Fênix do Rollback", "Renasce das cinzas de qualquer deploy.", ItemRarity.Legendary, 95).Retire(),
        Pet(27, "Unicórnio de Código", "Dizem que só aparece para quem escreve testes.", ItemRarity.Mythic, 180).Retire(),

        // Skins fixas (o id do manifest fica em AssetUrl). Nível 1 é brinde; 2 custa ouro; 3, joias.
        Item.CreateStarter(28, "Cavaleiro", "O escudeiro do reino, pronto para o primeiro duelo.", ItemSlot.Skin, "cavaleiro-1"),
        Item.CreateStarter(29, "Vampiro", "Programa melhor depois da meia-noite.", ItemSlot.Skin, "monstro-1"),
        Item.CreateStarter(30, "Orc", "Resolve tudo na força bruta, inclusive os loops.", ItemSlot.Skin, "orc-1"),
        Character(31, "Cavaleiro de Prata", "Armadura polida por mil code reviews.", ItemRarity.Rare, 120, "cavaleiro-2"),
        Character(32, "Vampiro Ancião", "Viu nascer e morrer três frameworks.", ItemRarity.Rare, 120, "monstro-2"),
        Character(33, "Orc Guerreiro", "Derruba bugs com um golpe só.", ItemRarity.Rare, 120, "orc-2"),
        Character(34, "Cavaleiro Real", "Guarda a branch principal do rei.", ItemRarity.Epic, 12, "cavaleiro-3"),
        Character(35, "Vampiro Lorde", "Domina a noite e o deploy de sexta.", ItemRarity.Epic, 12, "monstro-3"),
        Character(36, "Orc Chefe", "Comanda a horda do refactor.", ItemRarity.Epic, 12, "orc-3"),

        // Pets da fazenda (o id do manifest fica em AssetUrl), todos em ouro.
        Pet(37, "Touro", "Teimoso como um merge conflict.", ItemRarity.Rare, 120, "touro"),
        Pet(38, "Bezerro", "Ainda está aprendendo a andar, como o seu primeiro for.", ItemRarity.Uncommon, 80, "bezerro"),
        Pet(39, "Pintinho", "Pequeno, mas pia a cada teste que passa.", ItemRarity.Common, 40, "pintinho"),
        Pet(40, "Cordeiro", "Segue você para qualquer branch.", ItemRarity.Uncommon, 60, "cordeiro"),
        Pet(41, "Porquinho", "Adora uma lama de código legado.", ItemRarity.Uncommon, 60, "porquinho"),
        Pet(42, "Galo", "Canta quando o build quebra.", ItemRarity.Common, 50, "galo"),
        Pet(43, "Ovelha", "Conta linhas de código para dormir.", ItemRarity.Rare, 90, "ovelha"),
        Pet(44, "Peru", "Desconfia de qualquer dezembro.", ItemRarity.Uncommon, 70, "peru"),
        // Gato fora da loja (pedido do jogo); quem já comprou continua com ele.
        Pet(45, "Gato", "Nasceu num vaso e nunca mais saiu de perto.", ItemRarity.Rare, 100, "gato").Retire()
    ];

    private static Item Skin(int id, string name, string description, ItemSlot slot, ItemRarity rarity, int price) =>
        Item.Create(id, name, description, ItemType.Skin, slot, rarity, price, LayerOf(slot));

    private static Item Character(int id, string name, string description, ItemRarity rarity, int price, string asset) =>
        Item.Create(id, name, description, ItemType.Skin, ItemSlot.Skin, rarity, price, 0, asset);

    private static Item Pet(int id, string name, string description, ItemRarity rarity, int price, string? asset = null) =>
        Item.Create(id, name, description, ItemType.Pet, ItemSlot.Pet, rarity, price, LayerOf(ItemSlot.Pet), asset);
}
