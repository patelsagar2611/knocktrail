#requires -Version 7.4
<#
.SYNOPSIS
  Daily commands for KnockTrail.
.EXAMPLE
  ./dev.ps1 setup
#>
param(
    [Parameter(Position = 0)]
    [ValidateSet('help', 'setup', 'run', 'test', 'migrate')]
    [string] $Command = 'help'
)

# Stop at the first error, including errors from programs such as dotnet and npm.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$ProgressPreference = 'SilentlyContinue'

$api = Join-Path $PSScriptRoot 'src' 'KnockTrail.Api'
$data = Join-Path $PSScriptRoot 'src' 'KnockTrail.Data'
$web = Join-Path $PSScriptRoot 'web'
$apiAddress = 'http://localhost:5080'

function Assert-Docker {
    try { docker info *> $null }
    catch { throw 'Docker is not running. Start Docker Desktop, wait until it is ready, then try again.' }
}

function Start-Database {
    Assert-Docker
    # --wait returns only when PostgreSQL accepts connections.
    docker compose up --detach --wait
}

function Update-Database {
    dotnet tool restore
    dotnet ef database update --project $data --startup-project $api
}

function Wait-Api($process) {
    Write-Host 'Waiting for the API...'
    foreach ($attempt in 1..120) {
        if ($process.HasExited) { throw 'The API stopped while starting. Read the messages above.' }
        try {
            # Any answer will do, even an error. It means that the API is listening.
            Invoke-WebRequest "$apiAddress/api/status" -SkipHttpErrorCheck -TimeoutSec 10 | Out-Null
            return
        }
        catch { Start-Sleep -Seconds 1 }
    }
    throw 'The API did not start within two minutes.'
}

function Start-App {
    if (-not (Test-Path (Join-Path $web 'node_modules'))) { throw 'Run ./dev.ps1 setup first.' }
    Start-Database

    # The API runs in the background and the web app in front. Ctrl+C stops both.
    $process = Start-Process dotnet -NoNewWindow -PassThru -ArgumentList @(
        'watch', '--non-interactive', '--project', "`"$api`"", 'run')
    try {
        Wait-Api $process
        Write-Host 'Open http://localhost:5173 in your browser. Press Ctrl+C to stop.'
        npm --prefix $web run dev
    }
    finally {
        # "true" also stops the programs that dotnet watch started.
        if (-not $process.HasExited) { $process.Kill($true) }
    }
}

Push-Location $PSScriptRoot
try {
    switch ($Command) {
        'setup' {
            Start-Database
            dotnet restore
            npm --prefix $web ci
            Update-Database
            Write-Host 'Ready. Now run ./dev.ps1 run'
        }
        'run' { Start-App }
        'test' {
            # The database tests start their own PostgreSQL, so your local data is never touched.
            Assert-Docker
            dotnet test --solution KnockTrail.slnx
            # The web build also checks the TypeScript types.
            npm --prefix $web run build
        }
        'migrate' {
            Start-Database
            Update-Database
        }
        'help' {
            Write-Host 'setup    Install packages, start PostgreSQL and update its tables'
            Write-Host 'run      Start the API and the web app'
            Write-Host 'test     Run all tests and check the web app'
            Write-Host 'migrate  Update the tables. Never changes data'
        }
    }
}
finally { Pop-Location }
