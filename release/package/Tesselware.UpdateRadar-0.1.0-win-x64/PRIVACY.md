# Privacy note

Tesselware Update Radar 0.1.0 runs locally on Windows. The MVP does not send telemetry, create an account, upload application lists or store credentials.

The read-only scan starts the local `winget.exe` command and receives its output. WinGet may contact its configured package sources according to the user's Windows configuration. The app does not run installation commands and does not request administrator privileges.

The next version may add optional local history. Any remote diagnostics or telemetry would require a separate documented setting and a new privacy review.
