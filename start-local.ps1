# Starts the backend (http://localhost:5084) and the frontend (http://localhost:5173). Ctrl+C stops both.
# Package caches and temp files go to G: because C: is short on space.
$cache = 'G:\Utils\dev-cache'
New-Item -ItemType Directory -Force "$cache\nuget", "$cache\nuget-http", "$cache\nuget-scratch", "$cache\npm", "$cache\tmp" | Out-Null
$env:NUGET_PACKAGES = "$cache\nuget"
$env:NUGET_HTTP_CACHE_PATH = "$cache\nuget-http"
$env:NUGET_SCRATCH = "$cache\nuget-scratch"
$env:npm_config_cache = "$cache\npm"
$env:TEMP = "$cache\tmp"
$env:TMP = "$cache\tmp"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://localhost:5084'
$env:DOTNET_ROLL_FORWARD = 'Major' # the ASP.NET Core 8 runtime is not installed, use the newer one

$server = Join-Path $PSScriptRoot 'WikiGuesser.Server'
$client = Join-Path $PSScriptRoot 'wikiguesser.client'

dotnet build $server -v q -clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { exit 1 }

Set-Location $client
if (-not (Test-Path node_modules)) { npm.cmd ci }

$backend = Start-Process dotnet 'bin\Debug\net8.0\WikiGuesser.Server.dll' -WorkingDirectory $server -NoNewWindow -PassThru
try { npm.cmd run dev }
finally { Stop-Process -Id $backend.Id -ErrorAction SilentlyContinue }
