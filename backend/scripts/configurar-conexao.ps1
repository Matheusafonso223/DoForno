# Grava a conexão com o MySQL no .NET User Secrets, fora da pasta do projeto.
# A senha é digitada de forma oculta e não fica no histórico do terminal.
param(
    [string]$Servidor = 'localhost',
    [int]$Porta = 3306,
    [string]$Banco = 'doforno',
    [string]$Usuario = 'doforno_app',
    [string]$IdSegredos = 'doforno-api',   # o mesmo UserSecretsId do DoForno.Api.csproj
    [securestring]$Senha = (Read-Host "Senha do usuário $Usuario" -AsSecureString)
)

$ErrorActionPreference = 'Stop'
$senhaTexto = (New-Object System.Net.NetworkCredential('', $Senha)).Password
if (-not $senhaTexto) { throw 'A senha não pode ficar vazia.' }

# O builder trata caracteres especiais da senha, como ponto e vírgula e aspas.
$conexao = New-Object System.Data.Common.DbConnectionStringBuilder
$conexao['Server'] = $Servidor
$conexao['Port'] = $Porta
$conexao['Database'] = $Banco
$conexao['User ID'] = $Usuario
$conexao['Password'] = $senhaTexto

# Enviado pela entrada padrão para a senha não aparecer nos argumentos do processo.
# A saída é descartada porque o comando pode exibir o valor gravado.
@{ 'ConnectionStrings:DoForno' = $conexao.ToString() } | ConvertTo-Json |
    dotnet user-secrets set --id $IdSegredos | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Não foi possível gravar o segredo.' }

Write-Host 'Conexão gravada no User Secrets.'
