// Trilhas da Biblioteca: conteúdo estático (sem backend). Só links reais e conhecidos; os de vídeo
// apontam para canais verificados ou para uma busca no YouTube do assunto.

export type LinkTag = 'OFICIAL' | 'YOUTUBE' | 'ALURA' | 'PRÁTICA';

export interface StudyLink {
  label: string;
  url: string;
  tag: LinkTag;
}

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

const yt = (label: string, query: string): StudyLink => ({
  label,
  url: `https://www.youtube.com/results?search_query=${encodeURIComponent(query).replace(/%20/g, '+')}`,
  tag: 'YOUTUBE'
});
const doc = (label: string, url: string): StudyLink => ({ label, url, tag: 'OFICIAL' });
const practice = (label: string, url: string): StudyLink => ({ label, url, tag: 'PRÁTICA' });
const alura = (label: string, url: string): StudyLink => ({ label, url, tag: 'ALURA' });
const channel = (label: string, handle: string): StudyLink => ({ label, url: `https://www.youtube.com/@${handle}`, tag: 'YOUTUBE' });

const MDN = 'https://developer.mozilla.org/pt-BR/docs';
const LEARN = 'https://learn.microsoft.com/pt-br';
const FCC = practice('freeCodeCamp em português', 'https://www.freecodecamp.org/portuguese/learn');
const GITHUB_SKILLS = practice('GitHub Skills: cursos práticos', 'https://skills.github.com/');
const MASMORRA_GIT = practice('Prática de git no terminal da Masmorra', '/masmorra');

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
        docs: [doc('MDN: primeiros passos com JavaScript', `${MDN}/Learn/JavaScript/First_steps`)],
        videos: [channel('Curso em Vídeo', 'CursoemVideo'), yt('Lógica de programação para iniciantes', 'lógica de programação para iniciantes')],
        practice: [FCC]
      },
      {
        title: 'JavaScript básico',
        summary: 'Tipos, funções, arrays e objetos na linguagem do navegador.',
        docs: [doc('MDN: guia de JavaScript', `${MDN}/Web/JavaScript/Guide`)],
        videos: [yt('JavaScript para iniciantes', 'curso javascript para iniciantes'), alura('Formação Front-end', 'https://www.alura.com.br/formacao-front-end')],
        practice: [FCC]
      },
      {
        title: 'Git e GitHub',
        summary: 'Commits, branches e pull requests.',
        docs: [doc('Pro Git em português', 'https://git-scm.com/book/pt-br/v2'), doc('GitHub Docs: primeiros passos', 'https://docs.github.com/pt/get-started')],
        videos: [yt('Git e GitHub para iniciantes', 'git e github para iniciantes'), yt('Branches e pull requests', 'git branch pull request tutorial')],
        practice: [GITHUB_SKILLS, MASMORRA_GIT]
      },
      {
        title: 'HTML e CSS',
        summary: 'Estrutura da página, estilos, flexbox e layout responsivo.',
        docs: [doc('MDN: aprenda HTML', `${MDN}/Learn/HTML`), doc('MDN: aprenda CSS', `${MDN}/Learn/CSS`)],
        videos: [yt('HTML e CSS para iniciantes', 'curso html e css para iniciantes'), alura('Formação Front-end', 'https://www.alura.com.br/formacao-front-end')],
        practice: [practice('Flexbox Froggy', 'https://flexboxfroggy.com/#pt-br'), FCC]
      },
      {
        title: 'DOM e eventos',
        summary: 'Ler e mudar a página com JavaScript e reagir a cliques e teclas.',
        docs: [doc('MDN: DOM', `${MDN}/Web/API/Document_Object_Model`), doc('MDN: introdução a eventos', `${MDN}/Learn/JavaScript/Building_blocks/Events`)],
        videos: [yt('Manipulação do DOM', 'javascript dom eventos tutorial')],
        practice: [FCC]
      },
      {
        title: 'Assíncrono e APIs',
        summary: 'Promises, async/await e fetch para conversar com um servidor.',
        docs: [doc('MDN: Promise', `${MDN}/Web/JavaScript/Reference/Global_Objects/Promise`), doc('MDN: Fetch API', `${MDN}/Web/API/Fetch_API`)],
        videos: [yt('Async/await e fetch', 'javascript async await fetch api')],
        practice: [FCC]
      },
      {
        title: 'Testes automatizados',
        summary: 'Escrever testes que garantem que o código continua funcionando.',
        docs: [doc('Jest: primeiros passos', 'https://jestjs.io/pt-BR/docs/getting-started'), doc('Vitest: guia', 'https://vitest.dev/guide/')],
        videos: [yt('Testes em JavaScript', 'testes automatizados javascript jest')],
        practice: [practice('Roadmap de front-end', 'https://roadmap.sh/frontend')]
      },
      {
        title: 'Projeto final',
        summary: 'Uma aplicação completa publicada no GitHub Pages.',
        docs: [doc('GitHub Pages', 'https://docs.github.com/pt/pages')],
        videos: [channel('Rocketseat', 'rocketseat')],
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
        docs: [doc('MDN: Array (métodos e custo)', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array`)],
        videos: [yt('Notação Big O', 'notação big o explicação')],
        practice: [practice('VisuAlgo', 'https://visualgo.net/pt')]
      },
      {
        title: 'Arrays e strings',
        summary: 'Dois ponteiros, janelas deslizantes e contagem com mapas.',
        docs: [doc('MDN: Map', `${MDN}/Web/JavaScript/Reference/Global_Objects/Map`)],
        videos: [yt('Dois ponteiros e janela deslizante', 'two pointers sliding window algoritmo')],
        practice: [FCC]
      },
      {
        title: 'Ordenação',
        summary: 'Bubble, merge e quick sort, e quando usar cada um.',
        docs: [doc('MDN: Array.prototype.sort', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/sort`)],
        videos: [yt('Algoritmos de ordenação', 'algoritmos de ordenação merge sort quick sort')],
        practice: [practice('VisuAlgo: ordenação', 'https://visualgo.net/pt/sorting')]
      },
      {
        title: 'Busca',
        summary: 'Busca linear, binária e em árvores.',
        docs: [doc('MDN: Array.prototype.find', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/find`)],
        videos: [yt('Busca binária', 'busca binária algoritmo')],
        practice: [practice('VisuAlgo: árvores de busca', 'https://visualgo.net/pt/bst')]
      },
      {
        title: 'Recursão',
        summary: 'Funções que chamam a si mesmas, casos base e a pilha.',
        docs: [doc('MDN: recursão', `${MDN}/Glossary/Recursion`)],
        videos: [yt('Recursão explicada', 'recursão programação explicação')],
        practice: [FCC]
      },
      {
        title: 'Pilhas e filas',
        summary: 'Estruturas para parênteses, histórico e processamento em ordem.',
        docs: [doc('MDN: Array.prototype.push', `${MDN}/Web/JavaScript/Reference/Global_Objects/Array/push`)],
        videos: [yt('Pilhas e filas', 'estrutura de dados pilha e fila')],
        practice: [practice('VisuAlgo: listas', 'https://visualgo.net/pt/list')]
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
        docs: [doc('Guia do C#', `${LEARN}/dotnet/csharp/`)],
        videos: [channel('dotnet (oficial)', 'dotnet'), alura('Formação .NET', 'https://www.alura.com.br/formacao-dotnet')],
        practice: [practice('Microsoft Learn: introdução ao C#', `${LEARN}/training/paths/get-started-c-sharp-part-1/`)]
      },
      {
        title: 'Orientação a objetos',
        summary: 'Classes, interfaces, herança e encapsulamento.',
        docs: [doc('C#: programação orientada a objetos', `${LEARN}/dotnet/csharp/fundamentals/tutorials/oop`)],
        videos: [channel('balta', 'baltaio')],
        practice: [practice('Microsoft Learn: introdução ao C#', `${LEARN}/training/paths/get-started-c-sharp-part-1/`)]
      },
      {
        title: 'Coleções e LINQ',
        summary: 'Listas, dicionários e consultas com LINQ.',
        docs: [doc('LINQ', `${LEARN}/dotnet/csharp/linq/`)],
        videos: [yt('LINQ em C#', 'linq c# tutorial')],
        practice: [practice('Microsoft Learn: C#', `${LEARN}/dotnet/csharp/`)]
      },
      {
        title: 'Async e tarefas',
        summary: 'async/await e Task sem travar a aplicação.',
        docs: [doc('Programação assíncrona', `${LEARN}/dotnet/csharp/asynchronous-programming/`)],
        videos: [yt('Async await em C#', 'async await c#')],
        practice: [practice('Microsoft Learn: C#', `${LEARN}/dotnet/csharp/`)]
      },
      {
        title: 'ASP.NET Core Web API',
        summary: 'Controllers, rotas e respostas HTTP.',
        docs: [doc('Tutorial: primeira API Web', `${LEARN}/aspnet/core/tutorials/first-web-api`)],
        videos: [channel('dotnet (oficial)', 'dotnet')],
        practice: [practice('Tutorial: primeira API Web', `${LEARN}/aspnet/core/tutorials/first-web-api`)]
      },
      {
        title: 'EF Core e banco de dados',
        summary: 'Mapear tabelas, migrations e consultas.',
        docs: [doc('Visão geral do EF Core', `${LEARN}/ef/core/`)],
        videos: [yt('Entity Framework Core', 'entity framework core tutorial')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'Autenticação',
        summary: 'Identity, JWT e proteção das rotas.',
        docs: [doc('Autenticação no ASP.NET Core', `${LEARN}/aspnet/core/security/authentication/`)],
        videos: [yt('JWT no ASP.NET Core', 'jwt asp.net core autenticação')],
        practice: [practice('Microsoft Learn: ASP.NET Core', `${LEARN}/aspnet/core/`)]
      },
      {
        title: 'Testes com xUnit',
        summary: 'Testes de unidade e de integração da API.',
        docs: [doc('Testes de unidade com xUnit', `${LEARN}/dotnet/core/testing/unit-testing-with-dotnet-test`)],
        videos: [yt('xUnit em C#', 'xunit c# testes')],
        practice: [practice('Microsoft Learn: testes', `${LEARN}/dotnet/core/testing/`)]
      },
      {
        title: 'Projeto final',
        summary: 'Uma API completa com banco, autenticação e testes.',
        docs: [doc('ASP.NET Core', `${LEARN}/aspnet/core/`)],
        videos: [channel('balta', 'baltaio')],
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
        docs: [doc('Pro Git em português', 'https://git-scm.com/book/pt-br/v2')],
        videos: [yt('Git do zero', 'git do zero terminal')],
        practice: [MASMORRA_GIT]
      },
      {
        title: 'GitHub e colaboração',
        summary: 'Repositórios remotos, branches, pull requests e revisão.',
        docs: [doc('GitHub Docs: primeiros passos', 'https://docs.github.com/pt/get-started')],
        videos: [yt('Pull requests no GitHub', 'github pull request tutorial')],
        practice: [GITHUB_SKILLS]
      },
      {
        title: 'Portfólio',
        summary: 'Perfil do GitHub, README e projetos que mostram o que você sabe.',
        docs: [doc('GitHub Pages', 'https://docs.github.com/pt/pages')],
        videos: [channel('Código Fonte TV', 'codigofontetv')],
        practice: [GITHUB_SKILLS]
      },
      {
        title: 'Currículo e LinkedIn',
        summary: 'Como apresentar estudos e projetos para a primeira vaga.',
        docs: [doc('GitHub Docs: perfil', 'https://docs.github.com/pt/account-and-profile')],
        videos: [channel('Filipe Deschamps', 'FilipeDeschamps')],
        practice: [practice('Roadmap de front-end', 'https://roadmap.sh/frontend')]
      },
      {
        title: 'Entrevistas técnicas',
        summary: 'Desafios de código, conversa técnica e o que estudar antes.',
        docs: [doc('MDN: guia de JavaScript', `${MDN}/Web/JavaScript/Guide`)],
        videos: [yt('Entrevista técnica para desenvolvedor júnior', 'entrevista técnica desenvolvedor junior')],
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
        docs: [doc('Tutorial do Python', 'https://docs.python.org/pt-br/3/tutorial/index.html')],
        videos: [channel('Curso em Vídeo', 'CursoemVideo'), alura('Formação Python', 'https://www.alura.com.br/formacao-python')],
        practice: [FCC]
      },
      {
        title: 'Listas e dicionários',
        summary: 'As estruturas que você mais vai usar.',
        docs: [doc('Estruturas de dados', 'https://docs.python.org/pt-br/3/tutorial/datastructures.html')],
        videos: [yt('Listas e dicionários em Python', 'python listas e dicionários')],
        practice: [FCC]
      },
      {
        title: 'Funções e módulos',
        summary: 'Organizar o código e reaproveitar bibliotecas.',
        docs: [doc('Módulos', 'https://docs.python.org/pt-br/3/tutorial/modules.html')],
        videos: [yt('Funções em Python', 'python funções módulos')],
        practice: [FCC]
      },
      {
        title: 'Arquivos e CSV',
        summary: 'Ler e escrever arquivos e planilhas.',
        docs: [doc('Entrada e saída', 'https://docs.python.org/pt-br/3/tutorial/inputoutput.html')],
        videos: [yt('Ler CSV com Python', 'python ler arquivo csv')],
        practice: [FCC]
      },
      {
        title: 'Pandas',
        summary: 'Tabelas, filtros e agrupamentos.',
        docs: [doc('pandas: primeiros passos', 'https://pandas.pydata.org/docs/getting_started/index.html')],
        videos: [yt('Pandas para iniciantes', 'pandas python iniciantes'), alura('Ciência de Dados', 'https://www.alura.com.br/formacao-data-science')],
        practice: [FCC]
      },
      {
        title: 'Gráficos',
        summary: 'Visualizar dados com Matplotlib.',
        docs: [doc('Matplotlib: tutoriais', 'https://matplotlib.org/stable/tutorials/index.html')],
        videos: [yt('Matplotlib para iniciantes', 'matplotlib python gráficos')],
        practice: [FCC]
      },
      {
        title: 'Limpeza de dados',
        summary: 'Valores faltando, tipos e duplicados.',
        docs: [doc('pandas: primeiros passos', 'https://pandas.pydata.org/docs/getting_started/index.html')],
        videos: [yt('Limpeza de dados com pandas', 'limpeza de dados pandas')],
        practice: [FCC]
      },
      {
        title: 'Projeto de análise',
        summary: 'Uma análise completa, do arquivo ao gráfico.',
        docs: [doc('Tutorial do Python', 'https://docs.python.org/pt-br/3/tutorial/index.html')],
        videos: [channel('freeCodeCamp', 'freecodecamp')],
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
        docs: [doc('PostgreSQL: tutorial', 'https://www.postgresql.org/docs/current/tutorial.html')],
        videos: [yt('Modelagem de banco de dados', 'modelagem de banco de dados relacional')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'SELECT e filtros',
        summary: 'Consultar, filtrar e ordenar.',
        docs: [doc('PostgreSQL: consultas', 'https://www.postgresql.org/docs/current/tutorial-select.html')],
        videos: [yt('SQL para iniciantes', 'sql para iniciantes select')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'JOINs',
        summary: 'Juntar tabelas relacionadas.',
        docs: [doc('PostgreSQL: joins', 'https://www.postgresql.org/docs/current/tutorial-join.html')],
        videos: [yt('JOIN em SQL', 'sql join explicação')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'Agregações',
        summary: 'COUNT, SUM, GROUP BY e HAVING.',
        docs: [doc('PostgreSQL: agregações', 'https://www.postgresql.org/docs/current/tutorial-agg.html')],
        videos: [yt('GROUP BY em SQL', 'sql group by having')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'Índices',
        summary: 'Deixar as consultas rápidas sem exagero.',
        docs: [doc('PostgreSQL: índices', 'https://www.postgresql.org/docs/current/indexes.html')],
        videos: [yt('Índices em banco de dados', 'índices banco de dados sql')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      },
      {
        title: 'Transações',
        summary: 'Consistência quando várias coisas mudam juntas.',
        docs: [doc('PostgreSQL: transações', 'https://www.postgresql.org/docs/current/tutorial-transactions.html')],
        videos: [yt('Transações em SQL', 'transações sql acid')],
        practice: [practice('SQLBolt', 'https://sqlbolt.com/')]
      }
    ]
  }
];
