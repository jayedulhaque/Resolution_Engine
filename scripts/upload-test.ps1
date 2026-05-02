param(
    [Parameter(Mandatory = $true)]
    [string]$ImagePath,

    [string]$ApiUrl = "http://localhost:8080/poe/analyze"
)

if (-not (Test-Path -Path $ImagePath)) {
    Write-Error "Image not found: $ImagePath"
    exit 1
}

Write-Host "Uploading image to $ApiUrl ..."

try {
    # Invoke-RestMethod -Form requires PowerShell 7+; curl works on Windows 10+ and PS 5.1
    $curl = Get-Command curl.exe -ErrorAction SilentlyContinue
    if (-not $curl) {
        Write-Error "curl.exe not found. Install PowerShell 7+ or use curl from Git for Windows."
        exit 1
    }

    $raw = & curl.exe -s -X POST $ApiUrl -F "file=@$ImagePath"
    $response = $raw | ConvertFrom-Json
    Write-Host "Response:"
    $response | ConvertTo-Json -Depth 10
}
catch {
    Write-Error "Request failed: $($_.Exception.Message)"
    exit 1
}
