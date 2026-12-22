<#
.SYNOPSIS
    Publica uma versão nova do GTA Acessível no GitHub.

.DESCRIPTION
    Muda a versão no Directory.Build.props, compila o mod, o iniciador e o
    instalador, monta o zip, faz o commit e a etiqueta, manda pro GitHub e cria a
    versão com o instalador e o zip. O atualizador de dentro do mod acha essa
    versão sozinho.

    Precisa: árvore sem mudanças, main igual à do GitHub, o gh logado, e o
    Tolk.dll e o nvdaControllerClient64.dll em RecursosExternos\native, e o Script Hook V .NET em
    RecursosExternos\shvdn, e o Script Hook V em RecursosExternos\scripthook.

.EXAMPLE
    .\ferramentas\publicar-versao.ps1 -Versao 0.2.0 -Teste
    Publica a 0.2.0 marcada como versão de teste.

.EXAMPLE
    .\ferramentas\publicar-versao.ps1 -Versao 0.2.0 -SoMontar
    Só monta os arquivos em dist\v0.2.0, sem commit e sem publicar.
#>
param(
    [Parameter(Mandatory = $true)][string]$Versao,
    # Marca no GitHub como versão de teste (pre-release). O atualizador oferece ela do mesmo jeito.
    [switch]$Teste,
    [switch]$SoMontar
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
Set-Location $raiz

function Parar([string]$motivo) {
    Write-Host "Parei: $motivo"
    exit 1
}

function Rodar([string]$programa, [string[]]$argumentos) {
    & $programa @argumentos
    if ($LASTEXITCODE -ne 0) { Parar "$programa $($argumentos -join ' ') falhou." }
}

if ($Versao -notmatch '^\d+\.\d+\.\d+$') { Parar "a versão tem que ser no formato 0.2.0." }
$etiqueta = "v$Versao"

foreach ($dll in 'Tolk.dll', 'nvdaControllerClient64.dll') {
    if (-not (Test-Path "RecursosExternos\native\$dll")) {
        Parar "falta RecursosExternos\native\$dll. Sem ele, o mod publicado fica mudo."
    }
}

foreach ($arquivo in 'ScriptHookVDotNet-Loader.asi', 'ScriptHookVDotNet.dll', 'ScriptHookVDotNet2.dll', 'ScriptHookVDotNet3.dll') {
    if (-not (Test-Path "RecursosExternos\shvdn\$arquivo")) {
        Parar "falta RecursosExternos\shvdn\$arquivo. Sem ele, o instalador publicado depende da internet."
    }
}

foreach ($dll in 'ScriptHookV.dll', 'dinput8.dll') {
    if (-not (Test-Path "RecursosExternos\scripthook\$dll")) {
        Parar "falta RecursosExternos\scripthook\$dll. Sem ele, o mod instalado não roda."
    }
}

if (-not $SoMontar) {
    if (git status --porcelain) { Parar "tem mudança sem commit. Faça o commit ou guarde antes." }
    Rodar git @('fetch', '-q', 'origin')
    if ((git rev-parse HEAD) -ne (git rev-parse origin/main)) { Parar "a main daqui está diferente da do GitHub. Faça pull ou push antes." }
    if (git tag -l $etiqueta) { Parar "a versão $etiqueta já existe." }
}

# A versão de todos os programas sai daqui.
$props = Join-Path $raiz 'Directory.Build.props'
$texto = [IO.File]::ReadAllText($props)
[IO.File]::WriteAllText($props, ($texto -replace '<Version>[^<]+</Version>', "<Version>$Versao</Version>"))

$dotnet = 'dotnet'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { $dotnet = 'C:\Program Files\dotnet\dotnet.exe' }
# Uma pasta que não existe: o build não copia o mod pro jogo de quem publica.
Rodar $dotnet @('build', 'Instalador\Instalador.csproj', '-c', 'Release', '--no-incremental', '-p:PastaScriptsGta=__nao_copiar__')

# O zip tem a mesma arrumação da pasta do jogo.
$dist = Join-Path $raiz "dist\$etiqueta"
$pacote = Join-Path $dist 'pacote'
if (Test-Path $dist) { Remove-Item -Recurse -Force $dist }
New-Item -ItemType Directory -Force (Join-Path $pacote 'scripts') | Out-Null

$saidaDoMod = 'GTA\bin\Release'
Copy-Item "$saidaDoMod\GtaAcessivel.dll", "$saidaDoMod\NAudio*.dll", "$saidaDoMod\Newtonsoft.Json.dll",
    "$saidaDoMod\Microsoft.Win32.Registry.dll", "$saidaDoMod\System.Security.*.dll" (Join-Path $pacote 'scripts')
Copy-Item -Recurse "$saidaDoMod\GtaAcessivel" (Join-Path $pacote 'scripts')
Copy-Item 'Iniciador\bin\Release\IniciadorGtaAcessivel.exe', 'Iniciador\bin\Release\IniciadorGtaAcessivel.exe.config' $pacote
Copy-Item 'RecursosExternos\native\Tolk.dll', 'RecursosExternos\native\nvdaControllerClient64.dll' $pacote
$leiaMe = [IO.File]::ReadAllText((Join-Path $raiz 'ferramentas\versao\LEIA-ME.txt')).Replace('{versao}', $Versao)
[IO.File]::WriteAllText((Join-Path $pacote 'LEIA-ME.txt'), $leiaMe)

$zip = Join-Path $dist "GtaAcessivel-$etiqueta.zip"
Compress-Archive -Path (Join-Path $pacote '*') -DestinationPath $zip
$instalador = Join-Path $dist 'InstaladorGtaAcessivel.exe'
Copy-Item 'Instalador\bin\Release\InstaladorGtaAcessivel.exe' $instalador

if ($SoMontar) {
    # Sem publicar, a versão volta ao que era.
    [IO.File]::WriteAllText($props, $texto)
    Write-Host "Pronto. Os arquivos estão em $dist."
    exit 0
}

Rodar git @('add', 'Directory.Build.props')
Rodar git @('commit', '-q', '-m', "chore: release $etiqueta")
Rodar git @('tag', $etiqueta)
Rodar git @('push', '-q', 'origin', 'main', $etiqueta)

$notas = Join-Path $dist 'notas.md'
[IO.File]::WriteAllText($notas, [IO.File]::ReadAllText((Join-Path $raiz 'ferramentas\versao\notas.md')).Replace('{versao}', $Versao))
$argumentos = @('release', 'create', $etiqueta, $instalador, $zip, '--title', "GTA Acessível $Versao", '--notes-file', $notas)
if ($Teste) { $argumentos += '--prerelease' }
Rodar gh $argumentos

Write-Host "Versão $Versao publicada: https://github.com/igorAlves321/acessible-gta-v/releases/tag/$etiqueta"
