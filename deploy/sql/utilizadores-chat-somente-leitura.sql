/*
  Utilizadores SQL SÓ DE LEITURA para o chat de IA.
  Este script NÃO é executado pela aplicação: deve ser corrido por quem administra o SQL Server.
  Substituir <PALAVRA-PASSE> por uma palavra-passe forte e guardá-la em configuração segura
  (ConnectionStrings:ChatConsilTool e ConnectionStrings:ChatEmpWeb), nunca no código.
*/

-- ============================================================
-- 1) Base da ConsilTool: o chat só vê as vistas vw_Chat_*
-- ============================================================
USE [master];
CREATE LOGIN [consiltool_chat] WITH PASSWORD = N'<PALAVRA-PASSE>', CHECK_POLICY = ON;
GO
USE [ConsilTool];     -- nome da base da ConsilTool no servidor
CREATE USER [consiltool_chat] FOR LOGIN [consiltool_chat];
GRANT SELECT ON OBJECT::dbo.vw_Chat_Veiculos        TO [consiltool_chat];
GRANT SELECT ON OBJECT::dbo.vw_Chat_ErrosImportacao TO [consiltool_chat];
GRANT SELECT ON OBJECT::dbo.vw_Chat_Auditoria       TO [consiltool_chat];
GRANT SELECT ON OBJECT::dbo.vw_Chat_Equivalencias   TO [consiltool_chat];
-- Para o SELECT livre (ferramenta sql_consiltool): leitura de todas as tabelas, menos utilizadores/perfis (Identity). Sem escrita.
ALTER ROLE db_datareader ADD MEMBER [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetUsers      TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetUserRoles  TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetUserClaims TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetUserLogins TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetUserTokens TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetRoles      TO [consiltool_chat];
DENY SELECT ON OBJECT::dbo.AspNetRoleClaims TO [consiltool_chat];
-- Sem escrita: o utilizador não pertence a db_datawriter nem tem INSERT/UPDATE/DELETE/EXECUTE.
GO

-- ============================================================
-- 2) Emp_WEB (faturação): leitura de toda a base (SELECT livre), sem escrita.
--    Não se cria nenhum objeto na Emp_WEB; apenas um utilizador com permissões de leitura.
-- ============================================================
USE [master];
CREATE LOGIN [consiltool_chat_emp] WITH PASSWORD = N'<PALAVRA-PASSE>', CHECK_POLICY = ON;
GO
USE [Emp_WEB];
CREATE USER [consiltool_chat_emp] FOR LOGIN [consiltool_chat_emp];
ALTER ROLE db_datareader ADD MEMBER [consiltool_chat_emp];   -- só SELECT; nunca db_datawriter nem EXECUTE
GO
