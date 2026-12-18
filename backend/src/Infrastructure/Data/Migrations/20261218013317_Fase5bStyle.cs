using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Fase5bStyle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds");

            migrationBuilder.AddColumn<int>(
                name: "StyleTemplateId",
                table: "RecentChallenges",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StyleTemplateId",
                table: "MatchRounds",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StyleTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    League = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    ReferenceHtml = table.Column<string>(type: "mediumtext", nullable: false),
                    ViewportWidth = table.Column<int>(type: "int", nullable: false),
                    ViewportHeight = table.Column<int>(type: "int", nullable: false),
                    ReferenceImage = table.Column<byte[]>(type: "mediumblob", nullable: true),
                    RenderedAt = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StyleTemplates", x => x.Id);
                    table.CheckConstraint("CK_StyleTemplates_Viewport", "`ViewportWidth` BETWEEN 200 AND 1280 AND `ViewportHeight` BETWEEN 150 AND 960");
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "StyleTemplates",
                columns: new[] { "Id", "Description", "Difficulty", "League", "ReferenceHtml", "ReferenceImage", "RenderedAt", "Title", "ViewportHeight", "ViewportWidth" },
                values: new object[,]
                {
                    { 401, "Um cartão centralizado com avatar redondo, nome, classe e três atributos lado a lado.", 2, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#2b2135;display:flex;align-items:center;justify-content:center}.card{width:300px;background:#f4ead5;border-radius:12px;padding:20px;display:flex;flex-direction:column;align-items:center;gap:10px}.avatar{width:72px;height:72px;border-radius:50%;background:#c0533a;border:4px solid #e9b44c}h1{font-size:22px;color:#2b2135}.classe{font-size:13px;color:#7a5c3e;text-transform:uppercase;letter-spacing:2px}.stats{display:flex;gap:10px;width:100%}.stat{flex:1;background:#2b2135;color:#f4ead5;border-radius:8px;padding:8px 0;text-align:center}.stat b{display:block;font-size:18px;color:#e9b44c}.stat span{font-size:11px}</style></head><body><div class=\"card\"><div class=\"avatar\"></div><h1>Lia Ventoforte</h1><div class=\"classe\">Arqueira</div><div class=\"stats\"><div class=\"stat\"><b>18</b><span>FOR</span></div><div class=\"stat\"><b>24</b><span>AGI</span></div><div class=\"stat\"><b>12</b><span>INT</span></div></div></div></body></html>", null, null, "Cartão do herói", 360, 480 },
                    { 402, "Topo com logo à esquerda e links à direita, e três blocos de anúncio em linha.", 2, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#eef2f5}nav{height:56px;background:#1f3b4d;display:flex;align-items:center;justify-content:space-between;padding:0 20px}.logo{color:#ffd166;font-size:20px;font-weight:bold}.links{display:flex;gap:16px}.links a{color:#e0eaf0;font-size:14px;text-decoration:none}main{display:flex;gap:14px;padding:24px 20px}.box{flex:1;height:200px;border-radius:10px;padding:14px;color:#fff;font-size:15px;font-weight:bold}.a{background:#ef476f}.b{background:#06a77d}.c{background:#118ab2}</style></head><body><nav><div class=\"logo\">Guilda Ferro</div><div class=\"links\"><a>Missões</a><a>Membros</a><a>Loja</a></div></nav><main><div class=\"box a\">Caçada</div><div class=\"box b\">Torneio</div><div class=\"box c\">Mercado</div></main></body></html>", null, null, "Barra de navegação da guilda", 360, 480 },
                    { 403, "Uma coluna de itens com etiqueta de dificuldade à direita e recompensa embaixo do título.", 2, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#fdf6ec;padding:20px;display:flex;flex-direction:column;gap:12px}h1{font-size:20px;color:#5a3e2b}.item{display:flex;align-items:center;justify-content:space-between;background:#fff;border-left:6px solid #d9822b;border-radius:6px;padding:12px 14px}.item p{font-size:15px;color:#333}.item small{display:block;font-size:12px;color:#8a7766;margin-top:4px}.tag{font-size:12px;padding:4px 10px;border-radius:999px;color:#fff}.f{background:#4caf50}.m{background:#ff9800}.d{background:#e53935}</style></head><body><h1>Quadro de missões</h1><div class=\"item\"><p>Limpar o porão<small>10 de ouro</small></p><span class=\"tag f\">Fácil</span></div><div class=\"item\"><p>Escoltar a caravana<small>25 de ouro</small></p><span class=\"tag m\">Média</span></div><div class=\"item\"><p>Derrotar o dragão<small>60 de ouro</small></p><span class=\"tag d\">Difícil</span></div></body></html>", null, null, "Lista de missões", 360, 480 },
                    { 411, "Grade de 4 por 2 espaços de item com um painel de detalhes à direita.", 3, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#1b1b2f;display:flex;gap:14px;padding:20px}.grid{display:flex;flex-wrap:wrap;gap:8px;width:280px;align-content:flex-start}.slot{width:62px;height:62px;background:#2e2e4a;border:2px solid #45457a;border-radius:6px}.slot.on{background:#e43f5a;border-color:#ffb3c1}.info{flex:1;background:#f0e6d2;border-radius:8px;padding:14px;display:flex;flex-direction:column;gap:8px}.info h2{font-size:16px;color:#1b1b2f}.info p{font-size:12px;color:#555;line-height:1.4}.btn{margin-top:auto;background:#1b1b2f;color:#f0e6d2;text-align:center;padding:8px;border-radius:6px;font-size:13px}</style></head><body><div class=\"grid\"><div class=\"slot on\"></div><div class=\"slot\"></div><div class=\"slot\"></div><div class=\"slot\"></div><div class=\"slot\"></div><div class=\"slot\"></div><div class=\"slot\"></div><div class=\"slot\"></div></div><div class=\"info\"><h2>Espada Rubra</h2><p>Lâmina leve forjada em brasa viva. Ataque +12.</p><div class=\"btn\">Equipar</div></div></body></html>", null, null, "Painel de inventário", 360, 480 },
                    { 412, "Tabela de quatro jogadores com posição, nome e pontos, e o primeiro lugar destacado.", 3, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#0f4c5c;padding:24px;display:flex;flex-direction:column;gap:10px}h1{color:#fff;font-size:20px;text-align:center;margin-bottom:6px}.row{display:flex;align-items:center;gap:12px;background:#e3f2f1;border-radius:8px;padding:10px 14px}.row.top{background:#ffcb47}.pos{width:28px;height:28px;border-radius:50%;background:#0f4c5c;color:#fff;font-size:14px;display:flex;align-items:center;justify-content:center}.nome{flex:1;font-size:15px;color:#123}.pts{font-size:15px;font-weight:bold;color:#0f4c5c}</style></head><body><h1>Torneio de Inverno</h1><div class=\"row top\"><span class=\"pos\">1</span><span class=\"nome\">Morgana</span><span class=\"pts\">980</span></div><div class=\"row\"><span class=\"pos\">2</span><span class=\"nome\">Arthur</span><span class=\"pts\">870</span></div><div class=\"row\"><span class=\"pos\">3</span><span class=\"nome\">Bia</span><span class=\"pts\">760</span></div><div class=\"row\"><span class=\"pos\">4</span><span class=\"nome\">Caio</span><span class=\"pts\">655</span></div></body></html>", null, null, "Placar do torneio", 360, 480 },
                    { 413, "Formulário centralizado com dois campos, um botão largo e um rodapé com link.", 3, 4, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:linear-gradient(#3d2c2e,#1e1416);display:flex;align-items:center;justify-content:center}form{width:280px;background:#f7efe2;border-radius:14px;padding:22px;display:flex;flex-direction:column;gap:12px}h1{font-size:20px;color:#3d2c2e;text-align:center}label{font-size:12px;color:#6b5146}.field{height:36px;border:2px solid #c8b39b;border-radius:8px;background:#fff}.btn{height:40px;background:#b5462f;border-radius:8px;color:#fff;font-size:15px;font-weight:bold;display:flex;align-items:center;justify-content:center}p{font-size:12px;color:#6b5146;text-align:center}</style></head><body><form><h1>Taberna do Javali</h1><label>Usuário</label><div class=\"field\"></div><label>Senha</label><div class=\"field\"></div><div class=\"btn\">Entrar</div><p>Ainda não tem conta? Cadastre-se</p></form></body></html>", null, null, "Tela de login da taberna", 360, 480 },
                    { 501, "Grade de 3 por 2 cartões coloridos com o nome do pet embaixo de cada um.", 2, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#efe9f4;padding:20px}h1{font-size:20px;color:#4a2c6b;margin-bottom:12px}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}.pet{background:#fff;border-radius:10px;padding:10px;display:flex;flex-direction:column;align-items:center;gap:8px}.pic{width:100%;height:82px;border-radius:8px}.pet span{font-size:13px;color:#4a2c6b}</style></head><body><h1>Veterinário</h1><div class=\"grid\"><div class=\"pet\"><div class=\"pic\" style=\"background:#f28482\"></div><span>Dragão</span></div><div class=\"pet\"><div class=\"pic\" style=\"background:#84a59d\"></div><span>Lobo</span></div><div class=\"pet\"><div class=\"pic\" style=\"background:#f6bd60\"></div><span>Raposa</span></div><div class=\"pet\"><div class=\"pic\" style=\"background:#9d8df1\"></div><span>Coruja</span></div><div class=\"pet\"><div class=\"pic\" style=\"background:#8d99ae\"></div><span>Golem</span></div><div class=\"pet\"><div class=\"pic\" style=\"background:#43aa8b\"></div><span>Sapo</span></div></div></body></html>", null, null, "Galeria de pets", 360, 480 },
                    { 502, "Cabeçalho colorido com o nome e quatro números em grade 2 por 2.", 2, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#faf7ff}header{height:110px;background:#6a4c93;padding:24px;color:#fff}header h1{font-size:24px}header p{font-size:13px;opacity:.85;margin-top:6px}.grid{display:grid;grid-template-columns:1fr 1fr;gap:12px;padding:20px}.num{background:#fff;border:2px solid #e2d7f5;border-radius:10px;padding:14px}.num b{display:block;font-size:26px;color:#6a4c93}.num span{font-size:12px;color:#777}</style></head><body><header><h1>Morgana</h1><p>Ametista 2 · Mestre: Ronald</p></header><div class=\"grid\"><div class=\"num\"><b>142</b><span>Duelos</span></div><div class=\"num\"><b>61%</b><span>Vitórias</span></div><div class=\"num\"><b>874</b><span>Rating geral</span></div><div class=\"num\"><b>38</b><span>Quests</span></div></div></body></html>", null, null, "Perfil com estatísticas", 360, 480 },
                    { 503, "Duas colunas de produtos com preço em destaque e um botão de comprar em cada.", 2, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#22303c;padding:20px}.grid{display:grid;grid-template-columns:1fr 1fr;gap:14px}.produto{background:#f5f0e1;border-radius:10px;padding:12px;display:grid;grid-template-columns:52px 1fr;grid-template-rows:auto auto;gap:6px 10px}.icone{grid-row:span 2;width:52px;height:52px;border-radius:8px;background:#d4a373}.produto b{font-size:14px;color:#22303c}.preco{font-size:13px;color:#a44a3f;font-weight:bold}.comprar{grid-column:span 2;background:#22303c;color:#f5f0e1;text-align:center;font-size:12px;padding:6px;border-radius:6px}</style></head><body><div class=\"grid\"><div class=\"produto\"><div class=\"icone\"></div><b>Poção de vida</b><span class=\"preco\">15 ouro</span><div class=\"comprar\">Comprar</div></div><div class=\"produto\"><div class=\"icone\"></div><b>Corda élfica</b><span class=\"preco\">30 ouro</span><div class=\"comprar\">Comprar</div></div><div class=\"produto\"><div class=\"icone\"></div><b>Mapa antigo</b><span class=\"preco\">45 ouro</span><div class=\"comprar\">Comprar</div></div><div class=\"produto\"><div class=\"icone\"></div><b>Escudo de carvalho</b><span class=\"preco\">80 ouro</span><div class=\"comprar\">Comprar</div></div></div></body></html>", null, null, "Loja do mercador", 360, 480 },
                    { 511, "Layout em grade com barra lateral, cabeçalho e três cartões de conteúdo.", 3, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#f1f1f1;display:grid;grid-template-columns:120px 1fr;grid-template-rows:56px 1fr;height:360px}aside{grid-row:span 2;background:#2d132c;padding:14px 10px;display:flex;flex-direction:column;gap:10px}aside div{height:28px;border-radius:6px;background:#801336}aside div.on{background:#ee4540}header{background:#fff;border-bottom:2px solid #ddd;display:flex;align-items:center;padding:0 16px;font-size:18px;color:#2d132c;font-weight:bold}main{display:grid;grid-template-columns:repeat(3,1fr);gap:12px;padding:16px}.card{background:#fff;border-radius:8px;border-top:5px solid #c72c41;padding:10px;font-size:13px;color:#333}</style></head><body><aside><div class=\"on\"></div><div></div><div></div><div></div></aside><header>Masmorra</header><main><div class=\"card\">Quest fácil</div><div class=\"card\">Quest média</div><div class=\"card\">Quest difícil</div></main></body></html>", null, null, "Painel da masmorra", 360, 480 },
                    { 512, "Grade de 7 colunas com os dias e alguns blocos de treino coloridos.", 3, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#fff;padding:16px}h1{font-size:18px;color:#264653;margin-bottom:10px}.cal{display:grid;grid-template-columns:repeat(7,1fr);gap:6px}.dia{font-size:11px;color:#264653;text-align:center;font-weight:bold}.cel{height:52px;background:#f1faee;border-radius:6px;position:relative}.cel.t1{background:#2a9d8f}.cel.t2{background:#e9c46a}.cel.t3{background:#e76f51}</style></head><body><h1>Treinos de dezembro</h1><div class=\"cal\"><div class=\"dia\">D</div><div class=\"dia\">S</div><div class=\"dia\">T</div><div class=\"dia\">Q</div><div class=\"dia\">Q</div><div class=\"dia\">S</div><div class=\"dia\">S</div><div class=\"cel\"></div><div class=\"cel t1\"></div><div class=\"cel\"></div><div class=\"cel t2\"></div><div class=\"cel\"></div><div class=\"cel t1\"></div><div class=\"cel\"></div><div class=\"cel t3\"></div><div class=\"cel\"></div><div class=\"cel\"></div><div class=\"cel t1\"></div><div class=\"cel\"></div><div class=\"cel t2\"></div><div class=\"cel\"></div><div class=\"cel\"></div><div class=\"cel t2\"></div><div class=\"cel t3\"></div><div class=\"cel\"></div><div class=\"cel\"></div><div class=\"cel t1\"></div><div class=\"cel\"></div><div class=\"cel t1\"></div><div class=\"cel\"></div><div class=\"cel\"></div><div class=\"cel t3\"></div><div class=\"cel\"></div><div class=\"cel t2\"></div><div class=\"cel\"></div></div></body></html>", null, null, "Calendário de treinos", 360, 480 },
                    { 513, "Duas colunas: atributos com barras à esquerda e equipamentos em grade à direita.", 3, 5, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:480px;height:360px;overflow:hidden;background:#e8e1d3;display:grid;grid-template-columns:1fr 1fr;gap:16px;padding:18px}section{background:#fbf8f1;border-radius:10px;padding:12px}h2{font-size:15px;color:#3a2e39;margin-bottom:10px}.attr{display:grid;grid-template-columns:42px 1fr;align-items:center;gap:8px;margin-bottom:9px;font-size:12px;color:#3a2e39}.bar{height:10px;background:#d9cfc1;border-radius:5px}.bar i{display:block;height:100%;border-radius:5px;background:#8c2f39}.equip{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.equip div{height:54px;border-radius:8px;background:#3a2e39}</style></head><body><section><h2>Atributos</h2><div class=\"attr\">FOR<div class=\"bar\"><i style=\"width:70%\"></i></div></div><div class=\"attr\">AGI<div class=\"bar\"><i style=\"width:45%\"></i></div></div><div class=\"attr\">INT<div class=\"bar\"><i style=\"width:85%\"></i></div></div><div class=\"attr\">SOR<div class=\"bar\"><i style=\"width:30%\"></i></div></div></section><section><h2>Equipamento</h2><div class=\"equip\"><div></div><div></div><div></div><div></div><div></div><div></div></div></section></body></html>", null, null, "Ficha de personagem", 360, 480 },
                    { 611, "Banner, coluna de membros e área principal com notícias em grade.", 3, 6, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:640px;height:480px;overflow:hidden;background:#f4f4f9;display:grid;grid-template-columns:180px 1fr;grid-template-rows:120px 1fr;height:480px}.banner{grid-column:span 2;background:linear-gradient(90deg,#3a0ca3,#4361ee);color:#fff;padding:28px;font-size:28px;font-weight:bold}aside{background:#fff;border-right:2px solid #e0e0ee;padding:14px;display:flex;flex-direction:column;gap:10px}.membro{display:flex;align-items:center;gap:8px;font-size:13px;color:#333}.membro i{width:28px;height:28px;border-radius:50%;background:#f72585}main{padding:16px;display:grid;grid-template-columns:repeat(2,1fr);grid-auto-rows:150px;gap:14px}.noticia{background:#fff;border-radius:10px;padding:14px;border-left:6px solid #4cc9f0;font-size:14px;color:#222}.noticia.grande{grid-column:span 2;border-left-color:#f72585}</style></head><body><div class=\"banner\">Guilda dos Cristais</div><aside><div class=\"membro\"><i></i>Morgana</div><div class=\"membro\"><i></i>Arthur</div><div class=\"membro\"><i></i>Bia</div><div class=\"membro\"><i></i>Caio</div><div class=\"membro\"><i></i>Lia</div></aside><main><div class=\"noticia grande\">Torneio da guilda neste sábado</div><div class=\"noticia\">Novo membro: Lia</div><div class=\"noticia\">Recorde de bits da semana</div></main></body></html>", null, null, "Página da guilda", 480, 640 },
                    { 612, "Quatro indicadores no topo e um gráfico de barras feito só com CSS.", 3, 6, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:640px;height:480px;overflow:hidden;background:#101820;padding:20px;color:#fff}.kpis{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin-bottom:18px}.kpi{background:#1d2b38;border-radius:10px;padding:12px}.kpi b{display:block;font-size:24px;color:#fee715}.kpi span{font-size:12px;color:#9fb3c8}.chart{background:#1d2b38;border-radius:12px;height:300px;padding:20px;display:flex;align-items:flex-end;gap:16px}.chart div{flex:1;background:#fee715;border-radius:6px 6px 0 0}</style></head><body><div class=\"kpis\"><div class=\"kpi\"><b>874</b><span>Rating</span></div><div class=\"kpi\"><b>61%</b><span>Vitórias</span></div><div class=\"kpi\"><b>12</b><span>Sequência</span></div><div class=\"kpi\"><b>1.240</b><span>Bits</span></div></div><div class=\"chart\"><div style=\"height:40%\"></div><div style=\"height:65%\"></div><div style=\"height:30%\"></div><div style=\"height:80%\"></div><div style=\"height:55%\"></div><div style=\"height:95%\"></div><div style=\"height:70%\"></div></div></body></html>", null, null, "Painel de estatísticas", 480, 640 },
                    { 711, "Mosaico em grade com áreas de tamanhos diferentes, como um mapa de regiões.", 3, 7, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:640px;height:480px;overflow:hidden;background:#0b132b;padding:16px}.mapa{display:grid;grid-template-columns:repeat(4,1fr);grid-template-rows:repeat(3,1fr);gap:10px;height:448px}.r{border-radius:12px;padding:12px;font-size:14px;font-weight:bold;color:#0b132b}.a{grid-column:span 2;grid-row:span 2;background:#5bc0be}.b{background:#f4d35e}.c{background:#ee964b}.d{grid-row:span 2;background:#f95738}.e{background:#c5d86d}.f{grid-column:span 2;background:#9d4edd;color:#fff}.g{background:#e0fbfc}</style></head><body><div class=\"mapa\"><div class=\"r a\">Planícies</div><div class=\"r b\">Deserto</div><div class=\"r c\">Cânion</div><div class=\"r d\">Vulcão</div><div class=\"r e\">Bosque</div><div class=\"r f\">Montanhas de Cristal</div><div class=\"r g\">Lago</div></div></body></html>", null, null, "Mapa do reino", 480, 640 },
                    { 712, "Dois painéis de jogador nas pontas, placar no centro e o editor ocupando a parte de baixo.", 3, 7, "<!DOCTYPE html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><style>*{box-sizing:border-box;margin:0;padding:0}body{font-family:Arial,Helvetica,sans-serif;width:640px;height:480px;overflow:hidden;background:#1a1423;display:grid;grid-template-columns:1fr 160px 1fr;grid-template-rows:140px 1fr;gap:12px;padding:16px;height:480px}.jog{background:#372549;border-radius:12px;padding:14px;display:flex;align-items:center;gap:12px;color:#fff;font-size:16px}.jog i{width:60px;height:60px;border-radius:50%;background:#eacdc2}.jog.dir{flex-direction:row-reverse;text-align:right}.placar{background:#eacdc2;border-radius:12px;display:flex;align-items:center;justify-content:center;font-size:40px;font-weight:bold;color:#1a1423}.editor{grid-column:span 3;background:#0d0a12;border:2px solid #774c60;border-radius:12px;padding:16px;display:flex;flex-direction:column;gap:10px}.editor div{height:12px;border-radius:6px;background:#774c60}</style></head><body><div class=\"jog\"><i></i>Morgana</div><div class=\"placar\">1 : 1</div><div class=\"jog dir\"><i></i>Arthur</div><div class=\"editor\"><div style=\"width:60%\"></div><div style=\"width:80%\"></div><div style=\"width:45%\"></div><div style=\"width:70%\"></div><div style=\"width:30%\"></div><div style=\"width:55%\"></div></div></body></html>", null, null, "Tela de duelo", 480, 640 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecentChallenges_StyleTemplateId",
                table: "RecentChallenges",
                column: "StyleTemplateId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixProjectId` IS NOT NULL) + (`StyleTemplateId` IS NOT NULL) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRounds_StyleTemplateId",
                table: "MatchRounds",
                column: "StyleTemplateId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixVariantId` IS NOT NULL) + (`StyleTemplateId` IS NOT NULL) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_StyleTemplates_Difficulty_League",
                table: "StyleTemplates",
                columns: new[] { "Difficulty", "League" });

            migrationBuilder.AddForeignKey(
                name: "FK_MatchRounds_StyleTemplates_StyleTemplateId",
                table: "MatchRounds",
                column: "StyleTemplateId",
                principalTable: "StyleTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecentChallenges_StyleTemplates_StyleTemplateId",
                table: "RecentChallenges",
                column: "StyleTemplateId",
                principalTable: "StyleTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MatchRounds_StyleTemplates_StyleTemplateId",
                table: "MatchRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_RecentChallenges_StyleTemplates_StyleTemplateId",
                table: "RecentChallenges");

            migrationBuilder.DropTable(
                name: "StyleTemplates");

            migrationBuilder.DropIndex(
                name: "IX_RecentChallenges_StyleTemplateId",
                table: "RecentChallenges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges");

            migrationBuilder.DropIndex(
                name: "IX_MatchRounds_StyleTemplateId",
                table: "MatchRounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds");

            migrationBuilder.DropColumn(
                name: "StyleTemplateId",
                table: "RecentChallenges");

            migrationBuilder.DropColumn(
                name: "StyleTemplateId",
                table: "MatchRounds");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixProjectId` IS NOT NULL) = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixVariantId` IS NOT NULL) = 1");
        }
    }
}
