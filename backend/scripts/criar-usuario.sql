-- Cria o usuário da aplicação, com acesso somente ao banco doforno.
-- Execute uma única vez, conectado como administrador (MySQL Workbench).
-- Rode o script inteiro (Ctrl+Shift+Enter), e não só o comando sob o cursor.
-- Este script não cria, altera nem apaga bancos de dados.

-- O próprio MySQL gera a senha e a mostra no resultado (coluna "generated password").
-- Guarde-a: ela não aparece de novo.
CREATE USER 'doforno_app'@'localhost' IDENTIFIED BY RANDOM PASSWORD;

-- Primeira linha: uso diário da API. Segunda linha: necessária para as migrations.
GRANT SELECT, INSERT, UPDATE, DELETE,
      CREATE, ALTER, DROP, INDEX, REFERENCES
   ON `doforno`.* TO 'doforno_app'@'localhost';

-- Conferência: devem aparecer duas linhas, USAGE e as permissões em doforno.
SHOW GRANTS FOR 'doforno_app'@'localhost';
