#Requires -Version 5.1
<#
.SYNOPSIS
    Builds WeatherChecker from the current working tree and deploys it to an existing Azure web app.
.EXAMPLE
    .\install\azure\Update-WeatherCheckerAzure.ps1
#>
[CmdletBinding()]
param(
    [string]$AppName = 'weatherchecker-20261208',
    [string]$ResourceGroup = 'rg-weatherchecker',
    [string]$TenantId
)

$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot 'WeatherCheckerAzure.psm1') -Force

Assert-AppName -AppName $AppName
Initialize-AzureCli -TenantId $TenantId
Publish-WeatherCheckerToAzure -ResourceGroup $ResourceGroup -AppName $AppName
