// Trilhas da Biblioteca: conteúdo estático (sem backend). Os vídeos são reais, conferidos pelo
// oEmbed do YouTube (id, título e canal); as páginas são documentações e práticas conhecidas.

export type LinkTag = 'OFICIAL' | 'YOUTUBE' | 'ALURA' | 'PRÁTICA';

export interface VideoLink {
  kind: 'video';
  id: string;
  title: string;
  channel: string;
  tag: 'YOUTUBE';
}

export interface PageLink {
  kind: 'page';
  title: string;
  url: string;
  description: string;
  tag: LinkTag;
}

export type StudyLink = VideoLink | PageLink;

export interface TrailModule {
  title: string;
  summary: string;
  docs: StudyLink[];
  videos: StudyLink[];
  practice: StudyLink[];
}

export interface Trail {
  id: string;
  sigla: string;
  color: string;
  ink: string;
  name: string;
  description: string;
  topics: string[];
  hours: number;
  modules: TrailModule[];
}

export function linkUrl(link: StudyLink): string {
  return link.kind === 'video' ? `https://www.youtube.com/watch?v=${link.id}` : link.url;
}

// Chave do item no checklist: o mesmo link pode aparecer em módulos diferentes.
export function linkKey(moduleIndex: number, link: StudyLink): string {
  return `${moduleIndex}|${linkUrl(link)}`;
}

export function moduleLinks(module: TrailModule): StudyLink[] {
  return [...module.docs, ...module.videos, ...module.practice];
}

export function isInternal(link: StudyLink): boolean {
  return link.kind === 'page' && link.url.startsWith('/');
}

export function thumbnailUrl(link: VideoLink): string {
  return `https://img.youtube.com/vi/${link.id}/hqdefault.jpg`;
}

export function linkDomain(link: StudyLink): string {
  if (isInternal(link)) return 'devmania';
  return new URL(linkUrl(link)).hostname.replace(/^www\./, '');
}

export function faviconUrl(link: PageLink): string | null {
  return isInternal(link) ? null : `${new URL(link.url).origin}/favicon.ico`;
}

const video = (id: string, title: string, channel: string): VideoLink => ({ kind: 'video', id, title, channel, tag: 'YOUTUBE' });
const page = (tag: LinkTag) => (title: string, url: string, description: string): PageLink =>
  ({ kind: 'page', title, url, description, tag });
const doc = page('OFICIAL');
const practice = page('PRÁTICA');
const alura = page('ALURA');

const MDN = 'https://developer.mozilla.org/pt-BR/docs';
const LEARN = 'https://learn.microsoft.com/pt-br';
const FCC = practice('freeCodeCamp em português', 'https://www.freecodecamp.org/portuguese/learn',
  'Exercícios interativos e certificados gratuitos no navegador.');
const GITHUB_SKILLS = practice('GitHub Skills: cursos práticos', 'https://skills.github.com/',
  'Cursos curtos feitos dentro de um repositório seu no GitHub.');
const MASMORRA_GIT = practice('Prática de git no terminal da Masmorra', '/masmorra',
  'Treine os comandos do git no terminal do próprio DevMania.');
const SQLBOLT = practice('SQLBolt', 'https://sqlbolt.com/', 'Lições curtas de SQL com exercícios direto no navegador.');
const PRO_GIT = doc('Pro Git em português', 'https://git-scm.com/book/pt-br/v2', 'O livro oficial do git, gratuito e completo.');
const GITHUB_START = doc('GitHub Docs: primeiros passos', 'https://docs.github.com/pt/get-started',
  'Conta, repositórios e o fluxo básico do GitHub.');
const GITHUB_PAGES = doc('GitHub Pages', 'https://docs.github.com/pt/pages', 'Publique um site estático direto do seu repositório.');
const JS_GUIDE = doc('MDN: guia de JavaScript', `${MDN}/Web/JavaScript/Guide`, 'O guia completo da linguagem, do básico ao avançado.');
const FRONT_ALURA = alura('Formação Front-end', 'https://www.alura.com.br/formacao-front-end',
  'Formação paga da Alura com HTML, CSS e JavaScript.');
const CSHARP_LEARN = practice('Microsoft Learn: introdução ao C#', `${LEARN}/training/paths/get-started-c-sharp-part-1/`,
  'Módulos gratuitos com exercícios no navegador.');
const CSHARP_DOCS = practice('Microsoft Learn: C#', `${LEARN}/dotnet/csharp/`, 'Tutoriais e exemplos oficiais da linguagem.');
const FIRST_API = `${LEARN}/aspnet/core/tutorials/first-web-api`;
const PY_TUTORIAL = doc('Tutorial do Python', 'https://docs.python.org/pt-br/3/tutorial/index.html',
  'O tutorial oficial, traduzido para o português.');
const PANDAS_START = doc('pandas: primeiros passos', 'https://pandas.pydata.org/docs/getting_started/index.html',
  'Instalação e os conceitos básicos de DataFrame.');
const FRONT_ROADMAP = practice('Roadmap de front-end', 'https://roadmap.sh/frontend', 'Mapa do que estudar para a área de front-end.');

export const TRAILS: Trail[] = [
  {
    id: 'front-end-js',
    sigla: 'JS',
    color: '#f0d64a',
    ink: '#2b1d12',
    name: 'Front-end com JavaScript',
    description: 'Aprenda a criar páginas e aplicações web do zero até um projeto publicado.',
    topics: ['Lógica', 'JavaScript', 'Git', 'HTML e CSS', 'DOM', 'APIs'],
    hours: 30,
    modules: [
      {
        title: 'Lógica de programação',
        summary: 'Variáveis, condições, laços e como quebrar um problema em passos.',
        docs: [doc('MDN: primeiros passos com JavaScript', `${MDN}/Learn/JavaScript/First_steps`,
          'Variáveis, operadores e condições com exemplos.')],
        videos: [
          video('8mei6uVttho', 'Introdução a Algoritmos - Curso de Algoritmos #01', 'Curso em Vídeo'),
          video('gMxQ8vxH9Vk', 'Lógica de programação, por onde começar?', 'Attekita Dev')
        ],
        practice: [FCC]
      },
      {
        title: 'JavaScript básico',
        summary: 'Tipos, funções, arrays e objetos na linguagem do navegador.',
        docs: [JS_GUIDE],
        videos: [video('i6Oi-YtXnAU', 'Curso Javascript Completo [Iniciantes] + 14 Mini-Projetos', 'Dev Aprender'), FRONT_ALURA],
        practice: [FCC]
      },
      {
        title: 'Git e GitHub',
        summary: 'Commits, branches e pull requests.',
        docs: [PRO_GIT, GITHUB_START],
        videos: [
          video('-l4Aa8wef8s', 'Aprenda Git e Github em 5 minutos', 'Igor Mucharski'),
          video('RNbKd8cD0LI', 'Curso gratuito Git e Github #14 - Fazendo Pull Request (PR)', 'Tiago Matos')
        ],
        practice: [GITHUB_SKILLS, MASMORRA_GIT]
      },
      {
        title: 'HTML e CSS',
        summary: 'Estrutura da página, estilos, flexbox e layout responsivo.',
        docs: [
          doc('MDN: aprenda HTML', `${MDN}/Learn/HTML`, 'Tags, estrutura e semântica de uma página.'),
          doc('MDN: aprenda CSS', `${MDN}/Learn/CSS`, 'Seletores, caixas, flexbox e grid.')
        ],
        videos: [video('wx5Be8G8Zbo', 'Aprenda HTML e CSS em 40 Minutos - Tutorial para Iniciantes', 'Gustavo Campelo'), FRONT_ALURA],
        practice: [practice('Flexbox Froggy', 'https://flexboxfroggy.com/#pt-br', 'Jogo de sapos para aprender flexbox.'), FCC]
      },
      {
        title: 'DOM e eventos',
        summary: 'Ler e mudar a página com JavaScript e reagir a cliques e teclas.',
        docs: [
          doc('MDN: DOM', `${MDN}/Web/API/Document_Object_Model`, 'Como o JavaScript enxerga e altera a página.'),
          doc('MDN: introdução a eventos', `${MDN}/Learn/JavaScript/Building_blocks/Events`, 'Cliques, teclas e listeners.')
        ],
        videos: [video('Cq0UFeEY6mM', 'Aprenda EVENTOS no JAVASCRIPT em 6 Minutos', 'DevZito')],
        practice: [FCC]
      },
      {
        title: 'Assíncrono e APIs',
        summary: 'Promises, async/await e fetch para conversar com um servidor.',
        docs: [
          doc('MDN: Promise', `${MDN}/Web/JavaScript/Reference/Global_Objects/Promise`, 'Valores que chegam depois, com then e catch.'),
          doc('MDN: Fetch API', `${MDN}/Web/API/Fetch_API`, 'Requisições HTTP direto do navegador.')
        ],
        videos: [video('7zRNAcXS_ns', 'Aprenda a usar Async Await em JavaScript de forma fácil', 'DevZito')],
        practice: [FCC]
      },
      {
        title: 'Testes automatizados',
        summary: 'Escrever testes que garantem que o código continua funcionando.',
        docs: [
          doc('Jest: primeiros passos', 'https://jestjs.io/pt-BR/docs/getting-started', 'Instale o Jest e escreva o primeiro teste.'),
          doc('Vitest: guia', 'https://vitest.dev/guide/', 'Testes rápidos para projetos com Vite.')
        ],
        videos: [video('yV_61piC-nM', 'Testes Unitários do Zero (JavaScript + Jest)', 'Manual do Front')],
        practice: [FRONT_ROADMAP]
      },
      {
        title: 'Projeto final',
        summary: 'Uma aplicação completa publicada no GitHub Pages.',
        docs: [GITHUB_PAGES],
        videos: [video('sMPpv7lXkK8', 'Criando um projeto e entendendo a estrutura do TanStack Start', 'Rocketseat')],
        practice: [GITHUB_SKILLS]
      }
    ]
  },
  {
    id: 'algoritmos',
    sigla: 'JS',
    color: '#f0d64a',
    ink: '#2b1d12',
    name: 'Algoritmos para duelos',
    description: 'Estruturas de dados e técnicas para vencer mais rápido na Arena.',
    topics: ['Complexidade', 'Ordenação', 'Busca', 'Recursão'],
    hours: 20,
    modules: [
      {
        title: 'Complexidade',
        summary: 'Notação Big O: quanto o algoritmo cresce com a entrada.',
        docs: [doc('MDN: Array (métodos e custo)', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array`,
          'Os métodos de array e o que cada um percorre.')],
        videos: [video('zXBaLEGv0iM', 'Complexidade de Algoritmos em 3 passos com a Notação Big O', 'Ponto e vírgula')],
        practice: [practice('VisuAlgo', 'https://visualgo.net/pt', 'Algoritmos e estruturas animados passo a passo.')]
      },
      {
        title: 'Arrays e strings',
        summary: 'Dois ponteiros, janelas deslizantes e contagem com mapas.',
        docs: [doc('MDN: Map', `${MDN}/Web/JavaScript/Reference/Global_Objects/Map`, 'Dicionário chave e valor para contar e agrupar.')],
        videos: [video('WxRYkxaNZn8', 'Sliding Window | LeetCode 1493', 'Augusto Galego')],
        practice: [FCC]
      },
      {
        title: 'Ordenação',
        summary: 'Bubble, merge e quick sort, e quando usar cada um.',
        docs: [doc('MDN: Array.prototype.sort', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/sort`,
          'Ordenar arrays com uma função de comparação.')],
        videos: [video('BnsYGiYYdnQ', 'Lógica do algoritmo de ordenação merge sort', 'Informatica Nova Cruz')],
        practice: [practice('VisuAlgo: ordenação', 'https://visualgo.net/pt/sorting', 'Veja cada algoritmo de ordenação em ação.')]
      },
      {
        title: 'Busca',
        summary: 'Busca linear, binária e em árvores.',
        docs: [doc('MDN: Array.prototype.find', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/find`,
          'A busca linear pronta da linguagem.')],
        videos: [video('EgLE5HwRy_M', 'Como implementar BUSCA BINÁRIA? | Algoritmos #10', 'Programação Dinâmica')],
        practice: [practice('VisuAlgo: árvores de busca', 'https://visualgo.net/pt/bst', 'Inserir, buscar e remover numa árvore binária.')]
      },
      {
        title: 'Recursão',
        summary: 'Funções que chamam a si mesmas, casos base e a pilha.',
        docs: [doc('MDN: recursão', `${MDN}/Glossary/Recursion`, 'O que é recursão, em poucas linhas.')],
        videos: [video('NKymAD4pJZI', 'Recursividade // Dicionário do Programador', 'Código Fonte TV')],
        practice: [FCC]
      },
      {
        title: 'Pilhas e filas',
        summary: 'Estruturas para parênteses, histórico e processamento em ordem.',
        docs: [doc('MDN: Array.prototype.push', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/push`,
          'push, pop e shift: pilha e fila com arrays.')],
        videos: [video('OwiHoj-mAi8', 'Listas, Pilhas e Filas em Estruturas de Dados', 'Bóson Treinamentos')],
        practice: [practice('VisuAlgo: listas', 'https://visualgo.net/pt/list', 'Listas, pilhas e filas animadas.')]
      }
    ]
  },
  {
    id: 'back-end-csharp',
    sigla: 'C#',
    color: '#68217a',
    ink: '#f4ecff',
    name: 'Back-end com C# e .NET',
    description: 'Construa APIs com C#, banco de dados e autenticação, como o próprio DevMania.',
    topics: ['C#', 'POO', 'ASP.NET', 'EF Core', 'SQL'],
    hours: 40,
    modules: [
      {
        title: 'C# básico',
        summary: 'Tipos, variáveis, condições e laços em C#.',
        docs: [doc('Guia do C#', `${LEARN}/dotnet/csharp/`, 'A documentação oficial da linguagem.')],
        videos: [
          video('uKpGSdIWRqk', 'C# Curso Completo Para Iniciantes', 'Nuvem Treinamentos'),
          alura('Formação .NET', 'https://www.alura.com.br/formacao-dotnet', 'Formação paga da Alura com C# e .NET.')
        ],
        practice: [CSHARP_LEARN]
      },
      {
        title: 'Orientação a objetos',
        summary: 'Classes, interfaces, herança e encapsulamento.',
        docs: [doc('C#: programação orientada a objetos', `${LEARN}/dotnet/csharp/fundamentals/tutorials/oop`,
          'Classes, herança e polimorfismo com exemplos.')],
        videos: [video('o5g986Wpd18', 'A base do programador: Orientação a objetos', 'balta')],
        practice: [CSHARP_LEARN]
      },
      {
        title: 'Coleções e LINQ',
        summary: 'Listas, dicionários e consultas com LINQ.',
        docs: [doc('LINQ', `${LEARN}/dotnet/csharp/linq/`, 'Filtrar, ordenar e agrupar coleções.')],
        videos: [video('5qpXQIlL2Wc', 'Desvendando o PODER do LINQ em C#', 'Giaretta')],
        practice: [CSHARP_DOCS]
      },
      {
        title: 'Async e tarefas',
        summary: 'async/await e Task sem travar a aplicação.',
        docs: [doc('Programação assíncrona', `${LEARN}/dotnet/csharp/asynchronous-programming/`, 'Task, async e await explicados.')],
        videos: [video('_rvVFgRWSX4', 'Async/Await no C# | Como melhorar a performance do seu código?', 'Giaretta')],
        practice: [CSHARP_DOCS]
      },
      {
        title: 'ASP.NET Core Web API',
        summary: 'Controllers, rotas e respostas HTTP.',
        docs: [doc('Tutorial: primeira API Web', FIRST_API, 'Crie uma API com controllers, passo a passo.')],
        videos: [video('UXMKOgmQ7zI', 'API CRUD completa com C# e .NET 8 do Zero', 'Giaretta')],
        practice: [practice('Microsoft Learn: ASP.NET Core', `${LEARN}/aspnet/core/`, 'Tudo do ASP.NET Core em um só lugar.')]
      },
      {
        title: 'EF Core e banco de dados',
        summary: 'Mapear tabelas, migrations e consultas.',
        docs: [doc('Visão geral do EF Core', `${LEARN}/ef/core/`, 'O ORM do .NET: modelos, migrations e consultas.')],
        videos: [video('9RFavFvtnSk', 'Introdução ao EF Core com C#', 'Nuvem Treinamentos')],
        practice: [SQLBOLT]
      },
      {
        title: 'Autenticação',
        summary: 'Identity, JWT e proteção das rotas.',
        docs: [doc('Autenticação no ASP.NET Core', `${LEARN}/aspnet/core/security/authentication/`, 'Esquemas, tokens e [Authorize].')],
        videos: [video('4cMe8MaRXes', 'Autenticação JWT e Refresh Token .NET Core na prática', 'Cristian William Dev')],
        practice: [practice('Microsoft Learn: segurança', `${LEARN}/aspnet/core/security/`, 'Autorização, HTTPS e proteção de dados.')]
      },
      {
        title: 'Testes com xUnit',
        summary: 'Testes de unidade e de integração da API.',
        docs: [doc('Testes de unidade com xUnit', `${LEARN}/dotnet/core/testing/unit-testing-with-dotnet-test`,
          'Crie um projeto de testes e rode com dotnet test.')],
        videos: [video('40TujcOnLdQ', 'Criando Testes Unitários com C# e XUnit', 'Canal TI')],
        practice: [practice('Microsoft Learn: testes', `${LEARN}/dotnet/core/testing/`, 'Boas práticas de testes no .NET.')]
      },
      {
        title: 'Projeto final',
        summary: 'Uma API completa com banco, autenticação e testes.',
        docs: [doc('ASP.NET Core', `${LEARN}/aspnet/core/`, 'A documentação completa do framework.')],
        videos: [video('fmDYYsSXrKM', 'CRUD para IMPRESSIONAR na entrevista', 'balta')],
        practice: [GITHUB_SKILLS]
      }
    ]
  },
  {
    id: 'git-carreira',
    sigla: 'GIT',
    color: '#e44d26',
    ink: '#fff3ec',
    name: 'Git e carreira',
    description: 'Versionamento, portfólio no GitHub e como se preparar para a primeira vaga.',
    topics: ['Git', 'GitHub', 'Portfólio', 'Entrevistas'],
    hours: 12,
    modules: [
      {
        title: 'Git no terminal',
        summary: 'init, add, commit, log e desfazer mudanças.',
        docs: [PRO_GIT],
        videos: [video('pyM5QLS2h6M', 'APRENDA GIT e GITHUB DO ZERO - guia completo', 'Fernanda Kipper')],
        practice: [MASMORRA_GIT]
      },
      {
        title: 'GitHub e colaboração',
        summary: 'Repositórios remotos, branches, pull requests e revisão.',
        docs: [GITHUB_START],
        videos: [video('RNbKd8cD0LI', 'Curso gratuito Git e Github #14 - Fazendo Pull Request (PR)', 'Tiago Matos')],
        practice: [GITHUB_SKILLS]
      },
      {
        title: 'Portfólio',
        summary: 'Perfil do GitHub, README e projetos que mostram o que você sabe.',
        docs: [GITHUB_PAGES],
        videos: [video('ME58RWmVhe8', 'Portfólio de Programador: 5 Projetos que Garantem Contratação', 'Attekita Dev')],
        practice: [GITHUB_SKILLS]
      },
      {
        title: 'Currículo e LinkedIn',
        summary: 'Como apresentar estudos e projetos para a primeira vaga.',
        docs: [doc('GitHub Docs: perfil', 'https://docs.github.com/pt/account-and-profile', 'README de perfil, fixados e contribuições.')],
        videos: [video('1VArcBQGTZw', 'LINKEDIN PARA DEVS (o mínimo pra conseguir vagas)', 'Augusto Galego')],
        practice: [FRONT_ROADMAP]
      },
      {
        title: 'Entrevistas técnicas',
        summary: 'Desafios de código, conversa técnica e o que estudar antes.',
        docs: [JS_GUIDE],
        videos: [video('vmrGtxq5Xys', '3 perguntas de entrevista para dev JUNIOR', 'Fiasco')],
        practice: [FCC]
      }
    ]
  },
  {
    id: 'python-dados',
    sigla: 'PY',
    color: '#3776ab',
    ink: '#fff6d5',
    name: 'Python e dados',
    description: 'Do básico de Python à análise de dados com bibliotecas populares.',
    topics: ['Python', 'Listas', 'Pandas', 'Gráficos'],
    hours: 30,
    modules: [
      {
        title: 'Python básico',
        summary: 'Sintaxe, variáveis, condições e laços.',
        docs: [PY_TUTORIAL],
        videos: [
          video('g_R_Asf6Co0', 'Curso Básico de Python - Aula 1 - Introdução ao Python', 'Hashtag Programação'),
          alura('Formação Python', 'https://www.alura.com.br/formacao-python', 'Formação paga da Alura com Python do zero.')
        ],
        practice: [FCC]
      },
      {
        title: 'Listas e dicionários',
        summary: 'As estruturas que você mais vai usar.',
        docs: [doc('Estruturas de dados', 'https://docs.python.org/pt-br/3/tutorial/datastructures.html', 'Listas, tuplas, conjuntos e dicionários.')],
        videos: [video('0zYuLLIzPIQ', 'Aprenda Python na Prática (Listas, Tuplas, Dicionários)', 'Danki Code')],
        practice: [FCC]
      },
      {
        title: 'Funções e módulos',
        summary: 'Organizar o código e reaproveitar bibliotecas.',
        docs: [doc('Módulos', 'https://docs.python.org/pt-br/3/tutorial/modules.html', 'import, pacotes e a biblioteca padrão.')],
        videos: [video('_bZe0sh0tCs', 'Modularização com Python | Domine a importação de módulos', 'pythonando')],
        practice: [FCC]
      },
      {
        title: 'Arquivos e CSV',
        summary: 'Ler e escrever arquivos e planilhas.',
        docs: [doc('Entrada e saída', 'https://docs.python.org/pt-br/3/tutorial/inputoutput.html', 'Ler e escrever arquivos com open().')],
        videos: [video('huxF43B5_U4', 'Como Ler e Criar Arquivos CSV com Python (Passo a Passo)', 'Leandro Hirt')],
        practice: [FCC]
      },
      {
        title: 'Pandas',
        summary: 'Tabelas, filtros e agrupamentos.',
        docs: [PANDAS_START],
        videos: [
          video('TMfMkgLkeBQ', 'Tudo de Pandas para Python', 'Hashtag Programação'),
          alura('Ciência de Dados', 'https://www.alura.com.br/formacao-data-science', 'Formação paga da Alura em ciência de dados.')
        ],
        practice: [FCC]
      },
      {
        title: 'Gráficos',
        summary: 'Visualizar dados com Matplotlib.',
        docs: [doc('Matplotlib: tutoriais', 'https://matplotlib.org/stable/tutorials/index.html', 'Do primeiro gráfico aos gráficos compostos.')],
        videos: [video('iQOExGgu1Ow', 'Introdução aos gráficos com a biblioteca Matplotlib em Python', 'Bóson Treinamentos')],
        practice: [FCC]
      },
      {
        title: 'Limpeza de dados',
        summary: 'Valores faltando, tipos e duplicados.',
        docs: [PANDAS_START],
        videos: [video('EdlUaBMlEzE', 'Tudo sobre LIMPEZA DE DADOS NO PYTHON (Pandas)', 'Asimov Dados')],
        practice: [FCC]
      },
      {
        title: 'Projeto de análise',
        summary: 'Uma análise completa, do arquivo ao gráfico.',
        docs: [PY_TUTORIAL],
        videos: [video('HKuEi7HXFxo', 'Aprenda Análise de Dados com Python em 10min (para Iniciantes)', 'Hashtag Programação')],
        practice: [GITHUB_SKILLS]
      }
    ]
  },
  {
    id: 'banco-de-dados',
    sigla: 'SQL',
    color: '#2f4f8f',
    ink: '#e8efff',
    name: 'Banco de dados',
    description: 'Modelagem, consultas SQL e boas práticas com bancos relacionais.',
    topics: ['Modelagem', 'SQL', 'Índices'],
    hours: 18,
    modules: [
      {
        title: 'Modelagem',
        summary: 'Entidades, relacionamentos e chaves.',
        docs: [doc('PostgreSQL: tutorial', 'https://www.postgresql.org/docs/current/tutorial.html', 'O tutorial oficial do PostgreSQL (em inglês).')],
        videos: [video('8CkMX2qXgdY', 'Modelagem de dados - modelo conceitual, lógico e físico', 'Miriam TechCod')],
        practice: [SQLBOLT]
      },
      {
        title: 'SELECT e filtros',
        summary: 'Consultar, filtrar e ordenar.',
        docs: [doc('PostgreSQL: consultas', 'https://www.postgresql.org/docs/current/tutorial-select.html', 'SELECT, WHERE e ORDER BY.')],
        videos: [video('d2_355LYCF0', 'Aula de SQL - Consultas Básicas - SELECT - FROM - WHERE', 'Data Roma')],
        practice: [SQLBOLT]
      },
      {
        title: 'JOINs',
        summary: 'Juntar tabelas relacionadas.',
        docs: [doc('PostgreSQL: joins', 'https://www.postgresql.org/docs/current/tutorial-join.html', 'Combinar linhas de duas tabelas.')],
        videos: [video('Lt8Hry6N334', 'SQL Joins: INNER, LEFT, RIGHT e FULL JOIN com Exemplos', 'Canal TI')],
        practice: [SQLBOLT]
      },
      {
        title: 'Agregações',
        summary: 'COUNT, SUM, GROUP BY e HAVING.',
        docs: [doc('PostgreSQL: agregações', 'https://www.postgresql.org/docs/current/tutorial-agg.html', 'COUNT, SUM, GROUP BY e HAVING.')],
        videos: [video('jiQhZ6v3pMU', 'Como agrupar valores e usar GROUP BY e HAVING no SQL', 'Ronan Vico')],
        practice: [SQLBOLT]
      },
      {
        title: 'Índices',
        summary: 'Deixar as consultas rápidas sem exagero.',
        docs: [doc('PostgreSQL: índices', 'https://www.postgresql.org/docs/current/indexes.html', 'Tipos de índice e quando criar um.')],
        videos: [video('j1n6NX11-G4', 'Como usar ÍNDICES no Banco de Dados (SQL Server)', 'Nerd dos Dados')],
        practice: [SQLBOLT]
      },
      {
        title: 'Transações',
        summary: 'Consistência quando várias coisas mudam juntas.',
        docs: [doc('PostgreSQL: transações', 'https://www.postgresql.org/docs/current/tutorial-transactions.html', 'BEGIN, COMMIT e ROLLBACK.')],
        videos: [video('QEY4BsW1GoA', 'Transações de Banco de Dados: o conceito ACID', 'Leonardo Zamariola')],
        practice: [SQLBOLT]
      }
    ]
  }
];
