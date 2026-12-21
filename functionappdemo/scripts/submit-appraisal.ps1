[CmdletBinding()]
param(
    [string]$Endpoint = "http://localhost:7071/api/appraisals",
    [string]$FunctionKey,
    [string]$PayloadPath
)

$headers = @{}
if (-not [string]::IsNullOrWhiteSpace($FunctionKey)) {
    $headers["x-functions-key"] = $FunctionKey
}

if ([string]::IsNullOrWhiteSpace($PayloadPath)) {
    $body = @{
        employeeId = "E-1042"
        employeeName = "Taylor Employee"
        managerName = "Morgan Manager"
        reviewPeriod = "FY2026"
        rating = 4
        comments = "Dummy appraisal submission for local testing."
    } | ConvertTo-Json
}
else {
    $body = Get-Content -LiteralPath $PayloadPath -Raw
}

Invoke-RestMethod `
    -Method Post `
    -Uri $Endpoint `
    -Headers $headers `
    -ContentType "application/json" `
    -Body $body
