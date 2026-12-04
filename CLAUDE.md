# ConsilTool

Aplicação web interna (.NET 10, SQL Server, IIS) para importar veículos para a base de dados Emp_WEB do programa de faturação.

## Especificação
- A especificação completa está em `docs/PROMPT.md`. Segue-a à risca e, em caso de dúvida ou conflito, pergunta antes de assumir.
- Ficheiros de apoio em `docs/`: `script.sql` (estrutura da Emp_WEB), `ListaCarros.xlsx` e `importCarros.txt` (exemplos de importação), `vipnagorgialla.ttf` (fonte do título).

## Regras permanentes
- Responde em português de Portugal (pt-PT). Assume Windows e IIS.
- Comenta brevemente as linhas principais do código.
- Começa sempre por propor a arquitetura e a estrutura de pastas e espera pela minha confirmação antes de escrever código.
- Desenvolve por fases, pela ordem de `docs/PROMPT.md` (Forma de entrega), e faz um commit no fim de cada fase.

## Base de dados Emp_WEB (programa de faturação)
- Só ler as tabelas indicadas na especificação. Só escrever em `Tbl_Aut_Viaturas`, `Mov_Std_Processos` e `Tbl_Numeradores`.
- Nunca criar, alterar ou apagar objetos (tabelas, vistas, triggers, índices) na Emp_WEB.
- Uma transação por viatura. Nunca criar linhas em `Tbl_Numeradores`: se faltar o numerador, a viatura fica com erro.
- Desenvolver e testar sempre contra uma cópia da Emp_WEB, nunca contra produção.
- A staging, os utilizadores, os perfis, as equivalências de modelos e a auditoria ficam na base de dados própria da ConsilTool.

## Segurança
- Chave da API de IA e connection strings só em `dotnet user-secrets` (desenvolvimento) ou configuração segura (produção), nunca no código nem em ficheiros versionados.
- A IA do chat só lê, com utilizadores de base de dados só de leitura (sem escrita). Pode executar SELECT livre, mas só uma instrução SELECT validada pela aplicação (limites de linhas e tempo), nunca escrita, e sem acesso às tabelas Identity (AspNet*). Decisão do utilizador em 2026-12-04, que substitui a regra anterior de só vistas.
- Autenticação apenas pelo login próprio da aplicação (ASP.NET Core Identity), sem autenticação integrada do Windows.

## Estilo visual
- Fundo `#CECECE`. Cabeçalho e menu com fundo `#000000`. Título ConsilTool a branco na fonte Vipnagorgialla (bold e itálico sintetizados). Letras do menu a branco `#FFFFFF` (alterado a pedido do utilizador em 2026-12-04; antes `#C15500`).
- Todas as cores num único ficheiro de estilos ou de variáveis.
