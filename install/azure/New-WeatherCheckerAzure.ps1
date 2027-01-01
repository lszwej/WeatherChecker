#Requires -Version 5.1
<#
.SYNOPSIS
    Creates the Azure resources for WeatherChecker (resource group, Linux App Service plan, .NET 10 web app) and deploys the first version.
.EXAMPLE
    .\install\azure\New-WeatherCheckerAzure.ps1 -AppName weatherchecker-myname
#>
[CmdletBinding()]
param(
    [string]$AppName = 'weatherchecker-20261208',
    [string]$ResourceGroup = 'rg-weatherchecker',
    [string]$Location = 'swedencentral',
    [string]$PlanName = 'plan-weatherchecker',
    [ValidateSet('F1', 'B1', 'B2', 'B3', 'S1', 'P0V3', 'P1V3')]
    [string]$Sku = 'F1',
    [string]$TenantId
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'WeatherCheckerAzure.psm1') -Force

Assert-AppName -AppName $AppName
Initialize-AzureCli -TenantId $TenantId

Write-Host "Ensuring resource group '$ResourceGroup' in '$Location'..."
Invoke-AzureCli -Arguments @('group', 'create', '--name', $ResourceGroup, '--location', $Location, '--output', 'none') | Out-Null

Write-Host "Ensuring App Service plan '$PlanName' ($Sku, Linux)..."
Invoke-AzureCli -Arguments @(
    'appservice', 'plan', 'create', '--name', $PlanName, '--resource-group', $ResourceGroup,
    '--location', $Location, '--is-linux', '--sku', $Sku, '--output', 'none') | Out-Null

if (Test-AzureWebAppExists -ResourceGroup $ResourceGroup -AppName $AppName) {
    Write-Host "Web app '$AppName' already exists, skipping creation."
}
else {
    Write-Host "Creating web app '$AppName' (DOTNETCORE:10.0)..."
    Invoke-AzureCli -Arguments @(
        'webapp', 'create', '--name', $AppName, '--resource-group', $ResourceGroup,
        '--plan', $PlanName, '--runtime', 'DOTNETCORE:10.0', '--output', 'none') | Out-Null
}

Invoke-AzureCli -Arguments @(
    'webapp', 'update', '--name', $AppName, '--resource-group', $ResourceGroup,
    '--https-only', 'true', '--output', 'none') | Out-Null

Publish-WeatherCheckerToAzure -ResourceGroup $ResourceGroup -AppName $AppName
