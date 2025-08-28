# GitHub Secrets Setup Script for BookRecommender Proto
param(
    [string]$ConfigFile = "../config/azure-config.json",
    [string]$OpenAiApiKey = $env:OPENAI_API_KEY,
    [string]$UserSecretsProject,  # auto-detected if not specified
    [switch]$Force  # overwrite existing secrets
)

$ErrorActionPreference = "Stop"

Write-Host "[STEP] Checking GitHub CLI installation..." -ForegroundColor Blue
try {
    $ghVersion = gh version 2>$null
    Write-Host "[SUCCESS] GitHub CLI found" -ForegroundColor Green
} catch {
    Write-Host "[ERROR] GitHub CLI is not installed. Please install it first." -ForegroundColor Red
    Write-Host "[ERROR] Download from: https://cli.github.com/" -ForegroundColor Red
    exit 1
}

Write-Host "[STEP] Checking GitHub CLI authentication..." -ForegroundColor Blue
try {
    $ghAuth = gh auth status 2>&1
    Write-Host "[SUCCESS] GitHub CLI authenticated" -ForegroundColor Green
} catch {
    Write-Host "[ERROR] Please run 'gh auth login' first" -ForegroundColor Red
    exit 1
}

Write-Host "[STEP] Loading Azure configuration..." -ForegroundColor Blue
if (-not (Test-Path $ConfigFile)) {
    Write-Host "[ERROR] Configuration file not found: $ConfigFile" -ForegroundColor Red
    Write-Host "[ERROR] Please run '.\Setup-Azure.ps1' first" -ForegroundColor Red
    exit 1
}

$config = Get-Content $ConfigFile | ConvertFrom-Json
Write-Host "[SUCCESS] Configuration loaded successfully" -ForegroundColor Green

$SubscriptionId = $config.subscriptionId
$TenantId = $config.tenantId
$ResourceGroupName = $config.resourceGroupName
$ClientId = $config.managedIdentity.clientId
$GitHubRepo = $config.github.repository
$StaticWebAppName = $config.staticWebApp.name
$PostgresConnectionString = $config.postgresql.connectionString

Write-Host "[STEP] Setting GitHub repository context to: $GitHubRepo" -ForegroundColor Blue

# Auto-detect UserSecretsProject if not specified
if (-not $UserSecretsProject) {
    Write-Host "[STEP] Searching for project with UserSecretsId..." -ForegroundColor Blue
    
    # Search for .csproj files recursively from script directory
    $searchPaths = @(
        "./**/*.csproj"
    )
    
    foreach ($searchPath in $searchPaths) {
        Write-Host "[INFO] Searching in: $searchPath" -ForegroundColor Cyan
        $projects = Get-ChildItem -Path $searchPath -Recurse -ErrorAction SilentlyContinue
        
        foreach ($project in $projects) {
            try {
                $content = Get-Content $project.FullName -Raw -ErrorAction SilentlyContinue
                if ($content -and $content -match '<UserSecretsId>([^<]+)</UserSecretsId>') {
                    $UserSecretsProject = $project.FullName
                    Write-Host "[SUCCESS] Found project with UserSecretsId: $UserSecretsProject" -ForegroundColor Green
                    break
                }
            } catch {
                # Skip files that can't be read
                continue
            }
        }
        
        if ($UserSecretsProject) { break }
    }
    
    if (-not $UserSecretsProject) {
        Write-Host "[WARNING] No project file with UserSecretsId found. OpenAI key detection may fail." -ForegroundColor Yellow
    }
}

# Helper function to set secrets with re-entrancy support
function Set-GitHubSecret {
    param(
        [string]$Name,
        [string]$Value,
        [string]$Repository
    )
    
    if (-not $Value) {
        Write-Host "[WARNING] Skipping $Name (empty value)" -ForegroundColor Yellow
        return $false
    }
    
    # Check if secret already exists
    $existingSecrets = gh secret list -R $Repository --json name | ConvertFrom-Json
    $exists = $existingSecrets | Where-Object { $_.name -eq $Name }
    
    if ($exists -and -not $Force) {
        Write-Host "[INFO] Secret $Name already exists (use -Force to overwrite)" -ForegroundColor Yellow
        return $true
    }
    
    try {
        $Value | gh secret set $Name -R $Repository
        Write-Host "[SUCCESS] Secret $Name created/updated" -ForegroundColor Green
        return $true
    } catch {
        Write-Host "[ERROR] Failed to set secret $Name : $($_.Exception.Message)" -ForegroundColor Red
        return $false
    }
}

Write-Host "[STEP] Creating GitHub secrets..." -ForegroundColor Blue

$secretsToCreate = @(
    @{ Name = "BOOKRECOMMENDER_PROTO_AZURE_CLIENT_ID"; Value = $ClientId },
    @{ Name = "BOOKRECOMMENDER_PROTO_AZURE_TENANT_ID"; Value = $TenantId },
    @{ Name = "BOOKRECOMMENDER_PROTO_AZURE_SUBSCRIPTION_ID"; Value = $SubscriptionId },
    @{ Name = "BOOKRECOMMENDER_PROTO_AZURE_RESOURCE_GROUP"; Value = $ResourceGroupName },
    @{ Name = "BOOKRECOMMENDER_PROTO_POSTGRES_CONNECTION_STRING"; Value = $PostgresConnectionString }
)

$secretsCreated = 0
foreach ($secret in $secretsToCreate) {
    if (Set-GitHubSecret -Name $secret.Name -Value $secret.Value -Repository $GitHubRepo) {
        $secretsCreated++
    }
}

# Handle OpenAI API Key
Write-Host "[STEP] Processing OpenAI API Key..." -ForegroundColor Blue
if (-not $OpenAiApiKey -and (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    try {
        Write-Host "[INFO] Checking user-secrets for OpenAI key in project: $UserSecretsProject" -ForegroundColor Cyan
        if (Test-Path $UserSecretsProject) {
            $OpenAiApiKey = dotnet user-secrets list --project $UserSecretsProject 2>&1 |
                ForEach-Object {
                    $line = $_.ToString().Trim()
                    if ($line -like "OpenAI:ApiKey*") {
                        return ($line -split '=', 2)[1].Trim()
                    }
                } | Select-Object -First 1
            if ($OpenAiApiKey) {
                Write-Host "[INFO] Found OpenAI key in user-secrets" -ForegroundColor Cyan
            } else {
                Write-Host "[WARNING] No OpenAI key found in user-secrets" -ForegroundColor Yellow
            }
        } else {
            Write-Host "[WARNING] Project file not found: $UserSecretsProject" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "[WARNING] Could not read OpenAI key from user-secrets: $($_.Exception.Message)" -ForegroundColor Yellow
    }
}

if ($OpenAiApiKey) { 
    if (Set-GitHubSecret -Name "BOOKRECOMMENDER_PROTO_OPENAI_TOKEN" -Value $OpenAiApiKey -Repository $GitHubRepo) {
        $secretsCreated++
    }
} else {
    Write-Host "[WARNING] No OpenAI API key available. Set environment variable OPENAI_API_KEY or add to user-secrets" -ForegroundColor Yellow
}

Write-Host "[STEP] Retrieving Static Web App deployment token..." -ForegroundColor Blue
try {
    $deploymentToken = az staticwebapp secrets list --name $StaticWebAppName --resource-group $ResourceGroupName --query "properties.apiKey" -o tsv
    if ([string]::IsNullOrEmpty($deploymentToken)) {
        Write-Host "[ERROR] Failed to retrieve deployment token. Make sure the Static Web App exists." -ForegroundColor Red
        exit 1
    }
    Write-Host "[SUCCESS] Deployment token retrieved" -ForegroundColor Green
} catch {
    Write-Host "[ERROR] Failed to retrieve deployment token. Make sure the Static Web App exists and you have access." -ForegroundColor Red
    exit 1
}

Write-Host "[STEP] Setting Static Web App deployment token secret..." -ForegroundColor Blue
if (Set-GitHubSecret -Name "AZURE_STATIC_WEB_APPS_API_TOKEN" -Value $deploymentToken -Repository $GitHubRepo) {
    $secretsCreated++
}

Write-Host "[STEP] Verifying GitHub secrets..." -ForegroundColor Blue
$secretsList = gh secret list -R $GitHubRepo --json name | ConvertFrom-Json

$expectedSecrets = @(
    "BOOKRECOMMENDER_PROTO_AZURE_CLIENT_ID",
    "BOOKRECOMMENDER_PROTO_AZURE_TENANT_ID", 
    "BOOKRECOMMENDER_PROTO_AZURE_SUBSCRIPTION_ID",
    "BOOKRECOMMENDER_PROTO_AZURE_RESOURCE_GROUP",
    "BOOKRECOMMENDER_PROTO_POSTGRES_CONNECTION_STRING",
    "AZURE_STATIC_WEB_APPS_API_TOKEN"
)

$allFound = $true
foreach ($secretName in $expectedSecrets) {
    $found = $false
    foreach ($secret in $secretsList) {
        if ($secret.name -eq $secretName) {
            $found = $true
            break
        }
    }
    if ($found) {
        Write-Host "[SUCCESS] Secret found: $secretName" -ForegroundColor Green
    } else {
        Write-Host "[ERROR] Secret missing: $secretName" -ForegroundColor Red
        $allFound = $false
    }
}

Write-Host ""
if ($allFound) {
    Write-Host "GitHub Secrets Setup Completed Successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Summary: $secretsCreated secrets processed" -ForegroundColor Cyan
    Write-Host "Available Secrets:"
    Write-Host "- BOOKRECOMMENDER_PROTO_AZURE_CLIENT_ID"
    Write-Host "- BOOKRECOMMENDER_PROTO_AZURE_TENANT_ID"
    Write-Host "- BOOKRECOMMENDER_PROTO_AZURE_SUBSCRIPTION_ID"
    Write-Host "- BOOKRECOMMENDER_PROTO_AZURE_RESOURCE_GROUP"
    Write-Host "- BOOKRECOMMENDER_PROTO_POSTGRES_CONNECTION_STRING"
    Write-Host "- AZURE_STATIC_WEB_APPS_API_TOKEN"
    if ($OpenAiApiKey) {
        Write-Host "- BOOKRECOMMENDER_PROTO_OPENAI_TOKEN"
    }
    Write-Host ""
    Write-Host "Next Steps:"
    Write-Host "1. Push changes to trigger the deployment workflow"
    Write-Host "2. The workflow will use managed identity for Azure authentication"
    Write-Host "3. Monitor GitHub Actions for deployment status"
} else {
    Write-Host "Some secrets could not be verified. Please check the output above." -ForegroundColor Red
    Write-Host "Note: This may be due to timing issues with GitHub's API." -ForegroundColor Yellow
    exit 1
}
