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
- Viatura cujo VIN já existe em `Tbl_Aut_Viaturas`: nunca se insere a viatura. A validação avisa e o utilizador pode confirmar (botão por linha) "abrir novo processo": o envio só insere em `Mov_Std_Processos` (com a `strChave` da viatura existente e um numerador novo). Se o VIN existir em várias viaturas, ou a matrícula pertencer a outra viatura, continua a ser erro.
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

## Arquitetura
Solução `ConsilTool.slnx` (.NET 10, ASP.NET Core MVC), em camadas:
- `src/ConsilTool.Domain`: entidades (`Veiculo`, `AuditEntry`, `EquivalenciaModelo`, `ImportacaoErro`), enums e regras puras (`Vin`, `Matricula`, `TextoNormalizado`).
- `src/ConsilTool.Application`: serviços e interfaces (`Veiculos`, `Importacao`, `Validacao`, `Equivalencias`, `Faturacao`), `Seguranca/AppPermissions` (opções e perfis) e classes de opções.
- `src/ConsilTool.Infrastructure`: EF Core + Identity (base da ConsilTool, migrações), `EmpWebReader` (Dapper, só leitura), `Billing` (envio para a faturação), `Files` (Excel), `Ai` (extração e `Ai/Chat`).
- `src/ConsilTool.Web`: controladores, vistas, `wwwroot/css/theme.css` (cores) e `site.css`.
- `tests/ConsilTool.Tests`: xUnit. `deploy/sql`: scripts para o DBA. `tools/` e `ai-context/`: esquema da faturação dado à IA do chat (gerado por `tools/gerar-esquema-ia.py`).
- Tabela única `Veiculos` na ConsilTool. Estados: PorValidar=1, Validado=2, ComErro=3, Rejeitado=4, Importado=5 (Importado = enviado para a faturação). Origens: Manual, Excel, Pdf, Texto.
- Perfis: `Administrador` e `Gestor de Veículos`. O menu "Utilizadores" (gestão de utilizadores e alteração de palavras-passe pelo admin) é só do Administrador.

## Comandos
- Compilar e testar: `dotnet build ConsilTool.slnx` e `dotnet test tests/ConsilTool.Tests`.
- Correr: em `src/ConsilTool.Web`, `dotnet run --launch-profile http` (http://localhost:5034) ou `dotnet watch run`. A app aplica as migrações e cria o admin ao arrancar.
- Nova migração: `dotnet ef migrations add <Nome> -p src/ConsilTool.Infrastructure -s src/ConsilTool.Web` (ferramenta local `dotnet-tools.json`, versão 10.0.x).
- Publicar (`dotnet publish src/ConsilTool.Web -c Release -o C:\publish`): a saída é sempre `C:\publish`, nunca dentro do projeto (a pasta `src/ConsilTool.Web/publish` antiga seria incluída como conteúdo). Indicar ao utilizador os ficheiros a atualizar no servidor (normalmente só as DLLs `ConsilTool.*.dll`; nunca `appsettings*.json` nem `web.config`). Decisão do utilizador em 2026-12-12.
- Se o build falhar com MSB3021/MSB3027 (ficheiro bloqueado), a app ainda está a correr: pará-la primeiro.

## Configuração e segredos
- Segredos em ficheiro (instalação no cliente): `appsettings.Secrets.json` ao lado da aplicação e/ou o caminho em `CONSILTOOL_SECRETS_FILE` (de preferência fora da pasta publicada). É opcional, está no `.gitignore`, não vai no `dotnet publish` e tem prioridade sobre user-secrets e variáveis. O modelo versionado é `appsettings.Secrets.example.json`. Nunca pôr valores reais em ficheiros versionados.
- Em desenvolvimento: `dotnet user-secrets` em `src/ConsilTool.Web`. Em produção: variáveis de ambiente no IIS (`appcmd set config ... /section:system.webServer/aspNetCore /+environmentVariables`), com `__` no lugar de `:`.
- Chaves: `ConnectionStrings:ConsilTool`, `EmpWebRead`, `EmpWebWrite` (se faltar, o envio usa a `EmpWebRead`: em produção deve existir, com utilizador só com escrita nas 3 tabelas), `ChatConsilTool`, `ChatEmpWeb` (só leitura), `Ai:ApiKey`, `Seed:AdminUser` (omissão `admin`) e `Seed:AdminPassword` (só no primeiro arranque).
- Mapeamento dos campos enviados à faturação em `Billing` no `appsettings.json` (`{Fonte}` = variável, restante = literal). Modelo da IA em `Ai:Model`.
- `ChatLigacoes` exige as ligações `Chat*` separadas, nunca as de escrita. O script `deploy/sql/utilizadores-chat-somente-leitura.sql` cria os logins só de leitura (feito pelo DBA, a app não o executa).

## Decisões e armadilhas
- Excel layout v3 (`docs/ListadeAbertura_v3.xlsx`): o `TipoImport` vem da coluna `Cliente` (W): vazio = sem tipo (o operador escolhe; o tipo escolhido no ecrã de importação não se aplica ao Excel), `Consilcar` = `Impus`, outro valor = `ImpTR`. O envio usa o `TipoImport` da viatura em `strAbrevTpProcesso`. Decisão do utilizador em 2026-12-11.
- Excel: o leitor (`ExcelReader`) localiza as colunas pelo nome do cabeçalho; obrigatórias: `Vh code`, `Brand`, `Model`, `Km`, `Matrícula`, `Cliente` (a coluna antiga `TipoImport` já não é lida). Regra do tipo em `ExcelReader.TipoPorCliente`.
- A importação (`ImportacaoService`) já resolve marca e modelo na Emp_WEB (só leitura): marca por igualdade normalizada (descrição ou código, sem maiúsculas nem acentos); modelo por equivalência memorizada e, se não houver, igualdade normalizada. Se a Emp_WEB falhar, a importação segue e resolve-se ao validar. Antes só se resolvia ao carregar em "Validar" (marca a vermelho).
- PDF e texto colado: o `TipoImport` só fica preenchido se o utilizador escolher um tipo na combo antes de importar ("— escolher depois —" = vazio, a IA nunca o define). As combos têm `autocomplete="off"` para o browser não repor a seleção anterior. Upload: máximo de 20 ficheiros por lote (`Importacao:MaxFiles`), contando Excel e PDFs.
- Paginação (validação e lista de veículos): 10, 20 ou 50 linhas, omissão 20 (`TamanhoPagina.Normalizar`; valores inválidos usam 20), com a barra partilhada `Views/Shared/_Paginacao.cshtml` e a cor dos botões (`--cor-destaque`, em `site.css`). Decisão do utilizador em 2026-12-18.
- Ecrã de importar: sem o texto sobre staging; o resultado diz "passaram para validação".
- Scripts SQL idempotentes (`deploy/sql/criar-base-consiltool.sql`): as vistas `vw_Chat_*` são criadas dentro de `EXEC(N'...')` (a migração `VistasChat` usa o mesmo), porque `CREATE VIEW` tem de ser a única instrução do lote.
- Sub-aplicação no IIS (ex.: `/ConsilTool`): redirecionamentos têm de usar `Request.PathBase` (ex.: `ForcePasswordChangeMiddleware`).
- `Seed:AdminPassword` só vale na criação do admin (primeiro arranque) e o admin é obrigado a mudá-la. Para repor em desenvolvimento: apagar o utilizador na `ConsilTool_Dev` e arrancar a app.
- Não criar marcas nem modelos na Emp_WEB: as falhas ficam com erro e continuam selecionadas. Equivalências de modelos guardadas na ConsilTool.
- Extração por IA (texto/PDF): `tool_choice` tem de ser `auto` (alguns modelos dão erro 400 com `tool`). A IA só devolve dados para staging, nunca para a faturação, e ignora dados pessoais.
- Chat de IA: ferramentas fixas parametrizadas, vistas `vw_Chat_*` na base da ConsilTool e SELECT livre validado (`SqlSomenteLeitura`). Na Emp_WEB não se criam vistas.
- Os códigos de marca/modelo da `Emp_WEB_Dev` local (LocalDB, falsa) diferem dos da Emp_WEB real (ex.: Citroën `CIT` vs `6`): não misturar dados de testes entre as duas.
- `sqlcmd` na ConsilTool precisa de `-I` (QUOTED_IDENTIFIER). Não escrever para o shell caracteres acentuados fora de UTF-8.
- Não existem testes com a API real da Claude nem com utilizadores SQL só de leitura reais: validar antes de produção.

## Pendente
- Guia de publicação em IIS (bundle .NET 10, Application Pool, permissões de `App_Data` e `logs`) e migração teste→produção.
- Utilizador SQL dedicado `EmpWebWrite` e logins do chat em produção.
- Validar contra a Emp_WEB real: `strCodVersao`/`strCodNivel` NULL ou `''`, tipos das colunas, triggers e `dtmData`.
- Testar extração por texto/PDF e o chat com chave real; confirmar a licença da fonte Vipnagorgialla; verificação visual no browser.
