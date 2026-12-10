param([string]$Tool = '', [string]$ArgumentsJson = '{}')
$ErrorActionPreference = 'Stop'
$start = [System.Diagnostics.ProcessStartInfo]::new()
$start.FileName = 'C:/Users/ASUS/AppData/Local/Unity/bin/unity.exe'
$start.Arguments = 'mcp --project-path C:/Users/ASUS/Documents/EvenI/TurnZero/TurnZero --tools eval*,stop,open,list_open,list_instances'
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.RedirectStandardInput = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$client = [System.Diagnostics.Process]::Start($start)
$errors = $client.StandardError.ReadToEndAsync()
function Send-Request([int]$Id, [string]$Method, $Parameters) {
    $request = @{ jsonrpc = '2.0'; id = $Id; method = $Method; params = $Parameters }
    $client.StandardInput.WriteLine(($request | ConvertTo-Json -Depth 30 -Compress))
    $client.StandardInput.Flush()
    while ($true) {
        $pending = $client.StandardOutput.ReadLineAsync()
        if (-not $pending.Wait(25000)) { throw "Unity MCP timed out: $Method" }
        $line = $pending.Result
        if ($null -eq $line) { throw 'Unity MCP stream closed' }
        try { $response = $line | ConvertFrom-Json } catch { continue }
        if ($response.id -eq $Id) { return $response }
    }
}
try {
    $null = Send-Request 1 'initialize' @{ protocolVersion = '2024-11-05'; capabilities = @{}; clientInfo = @{ name = 'TurnZero-effect-verification'; version = '1' } }
    $client.StandardInput.WriteLine('{"jsonrpc":"2.0","method":"notifications/initialized"}')
    $client.StandardInput.Flush()
    $inventory = Send-Request 2 'tools/list' @{}
    if ([string]::IsNullOrEmpty($Tool)) {
        $inventory.result.tools | Select-Object name,inputSchema | ConvertTo-Json -Depth 12
    } else {
        if (-not ($inventory.result.tools | Where-Object name -eq $Tool)) { throw "Unavailable tool: $Tool" }
        $answer = Send-Request 3 'tools/call' @{ name = $Tool; arguments = ($ArgumentsJson | ConvertFrom-Json) }
        $answer | ConvertTo-Json -Depth 20
    }
} finally {
    $client.StandardInput.Close()
    if (-not $client.WaitForExit(2000)) { $client.Kill() }
    $client.Dispose()
}
