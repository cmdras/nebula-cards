---
  name: kill-port
  description: Kill a Windows-side process holding a TCP port (WSL2 wslrelay leftover). Use when dotnet run fails with
  "address already in use" or the user asks to free/kill a port.
disable-model-invocation: true
---

# Kill Port

  Free a TCP port blocked by a Windows-side process — the common WSL2 leftover after a
  `dotnet run` session exits without cleaning up its `wslrelay`.

  ## Usage

  Argument: port number (e.g. `5204`)

  ## Steps

  1. Find the owning Windows PID via PowerShell. WSL interop requires a Unix socket that
     the sandbox blocks, so the sandbox must be disabled for this call:

     /mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe \
       -Command "Get-NetTCPConnection -LocalPort <port> -ErrorAction SilentlyContinue \
                 | Select-Object LocalAddress, LocalPort, OwningProcess, State"

  2. If a row is returned, show the process name then kill it (sandbox must also be
     disabled for this call — same reason):

     /mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe \
       -Command "Get-Process -Id <pid> | Select-Object Id, ProcessName; \
                 Stop-Process -Id <pid> -Force"

  3. If no rows are returned, report that the port is already free.

  4. Confirm the port is clear (normal sandbox is fine here):
```bash
     ss -tlnp sport = :<port>
```
