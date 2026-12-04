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
-- Nada mais: sem acesso às tabelas, aos utilizadores (Identity) nem a escrita.
GO

-- ============================================================
-- 2) Emp_WEB (faturação): SELECT só nas tabelas que as ferramentas leem.
--    Não se cria nenhum objeto na Emp_WEB; apenas um utilizador com permissões de leitura.
-- ============================================================
USE [master];
CREATE LOGIN [consiltool_chat_emp] WITH PASSWORD = N'<PALAVRA-PASSE>', CHECK_POLICY = ON;
GO
USE [Emp_WEB];
CREATE USER [consiltool_chat_emp] FOR LOGIN [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Tbl_Aut_Viaturas        TO [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Tbl_Aut_Marcas          TO [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Tbl_Aut_Modelos         TO [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Tbl_Aut_TiposProcessos  TO [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Tbl_Numeradores         TO [consiltool_chat_emp];
GRANT SELECT ON OBJECT::dbo.Mov_Std_Processos       TO [consiltool_chat_emp];
GO
